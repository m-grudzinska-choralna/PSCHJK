using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Interwał, akord albo gama, które w nutach wyglądają tak, jak brzmią: razem albo kolejno.</summary>
/// <param name="Topic">Pozycja listy „Pytaj o”, czyli to, co trzeba rozpoznać.</param>
/// <param name="Symbol">Podpis pod nutami, np. „3&gt;” albo „a-moll harmoniczna”.</param>
/// <param name="Name">Nazwa w zdaniu, np. „tercja mała (3&gt;)”.</param>
/// <param name="Explanation">Pełne zdanie, np. „To tercja mała (3&gt;).”</param>
/// <param name="Key">Tonacja ze znakami przykluczowymi; interwały i akordy ich nie mają, więc stoją w C-dur.</param>
/// <param name="Notes">Od najniższej.</param>
/// <param name="Playback">Razem, kolejno w górę albo kolejno w dół.</param>
internal sealed record Example(
    EarAnswer Topic, string Symbol, string Name, string Explanation, Tonality Key, IReadOnlyList<MusicNote> Notes, HarmonyPlayback Playback,
    IReadOnlyList<NoteSound.ScoreTone> Score)
{
    /// <summary>Miejsca na nuty, zamknięte kreską. Razem mają zawsze tę samą szerokość, a podpis stoi pod środkiem całości.</summary>
    /// <param name="width">Szerokość w odstępach między liniami.</param>
    /// <param name="getColor">Kolor nuty o podanym numerze, licząc od najniższej; null to czarny.</param>
    public IReadOnlyList<SheetSlot> CreateSlots(double width, string caption, Func<int, string?>? getColor = null)
    {
        var notes = Notes.Select((note, index) => new SheetNote(note, Color: getColor?.Invoke(index))).ToList();
        if (Playback == HarmonyPlayback.Together)
        {
            return new[] { new SheetSlot(notes, width, caption) { EndLine = SheetBarLine.Single } };
        }

        if (Playback == HarmonyPlayback.Descending)
        {
            notes.Reverse();
        }

        return notes.Select((note, index) => new SheetSlot(new[] { note }, width / notes.Count, index == 0 ? caption : string.Empty)
        {
            CaptionWidth = width,
            EndLine = index == notes.Count - 1 ? SheetBarLine.Single : SheetBarLine.None
        }).ToList();
    }

    /// <summary>Numery nut, licząc od najniższej, których drugi przykład nie ma. W prymie inna jest tylko druga nuta.</summary>
    public IReadOnlyCollection<int> FindDifferences(Example other)
    {
        var known = other.Notes.Select(note => note.MidiKey).ToList();
        var indices = Enumerable.Range(0, Notes.Count);
        return (Playback == HarmonyPlayback.Descending ? indices.Reverse() : indices)
            .Where(index => !known.Remove(Notes[index].MidiKey))
            .ToHashSet();
    }
}
