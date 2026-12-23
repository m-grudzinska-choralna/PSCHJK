using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Układa nuty w takty oraz podpisuje interwały (KS2 Arkusz.GetArkusz_generowanie_* i Edytor.UtworzEkran).</summary>
public static class SheetBuilder
{
    /// <summary>Takty po <paramref name="barLength"/> nut, z podwójną kreską na końcu. Bez nut zostaje sam klucz.</summary>
    public static IReadOnlyList<SheetBar> CreateBars(bool bass, IReadOnlyList<SheetNote> notes, int barLength)
    {
        if (notes.Count == 0)
        {
            return new[] { new SheetBar(bass, notes, StartsClef: true, SheetBarLine.None) };
        }

        var chunks = notes.Chunk(barLength).ToList();
        return chunks.Select((chunk, index) => new SheetBar(
            bass, chunk, StartsClef: index == 0, index == chunks.Count - 1 ? SheetBarLine.Final : SheetBarLine.Single)).ToList();
    }

    /// <summary>Nuty parami: pierwsza z pary ma podpis z interwałem do drugiej. Nuta bez pary nie ma podpisu.</summary>
    public static IReadOnlyList<SheetNote> CreateIntervals(IReadOnlyList<MusicNote> notes, bool showFirst, bool showSecond) =>
        notes.Select((note, index) => new SheetNote(
            note,
            index % 2 == 0 && index < notes.Count - 1 ? MusicInterval.DescribeBetween(note, notes[index + 1]) : string.Empty,
            index % 2 == 0 ? showFirst : showSecond)).ToList();
}
