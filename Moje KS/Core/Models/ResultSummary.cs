using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Podsumowanie ostatnich odpowiedzi w jednym ćwiczeniu.</summary>
/// <param name="Right">Dobre odpowiedzi wśród ostatnich <paramref name="Total"/>, czyli mniej więcej z trzech serii.</param>
/// <param name="LastDay">Dzień ostatniej odpowiedzi; null, gdy żadnej jeszcze nie było.</param>
/// <param name="IsImproving">Ostatnio jest wyraźnie lepiej niż wcześniej.</param>
/// <param name="Hint">Co poćwiczyć; puste, gdy nic się nie powtarza.</param>
public sealed record ResultSummary(int Right, int Total, DateOnly? LastDay, bool IsImproving, string Hint)
{
    private const int Window = 30;

    /// <summary>Od takiej części dobrych odpowiedzi materiał jest opanowany.</summary>
    public const double Good = 0.85;

    /// <summary>Poniżej takiej części trzeba poćwiczyć.</summary>
    public const double Weak = 0.6;

    /// <summary>Po mniejszej liczbie odpowiedzi nic jeszcze nie wiadomo.</summary>
    public const int Enough = 5;

    public static ResultSummary Empty { get; } = new(0, 0, null, false, string.Empty);

    public double Share => Total == 0 ? 0 : (double)Right / Total;

    public static ResultSummary Create(IReadOnlyList<StudyAnswer> answers)
    {
        if (answers.Count == 0)
        {
            return Empty;
        }

        // Dziesięć punktów procentowych, z zapasem na zaokrąglenie ułamków
        const double clearly = 0.0999;
        const int comparable = 15;
        var last = TakeLast(answers, answers.Count);
        var earlier = TakeLast(answers, answers.Count - last.Count);
        var result = new ResultSummary(last.Sum(answer => answer.Right), last.Sum(answer => answer.Total), answers[^1].Day, false, Describe(last));
        var before = new ResultSummary(earlier.Sum(answer => answer.Right), earlier.Sum(answer => answer.Total), null, false, string.Empty);
        return result with { IsImproving = result.Total >= comparable && before.Total >= comparable && result.Share - before.Share >= clearly };
    }

    private static IReadOnlyList<StudyAnswer> TakeLast(IReadOnlyList<StudyAnswer> answers, int end)
    {
        var taken = new List<StudyAnswer>();
        for (var total = 0; end > 0 && total < Window; total += taken[^1].Total)
        {
            taken.Add(answers[--end]);
        }

        return taken;
    }

    // Pojedyncza pomyłka może być przypadkiem, dlatego liczą się dopiero powtórzone
    private static string Describe(IReadOnlyList<StudyAnswer> answers)
    {
        const int repeated = 2;
        var confused = answers
            .Where(answer => answer is { Asked: not null, Given: not null })
            .GroupBy(answer => string.CompareOrdinal(answer.Asked, answer.Given) < 0 ? (answer.Asked, answer.Given) : (answer.Given, answer.Asked))
            .Where(pair => pair.Count() >= repeated)
            .MaxBy(pair => pair.Count());
        if (confused is not null)
        {
            return $"Mylisz: {confused.Key.Item1} i {confused.Key.Item2}.";
        }

        const double unsure = 2.0 / 3;
        const int shown = 3;
        var hard = answers
            .Where(answer => answer.Asked is not null)
            .GroupBy(answer => answer.Asked!)
            .Where(topic => topic.Count(answer => answer.Right == 0) >= repeated && topic.Average(answer => answer.Right) < unsure)
            .OrderBy(topic => topic.Average(answer => answer.Right))
            .Take(shown)
            .Select(topic => topic.Key)
            .ToList();
        if (hard.Count > 0)
        {
            return $"Poćwicz: {string.Join(", ", hard)}.";
        }

        var rhythm = answers.Sum(answer => answer.RhythmMistakes);
        var pitch = answers.Sum(answer => answer.PitchMistakes);
        var missed = answers
            .SelectMany(answer => answer.MissedRhythms ?? Enumerable.Empty<string>())
            .GroupBy(name => name)
            .Where(name => name.Count() >= repeated)
            .MaxBy(name => name.Count());
        if (missed is not null && rhythm >= pitch)
        {
            return $"Poćwicz rytm: {missed.Key}.";
        }

        const int noticeable = 4;
        return Math.Max(rhythm, pitch) < noticeable || Math.Max(rhythm, pitch) < 2 * Math.Min(rhythm, pitch) ? string.Empty
            : rhythm > pitch ? "Najwięcej pomyłek jest w rytmie."
            : "Najwięcej pomyłek jest w wysokości dźwięków.";
    }
}
