using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Metrum z podziałem taktu na grupy główne: przy x/2 są nimi półnuty, przy x/4 ćwierćnuty, przy x/8 ćwierćnuty z kropką,
/// a w metrach nieregularnych jedne i drugie.
/// </summary>
public sealed class Metre
{
    private const int Quarter = RhythmicValue.Quarter;
    private const int DottedQuarter = Quarter * 3 / 2;
    private const int Half = 2 * Quarter;

    /// <summary>Na początku metra n/1 z edytora KS2; ich takty dzielą się na ćwierćnuty.</summary>
    public static IReadOnlyList<Metre> All { get; } = Enumerable.Range(1, 5).Select(beats => new Metre(beats, 1, Quarter))
        .Concat(new Metre[]
        {
            new(2, 2, Half),
            new(3, 2, Half),
            new(2, 4, Quarter),
            new(3, 4, Quarter),
            new(4, 4, Quarter),
            new(5, 4, Quarter),
            new(6, 4, Quarter),
            new(3, 8, DottedQuarter),
            new(5, 8, DottedQuarter, Quarter),
            new(5, 8, Quarter, DottedQuarter),
            new(6, 8, DottedQuarter),
            new(7, 8, DottedQuarter, Quarter, Quarter),
            new(7, 8, Quarter, Quarter, DottedQuarter),
            new(9, 8, DottedQuarter),
            new(12, 8, DottedQuarter)
        }).ToList();

    /// <summary>Metrum nowego arkusza w KS2: 1/1.</summary>
    public static Metre Default => All[0];

    // Jedna podana grupa powtarza się do końca taktu
    private Metre(int beats, int unit, params int[] groups)
    {
        Beats = beats;
        Unit = unit;
        Beat = RhythmicValue.Whole / unit;
        Length = beats * Beat;
        Groups = groups.Length == 1 ? Enumerable.Repeat(groups[0], Length / groups[0]).ToList() : groups;
    }

    public int Beats { get; }
    public int Unit { get; }

    /// <summary>Długość jednostki metrum, np. ósemki w 6/8.</summary>
    public int Beat { get; }

    /// <summary>Długość taktu.</summary>
    public int Length { get; }

    /// <summary>Długości kolejnych grup głównych.</summary>
    public IReadOnlyList<int> Groups { get; }

    /// <summary>Metra n/1 służą, jak w KS2, tylko do podziału na takty i nie są zapisywane na pięciolinii.</summary>
    public bool IsWritten => Unit > 1;

    /// <summary>Grupa główna, w której leży podane miejsce taktu.</summary>
    public (int Start, int Length) GetGroup(int position)
    {
        var start = 0;
        foreach (var length in Groups)
        {
            if (position < start + length)
            {
                return (start, length);
            }

            start += length;
        }

        throw new ArgumentOutOfRangeException(nameof(position));
    }

    public bool IsGroupBorder(int position) => position == Length || GetGroup(position).Start == position;

    public override string ToString() =>
        $"{Beats}/{Unit}" + (Groups.Distinct().Count() > 1 ? $" ({string.Join("+", Groups.Select(length => length / Beat))})" : string.Empty);
}
