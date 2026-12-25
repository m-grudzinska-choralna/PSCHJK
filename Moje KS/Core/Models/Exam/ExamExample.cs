using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Jeden przykład testu razem z odpowiedzią ucznia. Dobrą odpowiedź pokazuje się dopiero po całym teście.</summary>
public abstract class ExamExample
{
    protected ExamExample(ExamTask task) => Task = task;

    public ExamTask Task { get; }

    /// <summary>Ile razy przykład już zabrzmiał.</summary>
    public int Plays { get; set; }

    public int PlaysLeft => Math.Max(0, Task.Plays - Plays);

    public abstract bool IsAnswered { get; }

    /// <summary>Niczego już nie brakuje: są wszystkie nuty albo numery kart.</summary>
    public abstract bool IsComplete { get; }

    /// <summary>Odpowiedzi do wyników w „Co już umiem”.</summary>
    public abstract IReadOnlyList<StudyAnswer> CreateResults();

    /// <summary>Cała odpowiedź jest dobra.</summary>
    public abstract bool IsRight { get; }

    /// <summary>Punkty. Za odpowiedź dobrą częściowo jest ich odpowiednio mniej, zaokrąglonych w dół.</summary>
    public int Points
    {
        get
        {
            if (!IsAnswered)
            {
                return 0;
            }

            var results = CreateResults();
            var total = results.Sum(result => result.Total);
            return total == 0 ? 0 : Task.Points * results.Sum(result => result.Right) / total;
        }
    }
}

/// <summary>Pytanie z odpowiedziami na kartach.</summary>
public sealed class CardExample : ExamExample
{
    public CardExample(ExamTask task, EarQuestion question) : base(task)
    {
        Question = question;
        Places = new int?[question.Answers.Count];
    }

    public EarQuestion Question { get; }

    /// <summary>Wybrana karta, gdy wybiera się jedną.</summary>
    public EarAnswer? Chosen { get; set; }

    /// <summary>Numery nadane kolejnym kartom, gdy trzeba je ułożyć.</summary>
    public int?[] Places { get; }

    public override bool IsAnswered => Question.Order is null ? Chosen is not null : Places.Any(place => place is not null);

    public override bool IsComplete => Question.Order is null ? IsAnswered : Places.All(place => place is not null);

    public override bool IsRight => Question.Order is null ? Chosen == Question.Correct : GetOrder().Count == Places.Length && GetOrder().All(pair => pair.Asked == pair.Given);

    // Każdy nadany numer to osobna odpowiedź
    private IReadOnlyList<(EarAnswer Asked, EarAnswer Given)> GetOrder() => Places
        .Select((place, card) => (Place: place, Given: Question.Answers[card]))
        .Where(item => item.Place is not null)
        .Select(item => (Question.Order![item.Place!.Value - 1], item.Given))
        .ToList();

    public override IReadOnlyList<StudyAnswer> CreateResults() => Question.Order is null
        ? new[] { CreateResult(Question.Asked, Question.Correct, Chosen) }
        : GetOrder().Select(pair => CreateResult(pair.Asked.Name, pair.Asked, pair.Given))
            // Karty bez numeru też kosztują punkty
            .Concat(Enumerable.Repeat(0, Places.Count(place => place is null)).Select(_ => new StudyAnswer { Total = 1 }))
            .ToList();

    private static StudyAnswer CreateResult(string asked, EarAnswer correct, EarAnswer? given) =>
        given is null || given == correct ? StudyAnswer.Create(asked, null) : StudyAnswer.CreateMistake(asked, given.Name);
}

/// <summary>Zadanie z poleceniem, w którym uczeń pisze na pięciolinii.</summary>
public sealed class BuildExample : ExamExample
{
    public BuildExample(ExamTask task, BuildTask assignment) : base(task)
    {
        Assignment = assignment;
        Work = new BuildAnswer(assignment);
    }

    public BuildTask Assignment { get; }

    public BuildAnswer Work { get; }

    public override bool IsAnswered => Work.IsStarted;

    public override bool IsComplete => IsAnswered && Work.MissingCount == 0;

    public override bool IsRight => Work.Check().IsRight;

    public override IReadOnlyList<StudyAnswer> CreateResults() => Assignment.CreateResults(Work.Check());
}

/// <summary>Zadanie z kreskami taktowymi, belkami albo brakującymi wartościami.</summary>
public sealed class BarExample : ExamExample
{
    public BarExample(ExamTask task, BarTask assignment) : base(task)
    {
        Assignment = assignment;
        Work = new BarAnswer(assignment);
    }

    public BarTask Assignment { get; }

    public BarAnswer Work { get; }

    public override bool IsAnswered => Work.IsStarted;

    public override bool IsComplete => IsAnswered && Work.MissingCount == 0;

    public override bool IsRight => Work.Check().IsRight;

    public override IReadOnlyList<StudyAnswer> CreateResults() => new[] { Assignment.CreateResult(Work.Check()) };
}

/// <summary>Dyktando do uzupełnienia, poprawienia albo zapisania.</summary>
public sealed class WritingExample : ExamExample
{
    private readonly string _start;

    public WritingExample(ExamTask task, Dictation dictation, DictationAnswer answer) : base(task)
    {
        Dictation = dictation;
        Answer = answer;
        _start = Describe(answer);
    }

    public Dictation Dictation { get; }

    public DictationAnswer Answer { get; }

    // Zapis z błędami ma od początku wszystkie nuty, więc odpowiedzią jest dopiero ich zmiana
    public override bool IsAnswered => Describe(Answer) != _start;

    public override bool IsComplete => IsAnswered && Answer.IsComplete;

    private static string Describe(DictationAnswer answer) => string.Join('|', answer.Notes.Select(bar => DictationNote.Describe(bar, rhythmOnly: false)));

    public override bool IsRight => Answer.IsCorrect;

    public override IReadOnlyList<StudyAnswer> CreateResults() => new[] { Answer.CreateResult() };
}
