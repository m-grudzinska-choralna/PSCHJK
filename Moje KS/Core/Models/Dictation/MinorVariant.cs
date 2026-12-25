using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Odmiana moll, w której jest melodia.</summary>
/// <param name="Raised">Podwyższone stopnie liczone od 0.</param>
/// <param name="Degrees">Stopnie, które muszą być w melodii, żeby było wiadomo, że to ta odmiana.</param>
public sealed record MinorVariant(ScaleVariant Scale, string Name, IReadOnlyList<int> Raised, IReadOnlyList<int> Degrees)
{
    private const int Sixth = 5;
    private const int Seventh = 6;

    public static MinorVariant Natural { get; } = new(ScaleVariant.Natural, "naturalna", Array.Empty<int>(), new[] { Seventh });
    public static MinorVariant Harmonic { get; } = new(ScaleVariant.Harmonic, "harmoniczna", new[] { Seventh }, new[] { Sixth, Seventh });
    public static MinorVariant Dorian { get; } = new(ScaleVariant.Dorian, "dorycka", new[] { Sixth, Seventh }, new[] { Sixth });

    /// <summary>Melodycznej nie ma w podstawie programowej.</summary>
    public static IReadOnlyList<MinorVariant> All { get; } = new[] { Natural, Harmonic, Dorian };

    internal bool IsRecognizable(Tonality tonality, IReadOnlyList<IReadOnlyList<DictationNote>> bars)
    {
        var degrees = bars.SelectMany(bar => bar).Where(note => !note.IsRest)
            .Select(note => DictationGenerator.GetDegree(tonality, note.Note.Number)).ToHashSet();
        return Degrees.All(degrees.Contains);
    }

    /// <summary>Między dźwiękami jest interwał czysty, wielki albo mały, a nie zwiększony ani zmniejszony.</summary>
    internal bool IsPlain(Tonality tonality, int first, int second)
    {
        int GetKey(int number) => DictationGenerator.CreateScaleNote(tonality, number, RhythmicValue.Quarter, this).Note.MidiKey;
        var semitones = Math.Abs(GetKey(first) - GetKey(second)) % 12;
        return (Math.Abs(first - second) % 7) switch
        {
            0 => semitones == 0,
            1 => semitones is 1 or 2,
            2 => semitones is 3 or 4,
            3 => semitones == 5,
            4 => semitones == 7,
            5 => semitones is 8 or 9,
            _ => semitones is 10 or 11
        };
    }

    public override string ToString() => Name;
}
