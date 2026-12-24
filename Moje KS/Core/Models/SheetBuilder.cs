using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Układa nuty w takty oraz podpisuje interwały (KS2 Arkusz.GetArkusz_generowanie_* i Edytor.UtworzEkran).</summary>
public static class SheetBuilder
{
    /// <summary>Takty po <paramref name="barLength"/> nut, z podwójną kreską na końcu. Bez nut zostaje sam klucz.</summary>
    public static IReadOnlyList<SheetBar> CreateBars(bool bass, IReadOnlyList<SheetNote> notes, int barLength) =>
        CreateBars(bass, notes.Chunk(barLength).ToList());

    /// <summary>Takty wypełnione według metrum i wartości rytmicznych nut.</summary>
    /// <param name="groupNotes">Łączy krótkie nuty belkami w grupy rytmiczne; bez tego każda ma własne chorągiewki.</param>
    public static IReadOnlyList<SheetBar> CreateBars(bool bass, IReadOnlyList<SheetNote> notes, Metre metre, bool groupNotes) =>
        CreateBars(bass, RhythmicGrouping.CreateBars(notes, metre, groupNotes));

    /// <summary>Nuty parami: pierwsza z pary ma podpis z interwałem do drugiej. Nuta bez pary nie ma podpisu.</summary>
    public static IReadOnlyList<SheetNote> CreateIntervals(IReadOnlyList<MusicNote> notes, bool showFirst, bool showSecond) =>
        notes.Select((note, index) => new SheetNote(
            note,
            index % 2 == 0 && index < notes.Count - 1 ? MusicInterval.DescribeBetween(note, notes[index + 1]) : string.Empty,
            index % 2 == 0 ? showFirst : showSecond)).ToList();

    /// <summary>
    /// Pary nut w zapisie harmonicznym: niższa z podpisem, a nad nią wyższa. Obie mają wartość rytmiczną pierwszej wylosowanej,
    /// bo stoją na wspólnej lasce.
    /// </summary>
    public static IReadOnlyList<SheetNote> CreateHarmonicIntervals(IReadOnlyList<MusicNote> notes, bool showLower, bool showUpper) =>
        notes.Chunk(2).SelectMany(pair =>
        {
            var sorted = pair
                .Select(note => note.WithRhythm(pair[0].RhythmicValue.Name, pair[0].IsDotted))
                .OrderBy(note => note.Number)
                .ThenBy(note => note.MidiKey)
                .ToList();
            return new[]
            {
                new SheetNote(sorted[0], MusicInterval.DescribeBetween(sorted[0], sorted[1], showDirection: false), showLower),
                new SheetNote(sorted[1], string.Empty, showUpper, IsWithPrevious: true)
            };
        }).ToList();

    private static IReadOnlyList<SheetBar> CreateBars(bool bass, IReadOnlyList<IReadOnlyList<SheetNote>> bars) =>
        bars.Count == 0
            ? new[] { new SheetBar(bass, Array.Empty<SheetNote>(), StartsClef: true, SheetBarLine.None) }
            : bars.Select((bar, index) => new SheetBar(
                bass, bar, StartsClef: index == 0, index == bars.Count - 1 ? SheetBarLine.Final : SheetBarLine.Single)).ToList();
}
