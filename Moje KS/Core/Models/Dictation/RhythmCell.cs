using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Grupa rytmiczna; ujemne długości (w sześćdziesięcioczwórkach) to pauzy.</summary>
/// <param name="IsCompound">Grupa taktów ósemkowych (3/8, 6/8), w których miarą jest ćwierćnuta z kropką.</param>
public sealed record RhythmCell(int FromClass, int Weight, bool IsCompound, string Name, params int[] Durations)
{
    public int Length { get; } = Durations.Sum(duration => duration < 0 ? -duration : duration);

    /// <summary>
    /// Zapis w rodzaju „8. 16” albo „8 p8” (p to pauza), po którym zapamiętany zakres poznaje grupę. Nie zależy od jednostki długości.
    /// </summary>
    public string Code { get; } = string.Join(' ', Durations.Select(DescribeValue));

    /// <summary>Wypełnia każdy takt, więc jest w każdym zakresie.</summary>
    public bool IsBasic { get; init; }

    /// <summary>Długa nuta tylko na koniec dyktanda.</summary>
    public bool IsEnding { get; init; }

    public static IReadOnlyList<RhythmCell> All { get; } = new RhythmCell[]
    {
        new(1, 8, false, "ćwierćnuta", 16) { IsBasic = true },
        new(1, 6, false, "dwie ósemki", 8, 8),
        new(1, 3, false, "półnuta", 32),
        new(1, 0, false, "półnuta z kropką", 48) { IsEnding = true },
        new(2, 0, false, "cała nuta", 64) { IsEnding = true },
        new(1, 1, false, "pauza ćwierćnutowa", -16),
        new(2, 4, false, "ćwierćnuta z kropką i ósemka", 24, 8),
        new(3, 3, false, "cztery szesnastki", 4, 4, 4, 4),
        new(3, 3, false, "ósemka i dwie szesnastki", 8, 4, 4),
        new(3, 3, false, "dwie szesnastki i ósemka", 4, 4, 8),
        new(4, 3, false, "ósemka z kropką i szesnastka", 12, 4),
        new(4, 3, false, "synkopa: ósemka, ćwierćnuta, ósemka", 8, 16, 8),
        new(4, 1, false, "ósemka i pauza ósemkowa", 8, -8),
        new(4, 2, false, "pauza ósemkowa i ósemka", -8, 8),
        new(5, 3, false, "synkopa: szesnastka, ósemka, szesnastka", 4, 8, 4),
        new(5, 2, false, "szesnastka i ósemka z kropką", 4, 12),
        new(6, 2, false, "ósemka i ćwierćnuta z kropką", 8, 24),
        new(6, 2, false, "ósemka, pauza szesnastkowa i szesnastka", 8, -4, 4),
        new(6, 2, false, "pauza szesnastkowa, szesnastka i ósemka", -4, 4, 8),

        new(3, 4, true, "ćwierćnuta z kropką", 24) { IsBasic = true },
        new(3, 7, true, "trzy ósemki", 8, 8, 8),
        new(3, 6, true, "ćwierćnuta i ósemka", 16, 8),
        new(4, 3, true, "ósemka i ćwierćnuta", 8, 16),
        new(4, 2, true, "dwie ósemki i pauza ósemkowa", 8, 8, -8),
        new(5, 3, true, "ósemka z kropką, szesnastka i ósemka", 12, 4, 8),
        new(5, 3, true, "dwie ósemki i dwie szesnastki", 8, 8, 4, 4),
        new(6, 2, true, "ósemka, dwie szesnastki i ósemka", 8, 4, 4, 8),
        new(6, 2, true, "pauza ósemkowa i dwie ósemki", -8, 8, 8)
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

    private static string DescribeValue(int duration)
    {
        var (value, isDotted) = RhythmicValue.FromDuration(duration < 0 ? -duration : duration)!.Value;
        return (duration < 0 ? "p" : string.Empty) + value.ReciprocalLength.ToString(CultureInfo.InvariantCulture) + (isDotted ? "." : string.Empty);
    }

    public override string ToString() => Code;
}

/// <summary>Rytm ostatniego taktu; kończy się długą nutą.</summary>
/// <param name="Needs">Kody grup, które trzeba już znać, żeby go zapisać.</param>
internal sealed record RhythmEnding(int Weight, bool IsCompound, string[] Needs, params int[] Durations)
{
    private const string Half = "2";
    private const string DottedHalf = "2.";

    public int Length { get; } = Durations.Sum(duration => duration < 0 ? -duration : duration);

    public static IReadOnlyList<RhythmEnding> All { get; } = new RhythmEnding[]
    {
        new(4, false, new[] { Half }, 32),
        new(2, false, new string[0], 16, 16),
        new(2, false, new[] { "8 8" }, 8, 8, 16),
        new(1, false, new[] { "p4" }, 16, -16),
        new(4, false, new[] { DottedHalf }, 48),
        new(2, false, new[] { Half }, 16, 32),
        new(2, false, new[] { Half, "p4" }, 32, -16),
        new(2, false, new[] { "1" }, 64),
        new(4, false, new[] { Half }, 16, 16, 32),
        new(3, false, new[] { Half }, 32, 32),
        new(4, true, new string[0], 24),
        new(4, true, new[] { DottedHalf }, 48),
        new(3, true, new string[0], 24, 24),
        new(3, true, new[] { "8 8 8" }, 8, 8, 8, 24)
    };
}
