using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.Exam;

/// <summary>Układ próbnego testu, przykłady z numeru zestawu i punkty.</summary>
[DisplayName("19. Próbny test CEA: zestaw zadań i punkty")]
public sealed class ExamPlanTests
{
    private const int Sets = 60;

    private static ExamSession Create(int number, bool hasInstruments = true) =>
        new(ExamPlan.Create(new Random(number), hasInstruments), number, ExamViewModel.TestLevel);

    private static IEnumerable<ExamExample> GetAll(ExamSession session) => session.Plan.Tasks
        .SelectMany((task, index) => Enumerable.Range(0, task.Count).Select(example => session.Get(index, example)));

    private static string Describe(ExamExample example) => example switch
    {
        CardExample card => $"{card.Question.Text}|{card.Question.Explanation}|{string.Join(",", card.Question.Answers.Select(answer => answer.Name))}",
        BuildExample build => $"{build.Assignment.Text}|{build.Assignment.Explanation}",
        BarExample bars => $"{bars.Assignment.Text}|{bars.Assignment.Describe()}",
        WritingExample writing => string.Join("|", writing.Dictation.Bars.Concat(writing.Answer.Notes).Select(bar => DictationNote.Describe(bar, rhythmOnly: false))),
        _ => throw new InvalidOperationException()
    };

    [Fact]
    public void Every_test_has_14_tasks_and_50_points()
    {
        var plans = Enumerable.Range(0, 500).Select(number => ExamPlan.Create(new Random(number))).ToList();
        Assert.All(plans, plan =>
        {
            Assert.Equal((14, 50, 45), (plan.Tasks.Count, plan.MaxPoints, plan.Minutes));

            // Najpierw słuch, potem teoria; tylko w słuchu coś brzmi
            Assert.Equal(Enumerable.Range(0, 14).Select(index => index < 9), plan.Tasks.Select(task => task.IsListening));
            Assert.All(plan.Tasks, task => Assert.True(task.Info.FromClass <= ExamViewModel.ClassNumber));
            Assert.Equal(14, plan.Tasks.Select(task => task.Kind).Distinct().Count());
        });

        // Rodzaje zadań się zmieniają, ale podstawowe są zawsze
        Assert.Equal(1, plans.Select(plan => plan.Tasks[0].Kind).Distinct().Count());
        Assert.True(plans.SelectMany(plan => plan.Tasks).Select(task => task.Kind).Distinct().Count() >= 31);
        Assert.All(new[] { DictationKind.Intervals, DictationKind.Chords, DictationKind.Scales, DictationKind.Errors, DictationKind.WorkElements, DictationKind.Epochs },
            kind => Assert.All(plans, plan => Assert.Contains(plan.Tasks, task => task.Kind == kind)));
    }

    [Fact]
    public void Without_recordings_nobody_asks_about_instruments() => Assert.All(
        Enumerable.Range(0, 100).Select(number => ExamPlan.Create(new Random(number), hasInstruments: false)),
        plan => Assert.DoesNotContain(plan.Tasks, task => task.Kind == DictationKind.Instruments));

    [Fact]
    public void Same_number_gives_the_same_examples()
    {
        Recordings.Load();
        for (var number = 0; number < 10; number++)
        {
            var examples = GetAll(Create(number)).Select(Describe).ToList();
            Assert.Equal(examples, GetAll(Create(number)).Select(Describe));

            // Kolejność oglądania niczego nie zmienia
            var backwards = Create(number);
            Assert.Equal(
                examples.AsEnumerable().Reverse(),
                Enumerable.Range(0, 14).Reverse().SelectMany(task => Enumerable.Range(0, backwards.Plan.Tasks[task].Count).Reverse()
                    .Select(example => Describe(backwards.Get(task, example)))));
        }

        // Ten sam układ zadań z innym numerem ma inne przykłady
        var plan = ExamPlan.Create(new Random(1));
        Assert.NotEqual(
            GetAll(new ExamSession(plan, 1, ExamViewModel.TestLevel)).Select(Describe), GetAll(new ExamSession(plan, 2, ExamViewModel.TestLevel)).Select(Describe));
    }

