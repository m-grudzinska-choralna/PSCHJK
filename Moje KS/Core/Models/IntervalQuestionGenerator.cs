using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Losowanie pytań o interwały według KS2 (Dane.ZaladujElementy, GeneratorElementow, Ekran):
/// najpierw typ interwału, potem para nut tego typu oddalona od poprzedniego pytania.
/// </summary>
public sealed class IntervalQuestionGenerator
{
    private Ks2ScreenNavigator<IntervalQuestion>? _navigator;

    public IntervalQuestion? Current => _navigator?.Current;

    public bool IsAnswerShown => _navigator?.IsAnswerShown ?? false;

    /// <summary>Liczba par nut dostępnych dla interwału przy podanych ustawieniach.</summary>
    public static int CountPairs(MusicInterval interval, NoteRangeSettings settings) =>
        new IntervalPairGenerator(interval, settings).Count;

    /// <summary>Zaczyna ćwiczenie od nowa. Gdy żaden wybrany interwał nie ma dostępnych nut, nie ma też pytania.</summary>
    public void Reset(NoteRangeSettings settings, IEnumerable<MusicInterval> intervals)
    {
        var generators = intervals
            .Select(interval => (Interval: interval, Pairs: new IntervalPairGenerator(interval, settings)))
            .Where(item => item.Pairs.Count > 0)
            .ToDictionary(item => item.Interval, item => item.Pairs);
        if (generators.Count == 0)
        {
            _navigator = null;
            return;
        }

        var typePicker = CreateTypePicker(generators);
        var clef = settings.Clef;
        Ks2Element<IntervalPair>? previous = null;

        _navigator = new Ks2ScreenNavigator<IntervalQuestion>(() =>
        {
            var interval = typePicker.PickNext().Element;
            (previous, var notes) = generators[interval].DrawNext(previous);
            return new IntervalQuestion(notes, interval, clef);
        });
    }

    public void Next(bool showAnswers) => _navigator?.Next(showAnswers);

    public void Previous(bool showAnswers) => _navigator?.Previous(showAnswers);

    // Typ występuje proporcjonalnie do liczby swoich par; typy rzadkie (do 40% najliczniejszego) są częstsze o 60%.
    private static Ks2ElementPicker<MusicInterval> CreateTypePicker(Dictionary<MusicInterval, IntervalPairGenerator> generators)
    {
        var largest = generators.Values.Max(generator => generator.Count);
        var types = new List<MusicInterval>();
        foreach (var (interval, generator) in generators)
        {
            var weight = generator.Count <= largest * 0.4f ? 1.6f : 1f;
            types.AddRange(Enumerable.Repeat(interval, (int)Math.Ceiling(weight * generator.Count)));
        }

        return new Ks2ElementPicker<MusicInterval>(
            types.Select((interval, index) => new Ks2Element<MusicInterval>("typ_interwalu", index, interval, interval)).ToList(),
            (_, _) => 0);
    }
}
