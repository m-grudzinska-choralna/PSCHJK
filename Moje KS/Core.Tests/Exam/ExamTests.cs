using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.ViewModels;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.Exam;

/// <summary>Uczeń rozwiązuje cały test przyciskami ekranu.</summary>
[DisplayName("19. Próbny test CEA: przebieg testu")]
public sealed class ExamTests
{
    private static readonly DateOnly Day = new(2027, 5, 4);

    private readonly Student _student = new(6, DictationKind.Intervals);
    private DateTime _now = new(2027, 5, 4, 10, 0, 0);

    public ExamTests()
    {
        _student.Results.Today = () => Day;
        Exam.Now = () => _now;
    }

    private DictationViewModel Screen => _student.Screen;
    private ExamViewModel Exam => Screen.Exam;
    private ExamSession Session => Exam.Session!;

    private void Start(int number = 1)
    {
        Screen.ShowGalleryCommand.Execute(null);
        Screen.OpenExamCommand.Execute(null);
        Exam.NextNumber = number;
        Exam.StartCommand.Execute(null);
    }

    /// <summary>Odpowiada na to, co widać, klikając tak jak uczeń.</summary>
    private void Answer(bool isRight = true)
    {
        switch (Session.Current)
        {
            case CardExample { Question.Order: { } order }:
                foreach (var answer in isRight ? order : order.Reverse())
                {
                    Screen.Choices.Single(card => card.Answer == answer).SelectCommand.Execute(null);
                }

                break;
            case CardExample:
                _student.Answer(isRight);
                break;
            case BuildExample:
                _student.Build(isRight ? null : (_, notes) => notes.Select(note => new MusicNote(note.Number + 1, note.ChromaticSign)).ToList());
                break;
            case BarExample bars:
                if (isRight)
                {
                    _student.Arrange();
                }
                else if (bars.Assignment.Kind == BarTaskKind.Values)
                {
                    Screen.SelectByDigit(1);
                }
                else
                {
                    Screen.ToggleGapCommand.Execute(bars.Assignment.Gaps[0]);
                }

                break;
            case WritingExample when Screen.Kind.Kind == DictationKind.Errors:
                foreach (var bar in isRight ? Session.Current is WritingExample writing ? writing.Answer.GetWrongBars() : new List<int>() : new List<int>())
                {
                    _student.Rewrite(bar);
                }

                break;
            case WritingExample:
                _student.Write();
                break;
        }
    }

    /// <summary>Idzie dalej, a ostrzeżenie o braku odpowiedzi potwierdza drugim kliknięciem.</summary>
    private void Next()
    {
        var before = (Session.TaskIndex, Session.ExampleIndex, Exam.Stage);
        Screen.NextCommand.Execute(null);
        if (before == (Session.TaskIndex, Session.ExampleIndex, Exam.Stage))
        {
            Screen.NextCommand.Execute(null);
        }
    }

    private void GoToTask(int task)
    {
        while (Session.TaskIndex < task)
        {
            Next();
        }
    }

    private void Finish(bool isAnswering)
    {
        while (Exam.IsRunning)
        {
            if (isAnswering)
            {
                Answer();
            }

            Next();
        }
    }

    // ---- Początek ----

    [Fact]
    public void Only_class_6_sees_the_test()
    {
        Assert.True(Screen.IsExamOffered);
        Screen.SelectedLevel = Ask.Class(5);
        Assert.False(Screen.IsExamOffered);
        Screen.SelectedLevel = Ask.Class(6);
        Assert.True(Screen.IsExamOffered);
    }

    [Fact]
    public void Rules_come_first_and_the_clock_waits()
    {
        Screen.ShowGalleryCommand.Execute(null);
        Screen.OpenExamCommand.Execute(null);
        Assert.Equal((true, false, false, false), (Screen.IsExamPage, Screen.IsExam, Screen.IsExercise, Screen.IsGallery));
        Assert.True(Exam.IsIntro);
        Assert.False(Exam.HasPrevious);
        Assert.Null(Exam.Session);

        // Zmiana klasy ani klawiatura nie zaczyna pod spodem zwykłego ćwiczenia
        Screen.SelectedLevel = Ask.Class(5);
        Screen.Confirm();
        Assert.Equal((null, null), (Screen.Question, Screen.Dictation));
        Assert.True(Screen.IsExamPage);

        Exam.CloseCommand.Execute(null);
        Assert.Equal((false, true), (Screen.IsExamPage, Screen.IsGallery));
    }

