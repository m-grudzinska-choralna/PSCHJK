using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Losowanie kolejnych elementów według KS2 (GeneratorElementow.WylosujKolejnyElement): najpierw elementy
/// najrzadziej zadawane, bez niedawnych powtórek i w miarę możliwości odległe od poprzedniego.
/// </summary>
public sealed class Ks2ElementPicker<T>
{
    private readonly Random _random = new();
    private readonly IReadOnlyList<Ks2Element<T>> _elements;
    private readonly Func<T, T, float> _distance;
    private readonly List<Ks2Element<T>> _drawn = new();

    public Ks2ElementPicker(IReadOnlyList<Ks2Element<T>> elements, Func<T, T, float> distance)
    {
        _elements = elements;
        _distance = distance;
    }

    public int Count => _elements.Count;

    /// <param name="keepDistanceFrom">Element odniesienia dla odległości; domyślnie ostatnio wylosowany.</param>
    public Ks2Element<T> PickNext(Ks2Element<T>? keepDistanceFrom = null)
    {
        if (_elements.Count == 0)
        {
            throw new InvalidOperationException("No elements available.");
        }

        var minAskedCount = _elements.Min(element => element.AskedCount);
        var previousElementNumber = _drawn.Count > 0 ? _drawn[^1].ElementNumber : -1;
        var candidates = _elements
            .Where(element => element.AskedCount == minAskedCount
                && _drawn.Count - element.LastDrawIndex >= _elements.Count / 2
                && element.ElementNumber != previousElementNumber)
            .ToList();

        var reference = keepDistanceFrom ?? (_drawn.Count > 0 ? _drawn[^1] : null);
        if (reference is not null && candidates.Count > 0)
        {
            var maxDistance = candidates.Max(element => _distance(element.Element, reference.Element));
            var farCandidates = candidates
                .Where(element => _distance(element.Element, reference.Element) > maxDistance / 2)
                .ToList();
            if (farCandidates.Count > 1)
            {
                candidates = farCandidates;
            }
        }

        var selected = candidates.Count > 0
            ? candidates[_random.Next(candidates.Count)]
            : _elements[_random.Next(_elements.Count)];

        selected.AskedCount++;
        selected.LastDrawIndex = _drawn.Count + 1;
        _drawn.Add(selected);
        return selected;
    }
}