    [Fact]
    public void Empty_test_has_no_points()
    {
        Recordings.Load();
        for (var number = 0; number < Sets; number++)
        {
            var session = Create(number);
            Assert.All(GetAll(session), example => Assert.Equal((false, 0, false), (example.IsAnswered, example.Points, example.IsRight)));
            Assert.Equal(0, session.Points);
            Assert.Empty(session.GetResults());
        }
    }

    [Fact]
    public void Right_answers_give_all_points()
    {
        Recordings.Load();
        for (var number = 0; number < Sets; number++)
        {
            var session = Create(number);
            Assert.All(GetAll(session), example =>
            {
                Solve(example);
                Assert.True(example.IsRight, $"Zestaw {number}: {example.Task.Kind}");
                Assert.Equal(example.Task.Points, example.Points);
            });
            Assert.Equal(50, session.Points);
            Assert.All(session.GetResults().SelectMany(item => item.Answers), answer => Assert.Equal(answer.Total, answer.Right));
            Assert.Equal(14, session.GetResults().Count());
        }
    }

    internal static void Solve(ExamExample example)
    {
        switch (example)
        {
            case CardExample { Question.Order: { } order } card:
                for (var index = 0; index < card.Places.Length; index++)
                {
                    card.Places[index] = order.ToList().IndexOf(card.Question.Answers[index]) + 1;
                }

                break;
            case CardExample card:
                card.Chosen = card.Question.Correct;
                break;
            case BuildExample build:
                Writer.Fill(build.Work, build.Assignment);
                break;
            case BarExample bars:
                bars.Work.Solve();
                break;
            case WritingExample writing:
                Rewrite(writing, writing.Dictation.Bars);
                break;
        }
    }

    private static void Rewrite(WritingExample writing, IReadOnlyList<IReadOnlyList<DictationNote>> bars)
    {
        writing.Answer.Clear();
        for (var bar = 0; bar < bars.Count; bar++)
        {
            foreach (var note in bars[bar].Skip(writing.Answer.Notes[bar].Count).ToList())
            {
                Assert.True(writing.Answer.Add(note));
            }
        }
    }

    /// <summary>Pierwszy przykład podanego rodzaju; numery zestawów idą po kolei.</summary>
    private static T Find<T>(DictationKind kind, int skip = 0) where T : ExamExample
    {
        Recordings.Load();
        return Enumerable.Range(0, 500).Select(number => Create(number))
            .Where(session => session.Plan.Tasks.Any(task => task.Kind == kind))
            .Skip(skip)
            .Select(session => (T)session.Get(session.Plan.Tasks.Select(task => task.Kind).ToList().IndexOf(kind), 0))
            .First();
    }

    [Fact]
    public void Wrong_card_gives_no_points()
    {
        var example = Find<CardExample>(DictationKind.Intervals);
        var wrong = example.Question.Answers.First(answer => answer != example.Question.Correct);
        example.Chosen = wrong;
        Assert.Equal((true, false, 0), (example.IsAnswered, example.IsRight, example.Points));
        var result = Assert.Single(example.CreateResults());
        Assert.Equal((example.Question.Asked, wrong.Name, 0, 1), (result.Asked!, result.Given!, result.Right, result.Total));
    }

    [Theory]
    [InlineData(new[] { 0, 1, 2, 3 }, 3)]
    [InlineData(new[] { 0, 1, 3, 2 }, 1)]
    [InlineData(new[] { 0, 3, 1, 2 }, 0)]
    [InlineData(new[] { 3, 2, 1, 0 }, 0)]
    // Trzy karty bez czwartej to jeszcze nie cała odpowiedź
    [InlineData(new[] { 0, 1, 2 }, 2)]
    [InlineData(new[] { 0 }, 0)]
    public void Part_of_the_order_gives_part_of_the_points(int[] order, int points)
    {
        var example = Find<CardExample>(DictationKind.SoundOrder);
        for (var place = 0; place < order.Length; place++)
        {
            var card = example.Question.Answers.ToList().IndexOf(example.Question.Order![order[place]]);
            example.Places[card] = place + 1;
        }

        Assert.Equal((true, points, points == 3), (example.IsAnswered, example.Points, example.IsRight));
    }

