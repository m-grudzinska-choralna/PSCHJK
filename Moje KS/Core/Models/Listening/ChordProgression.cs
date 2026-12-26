using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

public enum HarmonicFunction
{
    Tonic,
    Subdominant,
    Dominant,
    DominantSeventh,

    /// <summary>Tonika VI stopnia, na którą dominanta rozwiązuje się w kadencji zwodniczej.</summary>
    SixthDegree
}

/// <summary>Akord w czterogłosie: bas z podstawą akordu i trzy wyższe głosy, od najniższego.</summary>
public sealed record HarmonicChord(HarmonicFunction Function, MusicNote Bass, IReadOnlyList<MusicNote> Upper)
{
    internal MusicNote GetVoice(int index) => index == 0 ? Bass : Upper[index - 1];
}

/// <summary>
/// Łączy akordy triady, D7 i tonikę VI stopnia według zasad harmonii: głosy idą najbliższą drogą, bez równoległych kwint i oktaw,
/// dźwięk prowadzący wchodzi na tonikę, a septyma schodzi o stopień.
/// </summary>
public static class ChordProgression
{
    private const int VoiceCount = 4;

    // Bas od C wielkiego do g małego, a wyższe głosy od g małego do g dwukreślnego. W węższym zakresie w niektórych tonacjach nie da się
    // rozwiązać dominanty zwodniczo
    private const int BassFrom = 9;
    private const int BassTo = 20;
    private const int UpperFrom = 20;
    private const int UpperTo = 34;

    private const int Octave = 7;
    private const int LeadingDegree = 6;
    private const int SeventhDegree = 3;

    /// <summary>Oznaczenie funkcji; kółko oznacza akord molowy.</summary>
    public static string GetSymbol(HarmonicFunction function, Tonality tonality)
    {
        var minor = tonality.IsMajor ? string.Empty : "°";
        return function switch
        {
            HarmonicFunction.Tonic => minor + "T",
            HarmonicFunction.Subdominant => minor + "S",
            HarmonicFunction.Dominant => "D",
            HarmonicFunction.DominantSeventh => "D7",
            _ => minor + "TVI"
        };
    }

    public static IReadOnlyList<HarmonicChord> Create(Tonality tonality, IReadOnlyList<HarmonicFunction> functions, Random random)
    {
        var layers = functions.Select((function, index) => GetVoicings(tonality, function, isStart: index == 0)).ToList();

        // Najtańsza droga przez możliwe układy kolejnych akordów. Losowe dodatki dają za każdym razem trochę inny przykład
        const double startSpread = 12;
        const double spread = 1.5;
        var costs = layers[0].Select(chord => random.NextDouble() * startSpread + GetStrain(chord)).ToArray();
        var origins = new List<int[]>();
        for (var layer = 1; layer < layers.Count; layer++)
        {
            var best = new double[layers[layer].Count];
            var origin = new int[best.Length];
            for (var index = 0; index < best.Length; index++)
            {
                (origin[index], best[index]) = Enumerable.Range(0, costs.Length)
                    .Select(from => (From: from, Cost: costs[from] + GetCost(tonality, layers[layer - 1][from], layers[layer][index])))
                    .MinBy(item => item.Cost);
                best[index] += random.NextDouble() * spread;
            }

            costs = best;
            origins.Add(origin);
        }

        var last = Array.IndexOf(costs, costs.Min());
        if (double.IsPositiveInfinity(costs[last]))
        {
            throw new InvalidOperationException($"Nie da się połączyć akordów w {tonality}: {string.Join(" ", functions)}.");
        }

        var chords = new List<HarmonicChord> { layers[^1][last] };
        for (var layer = origins.Count - 1; layer >= 0; layer--)
        {
            last = origins[layer][last];
            chords.Insert(0, layers[layer][last]);
        }

        return chords;
    }

    public static IReadOnlyList<NoteSound.ScoreTone> CreateScore(IReadOnlyList<HarmonicChord> chords, double step, double last)
    {
        const double bassGain = 0.42;
        const double upperGain = 0.32;
        return chords.SelectMany((chord, index) =>
        {
            var seconds = index == chords.Count - 1 ? last : step;
            return chord.Upper
                .Select(note => new NoteSound.ScoreTone(index * step, note.MidiKey, seconds, upperGain))
                .Prepend(new NoteSound.ScoreTone(index * step, chord.Bass.MidiKey, seconds, bassGain));
        }).ToList();
    }