    [Fact]
    public void Test_uses_class_6_even_for_a_younger_student()
    {
        Assert.Equal(6, ExamViewModel.TestLevel.Number);
        Start(3);
        var expected = Screen.Question!.Explanation;
        Exam.StopCommand.Execute(null);
        Exam.StopCommand.Execute(null);
        Screen.SelectedLevel = Ask.Class(1);
        Start(3);
        Assert.Equal(expected, Screen.Question!.Explanation);
        GoToTask(5);
        Assert.NotNull(Screen.Dictation);
        Assert.Equal(Ask.Class(6).GetValues(Screen.Dictation.Metre).Count(value => value > 0) <= Screen.Values.Count(value => !value.IsRest), true);
    }

    // ---- W czasie testu ----

    [Fact]
    public void Nothing_tells_whether_the_answer_is_right()
    {
        Start();
        while (Exam.IsRunning)
        {
            Answer();
            Assert.Equal((true, false, false), (Screen.IsExamRunning, Screen.IsFinished, Screen.HasSolution));
            Assert.Equal((false, false, false), (Screen.HasCheckButton, Screen.HasOwnPlayback, Screen.ShowSolutionCommand.CanExecute(null)));
            Assert.Equal(MascotMood.Asking, Screen.Mood);
            Assert.All(Screen.Choices, card => Assert.Equal((false, false, false), (card.IsRight, card.IsMistake, card.IsFaded)));
            Assert.Empty(Screen.Fragments);
            Assert.DoesNotContain("Sprawdź", Screen.Message + Screen.Comment);
            Assert.All(Exam.Rows, row => Assert.Null(row.Points));
            Assert.All(Exam.Rows.SelectMany(row => row.Dots), dot => Assert.Null(dot.Mark));
            Assert.Equal((0, 0), (_student.Results.Count, _student.Review.Stars));
            Next();
        }
    }

    [Fact]
    public void Card_can_be_changed_before_going_on()
    {
        Start();
        var example = (CardExample)Session.Current;
        _student.WrongCard.SelectCommand.Execute(null);
        Assert.Equal((true, true), (_student.WrongCard.IsChosen, example.IsAnswered));
        _student.RightCard.SelectCommand.Execute(null);
        Assert.Same(_student.RightCard, Assert.Single(Screen.Choices, card => card.IsChosen));
        Assert.Equal(example.Question.Correct, example.Chosen);
        Assert.Equal((true, true, false), (Exam.Rows[0].Dots[0].IsAnswered, Exam.Rows[0].Dots[0].IsCurrent, Exam.Rows[0].Dots[1].IsAnswered));

        Screen.Confirm();
        Assert.Equal("Zadanie 1 z 14 · przykład 2 z 5", Screen.Details);
        Assert.NotSame(example, Session.Current);
        Assert.DoesNotContain(Screen.Choices, card => card.IsChosen);
    }

    [Fact]
    public void Numbers_of_the_cards_are_remembered()
    {
        Start(Enumerable.Range(0, 100).First(number => ExamPlan.Create(new Random(number)).Tasks[4].Kind == DictationKind.SoundOrder));
        GoToTask(4);
        Answer();
        Assert.Equal((true, 3), (Session.Current.IsRight, Session.Current.Points));
        Assert.Contains("Kliknij „Dalej”", Screen.Message);
        Assert.True(Screen.IsNextReady);

        // Zabrany numer też się liczy
        Screen.Choices[0].SelectCommand.Execute(null);
        Assert.Equal((false, false), (Session.Current.IsRight, Screen.IsNextReady));
    }

