using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Rytm do wystukania. Podstawa programowa, s. 214: uczeń realizuje jedno- i dwugłosowe rytmy, także a vista. Podział na klasy według
/// wymagań szkoły: w klasie 6 dwa głosy, prawą i lewą ręką, oraz rytm z pamięci.
/// </summary>
/// <param name="Rhythm">Lewa ręka jest w <see cref="Dictation.GivenVoice"/>.</param>
/// <param name="Way">Kod sposobu wystukiwania.</param>
internal sealed record TapTask(Dictation Rhythm, string Way)
{
    public const string FromNotes = "notes";
    public const string ByEar = "ear";
    public const string FromMemory = "memory";
    public const string BothHands = "hands";

    private const int Longest = 8;

    /// <summary>Dłuższego rytmu nie da się zapamiętać ze słuchu, a dwa długie rytmy nie zmieściłyby się na małym ekranie.</summary>
    private const int LongestHard = 4;

    private const int BarsByEar = 2;

    private const int MemoryClass = 4;
    private const int HandsClass = 6;

    // Obie ręce mają różne rytmy, więc każdy z osobna musi być prosty
    private const int RightClass = 3;
    private const int LeftClass = 1;
    private const int CompoundClass = 3;

    private const int RightNote = DictationNote.MiddleTreble;
    private const int LeftNote = 23;
    private const int MaxAttempts = 40;

    public bool HasTwoHands => Rhythm.GivenVoice is not null;
    public bool IsByEar => Way == ByEar;
    public bool IsFromMemory => Way == FromMemory;

    /// <summary>Prawa ręka, a pod nią lewa.</summary>
    private IEnumerable<IReadOnlyList<IReadOnlyList<DictationNote>>> Voices =>
        Rhythm.GivenVoice is { } left ? new[] { Rhythm.Bars, left.Bars } : new[] { Rhythm.Bars };

    public static EarSetting GetSetting(StudyLevel level)
    {
        var items = new List<EarSettingItem> { new(FromNotes, "z nut"), new(ByEar, "ze słuchu") };
        if (level.Number >= MemoryClass)
        {
            items.Add(new EarSettingItem(FromMemory, "z pamięci"));
        }

        if (level.Number >= HandsClass)
        {
            items.Add(new EarSettingItem(BothHands, "na dwie ręce"));
        }

        return new EarSetting("Stukam", items, items[0]);
    }

    public static int GetLongest(string? way) => way is ByEar or BothHands ? LongestHard : Longest;

    /// <summary>Liczba taktów na początek.</summary>
    public static int GetDefaultBars(string? way, StudyLevel level) => way == ByEar ? BarsByEar : level.DefaultBars;

    /// <exception cref="NoMaterialException">Z zakresu nie da się ułożyć takiego rytmu.</exception>
    public static TapTask Create(DictationGenerator generator, DictationRequest request, string way)
    {
        if (way != BothHands)
        {
            // Rytm, którego nie widać, musi dać się zapamiętać
            return new TapTask(generator.Create(way == FromNotes ? request : request with { Level = request.Level.CreateEasier() }), way);
        }

        var simple = request with { HasFeatures = false };
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var right = generator.Create(simple with { Level = Simplify(request.Level, RightClass) });
            var left = generator.Create(simple with { Level = Simplify(request.Level, LeftClass), Metre = right.Metre });
            if (!right.IsSame(left.Bars))
            {
                return new TapTask(right with { GivenVoice = new DictationVoice(Bass: false, IsUpper: false, left.Bars) }, way);
            }
        }

