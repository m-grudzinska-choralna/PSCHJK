using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Melodia do zaśpiewania z nut. Podstawa programowa, s. 213–214: uczeń śpiewa a vista i transponuje głosem. Podział na klasy według
/// wymagań szkoły: od klasy 4 także klucz basowy i melodie, których trzeba się nauczyć z zapisu i zaśpiewać bez nut.
/// </summary>
/// <param name="Written">Melodia w nutach.</param>
/// <param name="Sung">To, co uczeń ma zaśpiewać; inne niż w nutach tylko wtedy, gdy śpiewa w innej tonacji.</param>
/// <param name="Way">Kod sposobu śpiewania.</param>
internal sealed record SingingTask(Dictation Written, Dictation Sung, string Way)
{
    public const string FromNotes = "notes";
    public const string FromMemory = "memory";
    public const string InOtherKey = "key";

    /// <summary>Tyle taktów da się od razu śpiewać w innej tonacji, a na małym ekranie widać naraz oba zapisy.</summary>
    public const int LongestInOtherKey = 4;

    private const int AdvancedClass = 4;
    private const int SeventhClass = 5;

    /// <summary>Od a małego do e dwukreślnego: skala, w której dzieci śpiewają wygodnie. W kluczu basowym to samo oktawę niżej.</summary>
    private const int LowestNote = 21;
    private const int HighestNote = 32;

    // Po przeniesieniu do innej tonacji melodia może wyjść trochę poza tę skalę: od g małego do f dwukreślnego
    private const int Margin = 1;

    /// <summary>Najdalej o tercję, a więc tak jak w pisemnej transpozycji.</summary>
    private const int MaxSteps = 2;

    private const int Octave = 7;
    private const int MaxAttempts = 100;

    public bool IsFromMemory => Way == FromMemory;
    public bool IsInOtherKey => Way == InOtherKey;

    /// <summary>Null w klasach, w których śpiewa się tylko z nut.</summary>
    public static EarSetting? GetSetting(StudyLevel level)
    {
        if (level.Number < AdvancedClass)
        {
            return null;
        }

        var items = new EarSettingItem[] { new(FromNotes, "z nut"), new(FromMemory, "z pamięci"), new(InOtherKey, "w innej tonacji") };
        return new EarSetting("Śpiewam", items, items[0]);
    }

    /// <exception cref="NoMaterialException">Z zakresu nie da się ułożyć takiej melodii.</exception>
    public static SingingTask Create(DictationGenerator generator, DictationRequest request, string way, Random random)
    {
        var (from, to) = request.Level.GetRange(bass: false);
        var octaves = request.Bass ? Octave : 0;
        request = request with { Level = request.Level.CreateEasier(), Range = (Math.Max(from, LowestNote) - octaves, Math.Min(to, HighestNote) - octaves) };
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var melody = generator.Create(request);
            if (!HasSmoothEnding(melody))
            {
                continue;
            }

            if (way != InOtherKey)
            {
                return new SingingTask(melody, melody, way);
            }

            var numbers = GetNumbers(melody);
            var fitting = GetShifts(melody.Tonality, request.Level)
                .Where(shift => numbers.Min() + shift.Steps >= LowestNote - Margin - octaves && numbers.Max() + shift.Steps <= HighestNote + Margin - octaves)
                .ToList();
            if (fitting.Count > 0)
            {
                return new SingingTask(melody, Move(melody, fitting[random.Next(fitting.Count)]), way);
            }
        }

