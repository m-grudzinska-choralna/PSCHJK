using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Powtórki w rosnących odstępach (jak w Anki), z oceną wyłącznie na podstawie poprawności odpowiedzi.
/// Nową kartę trzeba dwa razy z rzędu odgadnąć tego samego dnia, a potem wraca po 1, 3, 7… dniach.
/// </summary>
public sealed class ReviewSession
{
    /// <summary>Liczba dni do następnej powtórki dla poziomów 1, 2, 3…</summary>
    public static IReadOnlyList<int> Intervals { get; } = new[] { 1, 3, 7, 14, 30, 60, 120 };

    public const int StepsToLearn = 2;

    /// <summary>Poziom, od którego karta liczy się jako opanowana.</summary>
    public const int MasteredStage = 4;

    // Karta w nauce wraca najwcześniej po trzech innych pytaniach, a naraz uczymy najwyżej pięciu
    private const int LearningGap = 4;
    private const int LearningLimit = 5;

    private readonly ReviewProgress _progress;
    private readonly List<ReviewCard> _cards;
    private readonly Func<DateOnly> _today;
    private readonly Random _random;
    private readonly Dictionary<string, int> _askedAt = new();
    private int _questionNumber;

    public ReviewSession(ReviewProgress progress, IEnumerable<ReviewCard> cards, Func<DateOnly>? today = null, Random? random = null)
    {
        _progress = progress;
        _today = today ?? (() => DateOnly.FromDateTime(DateTime.Now));
        _random = random ?? new Random();
        _cards = cards.OrderBy(card => card.Level).ThenBy(_ => _random.Next()).ToList();
    }

    public ReviewCard? Current { get; private set; }

    /// <summary>Pytanie ponad plan: nie zmienia terminów powtórek.</summary>
    public bool IsExtraPractice { get; private set; }

    /// <summary>Karta jest nowa albo jeszcze nieutrwalona.</summary>
    public bool IsCurrentNew => Current is { } card && StateOf(card) is null or { IsLearning: true };

    /// <summary>Najbliższy termin powtórki kart z tego zestawu.</summary>
    public DateOnly? NextDue => _cards.Select(StateOf).Where(state => state is not null).Min(state => state?.Due);

    /// <summary>Wybiera następną kartę; null oznacza koniec powtórek na dziś.</summary>
    public ReviewCard? Next(bool allowExtraPractice = false)
    {
        var next = PickScheduled();
        IsExtraPractice = false;

        // Ta sama karta od razu po podpowiedzi niczego nie uczy, więc przedzielamy ją inną, już znaną
        if (next is null ? allowExtraPractice : next == Current)
        {
            var others = _cards.Where(card => card != Current).ToList();
            if (others.Count > 0 || next is null)
            {
                IsExtraPractice = _cards.Count > 0;
                next = others.Count > 0 ? others[_random.Next(others.Count)] : _cards.FirstOrDefault();
            }
        }

        Current = next;
        if (next is not null)
        {
            _askedAt[next.Key] = ++_questionNumber;
        }

        return next;
    }

    /// <summary>Zapisuje odpowiedź na bieżące pytanie. Zwraca true, gdy karta właśnie została opanowana.</summary>
    public bool Answer(bool isCorrect)
    {
        if (Current is not { } card || IsExtraPractice)
        {
            return false;
        }

        var today = _today();
        if (!_progress.Cards.TryGetValue(card.Key, out var state))
        {
            _progress.Cards[card.Key] = state = new ReviewCardState();
        }

        if (!isCorrect)
        {
            // Pomyłka cofa o dwa poziomy, a nie do początku, żeby nie zniechęcać
            state.Stage = Math.Max(0, state.Stage - (state.IsLearning ? 0 : 2));
            state.IsLearning = true;
            state.Steps = 0;
            state.Due = today;
            return false;
        }

        if (state.IsLearning)
        {
            state.Due = today;
            if (++state.Steps < StepsToLearn)
            {
                return false;
            }

            state.IsLearning = false;
            state.Stage = Math.Max(1, state.Stage);
        }
        else
        {
            state.Stage = Math.Min(Intervals.Count, state.Stage + 1);
        }

        state.Due = today.AddDays(DaysFor(state.Stage));
        if (state.Stage < MasteredStage || state.IsMastered)
        {
            return false;
        }

        return state.IsMastered = true;
    }

    // Karty poznane jednego dnia rozchodzą się w czasie, zamiast wracać zawsze razem
    private int DaysFor(int stage)
    {
        var days = Intervals[stage - 1];
        var spread = days / 7;
        return days + _random.Next(-spread, spread + 1);
    }

    private ReviewCard? PickScheduled()
    {
        var today = _today();
        var learning = new List<ReviewCard>();
        var due = new List<ReviewCard>();
        ReviewCard? fresh = null;
        foreach (var card in _cards)
        {
            var state = StateOf(card);
            if (state is null)
            {
                fresh ??= card;
            }
            else if (state.IsLearning)
            {
                learning.Add(card);
            }
            else if (state.Due <= today)
            {
                due.Add(card);
            }
        }

        var oldest = learning.OrderBy(AskedAt).FirstOrDefault();
        if (oldest is not null && _questionNumber + 1 - AskedAt(oldest) >= LearningGap)
        {
            return oldest;
        }

        if (due.Count > 0)
        {
            return due[_random.Next(due.Count)];
        }

        return learning.Count < LearningLimit ? fresh ?? oldest : oldest;
    }

    private int AskedAt(ReviewCard card) => _askedAt.GetValueOrDefault(card.Key, -LearningGap);

    private ReviewCardState? StateOf(ReviewCard card) => _progress.Cards.GetValueOrDefault(card.Key);
}
