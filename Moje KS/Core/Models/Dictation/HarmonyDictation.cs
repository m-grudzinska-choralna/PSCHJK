using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Interwał albo akord, który można wskazać jako odpowiedź.</summary>
/// <param name="Title">Symbol na przycisku.</param>
/// <param name="Description">Pełna nazwa.</param>
/// <param name="Intervals">Interwały kolejnych dźwięków liczone od podstawy.</param>
/// <param name="Inversion">Ile najniższych składników przeniesiono o oktawę w górę.</param>
public sealed record HarmonyAnswer(string Code, string Title, string Description, IReadOnlyList<MusicInterval> Intervals, int Inversion, int FromClass)
{
    private static MusicInterval Interval(string symbol) => MusicInterval.All.First(interval => interval.Symbol == symbol);

    private static HarmonyAnswer Chord(string code, string title, string description, int fromClass, int inversion, params string[] intervals) =>
        new(code, title, description, intervals.Select(Interval).ToList(), inversion, fromClass);

    /// <summary>Rozpoznawanie przewrotów program przewiduje od klasy 4, a dominanty septymowej od klasy 5.</summary>
    private static readonly HarmonyAnswer[] AllChords =
    {
        Chord("dur", "dur", "durowy (+)", 1, 0, "3", "5"),
        Chord("moll", "moll", "molowy (o)", 1, 0, "3>", "5"),
        Chord("zm", "zm", "zmniejszony", 3, 0, "3>", "5>"),
        Chord("zw", "zw", "zwiększony", 3, 0, "3", "5<"),
        Chord("dur-1", "dur 6", "durowy, I przewrót", 4, 1, "3", "5"),
        Chord("moll-1", "moll 6", "molowy, I przewrót", 4, 1, "3>", "5"),
        Chord("dur-2", "dur 6/4", "durowy, II przewrót", 4, 2, "3", "5"),
        Chord("moll-2", "moll 6/4", "molowy, II przewrót", 4, 2, "3>", "5"),
        Chord("d7", "D7", "dominanta septymowa", 5, 0, "3", "5", "7")
    };

    public static IReadOnlyList<HarmonyAnswer> GetChords(DictationLevel level) => AllChords.Where(chord => chord.FromClass <= level.Number).ToList();

    public static IReadOnlyList<HarmonyAnswer> GetIntervals(DictationLevel level) => level.Intervals
        // Kwarta zwiększona i kwinta zmniejszona brzmią tak samo
        .Select(interval => interval.Symbol == "4<"
            ? new HarmonyAnswer(interval.Code, "4< 5>", "tryton", new[] { interval }, 0, level.Number)
            : new HarmonyAnswer(interval.Code, interval.Symbol, interval.FullName, new[] { interval }, 0, level.Number))
        .ToList();
}

public enum HarmonyPlayback
{
    Ascending,
    Descending,
    AscendingThenTogether,
    Together
}

/// <param name="Notes">Dźwięki od najniższego.</param>
public sealed record HarmonyQuestion(HarmonyAnswer Answer, IReadOnlyList<MusicNote> Notes);

/// <summary>Losuje zagrane interwały i akordy.</summary>
public sealed class HarmonyGenerator
{
    private readonly Random _random;
    private readonly Queue<HarmonyAnswer> _upcoming = new();
    private HarmonyAnswer? _last;

    public HarmonyGenerator(Random? random = null) => _random = random ?? new Random();

    public void Reset() => _upcoming.Clear();

    public HarmonyQuestion Create(IReadOnlyList<HarmonyAnswer> answers, bool bass)
    {
        // Każda odpowiedź trafia się równie często, a nie po kilka razy z rzędu
        if (_upcoming.Count == 0)
        {
            var shuffled = answers.ToArray();
            _random.Shuffle(shuffled);
            if (shuffled.Length > 1 && shuffled[0].Code == _last?.Code)
            {
                (shuffled[0], shuffled[^1]) = (shuffled[^1], shuffled[0]);
            }

            foreach (var item in shuffled)
            {
                _upcoming.Enqueue(item);
            }
        }

        var answer = _last = _upcoming.Dequeue();
        var (from, to) = bass ? (11, 23) : (20, 34);
        var candidates = Enumerable.Range(from, to - from + 1)
            .SelectMany(number => new[] { "none", "none", "sharp", "flat" }.Select(sign => new MusicNote(number, sign)))
            .Select(root => CreateNotes(answer, root))
            .OfType<IReadOnlyList<MusicNote>>()
            .Where(notes => notes[^1].Number <= to)
            .ToList();
        return new HarmonyQuestion(answer, candidates[_random.Next(candidates.Count)]);
    }

    /// <summary>Null, gdy zapis wymagałby podwójnego znaku chromatycznego.</summary>
    private static IReadOnlyList<MusicNote>? CreateNotes(HarmonyAnswer answer, MusicNote root)
    {
        var notes = new List<MusicNote> { root };
        foreach (var interval in answer.Intervals)
        {
            if (interval.Above(root) is not { ChromaticSign: "none" or "sharp" or "flat" } note)
            {
                return null;
            }

            notes.Add(note);
        }

        for (var count = 0; count < answer.Inversion; count++)
        {
            var lowest = notes[0];
            notes.RemoveAt(0);
            notes.Add(new MusicNote(lowest.Number + 7, lowest.ChromaticSign));
        }

        return notes;
    }
}
