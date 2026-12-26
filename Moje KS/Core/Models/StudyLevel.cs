using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Zakres materiału wspólny dla wszystkich ćwiczeń: klasa cyklu sześcioletniego albo własny zakres nauczyciela, który od niej wychodzi.
/// Tonacje, interwały i trójdźwięki klas 1–3 pochodzą z programu PSM I st. w Jeleniej Górze, a klas 4–6 także z wymagań edukacyjnych
/// dla pierwszego etapu nauczania (liczba znaków przykluczowych, metra, synkopy).
/// </summary>
public sealed class StudyLevel
{
    private static readonly string[] SimpleMetres = { "2/4", "3/4" };
    private static readonly string[] QuarterMetres = { "2/4", "3/4", "4/4" };
    private static readonly string[] AllMetres = { "2/4", "3/4", "4/4", "3/8", "6/8" };

    private static readonly string[] SimpleIntervals = { "1", "2>", "2", "3>", "3", "4", "5", "6>", "6", "7", "7<", "8" };

    private static readonly string[] TwoSigns = { "C-dur", "G-dur", "F-dur", "D-dur", "B-dur", "a-moll", "e-moll", "d-moll", "h-moll", "g-moll" };
    private static readonly string[] ThreeSigns = TwoSigns.Concat(new[] { "A-dur", "Es-dur", "fis-moll", "c-moll" }).ToArray();

    /// <summary>Tonacje do własnego zakresu: niektóre szkoły dochodzą do czterech znaków.</summary>
    public static IReadOnlyList<Tonality> AllTonalities { get; } = Find(
        Tonality.All, tonality => tonality.Name,
        "C-dur", "G-dur", "F-dur", "D-dur", "B-dur", "A-dur", "Es-dur", "E-dur", "As-dur",
        "a-moll", "e-moll", "d-moll", "h-moll", "g-moll", "fis-moll", "c-moll", "cis-moll", "f-moll");

    public static IReadOnlyList<Metre> AllMetreItems { get; } = Find(Metre.All, metre => metre.ToString(), AllMetres);

    /// <summary>Interwały do własnego zakresu. Kwarta zwiększona oznacza też kwintę zmniejszoną, bo brzmią tak samo.</summary>
    public static IReadOnlyList<MusicInterval> AllIntervals { get; } =
        Find(MusicInterval.All, interval => interval.Symbol, "1", "2>", "2", "3>", "3", "4", IntervalStep.Tritone, "5", "6>", "6", "7", "7<", "8");

    /// <summary>Klasy 1–6. Numery nut zakresów: 23 to c razkreślne, 30 to c dwukreślne.</summary>
    public static IReadOnlyList<StudyLevel> Classes { get; } = new StudyLevel[]
    {
        new(1, new[] { "C-dur" }, SimpleMetres, new[] { "1", "3>", "3", "5", "8" }, (22, 32), (19, 23), (23, 30), 2, 60),
        new(2, new[] { "C-dur", "G-dur", "F-dur" }, QuarterMetres, new[] { "1", "2>", "2", "3>", "3", "4", "5", "8" },
            (20, 34), (16, 23), (23, 31), 4, 66),
        new(3, new[] { "C-dur", "G-dur", "F-dur", "D-dur", "B-dur", "a-moll" }, AllMetres, SimpleIntervals, (20, 37), (13, 25), (23, 32), 4, 70),
        new(4, TwoSigns, AllMetres, SimpleIntervals.Append(IntervalStep.Tritone).ToArray(), (20, 37), (9, 26), (22, 33), 4, 72),
        new(5, ThreeSigns, AllMetres, SimpleIntervals.Append(IntervalStep.Tritone).ToArray(), (20, 37), (9, 26), (21, 33), 4, 76),
        new(6, ThreeSigns, AllMetres, SimpleIntervals.Append(IntervalStep.Tritone).ToArray(), (20, 37), (9, 26), (20, 34), 4, 80)
    };

    private StudyLevel(
        int number, string[] tonalities, string[] metres, string[] intervals, (int From, int To) trebleNotes, (int From, int To) bassNotes,
        (int From, int To) range, int bars, int tempo)
    {
        Number = number;
        Code = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Name = $"Klasa {number}";
        Tonalities = Find(Tonality.All, tonality => tonality.Name, tonalities);
        Metres = Find(Metre.All, metre => metre.ToString(), metres);
        Intervals = Find(MusicInterval.All, interval => interval.Symbol, intervals);
        Chords = HarmonyAnswer.AllChords.Where(chord => chord.FromClass <= number).ToList();
        Rhythms = RhythmCell.All.Where(cell => cell.FromClass <= number).ToList();
        Features = DictationFeature.All.Where(feature => feature.FromClass <= number).ToList();
        TrebleNotes = trebleNotes;
        BassNotes = bassNotes;
        Range = range;
        DefaultBars = bars;
        DefaultTempo = tempo;
    }

