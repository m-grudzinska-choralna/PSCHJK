using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

public sealed record IntervalPair(MusicNote Lower, MusicNote Upper);

/// <summary>Losuje pary nut jednego interwału (KS2 GeneratorElementow, rodzaj „interwal”).</summary>
public sealed class IntervalPairGenerator
{
    private readonly Random _random = new();
    private readonly IReadOnlyList<string> _rhythmicValues;
    private readonly Ks2ElementPicker<IntervalPair> _picker;

    /// <param name="skipIdenticalSigns">Pomija pary, w których obie nuty mają ten sam znak (także obie bez znaku).</param>
    public IntervalPairGenerator(MusicInterval interval, NoteRangeSettings settings, bool skipIdenticalSigns = false)
    {
        _rhythmicValues = settings.SelectedRhythmicValues;
        _picker = new Ks2ElementPicker<IntervalPair>(
            CreatePairs(interval, settings, skipIdenticalSigns)
                .Select((pair, index) => new Ks2Element<IntervalPair>("interwal", index, pair, pair))
                .ToList(),
            (left, right) => left.Lower.Number == right.Lower.Number || left.Upper.Number == right.Upper.Number ? 0 : 1);
    }

    /// <summary>Liczba par nut dostępnych przy podanych ustawieniach.</summary>
    public int Count => _picker.Count;

    /// <summary>Kolejna para w losowej kolejności nut i z losowymi wartościami rytmicznymi.</summary>
    /// <param name="keepDistanceFrom">Para, od której nowa ma się różnić; domyślnie poprzednia z tego generatora.</param>
    public (Ks2Element<IntervalPair> Element, IReadOnlyList<MusicNote> Notes) DrawNext(Ks2Element<IntervalPair>? keepDistanceFrom = null)
    {
        var element = _picker.PickNext(keepDistanceFrom);
        var notes = new[] { WithRandomRhythm(element.Element.Lower), WithRandomRhythm(element.Element.Upper) };
        if (_random.Next(2) == 1)
        {
            Array.Reverse(notes);
        }

        return (element, notes);
    }

    private MusicNote WithRandomRhythm(MusicNote note) =>
        new(note.Number, note.ChromaticSign, _rhythmicValues[_random.Next(_rhythmicValues.Count)]);

    private static IEnumerable<IntervalPair> CreatePairs(MusicInterval interval, NoteRangeSettings settings, bool skipIdenticalSigns)
    {
        for (var number = settings.FromNumber; number <= settings.ToNumber - interval.Degrees + 1; number++)
        {
            foreach (var sign in settings.SelectedChromaticSigns)
            {
                var lower = new MusicNote(number, sign);
                var upper = interval.Above(lower);
                if (upper is not null
                    && settings.SelectedChromaticSigns.Contains(upper.ChromaticSign)
                    && !(skipIdenticalSigns && upper.ChromaticSign == sign))
                {
                    yield return new IntervalPair(lower, upper);
                }
            }
        }
    }
}