    [Fact]
    public void Skipping_needs_a_second_click()
    {
        Start();
        Screen.NextCommand.Execute(null);
        Assert.Equal((0, 0), (Session.TaskIndex, Session.ExampleIndex));
        Assert.Contains("kliknij „Dalej” jeszcze raz", Screen.Message + Screen.Comment);

        // Po odpowiedzi ostrzeżenie znika, a „Dalej” działa od razu
        Answer();
        Assert.Equal(((CardExample)Session.Current).Question.Text, Screen.Message);
        Screen.NextCommand.Execute(null);
        Assert.Equal(1, Session.ExampleIndex);
        Screen.NextCommand.Execute(null);
        Screen.NextCommand.Execute(null);
        Assert.Equal(2, Session.ExampleIndex);
    }

    [Fact]
    public void Unfinished_dictation_needs_a_second_click()
    {
        Start();
        Assert.False(Screen.IsNextReady);
        Answer();
        Assert.True(Screen.IsNextReady);
        GoToTask(6);
        Assert.False(Screen.IsNextReady);
        Screen.NextCommand.Execute(null);
        Assert.Contains("Nie ma jeszcze odpowiedzi", Screen.Message + Screen.Comment);

        // Zaczęty zapis to coś nowego, więc ostrzeżenie pojawia się jeszcze raz
        Screen.SelectNoteCommand.Execute(0);
        Screen.RemoveCommand.Execute(null);
        Assert.True(Session.Current.IsAnswered);
        Screen.NextCommand.Execute(null);
        Assert.Equal((6, false), (Session.TaskIndex, Screen.IsNextReady));
        Assert.Contains("Czegoś jeszcze brakuje", Screen.Message + Screen.Comment);
        for (var bar = 0; bar < Screen.Dictation!.Bars.Count; bar++)
        {
            _student.Rewrite(bar);
        }

        Assert.True(Screen.IsNextReady);
        Screen.NextCommand.Execute(null);
        Assert.Equal(7, Session.TaskIndex);
    }

    [Fact]
    public async Task Every_example_sounds_only_a_few_times()
    {
        Start();
        Assert.True(Screen.IsPlayVisible);
        for (var left = 2; left > 0; left--)
        {
            Assert.Equal($"Zostało odsłuchań: {left}", Screen.PlaysText);
            Assert.True(Screen.TogglePlaybackCommand.CanExecute(null));
            await Screen.TogglePlaybackCommand.ExecuteAsync(null);
        }

        Assert.Equal("Zostało odsłuchań: 0", Screen.PlaysText);
        Assert.False(Screen.TogglePlaybackCommand.CanExecute(null));
        Next();
        Assert.Equal("Zostało odsłuchań: 2", Screen.PlaysText);

        // Dyktando brzmi częściej, zawsze w całości i z odliczaniem
        GoToTask(5);
        Assert.Equal("Zostało odsłuchań: 6", Screen.PlaysText);
        await Screen.TogglePlaybackCommand.ExecuteAsync(null);
        Assert.Equal("Zostało odsłuchań: 5", Screen.PlaysText);
        Assert.NotEmpty(Screen.LastScore!);

        // W teorii nie ma czego słuchać
        GoToTask(9);
        Assert.Equal((false, string.Empty, false), (Screen.IsPlayVisible, Screen.PlaysText, Screen.TogglePlaybackCommand.CanExecute(null)));
    }