    [Fact]
    public void Every_corrected_bar_counts()
    {
        var checkedPartially = 0;
        for (var skip = 0; skip < 20; skip++)
        {
            var example = Find<WritingExample>(DictationKind.Errors, skip);
            var (right, mistaken) = (example.Dictation.Bars, example.Dictation.Mistaken!);
            var wrong = example.Answer.GetWrongBars();

            // Pierwszy zły takt jest poprawiony, a reszta bez zmian
            Rewrite(example, mistaken.Select((bar, index) => index == wrong[0] ? right[index] : bar).ToList());
            Assert.True(example.IsAnswered);
            Assert.Equal(wrong.Count == 1 ? 4 : 4 / wrong.Count, example.Points);
            checkedPartially += wrong.Count > 1 ? 1 : 0;

            // Zepsuty dobry takt kosztuje tyle, ile daje poprawiony
            var good = Enumerable.Range(0, mistaken.Count).First(index => !wrong.Contains(index));
            Rewrite(example, mistaken.Select((bar, index) => index == good ? mistaken[wrong[0]] : bar).ToList());
            Assert.Equal((true, 0), (example.IsAnswered, example.Points));
        }

        Assert.True(checkedPartially > 0);
    }

    [Fact]
    public void Unchanged_or_restored_notation_is_not_an_answer()
    {
        var example = Find<WritingExample>(DictationKind.Errors);
        Assert.True(example.Answer.IsStarted);
        Rewrite(example, example.Dictation.Bars);
        Assert.True(example.IsAnswered);
        Rewrite(example, example.Dictation.Mistaken!);
        Assert.False(example.IsAnswered);
    }

    [Fact]
    public void Half_of_the_gaps_gives_less_than_all_points()
    {
        var example = Find<WritingExample>(DictationKind.Gaps);
        var missing = example.Answer.Notes.Select((bar, index) => (bar, index)).Where(item => item.bar.Count == 0).Select(item => item.index).ToList();
        Assert.Equal(2, missing.Count);
        foreach (var note in example.Dictation.Bars[missing[0]])
        {
            Assert.True(example.Answer.Add(note));
        }

        Assert.InRange(example.Points, 1, 3);
        Assert.False(example.IsRight);
    }

    [Theory]
    [InlineData(DictationKind.KeyChords)]
    [InlineData(DictationKind.WriteScale)]
    [InlineData(DictationKind.BuildChord)]
    public void Unfinished_notation_is_never_right(DictationKind kind)
    {
        var example = Find<BuildExample>(kind);
        var slot = Enumerable.Range(0, example.Assignment.Slots.Count).First(index => Writer.GetNeeded(example.Assignment, index).Count > 0);
        Writer.Put(example.Work, slot, Writer.GetNeeded(example.Assignment, slot)[0]);
        Assert.True(example.IsAnswered);
        Assert.False(example.IsRight);
        Assert.InRange(example.Points, 0, 1);
    }

    // Każdy podpisany akord to jeden punkt, także wtedy, gdy zabrakło czasu na resztę
    [Fact]
    public void Every_signed_chord_gives_a_point()
    {
        var example = Find<BuildExample>(DictationKind.WriteCadence);
        Assert.Equal((3, 6, false), (example.Task.MaxPoints, example.Task.Plays, example.IsAnswered));
        var points = new List<int>();
        foreach (var slot in new[] { 3, 5, 7 })
        {
            Writer.Sign(example.Work, slot, example.Assignment.Slots[slot].Symbol!);
            points.Add(example.Points);
            Assert.Equal((true, slot == 7, slot == 7), (example.IsAnswered, example.IsComplete, example.IsRight));
        }

        Assert.Equal(new[] { 1, 2, 3 }, points);
    }

    [Fact]
    public void Listening_goes_only_forward_and_theory_is_free()
    {
        Recordings.Load();
        var session = Create(7);
        var visited = new List<(int, int)>();
        while (!session.IsLast)
        {
            visited.Add((session.TaskIndex, session.ExampleIndex));
            Assert.Equal(
                Enumerable.Range(0, 14).Where(task => task == session.TaskIndex || (session.TaskIndex >= 9 && task >= 9)),
                Enumerable.Range(0, 14).Where(session.CanGoTo));
            session.MoveNext();
        }

        Assert.Equal(session.Plan.Tasks.Sum(task => task.Count) - 1, visited.Distinct().Count());
        session.MoveNext();
        Assert.Equal((13, 2), (session.TaskIndex, session.ExampleIndex));
    }
}