    public static SheetChordsRow CreateRow(Tonality tonality, IReadOnlyList<HarmonicChord> chords) =>
        new(tonality, chords.Select(chord => new SheetChord(chord.Bass, chord.Upper, GetSymbol(chord.Function, tonality))).ToList());

    /// <summary>Wszystkie składniki brzmią, a w wyższych głosach żaden się nie powtarza.</summary>
    internal static bool IsComplete(Tonality tonality, HarmonicChord chord)
    {
        int CountTones(IEnumerable<MusicNote> notes) => notes.Select(note => DictationGenerator.GetDegree(tonality, note.Number)).Distinct().Count();
        return CountTones(chord.Upper) == chord.Upper.Count && CountTones(chord.Upper.Append(chord.Bass)) == GetTones(chord.Function).Length;
    }

    /// <summary>Stopnie gamy liczone od 0: podstawa, tercja, kwinta i septyma.</summary>
    internal static int[] GetTones(HarmonicFunction function) => function switch
    {
        HarmonicFunction.Tonic => new[] { 0, 2, 4 },
        HarmonicFunction.Subdominant => new[] { 3, 5, 0 },
        HarmonicFunction.Dominant => new[] { 4, LeadingDegree, 1 },
        HarmonicFunction.DominantSeventh => new[] { 4, LeadingDegree, 1, SeventhDegree },
        _ => new[] { 5, 0, 2 }
    };

    /// <param name="isStart">Bez układów, które mają sens tylko jako rozwiązanie dominanty.</param>
    private static IReadOnlyList<HarmonicChord> GetVoicings(Tonality tonality, HarmonicFunction function, bool isStart)
    {
        var tones = GetTones(function);
        int GetTone(int number) => Array.IndexOf(tones, DictationGenerator.GetDegree(tonality, number));
        MusicNote CreateNote(int number) => DictationGenerator.CreateScaleNote(tonality, number, RhythmicValue.Whole).Note;

        var numbers = Enumerable.Range(UpperFrom, UpperTo - UpperFrom + 1).Where(number => GetTone(number) >= 0).ToList();
        var uppers =
            from low in numbers
            from middle in numbers
            from high in numbers
            where low < middle && middle < high && high - low <= Octave
                && IsAllowed(function, new[] { GetTone(low), GetTone(middle), GetTone(high) }, isStart)
            select new[] { CreateNote(low), CreateNote(middle), CreateNote(high) };
        var basses = Enumerable.Range(BassFrom, BassTo - BassFrom + 1).Where(number => GetTone(number) == 0).Select(CreateNote).ToList();
        return uppers.SelectMany(upper => basses.Select(bass => new HarmonicChord(function, bass, upper))).ToList();
    }

    /// <param name="tones">Składniki trzech wyższych głosów: 0 podstawa, 1 tercja, 2 kwinta, 3 septyma.</param>
    private static bool IsAllowed(HarmonicFunction function, int[] tones, bool isStart)
    {
        var sorted = string.Concat(tones.Order());
        return function switch
        {
            // W D7 można opuścić kwintę
            HarmonicFunction.DominantSeventh => sorted is "123" or "013",

            // Po pełnym D7 tonika jest bez kwinty, a w kadencji zwodniczej VI stopień ma podwojoną tercję
            HarmonicFunction.Tonic => sorted == "012" || (!isStart && sorted == "001"),
            HarmonicFunction.SixthDegree => sorted == "012" || (!isStart && sorted == "112"),
            _ => sorted == "012"
        };
    }

    /// <summary>Kara za dźwięki z dwiema liniami dodanymi: pojawiają się tylko wtedy, gdy wymaga tego prowadzenie głosów.</summary>
    private static double GetStrain(HarmonicChord chord)
    {
        const double strain = 5;
        return strain * ((chord.Bass.Number == BassFrom ? 1 : 0) + chord.Upper.Count(note => note.Number is <= 21 or UpperTo));
    }

