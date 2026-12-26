using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Grupa rytmiczna.</summary>
/// <param name="IsCompound">Grupa taktów ósemkowych (3/8, 6/8), w których miarą jest ćwierćnuta z kropką.</param>
/// <param name="Code">Wartości nut, np. „8. 16”; zasady opisuje <see cref="RhythmicValue.Parse"/>.</param>
public sealed record RhythmCell(int FromClass, int Weight, bool IsCompound, string Name, string Code)
{
    /// <summary>Długości kolejnych nut; pauzy mają ujemne.</summary>
    public IReadOnlyList<int> Durations { get; } = RhythmicValue.Parse(Code);

    public int Length => Durations.Sum(System.Math.Abs);

    public bool IsTriplet => Durations.Any(duration => RhythmicValue.FromDuration(duration) is { IsTriplet: true });

    /// <summary>Wypełnia każdy takt, więc jest w każdym zakresie.</summary>
    public bool IsBasic { get; init; }

    /// <summary>Długa nuta tylko na koniec dyktanda.</summary>
    public bool IsEnding { get; init; }

    public static IReadOnlyList<RhythmCell> All { get; } = new RhythmCell[]
    {
        new(1, 8, false, "ćwierćnuta", "4") { IsBasic = true },
        new(1, 6, false, "dwie ósemki", "8 8"),
        new(1, 3, false, "półnuta", "2"),
        new(1, 0, false, "półnuta z kropką", "2.") { IsEnding = true },
        new(2, 0, false, "cała nuta", "1") { IsEnding = true },
        new(1, 1, false, "pauza ćwierćnutowa", "p4"),
        new(2, 4, false, "ćwierćnuta z kropką i ósemka", "4. 8"),
        new(3, 3, false, "cztery szesnastki", "16 16 16 16"),
        new(3, 3, false, "ósemka i dwie szesnastki", "8 16 16"),
        new(3, 3, false, "dwie szesnastki i ósemka", "16 16 8"),
        new(4, 3, false, "ósemka z kropką i szesnastka", "8. 16"),
        new(4, 3, false, "synkopa: ósemka, ćwierćnuta, ósemka", "8 4 8"),
        new(4, 3, false, "triola ósemkowa", "8t 8t 8t"),
        new(4, 1, false, "ósemka i pauza ósemkowa", "8 p8"),
        new(4, 2, false, "pauza ósemkowa i ósemka", "p8 8"),
        new(5, 3, false, "synkopa: szesnastka, ósemka, szesnastka", "16 8 16"),
        new(5, 2, false, "szesnastka i ósemka z kropką", "16 8."),
        new(6, 2, false, "ósemka i ćwierćnuta z kropką", "8 4."),
        new(6, 2, false, "ósemka, pauza szesnastkowa i szesnastka", "8 p16 16"),
        new(6, 2, false, "pauza szesnastkowa, szesnastka i ósemka", "p16 16 8"),

        new(3, 4, true, "ćwierćnuta z kropką", "4.") { IsBasic = true },
        new(3, 7, true, "trzy ósemki", "8 8 8"),
        new(3, 6, true, "ćwierćnuta i ósemka", "4 8"),
        new(4, 3, true, "ósemka i ćwierćnuta", "8 4"),
        new(4, 2, true, "dwie ósemki i pauza ósemkowa", "8 8 p8"),
        new(5, 3, true, "ósemka z kropką, szesnastka i ósemka", "8. 16 8"),
        new(5, 3, true, "dwie ósemki i dwie szesnastki", "8 8 16 16"),
        new(6, 2, true, "ósemka, dwie szesnastki i ósemka", "8 16 16 8"),
        new(6, 2, true, "pauza ósemkowa i dwie ósemki", "p8 8 8")
    };

    /// <summary>Dzieli takt na grupy, z których każda kończy się razem z miarą. Grupa spoza listy ma <c>Cell</c> null.</summary>
    internal static IEnumerable<(int Start, int End, RhythmCell? Cell)> Split(IEnumerable<DictationNote> bar, Metre metre)
    {
        var isCompound = metre.Unit == 8;
        var beat = All.First(cell => cell.IsBasic && cell.IsCompound == isCompound).Length;
        var group = new List<int>();
        var start = 0;
        var end = 0;
        foreach (var note in bar)
        {
            group.Add(note.IsRest ? -note.Duration : note.Duration);
            end += note.Duration;
            if (end % beat == 0)
            {
                yield return (start, end, All.FirstOrDefault(cell => cell.IsCompound == isCompound && cell.Durations.SequenceEqual(group)));
                group.Clear();
                start = end;
            }
        }
    }

