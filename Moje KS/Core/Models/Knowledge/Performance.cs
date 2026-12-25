using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Sposób zagrania melodii: głośność, tempo i artykulacja, także zmieniające się w trakcie.</summary>
/// <param name="Tempo">Liczba ćwierćnut na minutę na początku.</param>
/// <param name="Gain">Głośność na początku, od 0 do 1.</param>
public sealed record Performance(double Tempo = 100, double Gain = 0.6)
{
    /// <summary>Tempo na końcu; null, gdy się nie zmienia.</summary>
    public double? EndTempo { get; init; }

    /// <summary>Głośność na końcu; null, gdy się nie zmienia.</summary>
    public double? EndGain { get; init; }

    /// <summary>Jaka część każdej nuty brzmi.</summary>
    public double Share { get; init; } = 0.92;

    /// <summary>Brzmienie inne niż fortepian.</summary>
    public NoteTimbre? Timbre { get; init; }

    /// <param name="notes">Klawisz i długość w ćwierćnutach; klawisz 0 oznacza pauzę.</param>
    public IReadOnlyList<NoteSound.ScoreTone> Play(IReadOnlyList<(int Key, double Beats)> notes)
    {
        const double step = 0.25;
        var tones = new List<NoteSound.ScoreTone>();
        var length = notes.Sum(note => note.Beats);
        var (position, start) = (0d, 0d);
        foreach (var (key, beats) in notes)
        {
            // Tempo zmienia się też w trakcie długiej nuty
            var seconds = 0d;
            for (var passed = 0d; passed < beats; passed += step)
            {
                var part = Math.Min(step, beats - passed);
                seconds += part * 60 / Between(Tempo, EndTempo, (position + passed + part / 2) / length);
            }

            if (key > 0)
            {
                // Pierwsza nuta ma głośność początkową, a ostatnia końcową
                var last = length - notes[^1].Beats;
                tones.Add(new NoteSound.ScoreTone(start, key, seconds * Share, Between(Gain, EndGain, last > 0 ? position / last : 0), Timbre));
            }

            start += seconds;
            position += beats;
        }

        return tones;

        static double Between(double first, double? end, double part) => first + ((end ?? first) - first) * part;
    }
}
