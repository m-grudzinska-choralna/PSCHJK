using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Wylosowane interwały: kolejne pary nut w jednym kluczu.</summary>
public sealed record RandomIntervalsScreen(Tonality Tonality, bool Bass, IReadOnlyList<MusicNote> Notes);

/// <summary>Odpowiednik KS2 „Losowe interwały” (Ekran generowanie/interwaly).</summary>
public sealed class RandomIntervalsGenerator
{
    private readonly Random _random = new();
    private Dictionary<MusicInterval, IntervalPairGenerator> _generators = new();
    private Ks2ScreenNavigator<RandomIntervalsScreen>? _navigator;

    /// <summary>Ile razy każdy interwał ma wystąpić na nowym ekranie.</summary>
    public Dictionary<MusicInterval, int> Counts { get; } = MusicInterval.All.ToDictionary(interval => interval, _ => 0);

    public RandomIntervalsScreen? Current => _navigator?.Current;

    /// <summary>Liczba różnych par nut dostępnych dla interwału przy bieżących ustawieniach.</summary>
    public int CountAvailable(MusicInterval interval) =>
        _generators.TryGetValue(interval, out var generator) ? generator.Count : 0;

    /// <summary>Zaczyna od nowa i kasuje poprzednie ekrany.</summary>
    public void Reset(NoteRangeSettings settings, Tonality tonality, bool skipIdenticalSigns)
    {
        var bass = settings.Clef == "basowy";
        _generators = MusicInterval.All.ToDictionary(
            interval => interval, interval => new IntervalPairGenerator(interval, settings, skipIdenticalSigns));
        _navigator = new Ks2ScreenNavigator<RandomIntervalsScreen>(() => new RandomIntervalsScreen(tonality, bass, DrawNotes()));
    }

    public void Next() => _navigator?.Next(showAnswers: false);

    public void Previous() => _navigator?.Previous(showAnswers: false);

    /// <summary>Dodaje nowy ekran na końcu, np. po zmianie liczby interwałów; do poprzednich nadal można wrócić.</summary>
    public void AddNew() => _navigator?.AddNew();

    // Interwały bez dostępnych nut są pomijane; gdy par jest za mało, powtarzają się
    private IReadOnlyList<MusicNote> DrawNotes()
    {
        var intervals = Counts
            .Where(item => CountAvailable(item.Key) > 0)
            .SelectMany(item => Enumerable.Repeat(item.Key, item.Value))
            .ToArray();
        _random.Shuffle(intervals);
        return intervals.SelectMany(interval => _generators[interval].DrawNext().Notes).ToList();
    }
}