    /// <summary>Co jest trudne w tym miejscu: nazwa grupy albo łuk; null, gdy to zwykła miara.</summary>
    internal static string? GetName(IEnumerable<DictationNote> bar, Metre metre, DictationSound sound) => sound.Parts.Count > 1
        ? DictationFeature.Tie.Name
        : Split(bar, metre).FirstOrDefault(item => sound.Position >= item.Start && sound.Position < item.End).Cell is { IsBasic: false } cell
            ? cell.Name
            : null;

    public override string ToString() => Code;
}

/// <summary>Coś, co może się trafić w dyktandzie oprócz grup rytmicznych. Tak samo jak grupy wybiera się to do własnego zakresu.</summary>
/// <param name="Name">Pełna nazwa w podpowiedzi i w wynikach.</param>
public sealed record DictationFeature(string Code, int FromClass, string Title, string Name)
{
    /// <summary>Czy może się trafić w takim dyktandzie.</summary>
    public bool IsIn(DictationKind kind, bool isRhythmOnly) => (!isRhythmOnly || this == Upbeat || this == Tie) && kind switch
    {
        DictationKind.Rhythm or DictationKind.MelodyRhythm or DictationKind.Memory or DictationKind.Tapping => true,
        // Same wysokości zapisuje się w równych wartościach
        DictationKind.Melody => this != Tie,
        // Śpiewa się od razu z nut, więc melodia ma być łatwa
        DictationKind.Singing => this == Upbeat || this == MinorVariants,
        _ => false
    };

    /// <summary>Melodia zaczyna się niepełnym taktem, a ostatni takt jest o niego krótszy.</summary>
    public static DictationFeature Upbeat { get; } = new("upbeat", 3, "przedtakt", "przedtakt i niepełny ostatni takt");

    public static DictationFeature Tie { get; } = new("tie", 3, "łuk", "nuta przedłużona łukiem");

    /// <summary>Bez niej melodie molowe są zawsze harmoniczne.</summary>
    public static DictationFeature MinorVariants { get; } = new("minor", 4, "odmiany moll", "moll także naturalna i dorycka, a nie tylko harmoniczna");

    public static DictationFeature Alteration { get; } = new("altered", 5, "dźwięki zmienione", "jeden dźwięk melodii spoza gamy");

    public static IReadOnlyList<DictationFeature> All { get; } = new[] { Upbeat, Tie, MinorVariants, Alteration };
}

/// <summary>Rytm ostatniego taktu; kończy się długą nutą.</summary>
/// <param name="Needs">Kody grup, które trzeba już znać, żeby go zapisać.</param>
internal sealed record RhythmEnding(int Weight, bool IsCompound, string[] Needs, string Code)
{
    private const string Half = "2";
    private const string DottedHalf = "2.";

    public IReadOnlyList<int> Durations { get; } = RhythmicValue.Parse(Code);

    public int Length => Durations.Sum(System.Math.Abs);

    public static IReadOnlyList<RhythmEnding> All { get; } = new RhythmEnding[]
    {
        new(4, false, new[] { Half }, "2"),
        new(2, false, new string[0], "4 4"),
        new(2, false, new[] { "8 8" }, "8 8 4"),
        new(1, false, new[] { "p4" }, "4 p4"),
        new(4, false, new[] { DottedHalf }, "2."),
        new(2, false, new[] { Half }, "4 2"),
        new(2, false, new[] { Half, "p4" }, "2 p4"),
        new(2, false, new[] { "1" }, "1"),
        new(4, false, new[] { Half }, "4 4 2"),
        new(3, false, new[] { Half }, "2 2"),
        // Ostatni takt po przedtakcie; w metrach 3/4 i 4/4 pasują do niego rytmy krótszych taktów
        new(1, false, new string[0], "4"),
        new(1, true, new[] { "4 8" }, "4"),
        new(3, true, new[] { "4 8" }, "4. 4"),
        new(1, true, new[] { "4 8", "8 8 8" }, "8 8 8 4"),
        new(4, true, new string[0], "4."),
        new(4, true, new[] { DottedHalf }, "2."),
        new(3, true, new string[0], "4. 4."),
        new(3, true, new[] { "8 8 8" }, "8 8 8 4.")
    };
}
