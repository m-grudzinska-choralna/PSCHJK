using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Dźwięki melodii zmienione chromatycznie, czyli obce w jej gamie.</summary>
internal static class MelodyAlterations
{
    /// <summary>
    /// Możliwe zmiany: dźwięk przejściowy między dwoma stopniami odległymi o cały ton. Taki półton nie należy do gamy i prowadzi do
    /// następnej nuty, więc brzmi naturalnie, ale jest słyszalny. Nuty pod łukiem zostają bez zmian.
    /// </summary>
    public static IReadOnlyList<(int Index, DictationNote Note)> Find(IReadOnlyList<IReadOnlyList<DictationNote>> bars)
    {
        var notes = bars.SelectMany(bar => bar).ToList();
        var result = new List<(int, DictationNote)>();
        for (var index = 1; index + 1 < notes.Count; index++)
        {
            var (previous, note, next) = (notes[index - 1], notes[index], notes[index + 1]);
            var step = next.Note.Number - note.Note.Number;
            if (previous.IsRest || note.IsRest || next.IsRest || previous.IsTied || note.IsTied || note.Duration < RhythmicValue.Quarter / 2
                || Math.Abs(step) != 1 || Math.Abs(next.Note.MidiKey - note.Note.MidiKey) != 2
                || Math.Abs(previous.Note.Number - note.Note.Number) > 2)
            {
                continue;
            }

            // Podwójne znaki byłyby w tej szkole za trudne
            var sign = (note.Note.ChromaticSign, step) switch
            {
                ("none", 1) => "sharp",
                ("none", -1) => "flat",
                ("flat", 1) or ("sharp", -1) => "none",
                _ => null
            };
            var altered = sign is null ? null : DictationNote.Create(note.Note.Number, sign, note.Duration);
            if (altered is not null && altered.Note.MidiKey != previous.Note.MidiKey)
            {
                result.Add((index, altered));
            }
        }

        return result;
    }

    /// <summary>Melodia z jedną nutą zamienioną na inną.</summary>
    public static IReadOnlyList<IReadOnlyList<DictationNote>> Replace(IReadOnlyList<IReadOnlyList<DictationNote>> bars, int index, DictationNote note)
    {
        var next = 0;
        return bars.Select(bar => (IReadOnlyList<DictationNote>)bar.Select(item => next++ == index ? note : item).ToList()).ToList();
    }
}