    [Fact]
    public void Theory_tasks_can_be_revisited()
    {
        Start();
        Assert.All(Exam.Rows, row => Assert.False(row.OpenCommand.CanExecute(null)));
        Assert.False(Exam.CanRevisit);
        GoToTask(9);
        Assert.True(Exam.CanRevisit);
        Assert.Equal(Enumerable.Range(0, 14).Select(index => index >= 9), Exam.Rows.Select(row => row.OpenCommand.CanExecute(null)));
        Answer();
        var written = Screen.Work!.Notes.Sum(notes => notes.Count);
        Assert.True(written > 0 || Screen.Work.IsStarted);
        var example = Session.Current;

        Exam.Rows[12].OpenCommand.Execute(null);
        Assert.Equal(("Zadanie 13 z 14 · przykład 1 z 3", true), (Screen.Details, Exam.Rows[12].IsCurrent));
        Answer(isRight: false);

        // Drugie kliknięcie tego samego zadania pokazuje następny przykład
        Exam.Rows[12].OpenCommand.Execute(null);
        Assert.Equal("Zadanie 13 z 14 · przykład 2 z 3", Screen.Details);

        Exam.Rows[9].OpenCommand.Execute(null);
        Assert.Same(example, Session.Current);
        Assert.Equal(written, Screen.Work!.Notes.Sum(notes => notes.Count));
        Exam.Rows[12].OpenCommand.Execute(null);
        Assert.True(_student.WrongCard.IsChosen);
    }

    [Fact]
    public void Test_waits_when_the_student_looks_elsewhere()
    {
        Start();
        Answer();
        Next();
        var question = Screen.Question;
        Screen.ShowGalleryCommand.Execute(null);
        Assert.Equal((true, false, "Wróć do testu"), (Screen.IsGallery, Screen.IsExam, Exam.BannerText));

        // Zwykłe ćwiczenie działa w tym czasie normalnie
        Screen.SelectedLevel = Ask.Class(4);
        Assert.True(Screen.IsExamOffered);
        _student.Open(DictationKind.Intervals);
        _student.Answer(isRight: true);
        Assert.True(Screen.IsFinished);
        Assert.Equal(1, _student.Results.Count);

        Screen.OpenExamCommand.Execute(null);
        Assert.Same(question, Screen.Question);
        Assert.Equal("Zadanie 1 z 14 · przykład 2 z 5", Screen.Details);
    }

    [Fact]
    public void Stopping_needs_a_second_click_and_saves_nothing()
    {
        Start();
        Answer();
        Exam.StopCommand.Execute(null);
        Assert.Equal(("Na pewno przerwać?", true), (Exam.StopText, Exam.IsRunning));
        _student.WrongCard.SelectCommand.Execute(null);
        Assert.Equal("Przerwij test", Exam.StopText);
        Exam.StopCommand.Execute(null);
        Exam.StopCommand.Execute(null);
        Assert.Equal((true, false, null), (Screen.IsGallery, Exam.IsRunning, Exam.Session));
        Assert.Empty(_student.Results.Exams);
        Assert.Equal(0, _student.Results.Count);
        Assert.Equal("Próbny test CEA", Exam.BannerText);
    }

    // ---- Zegar ----

    [Fact]
    public void Clock_counts_down_and_ends_the_test()
    {
        Start();
        Assert.Equal(("45:00", false), (Exam.TimeText, Exam.IsTimeShort));
        _now = _now.AddSeconds(61);
        Exam.Tick();
        Assert.Equal("43:59", Exam.TimeText);
        _now = _now.AddMinutes(39);
        Exam.Tick();
        Assert.Equal(("4:59", true), (Exam.TimeText, Exam.IsTimeShort));
        Answer();
        _now = _now.AddMinutes(5);
        Exam.Tick();
        Assert.Equal((true, true, false), (Exam.IsFinished, Screen.IsExamPage, Screen.IsExam));
        Assert.StartsWith("Czas minął. Twój wynik: 1 z 50 punktów, czyli 2%.", Exam.ResultText);
        Assert.Equal(1, Assert.Single(_student.Results.Exams).Points);
    }

    [Fact]
    public void Time_also_ends_outside_the_test_and_the_result_waits()
    {
        Start();
        _student.Open(DictationKind.Scales);
        var question = Screen.Question;
        _now = _now.AddHours(1);
        Exam.Tick();
        Assert.Same(question, Screen.Question);
        Assert.True(Screen.IsExercise);
        Assert.Equal("Wyniki testu CEA", Exam.BannerText);
        Screen.ShowGalleryCommand.Execute(null);
        Screen.OpenExamCommand.Execute(null);
        Assert.Equal((true, true), (Screen.IsExamPage, Exam.IsFinished));
        Assert.StartsWith("Czas minął.", Exam.ResultText);
    }