    private StudyLevel(StudyLevel start, OwnLevel own)
    {
        IsOwn = true;
        Number = start.Number;
        Code = own.Code;
        Name = own.Name;
        Tonalities = Choose(AllTonalities, own.Tonalities, tonality => tonality.Name, start.Tonalities);
        Metres = Choose(AllMetreItems, own.Metres, metre => metre.ToString(), start.Metres);
        Intervals = AllIntervals.Where(interval => own.Intervals.Contains(interval.Symbol)).ToList();
        Chords = HarmonyAnswer.AllChords.Where(chord => own.Chords.Contains(chord.Code)).ToList();
        Rhythms = RhythmCell.All.Where(cell => cell.IsBasic || own.Rhythms.Contains(cell.Code)).ToList();
        Features = DictationFeature.All.Where(feature => own.Features.Contains(feature.Code)).ToList();
        TrebleNotes = ChooseNotes(own.TrebleFrom, own.TrebleTo, NoteRangeSettings.TrebleNotes, start.TrebleNotes);
        BassNotes = ChooseNotes(own.BassFrom, own.BassTo, NoteRangeSettings.BassNotes, start.BassNotes);
        Range = start.Range;
        DefaultBars = start.DefaultBars;
        DefaultTempo = start.DefaultTempo;
    }

    /// <summary>Klasa, a we własnym zakresie klasa, od której on wychodzi. Zależy od niej trudność melodii i rodzaje ćwiczeń.</summary>
    public int Number { get; }

    /// <summary>Numer klasy albo kod własnego zakresu.</summary>
    public string Code { get; }

    public string Name { get; }
    public bool IsOwn { get; }
    public IReadOnlyList<Tonality> Tonalities { get; }
    public IReadOnlyList<Metre> Metres { get; }
    public IReadOnlyList<MusicInterval> Intervals { get; }
    public IReadOnlyList<HarmonyAnswer> Chords { get; }
    public IReadOnlyList<RhythmCell> Rhythms { get; }
    public IReadOnlyList<DictationFeature> Features { get; }

    /// <summary>Numery nut do czytania w kluczu wiolinowym i w basowym.</summary>
    public (int From, int To) TrebleNotes { get; }
    public (int From, int To) BassNotes { get; }

    /// <summary>Zakres melodii w kluczu wiolinowym.</summary>
    public (int From, int To) Range { get; }

    public int DefaultBars { get; }

    /// <summary>Liczba ćwierćnut na minutę.</summary>
    public int DefaultTempo { get; }

    /// <summary>Synkopa przechodzi przez granicę miary, więc bez niej takiego rytmu nie wolno ułożyć.</summary>
    internal bool HasSyncopation => Rhythms.Any(cell => cell.Code == "8 4 8");

    /// <param name="own">Nieznane kody są pomijane, a tam, gdzie bez materiału nie da się ćwiczyć, zostaje materiał klasy.</param>
    public static StudyLevel Create(OwnLevel own) => new(Classes[Math.Clamp(own.Class, 1, Classes.Count) - 1], own);

    /// <summary>Ten zakres w postaci do zapisania pod nową nazwą.</summary>
    public OwnLevel ToOwn(string code, string name) => new()
    {
        Code = code,
        Name = name,
        Class = Number,
        Tonalities = Tonalities.Select(tonality => tonality.Name).ToList(),
        Metres = Metres.Select(metre => metre.ToString()).ToList(),
        Intervals = Intervals.Select(interval => interval.Symbol).ToList(),
        Chords = Chords.Select(chord => chord.Code).ToList(),
        Rhythms = Rhythms.Select(cell => cell.Code).ToList(),
        Features = Features.Select(feature => feature.Code).ToList(),
        TrebleFrom = TrebleNotes.From,
        TrebleTo = TrebleNotes.To,
        BassFrom = BassNotes.From,
        BassTo = BassNotes.To
    };

    /// <summary>
    /// Te same tonacje i metra, ale skoki i rytmy poznane dwie klasy wcześniej: do zadań, w których gra się albo śpiewa od razu lub z pamięci,
    /// a nie po kilku odsłuchaniach. Własnego zakresu nie zmienia, bo wybrał go nauczyciel.
    /// </summary>
    internal StudyLevel CreateEasier()
    {
        const int simple = 2;
        const int compound = 3;
        const int earlier = 2;
        if (IsOwn)
        {
            return this;
        }

        var own = ToOwn(Code, Name);
        own.Class = Math.Max(Math.Min(simple, Number), Number - earlier);
        own.Rhythms = Rhythms
            .Where(cell => cell.FromClass <= Math.Max(cell.IsCompound ? compound : simple, Number - earlier))
            .Select(cell => cell.Code)
            .ToList();
        return Create(own);
    }

