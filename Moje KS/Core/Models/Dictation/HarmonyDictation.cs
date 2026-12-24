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
    : EarAnswer(Code, Title, Description)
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
        .Select(interval => interval.Symbol == IntervalStep.Tritone
            ? new HarmonyAnswer(interval.Code, IntervalStep.TritoneText, "tryton", new[] { interval }, 0, level.Number)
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
    private readonly EarDeck _deck;

    public HarmonyGenerator(Random? random = null)
    {
        _random = random ?? new Random();
        _deck = new EarDeck(_random);
    }

    public void Reset() => _deck.Reset();

    /// <param name="maxSigns">Ile najwięcej znaków chromatycznych może mieć zapis.</param>
    /// <returns>Pytanie, którego odpowiedź jest jednym z elementów <paramref name="answers"/>.</returns>
    public HarmonyQuestion Create(IReadOnlyList<HarmonyAnswer> answers, bool bass, int maxSigns)
    {
        var code = _deck.Draw(answers.Select(item => item.Code));
        var answer = answers.First(item => item.Code == code);
        var (from, to) = bass ? (11, 23) : (20, 34);
        var candidates = Enumerable.Range(from, to - from + 1)
            .SelectMany(number => new[] { "none", "none", "sharp", "flat" }.Select(sign => new MusicNote(number, sign)))
            .Select(root => CreateNotes(answer, root))
            .OfType<IReadOnlyList<MusicNote>>()
            .Where(notes => notes[^1].Number <= to && notes.Count(note => note.ChromaticSign != "none") <= maxSigns && !notes.Any(IsOddSpelling))
            .ToList();
        return new HarmonyQuestion(answer, candidates[_random.Next(candidates.Count)]);
    }

    /// <summary>Ces, fes, eis i his brzmią jak sąsiednia nuta bez znaku, więc tylko utrudniałyby czytanie.</summary>
    private static bool IsOddSpelling(MusicNote note) =>
        (note.ChromaticSign == "flat" && note.DistanceToPrevious == 1) || (note.ChromaticSign == "sharp" && note.DistanceToNext == 1);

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