    // ---- Wynik ----

    [Fact]
    public void All_right_answers_give_50_points_and_15_stars()
    {
        Start(2);
        Finish(isAnswering: true);
        Assert.Equal((true, true), (Exam.IsFinished, Screen.IsExamPage));
        Assert.StartsWith("Twój wynik: 50 z 50 punktów, czyli 100%. Gwiazdki: +15.", Exam.ResultText);
        Assert.Equal((MascotMood.Happy, false), (Exam.Mood, Exam.HasWeakest));
        Assert.Equal(15, _student.Review.Stars);
        Assert.All(Exam.Rows, row => Assert.Equal((row.Task.MaxPoints, 1.0, ResultMark.Good), (row.Points!.Value, row.Share, row.Mark)));
        var exam = Assert.Single(_student.Results.Exams);
        Assert.Equal((Day, 50, 50), (exam.Day, exam.Points, exam.MaxPoints));

        // Odpowiedzi są też w „Co już umiem”
        Assert.Equal(5, _student.Results.Get(StudyExercise.Get(DictationKind.Intervals, isRhythmOnly: false)).Count);
        Assert.All(_student.Results.Exercises.Values.SelectMany(answers => answers), answer => Assert.Equal(answer.Total, answer.Right));
    }

    [Fact]
    public void Skipped_examples_are_not_mistakes_in_the_results()
    {
        Start();
        Answer(isRight: false);
        Next();
        Finish(isAnswering: false);
        Assert.StartsWith("Twój wynik: 0 z 50 punktów, czyli 0%.", Exam.ResultText);
        Assert.DoesNotContain("Gwiazdki", Exam.ResultText);
        Assert.Equal((1, MascotMood.Comforting), (_student.Results.Count, Exam.Mood));
        Assert.All(Exam.Rows, row => Assert.Equal((0, ResultMark.Weak), (row.Points!.Value, row.Mark)));
    }

    [Fact]
    public void End_warns_about_empty_theory_tasks()
    {
        Start();
        GoToTask(9);
        Answer();
        Next();
        while (!Session.IsLast)
        {
            Next();
        }

        Assert.Equal("Zakończ test", Screen.NextButtonText);
        Screen.NextCommand.Execute(null);
        Assert.True(Exam.IsRunning);
        Assert.Contains("Bez odpowiedzi są zadania: 10, 11, 12, 13, 14.", Screen.Message + Screen.Comment);
        Screen.NextCommand.Execute(null);
        Assert.True(Exam.IsFinished);
    }