    /// <summary>W kluczu basowym melodia leży oktawę niżej, najwyżej do e razkreślnego.</summary>
    public (int From, int To) GetRange(bool bass) => bass ? (Range.From - 7, Math.Min(25, Range.To - 7)) : Range;

    internal IEnumerable<RhythmCell> GetCells(Metre metre) =>
        Rhythms.Where(cell => !cell.IsEnding && cell.IsCompound == IsCompound(metre) && cell.Length <= metre.Length);

    /// <summary>Długość przedtaktu: jedna jednostka metrum. Zero, gdy zakres nie ma przedtaktu albo rytmu, który by go dopełnił.</summary>
    internal int GetUpbeat(Metre metre) =>
        Features.Contains(DictationFeature.Upbeat) && GetEndings(metre, upbeat: metre.Beat).Count > 0 ? metre.Beat : 0;

    /// <summary>Rytmy ostatniego taktu. Gdy zakres nie ma długich nut, takt wypełniają same miary.</summary>
    /// <param name="isAllowed">Dodatkowy warunek na długości nut.</param>
    /// <param name="upbeat">Długość przedtaktu, o którą ostatni takt jest krótszy.</param>
    internal IReadOnlyList<RhythmEnding> GetEndings(Metre metre, Func<IReadOnlyList<int>, bool>? isAllowed = null, int upbeat = 0)
    {
        var length = metre.Length - upbeat;
        var known = Rhythms.Select(cell => cell.Code).ToHashSet();
        var endings = RhythmEnding.All
            .Where(ending => ending.IsCompound == IsCompound(metre) && ending.Length == length && ending.Needs.All(known.Contains))
            .Where(ending => isAllowed?.Invoke(ending.Durations) != false)
            .ToList();
        var beat = RhythmCell.All.First(cell => cell.IsBasic && cell.IsCompound == IsCompound(metre));
        return endings.Count > 0 || length % beat.Length > 0
            ? endings
            : new[] { new RhythmEnding(1, IsCompound(metre), Array.Empty<string>(), string.Join(' ', Enumerable.Repeat(beat.Code, length / beat.Length))) };
    }

    /// <summary>Długości nut i pauz (ujemne), których może użyć uczeń, od najdłuższych.</summary>
    public IReadOnlyList<int> GetValues(Metre metre) => GetCells(metre).SelectMany(cell => cell.Durations)
        .Concat(GetEndings(metre).Concat(GetUpbeat(metre) is > 0 and var upbeat ? GetEndings(metre, upbeat: upbeat) : Array.Empty<RhythmEnding>())
            .SelectMany(ending => ending.Durations))
        .Distinct()
        .OrderBy(duration => duration < 0)
        .ThenByDescending(Math.Abs)
        .ToList();

    private static bool IsCompound(Metre metre) => metre.Unit == 8;

    private static IReadOnlyList<T> Find<T>(IEnumerable<T> all, Func<T, string> getName, params string[] names) =>
        names.Select(name => all.First(item => getName(item) == name)).ToList();

    private static IReadOnlyList<T> Choose<T>(IEnumerable<T> all, ICollection<string> names, Func<T, string> getName, IReadOnlyList<T> fallback)
    {
        var chosen = all.Where(item => names.Contains(getName(item))).ToList();
        return chosen.Count > 0 ? chosen : fallback;
    }

    private static (int From, int To) ChooseNotes(int from, int to, IReadOnlyList<string> notes, (int From, int To) fallback) =>
        from < to && from >= NoteRangeSettings.NoteNumber(notes[0]) && to <= NoteRangeSettings.NoteNumber(notes[^1]) ? (from, to) : fallback;

    public override string ToString() => Name;
}

/// <summary>Własny zakres materiału w postaci do zapisania. Pozycje są zapisane nazwami i kodami.</summary>
public sealed class OwnLevel
{
    /// <summary>Stały kod, dzięki któremu po zmianie nazwy zostaje to, co program zapamiętał dla tego zakresu.</summary>
    public string Code { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    /// <summary>Klasa, od której zakres wychodzi.</summary>
    public int Class { get; set; } = 1;

    public List<string> Tonalities { get; set; } = new();
    public List<string> Metres { get; set; } = new();
    public List<string> Intervals { get; set; } = new();
    public List<string> Chords { get; set; } = new();
    public List<string> Rhythms { get; set; } = new();

    /// <summary>Zakresy zapisane, zanim program miał przedtakt i łuk, nie mają żadnego.</summary>
    public List<string> Features { get; set; } = new();

    public int TrebleFrom { get; set; }
    public int TrebleTo { get; set; }
    public int BassFrom { get; set; }
    public int BassTo { get; set; }
}