        throw new NoMaterialException("Nie udało się ułożyć melodii do śpiewania.");
    }

    private static IReadOnlyList<int> GetNumbers(Dictation melody) =>
        melody.Bars.SelectMany(bar => bar).Where(note => !note.IsRest).Select(note => note.Note.Number).ToList();

    // Skala głosu nie zawsze ma obie toniki, więc dźwięk prowadzący mógłby zamiast na wyższą opaść o septymę na niższą
    private static bool HasSmoothEnding(Dictation melody)
    {
        const int leading = 6;
        const int fifth = 4;
        var numbers = GetNumbers(melody);
        if (numbers.Count < 2)
        {
            return true;
        }

        var step = numbers[^1] - numbers[^2];
        return DictationGenerator.GetDegree(melody.Tonality, numbers[^2]) == leading ? step == 1 : Math.Abs(step) <= fifth;
    }

    // Nowej tonacji nie trzeba czytać z nut, więc własny zakres z jedną tonacją bierze ją spoza siebie
    private static IReadOnlyList<KeyShift> GetShifts(Tonality source, StudyLevel level)
    {
        var known = Find(level.Tonalities);
        return known.Count > 0 ? known : Find(StudyLevel.AllTonalities);

        List<KeyShift> Find(IEnumerable<Tonality> targets) =>
            KeyShift.FindNearest(source, targets).Where(shift => Math.Abs(shift.Steps) is >= 1 and <= MaxSteps).ToList();
    }

    private static Dictation Move(Dictation melody, KeyShift shift) => melody with
    {
        Tonality = shift.Target,
        Bars = melody.Bars.Select(bar => (IReadOnlyList<DictationNote>)bar.Select(note => note.IsRest ? note : Move(note, shift)).ToList()).ToList()
    };

    private static DictationNote Move(DictationNote note, KeyShift shift)
    {
        var moved = note.Note.Move(shift.Steps, shift.Semitones)!;
        return DictationNote.Create(moved.Number, moved.ChromaticSign, note.Duration) with { IsTied = note.IsTied };
    }

    // ---- Dźwięk ----

    /// <summary>
    /// Utrwalenie tonacji: od klasy 4 triada, a od 5 także D7 z rozwiązaniem. Na końcu zawsze sama tonika, bo od niej szuka się pierwszego
    /// dźwięku.
    /// </summary>
    public IReadOnlyList<NoteSound.ScoreTone> CreateIntro(StudyLevel level, Random random)
    {
        var tonic = DictationPlayback.CreateTonic(Sung.Tonality, Sung.Bass);
        if (level.Number < AdvancedClass)
        {
            return tonic;
        }

        const double pause = 0.35;
        var dominant = level.Number >= SeventhClass ? HarmonicFunction.DominantSeventh : HarmonicFunction.Dominant;
        return EarScore.Join(pause, KeyIntro.CreateTriad(Sung.Tonality, random, dominant), tonic);
    }

    public IReadOnlyList<NoteSound.ScoreTone> CreateFirstNote()
    {
        const double seconds = 1.6;
        return new[] { new NoteSound.ScoreTone(0, Sung.Bars.SelectMany(bar => bar).First(note => !note.IsRest).Note.MidiKey, seconds, 0.85) };
    }

    /// <summary>Dwa takty odliczania, a potem puls przez całą melodię, żeby uczeń nie zgubił tempa.</summary>
    public IReadOnlyList<NoteSound.ScoreTone> CreateCountIn(double tempo) => DictationPlayback.CreatePulse(Sung, tempo);

    /// <summary>Dźwięki, które mikrofon ma usłyszeć. Kilka nut połączonych łukiem to jeden dźwięk.</summary>
    public IReadOnlyList<SungNote> CreateNotes(double tempo) => GetSounds(Sung)
        .Select(sound => new SungNote(
            DictationPlayback.GetStart(Sung, sound, tempo), sound.Length * DictationPlayback.GetUnit(tempo), sound.Note.Note.MidiKey))
        .ToList();

    private static IEnumerable<DictationSound> GetSounds(Dictation melody) => DictationSound.Find(melody, melody.Bars).Where(sound => !sound.Note.IsRest);

    /// <summary>Uczeń śpiewał dobrze, ale w tonacji z nut, a nie w tej, w której miał.</summary>
    public bool IsWrittenKey(int shift)
    {
        const int octave = 12;
        return IsInOtherKey && (GetFirst(Written).MidiKey - GetFirst(Sung).MidiKey - shift) % octave == 0;
    }

    // ---- Zapis ----

    /// <param name="getName">Nazwa pod nutą; null oznacza nuty bez podpisów, ale z miejscem na nie.</param>
    /// <param name="check">To, co usłyszał mikrofon: kolor nut, a pod złą nutą strzałka albo krzyżyk zamiast nazwy.</param>
    public static SheetBarsRow CreateRow(Dictation melody, Func<MusicNote, string>? getName, SungCheck? check = null)
    {
        // Pusty podpis zabrałby też miejsce na podpisy, a wtedy nuty przesuwałyby się po odsłuchaniu wzoru
        const string noName = " ";
        var row = DictationSheet.CreateRow(melody.Tonality, melody.Metre, melody.Bass, isRhythmOnly: false, melody.Bars, offset: 0, melody.Upbeat);
        var marks = check is null
            ? new Dictionary<(int Bar, int Index), SungMark>()
            : GetSounds(melody).Zip(check.Marks).SelectMany(item => item.First.Parts.Select(part => (part, item.Second))).ToDictionary(item => item.part, item => item.Second);
        return row with
        {
            Bars = row.Bars.Select((bar, barIndex) => bar with
            {
                Notes = bar.Notes.Select((note, index) => marks.TryGetValue((barIndex, index), out var mark)
                    ? note with { Caption = GetSymbol(mark) ?? GetName(note), Color = mark == SungMark.Good ? EarSheet.Right : EarSheet.Wrong }
                    : note with { Caption = GetName(note) }).ToList()
            }).ToList()
        };

        string GetName(SheetNote note) => getName is null || note.IsRest ? noName : getName(note.Note);

        static string? GetSymbol(SungMark mark) => mark switch
        {
            SungMark.Low => "↑",
            SungMark.High => "↓",
            SungMark.Missed => "×",
            _ => null
        };
    }

    // ---- Opis ----

    /// <summary>Np. „o tercję małą niżej”.</summary>
    public string DescribeShift()
    {
        var (from, to) = (GetFirst(Written), GetFirst(Sung));
        var (interval, direction) = MusicInterval.FindBetween(from, to)!.Value;
        return $"o {TheoryText.GetAccusative(interval)} {(direction > 0 ? "wyżej" : "niżej")}";
    }

    private static MusicNote GetFirst(Dictation melody) => melody.Bars.SelectMany(bar => bar).First(note => !note.IsRest).Note;

    /// <summary>Samoocena do „Co już umiem”. Nazwa mówi, co jeszcze poćwiczyć.</summary>
    public StudyAnswer CreateAnswer(bool isRight)
    {
        var asked = IsFromMemory ? "śpiewanie z pamięci"
            : IsInOtherKey ? "śpiewanie w innej tonacji"
            : Written.Bass ? "melodie w kluczu basowym"
            : Written.Tonality.IsMajor ? "melodie durowe" : "melodie molowe";
        return isRight ? StudyAnswer.Create(asked, given: null) : StudyAnswer.CreateMistake(asked, string.Empty);
    }
}
