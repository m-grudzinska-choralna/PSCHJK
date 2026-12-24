using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Komórka rytmiczna; ujemne długości (w sześćdziesięcioczwórkach) to pauzy.</summary>
/// <param name="IsCompound">Komórka taktów ósemkowych (3/8, 6/8), w których grupą jest ćwierćnuta z kropką.</param>
internal sealed record RhythmCell(int FromClass, int Weight, bool IsCompound, params int[] Durations)
{
    public int Length { get; } = Durations.Sum(duration => duration < 0 ? -duration : duration);

    public static IReadOnlyList<RhythmCell> All { get; } = new RhythmCell[]
    {
        new(1, 8, false, 16),
        new(1, 6, false, 8, 8),
        new(1, 3, false, 32),
        new(1, 1, false, -16),
        new(2, 4, false, 24, 8),
        new(3, 3, false, 4, 4, 4, 4),
        new(3, 3, false, 8, 4, 4),
        new(3, 3, false, 4, 4, 8),
        new(4, 3, false, 12, 4),
        new(4, 3, false, 8, 16, 8),
        new(4, 1, false, 8, -8),
        new(4, 2, false, -8, 8),
        new(5, 3, false, 4, 8, 4),
        new(5, 2, false, 4, 12),
        new(6, 2, false, 8, 24),
        new(6, 2, false, 8, -4, 4),
        new(6, 2, false, -4, 4, 8),

        new(3, 4, true, 24),
        new(3, 7, true, 8, 8, 8),
        new(3, 6, true, 16, 8),
        new(4, 3, true, 8, 16),
        new(4, 2, true, 8, 8, -8),
        new(5, 3, true, 12, 4, 8),
        new(5, 3, true, 8, 8, 4, 4),
        new(6, 2, true, 8, 4, 4, 8),
        new(6, 2, true, -8, 8, 8)
    };

    /// <summary>Ostatni takt kończy się długą nutą.</summary>
    public static IReadOnlyList<RhythmCell> Endings { get; } = new RhythmCell[]
    {
        new(1, 4, false, 32),
        new(1, 2, false, 16, 16),
        new(1, 2, false, 8, 8, 16),
        new(1, 1, false, 16, -16),
        new(1, 4, false, 48),
        new(1, 2, false, 16, 32),
        new(1, 2, false, 32, -16),
        new(2, 2, false, 64),
        new(2, 4, false, 16, 16, 32),
        new(2, 3, false, 32, 32),
        new(3, 4, true, 24),
        new(3, 4, true, 48),
        new(3, 3, true, 24, 24),
        new(3, 3, true, 8, 8, 8, 24)
    };
}

/// <summary>
/// Zakres materiału jednej klasy. Tonacje, interwały i trójdźwięki klas 1–3 pochodzą z programu PSM I st. w Jeleniej Górze,
/// a klas 4–6 także z wymagań edukacyjnych dla pierwszego etapu nauczania (liczba znaków przykluczowych, metra, synkopy).
/// </summary>
public sealed class DictationLevel
{
    private DictationLevel(
        int number, string cycle, string[] tonalities, string[] metres, string[] intervals, (int From, int To) range, int bars, int tempo)
    {
        Number = number;
        Name = $"Klasa {number}{cycle}";
        Tonalities = tonalities.Select(name => Tonality.All.First(tonality => tonality.Name == name)).ToList();
        Metres = metres.Select(name => Metre.All.First(metre => metre.ToString() == name)).ToList();
        Intervals = intervals.Select(symbol => MusicInterval.All.First(interval => interval.Symbol == symbol)).ToList();
        Range = range;
        DefaultBars = bars;
        DefaultTempo = tempo;
    }

    private static readonly string[] SimpleMetres = { "2/4", "3/4" };
    private static readonly string[] QuarterMetres = { "2/4", "3/4", "4/4" };
    private static readonly string[] AllMetres = { "2/4", "3/4", "4/4", "3/8", "6/8" };

    private static readonly string[] SimpleIntervals = { "1", "2>", "2", "3>", "3", "4", "5", "6>", "6", "7", "7<", "8" };

    private static readonly string[] TwoSigns = { "C-dur", "G-dur", "F-dur", "D-dur", "B-dur", "a-moll", "e-moll", "d-moll", "h-moll", "g-moll" };

    /// <summary>Numery nut zakresu: 23 to c razkreślne, 30 to c dwukreślne.</summary>
    public static IReadOnlyList<DictationLevel> All { get; } = new DictationLevel[]
    {
        new(1, "", new[] { "C-dur" }, SimpleMetres, new[] { "1", "3>", "3", "5", "8" }, (23, 30), 2, 60),
        new(2, "", new[] { "C-dur", "G-dur", "F-dur" }, QuarterMetres, new[] { "1", "2>", "2", "3>", "3", "4", "5", "8" }, (23, 31), 4, 66),
        new(3, "", new[] { "C-dur", "G-dur", "F-dur", "D-dur", "B-dur", "a-moll" }, AllMetres, SimpleIntervals, (23, 32), 4, 70),
        new(4, " (4-letni: II)", TwoSigns, AllMetres, SimpleIntervals.Append("4<").ToArray(), (22, 33), 4, 72),
        new(5, " (4-letni: III)", TwoSigns.Concat(new[] { "A-dur", "Es-dur", "fis-moll", "c-moll" }).ToArray(),
            AllMetres, SimpleIntervals.Append("4<").ToArray(), (21, 33), 4, 76),
        new(6, " (4-letni: IV)", TwoSigns.Concat(new[] { "A-dur", "Es-dur", "fis-moll", "c-moll" }).ToArray(),
            AllMetres, SimpleIntervals.Append("4<").ToArray(), (20, 34), 4, 80)
    };

    public int Number { get; }
    public string Name { get; }
    public IReadOnlyList<Tonality> Tonalities { get; }
    public IReadOnlyList<Metre> Metres { get; }
    public IReadOnlyList<MusicInterval> Intervals { get; }

    /// <summary>Zakres melodii w kluczu wiolinowym.</summary>
    public (int From, int To) Range { get; }

    public int DefaultBars { get; }

    /// <summary>Liczba ćwierćnut na minutę.</summary>
    public int DefaultTempo { get; }

    /// <summary>W kluczu basowym melodia leży oktawę niżej, najwyżej do e razkreślnego.</summary>
    public (int From, int To) GetRange(bool bass) => bass ? (Range.From - 7, System.Math.Min(25, Range.To - 7)) : Range;

    internal IEnumerable<RhythmCell> GetCells(Metre metre) => Filter(RhythmCell.All, metre).Where(cell => cell.Length <= metre.Length);

    internal IEnumerable<RhythmCell> GetEndings(Metre metre) => Filter(RhythmCell.Endings, metre).Where(cell => cell.Length == metre.Length);

    /// <summary>Długości nut i pauz (ujemne), których może użyć uczeń, od najdłuższych.</summary>
    public IReadOnlyList<int> GetValues(Metre metre) => GetCells(metre).Concat(GetEndings(metre))
        .SelectMany(cell => cell.Durations)
        .Distinct()
        .OrderBy(duration => duration < 0)
        .ThenByDescending(System.Math.Abs)
        .ToList();

    private IEnumerable<RhythmCell> Filter(IEnumerable<RhythmCell> cells, Metre metre) =>
        cells.Where(cell => cell.FromClass <= Number && cell.IsCompound == (metre.Unit == 8));

    public override string ToString() => Name;
}