    [Fact]
    public void Next_result_is_compared_with_the_previous_one()
    {
        _student.Results.AddExam(10, 50);
        _student.Results.Today = () => Day.AddDays(3);
        Screen.ShowGalleryCommand.Execute(null);
        Screen.OpenExamCommand.Execute(null);
        Assert.Equal("Ostatni wynik: 10 z 50 punktów (3 dni temu).", Exam.PreviousText);
        Start(2);
        Finish(isAnswering: true);
        Assert.Contains("To więcej niż poprzednio (10)!", Exam.ResultText);

        // „Nowy test” zaczyna od zasad, bo inaczej czas ruszyłby bez uprzedzenia
        Exam.RestartCommand.Execute(null);
        Assert.Equal((true, true), (Exam.IsIntro, Screen.IsExamPage));
        Assert.Equal("Ostatni wynik: 50 z 50 punktów (dzisiaj).", Exam.PreviousText);
        Exam.StartCommand.Execute(null);
        Finish(isAnswering: false);
        Assert.Contains("Poprzednio: 50.", Exam.ResultText);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(9)]
    [InlineData(12)]
    public void Solutions_can_be_seen_after_the_test(int number)
    {
        Start(number);
        var isRight = true;
        while (Exam.IsRunning)
        {
            // Na przemian dobrze, źle i bez odpowiedzi
            if (Session.ExampleIndex < 2)
            {
                Answer(isRight);
                isRight = !isRight;
            }

            Next();
        }

        var recorded = _student.Results.Count;
        Exam.Rows[0].OpenCommand.Execute(null);
        for (var shown = 0; shown < Session.Plan.Tasks.Sum(task => task.Count); shown++)
        {
            var example = Session.Current;
            Assert.Equal((true, false, true), (Screen.IsExamReview, Screen.IsExamRunning, Screen.IsFinished));
            Assert.Equal((false, false, false), (Screen.HasCheckButton, Screen.HasClearButton, Screen.HasRemoveButton));
            var text = Screen.IsConstruction || Screen.IsBars ? Screen.Comment : Screen.Message;
            Assert.StartsWith(
                example.IsRight ? "Dobrze!" : !example.IsAnswered ? "Bez odpowiedzi." : example.Points > 0 ? "Częściowo dobrze:" : "Tu był błąd.", text);
            Assert.Equal(example.IsRight ? MascotMood.Happy : MascotMood.Comforting, Screen.Mood);
            Assert.Equal(string.Empty, Screen.PlaysText);
            switch (example)
            {
                case CardExample { Question.Order: null } card:
                    Assert.True(_student.RightCard.IsRight);
                    Assert.Equal(example.IsAnswered && !example.IsRight, Screen.Choices.Any(choice => choice.IsMistake && choice.Answer == card.Chosen));
                    Assert.Contains(card.Question.Explanation, text);

                    // Kliknięcie karty już niczego nie zmienia
                    _student.WrongCard.SelectCommand.Execute(null);
                    Assert.False(Screen.Choices.Any(choice => choice.IsChosen));
                    break;
                case CardExample { Question.Order: { } order }:
                    Assert.All(Screen.Choices, choice => Assert.Equal(choice.Answer, order[choice.Place!.Value - 1]));
                    break;
                default:
                    // Kadencję i przykładowe zakończenie melodii widać także po dobrej odpowiedzi
                    Assert.Equal(
                        !example.IsRight || example is BuildExample { Assignment.ShowsWhole: true } || example.Task.Info.Kind == DictationKind.FinishMelody,
                        Screen.HasSolution);
                    break;
            }

            Screen.NextCommand.Execute(null);
        }

        // Po ostatnim przykładzie wraca lista wyników, a oglądanie nic nie dopisuje
        Assert.Equal((true, false), (Screen.IsExamPage, Exam.IsReviewing));
        Assert.Equal(recorded, _student.Results.Count);
        Assert.Single(_student.Results.Exams);
    }

    [Fact]
    public async Task Solutions_can_be_heard_without_a_limit()
    {
        Start();
        await Screen.TogglePlaybackCommand.ExecuteAsync(null);
        await Screen.TogglePlaybackCommand.ExecuteAsync(null);
        Finish(isAnswering: false);
        Exam.Rows[0].OpenCommand.Execute(null);
        for (var play = 0; play < 4; play++)
        {
            Assert.True(Screen.TogglePlaybackCommand.CanExecute(null));
            await Screen.TogglePlaybackCommand.ExecuteAsync(null);
        }

        Exam.ShowResultCommand.Execute(null);
        Assert.True(Screen.IsExamPage);
    }

    [Fact]
    public void Weakest_task_opens_its_exercise()
    {
        Start();
        while (Session.TaskIndex == 0)
        {
            Answer(isRight: Session.ExampleIndex > 0);
            Next();
        }

        Finish(isAnswering: false);
        Assert.Equal("4 z 5", Exam.Rows[0].Score);
        Assert.Equal(1, Exam.Weakest!.Index);
        Exam.PractiseWeakestCommand.Execute(null);
        Assert.Equal((DictationKind.Chords, true, false), (Screen.Kind.Kind, Screen.IsExercise, Screen.IsExam));
        Assert.StartsWith("Przykład 1 z 10", Screen.Details);

        // Wyniki testu czekają
        Screen.ShowGalleryCommand.Execute(null);
        Screen.OpenExamCommand.Execute(null);
        Assert.Equal((true, true), (Screen.IsExamPage, Exam.IsFinished));
    }
}
