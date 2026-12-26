using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Przeniesienie melodii do innej tonacji: stopnie i półtony, ujemne w dół.</summary>
internal sealed record KeyShift(Tonality Target, int Steps, int Semitones)
{
    private const int OctaveSteps = 7;

    /// <summary>Do tonacji w tym samym trybie, najkrótszą drogą, żeby obie melodie leżały blisko siebie.</summary>
    public static IReadOnlyList<KeyShift> FindNearest(Tonality source, IEnumerable<Tonality> targets)
    {
        var tonic = GetTonic(source);
        return targets
            .Where(target => target != source && target.IsMajor == source.IsMajor)
            .Select(target => (Target: target, Tonic: GetTonic(target)))
            .Select(item => (item.Target, Steps: GetNearest(item.Tonic.Number - tonic.Number), Semitones: item.Tonic.MidiKey - tonic.MidiKey))
            .Select(item => new KeyShift(item.Target, item.Steps, GetSemitones(item.Semitones, item.Steps)))
            .ToList();
    }

    public static MusicNote GetTonic(Tonality tonality) => tonality.CreateScale(ScaleVariant.Natural, bass: false)[0];

    // Np. sześć stopni w górę to ta sama tonacja co jeden w dół
    private static int GetNearest(int distance) => (distance + 2 * OctaveSteps + OctaveSteps / 2) % OctaveSteps - OctaveSteps / 2;

    // Tonika leży w dowolnej oktawie, a półtonów ma być tyle, ile pasuje do liczby stopni. Oktawa to siedem stopni i dwanaście półtonów
    private static int GetSemitones(int distance, int steps)
    {
        const int octave = 12;
        return new[] { -2, -1, 0, 1, 2 }.Select(octaves => distance + octaves * octave).MinBy(semitones => Math.Abs(semitones * OctaveSteps - steps * octave));
    }
}