    /// <summary>Im większe skoki, tym drożej; nieskończoność oznacza połączenie niedozwolone.</summary>
    private static double GetCost(Tonality tonality, HarmonicChord previous, HarmonicChord next)
    {
        const double forbidden = double.PositiveInfinity;
        const double repeatedChord = 12;
        const double hiddenPerfect = 3;
        const double awkwardLeap = 3;

        var isResolving = previous.Function is HarmonicFunction.Dominant or HarmonicFunction.DominantSeventh
            && next.Function is HarmonicFunction.Tonic or HarmonicFunction.SixthDegree;
        var hasFifth = next.Upper.Any(note => DictationGenerator.GetDegree(tonality, note.Number) == GetTones(next.Function)[2]);
        if (!isResolving && !hasFifth && next.Function == HarmonicFunction.Tonic)
        {
            return forbidden;
        }

        var steps = new int[VoiceCount];
        var cost = GetStrain(next);
        for (var voice = 0; voice < VoiceCount; voice++)
        {
            var (from, to) = (previous.GetVoice(voice), next.GetVoice(voice));
            var step = steps[voice] = to.Number - from.Number;
            var semitones = Math.Abs(to.MidiKey - from.MidiKey);
            var degree = DictationGenerator.GetDegree(tonality, from.Number);
            if (voice > 0 && isResolving && ((degree == LeadingDegree && step != 1) || (degree == SeventhDegree && step != -1)))
            {
                return forbidden;
            }

            // Sekunda zwiększona w molowej odmianie harmonicznej
            if (Math.Abs(step) == 1 && semitones > 2)
            {
                return forbidden;
            }

            cost += voice == 0
                ? Math.Abs(step) switch { 0 or 1 => 0, 3 => 0.5, 2 or 4 => 1, <= Octave => 4, _ => forbidden }
                : Math.Abs(step) switch { 0 => 0, 1 => 1, 2 => 2, 3 => 4, 4 => 6, _ => forbidden };
            cost += voice > 0 && semitones == 6 ? awkwardLeap : 0;
        }

        for (var low = 0; low < VoiceCount; low++)
        {
            for (var high = low + 1; high < VoiceCount; high++)
            {
                const int fifth = 7;
                const int octave = 12;
                var before = (previous.GetVoice(high).MidiKey - previous.GetVoice(low).MidiKey) % octave;
                var after = (next.GetVoice(high).MidiKey - next.GetVoice(low).MidiKey) % octave;
                if (after is not (0 or fifth) || steps[low] == 0 || steps[high] == 0)
                {
                    continue;
                }

                if (before == after)
                {
                    return forbidden;
                }

                // Skok obu skrajnych głosów w tę samą stronę na kwintę albo oktawę
                if (low == 0 && high == VoiceCount - 1 && Math.Sign(steps[low]) == Math.Sign(steps[high]) && Math.Abs(steps[high]) > 1)
                {
                    cost += hiddenPerfect;
                }
            }
        }

        // Ta sama funkcja drugi raz brzmi w innym układzie
        return steps.All(step => step == 0) ? cost + repeatedChord : cost;
    }
}

/// <summary>Utrwalenie tonacji przed pytaniem, takie jak na lekcji.</summary>
internal static class KeyIntro
{
    public const string Scale = "scale";
    public const string Chord = "chord";
    public const string Triad = "triad";

    public static IReadOnlyList<EarSettingItem> Items { get; } = new EarSettingItem[]
    {
        new(Scale, "gama"),
        new(Chord, "trójdźwięk toniczny"),
        new(Triad, "triada harmoniczna")
    };

    public static IReadOnlyList<NoteSound.ScoreTone> Create(Tonality tonality, bool bass, string? kind, Random random) => kind switch
    {
        Triad => CreateTriad(tonality, random),
        Chord => DictationPlayback.CreateTonic(tonality, bass),
        _ => CreateScale(tonality, bass)
    };

    /// <summary>Triada T–S–D–T.</summary>
    /// <param name="dominant">Dominanta może mieć septymę.</param>
    public static IReadOnlyList<NoteSound.ScoreTone> CreateTriad(
        Tonality tonality, Random random, HarmonicFunction dominant = HarmonicFunction.Dominant) => ChordProgression.CreateScore(
        ChordProgression.Create(
            tonality,
            new[] { HarmonicFunction.Tonic, HarmonicFunction.Subdominant, dominant, HarmonicFunction.Tonic }, random),
        step: 0.75, last: 1.2);

    private static IReadOnlyList<NoteSound.ScoreTone> CreateScale(Tonality tonality, bool bass)
    {
        const int octave = 8;
        var scale = tonality.CreateScale(tonality.IsMajor ? ScaleVariant.Natural : ScaleVariant.Harmonic, bass).Take(octave).ToList();
        var chord = new[] { 0, 2, 4 }.Select(index => new NoteSound.ScoreTone(0, scale[index].MidiKey, 1.1, 0.42)).ToList();
        return EarScore.Join(0.1, EarScore.CreateMelody(scale, step: 0.32, last: 0.5, gain: 0.7), chord);
    }
}