        throw new NoMaterialException("Nie udało się ułożyć dwóch różnych rytmów.");
    }

    // Bez trioli, bo ta jest dopiero od klasy 4. Własny zakres też się upraszcza, ale tylko do rytmów, które ma
    private static StudyLevel Simplify(StudyLevel level, int simplestClass)
    {
        var own = level.ToOwn(level.Code, level.Name);
        own.Rhythms = level.Rhythms
            .Where(cell => cell.FromClass <= (cell.IsCompound ? CompoundClass : simplestClass))
            .Select(cell => cell.Code)
            .ToList();
        return StudyLevel.Create(own);
    }

    // ---- Dźwięk ----

    /// <summary>Wzór: odliczanie i rytm razem z pulsem. Lewa ręka brzmi niżej.</summary>
    public IReadOnlyList<NoteSound.ScoreTone> CreateModel(double tempo)
    {
        var voices = Voices.Select((bars, hand) => (IReadOnlyList<IReadOnlyList<DictationNote>>)bars
            .Select(bar => (IReadOnlyList<DictationNote>)bar
                .Select(note => DictationNote.Create(hand == 0 ? RightNote : LeftNote, "none", note.Duration, note.IsRest) with { IsTied = note.IsTied })
                .ToList())
            .ToList());
        return DictationPlayback.Create(voices.ToList(), Rhythm.Metre, tempo, isFlat: false, countIn: true, hasPulse: true, Rhythm.Upbeat);
    }

    /// <summary>To, co uczeń wystukał, razem z pulsem.</summary>
    /// <param name="taps">Uderzenia każdej ręki w sekundach od początku odliczania.</param>
    public IReadOnlyList<NoteSound.ScoreTone> CreateOwn(IReadOnlyList<IReadOnlyList<double>> taps, double tempo)
    {
        const double seconds = 0.2;
        var keys = new[] { RightNote, LeftNote }.Select(number => new MusicNote(number, "none").MidiKey).ToList();
        return DictationPlayback.CreatePulse(Rhythm, tempo)
            .Concat(taps.SelectMany((hand, index) => hand.Where(time => time >= 0).Select(time => new NoteSound.ScoreTone(time, keys[index], seconds, 0.7))))
            .ToList();
    }

    /// <summary>Początki nut każdej ręki w sekundach od początku odliczania. Nuta przedłużona łukiem to jedno uderzenie.</summary>
    public IReadOnlyList<IReadOnlyList<double>> GetOnsets(double tempo)
    {
        var start = DictationPlayback.GetCountInSeconds(Rhythm, tempo);
        var unit = DictationPlayback.GetUnit(tempo);
        return Voices.Select(bars => (IReadOnlyList<double>)GetSounds(bars).Select(sound => start + GetTime(sound) * unit).ToList()).ToList();
    }

    /// <summary>Jak długo trwa odliczanie i cały rytm.</summary>
    public double GetSeconds(double tempo) =>
        DictationPlayback.GetCountInSeconds(Rhythm, tempo) + Rhythm.Bars.SelectMany(bar => bar).Sum(note => note.Duration) * DictationPlayback.GetUnit(tempo);

    private IEnumerable<DictationSound> GetSounds(IReadOnlyList<IReadOnlyList<DictationNote>> bars) =>
        DictationSound.Find(Rhythm, bars).Where(sound => !sound.Note.IsRest);

    private int GetTime(DictationSound sound) => Enumerable.Range(0, sound.Bar).Sum(Rhythm.GetLength) + sound.Position;

    // ---- Zapis ----

    /// <param name="check">Null oznacza rytm przed wystukaniem.</param>
    public IReadOnlyList<SheetRow> CreateRows(TapCheck? check)
    {
        // Miejsce na strzałki jest od początku, żeby nuty się nie przesuwały
        const string noCaption = " ";
        return Voices.Select((bars, hand) =>
        {
            var marks = GetSounds(bars)
                .SelectMany((sound, index) => sound.Parts.Select((part, number) => (part, Mark: check?.Marks[hand][index], IsFirst: number == 0)))
                .ToDictionary(item => item.part);
            var row = DictationSheet.CreateRow(Rhythm.Tonality, Rhythm.Metre, bass: false, isRhythmOnly: true, bars, offset: 0, Rhythm.Upbeat);
            return (SheetRow)(row with
            {
                IsJoinedToNext = hand == 0 && HasTwoHands,
                Bars = row.Bars.Select((bar, barIndex) => bar with
                {
                    Notes = bar.Notes.Select((note, index) => marks.TryGetValue((barIndex, index), out var item) && item.Mark is { } mark
                        ? note with { Caption = item.IsFirst ? GetSymbol(mark) : noCaption, Color = mark == TapMark.Good ? EarSheet.Right : EarSheet.Wrong }
                        : note with { Caption = noCaption }).ToList()
                }).ToList()
            });
        }).ToList();

        static string GetSymbol(TapMark mark) => mark switch
        {
            TapMark.Early => "←",
            TapMark.Late => "→",
            TapMark.Missed => "×",
            _ => noCaption
        };
    }

    // ---- Wynik ----

    public StudyAnswer CreateResult(TapCheck check)
    {
        var missed = Voices.SelectMany((bars, hand) => GetSounds(bars)
                .Zip(check.Marks[hand], (sound, mark) => (Sound: sound, Mark: mark))
                .Where(item => item.Mark != TapMark.Good)
                .GroupBy(item => item.Sound.Bar)
                .Select(bar => RhythmCell.GetName(bars[bar.Key], Rhythm.Metre, bar.First().Sound)))
            .OfType<string>()
            .ToList();
        return new StudyAnswer { Right = check.Good, Total = check.Total, MissedRhythms = missed.Count > 0 ? missed : null };
    }
}
