using System;
using System.Collections.Generic;

namespace KsztalcenieSluchu.Models;

/// <summary>Podpisy klawiszy w edytorze (KS2 podpisy_klawiszy_rodzaj).</summary>
[Flags]
public enum KeyLabels
{
    None = 0,
    Sharps = 1,
    Flats = 2,
    SharpsAndFlats = Sharps | Flats
}

/// <param name="Level">Wiersz podpisu, licząc od dołu klawisza.</param>
public sealed record KeyLabel(MusicNote Note, int Level)
{
    /// <summary>Nuty podwyższone i obniżone, których klawisze leżą na klawiaturze między podanymi białymi klawiszami.</summary>
    public static IEnumerable<KeyLabel> Create(int fromNumber, int toNumber, KeyLabels labels)
    {
        var firstKey = new MusicNote(fromNumber).MidiKey;
        var lastKey = new MusicNote(toNumber).MidiKey;

        // Sąsiednie nuty też mogą trafiać w klawisze z zakresu, np. his na klawisz c
        var first = Math.Max(0, fromNumber - 1);
        var last = Math.Min(NoteRangeSettings.Notes.Count - 1, toNumber + 1);
        foreach (var (kind, sign, level) in new[] { (KeyLabels.Sharps, "sharp", 0), (KeyLabels.Flats, "flat", 1) })
        {
            for (var number = first; number <= last && labels.HasFlag(kind); number++)
            {
                var note = new MusicNote(number, sign);
                if (note.MidiKey >= firstKey && note.MidiKey <= lastKey)
                {
                    yield return new KeyLabel(note, level);
                }
            }
        }
    }
}
