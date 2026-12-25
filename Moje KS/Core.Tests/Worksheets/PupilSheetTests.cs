using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.Worksheets;

/// <summary>Uczeń rozwiązuje zestaw z linku, a nauczyciel ogląda jego rozwiązania.</summary>
[DisplayName("21. Zestawy dla uczniów: rozwiązywanie")]
public sealed class PupilSheetTests : IDisposable
{
    private readonly Storage _storage = new();
    private readonly WorksheetBook _book = new();
    private readonly StudyResults _results = new();
    private readonly ReviewViewModel _review = new();
    private readonly Worksheet _sheet = Sheets.Create(4, (DictationKind.Intervals, 2), (DictationKind.ReadKeys, 3), (DictationKind.Rhythm, 1));

    public PupilSheetTests()
    {
        // Ostrzeżenie o niewczytanych brzmieniach nie dotyczy tych testów
        Recordings.Load();
        Screen = new DictationViewModel(_review, new StudyViewModel(), _results, _book) { IsSoundEnabled = false };
    }

    public void Dispose() => _storage.Dispose();

    private DictationViewModel Screen { get; }
    private ExamViewModel Exam => Screen.Exam;
    private ExamSession Session => Exam.Session!;

    private void Start(int pupil = 5)
    {
        Screen.OpenSheet(_sheet, pupil, isKey: false);
        Exam.StartCommand.Execute(null);
    }

    private void Choose(bool isRight)
    {
        var question = Assert.IsType<CardExample>(Session.Current).Question;
        Screen.Choices.First(card => card.Answer == question.Correct == isRight).SelectCommand.Execute(null);
    }

    private void Finish()
    {
        Session.GoTo(2);
        Screen.NextCommand.Execute(null);
        Screen.NextCommand.Execute(null);
        Assert.True(Exam.IsFinished);
    }

    [Fact]
    public void Rules_list_the_tasks()
    {
        Screen.OpenSheet(_sheet, 5, isKey: false);
        Assert.True(Screen.IsExamPage && Exam.IsIntro && Exam.IsPupilSheet);
        Assert.Equal(("Zestaw zadań od nauczyciela", "Uczeń nr 5", "Zestaw od nauczyciela"), (Exam.Title, Exam.Subtitle, Exam.BannerText));
        Assert.Contains("Interwały (2), Jaka to tonacja? (3), Dyktando rytmiczne (1)", Exam.Rules[0]);
        Assert.StartsWith("Nie ma zegara.", Exam.Rules[1]);
        Assert.False(Exam.HasCode || Exam.HasPrevious);

        _sheet.IsLimited = true;
        Assert.StartsWith("Każdego przykładu ze słuchu możesz posłuchać tylko kilka razy.", Exam.Rules[1]);
        _sheet.Tasks.RemoveAll(task => task.Kind != "ReadKeys");
        Assert.StartsWith("Nie ma zegara.", Exam.Rules[1]);
    }

    [Fact]
    public void Sheet_has_its_own_level_and_no_clock()
    {
        Start();
        Assert.Equal(("4", 1), (Exam.Level.Code, _sheet.CreateSession(5).Plan.Tasks[0].Points));
        Assert.True(Exam.IsRunning && !Exam.IsClockVisible && Exam.CanRevisit);
        Exam.Now = () => DateTime.UtcNow.AddYears(1);
        Exam.Tick();
        Assert.True(Exam.IsRunning);
        Assert.Equal(Sheets.GetExamples(_sheet, 5)[0], WorksheetPage.GetSolution(Session.Current) + "|"
            + string.Join(",", ((CardExample)Session.Current).Question.Answers.Select(answer => answer.Code)));
        Assert.Equal(new[] { "1. Interwały", "2. Jaka to tonacja?", "3. Dyktando rytmiczne" }, Exam.Rows.Select(row => row.Title));
        Assert.Equal(("Przerwij zestaw", "Wróć do zestawu"), (Exam.StopText, Exam.BannerText));
    }

    [Fact]
    public void Pupil_can_return_to_every_task()
    {
        Start();
        Choose(isRight: true);
        Assert.All(Exam.Rows, row => Assert.True(row.CanOpen));
        Exam.Rows[2].OpenCommand.Execute(null);
        Assert.Equal((2, "Zakończ zestaw"), (Session.TaskIndex, Screen.NextButtonText));
        Exam.Rows[0].OpenCommand.Execute(null);
        Assert.Equal((0, 0), (Session.TaskIndex, Session.ExampleIndex));
        Assert.True(Session.Current.IsAnswered);
        Exam.Rows[0].OpenCommand.Execute(null);
        Assert.Equal((0, 1), (Session.TaskIndex, Session.ExampleIndex));

        // Bez odpowiedzi też można iść dalej, bo da się wrócić
        Screen.NextCommand.Execute(null);
        Assert.Equal(1, Session.TaskIndex);
    }

    [Fact]
    public void Warning_at_the_end_names_every_unanswered_task()
    {
        Start();
        Choose(isRight: true);
        Session.GoTo(2);
        Assert.Equal("Bez odpowiedzi są zadania: 1, 2, 3. Wróć do nich albo kliknij „Zakończ zestaw” jeszcze raz.", Exam.MoveNext());
        Assert.True(Exam.IsRunning);
        Assert.Null(Exam.MoveNext());
        Assert.True(Exam.IsFinished);
    }

    [Fact]
    public void Listening_is_unlimited_unless_the_teacher_limits_it()
    {
        Start();
        for (var play = 0; play < 12; play++)
        {
            Assert.True(Screen.TogglePlaybackCommand.CanExecute(null));
            Session.Current.Plays++;
        }

        Assert.Equal(string.Empty, Screen.PlaysText);
        Exam.StopCommand.Execute(null);
        Exam.StopCommand.Execute(null);

        _sheet.IsLimited = true;
        Start();
        Assert.Equal("Zostało odsłuchań: 2", Screen.PlaysText);
        Session.Current.Plays = 2;
        Assert.False(Screen.TogglePlaybackCommand.CanExecute(null));
    }

    [Fact]
    public void Code_has_the_points_of_the_pupil()
    {
        Start();
        Choose(isRight: true);
        Screen.NextCommand.Execute(null);
        Choose(isRight: false);
        Screen.NextCommand.Execute(null);
        Choose(isRight: true);
        Screen.NextCommand.Execute(null);
        Choose(isRight: true);
        Finish();
        Assert.True(WorksheetCode.Read(_sheet, Exam.Code) is (5, { } points) && points.SequenceEqual(new[] { 1, 2, 0 }), Exam.Code);
        Assert.StartsWith("Twój wynik: 3 z 9 punktów, czyli 33%. Gwiazdki: +1.", Exam.ResultText);
        Assert.Equal(("Wynik zestawu", "Wynik zestawu"), (Exam.BannerText, Exam.BackText));

        // Zestaw liczy się do „Co już umiem”, ale nie jest próbnym testem
        Assert.Equal(4, _results.Count);
        Assert.Empty(_results.Exams);
        Assert.Equal(1, _review.Stars);
    }

    [Fact]
    public void First_code_stays_after_solving_again()
    {
        Start();
        Choose(isRight: false);
        Finish();
        var code = Exam.Code;
        Exam.CloseSheetCommand.Execute(null);
        Assert.False(Exam.IsSheet || Exam.HasCode || Screen.IsExamPage);
        Assert.Equal("Próbny test CEA", Exam.Title);

        // Po ponownym otwarciu strony, z zapisu w przeglądarce
        var again = new DictationViewModel(new ReviewViewModel(), new StudyViewModel(), new StudyResults(), WorksheetBook.Load());
        again.OpenSheet(_sheet, 5, isKey: false);
        Assert.Equal((code, "Rozwiąż jeszcze raz"), (again.Exam.Code, again.Exam.StartText));
        Assert.StartsWith("Ten zestaw masz już rozwiązany.", again.Exam.PreviousText);
        Assert.StartsWith("Zadania", Assert.Single(again.Exam.Rules));
        again.OpenSheet(_sheet, 6, isKey: false);
        Assert.Equal((string.Empty, "Zaczynam", string.Empty), (again.Exam.Code, again.Exam.StartText, again.Exam.PreviousText));

        Start();
        Choose(isRight: true);
        Finish();
        Assert.Equal(1, Session.Points);
        Assert.Equal(code, Exam.Code);
        Assert.Single(_book.Solved);
    }

    [Fact]
    public void Class_link_asks_for_the_number()
    {
        Screen.OpenSheet(_sheet, 0, isKey: false);
        Assert.True(Exam.AsksNumber);
        Assert.Equal((25, 1, 25), (Exam.Numbers.Count, Exam.Numbers[0], Exam.Numbers[^1]));
        Assert.Null(Exam.SelectedNumber);
        Assert.False(Exam.StartCommand.CanExecute(null));

        Exam.SelectedNumber = 8;
        Assert.Equal("Uczeń nr 8", Exam.Subtitle);
        Assert.True(Exam.StartCommand.CanExecute(null));
        Exam.StartCommand.Execute(null);
        Assert.Equal(WorksheetPage.GetSolution(_sheet.CreateSession(8).Get(0, 0)), WorksheetPage.GetSolution(Session.Current));

        // Po starcie numeru nie można już zmienić
        Exam.SelectedNumber = 9;
        Assert.Equal(8, Exam.Pupil);
        Finish();
        var code = Exam.Code;
        Assert.Equal(8, WorksheetCode.Read(_sheet, code)!.Value.Pupil);

        Screen.OpenSheet(_sheet, 0, isKey: false);
        Exam.SelectedNumber = 8;
        Assert.Equal(code, Exam.Code);
        Assert.True(Exam.HasPrevious);
        Exam.SelectedNumber = 9;
        Assert.False(Exam.HasCode || Exam.HasPrevious);
    }

    [Fact]
    public void Personal_link_does_not_ask()
    {
        Screen.OpenSheet(_sheet, 5, isKey: false);
        Assert.False(Exam.AsksNumber);
        Exam.SelectedNumber = 9;
        Assert.Equal(5, Exam.Pupil);
    }

    [Fact]
    public void Key_shows_solutions_and_counts_nothing()
    {
        var closed = 0;
        Exam.KeyClosed += () => closed++;
        _sheet.Tasks.Add(new WorksheetTask { Kind = "SoundOrder", Count = 1 });
        _sheet.Tasks.Add(new WorksheetTask { Kind = "BuildInterval", Count = 1 });
        Screen.OpenSheet(_sheet, 5, isKey: true);
        Assert.True(Screen.IsExamReview && Exam.IsKey && !Exam.IsPupilSheet);
        var messages = new List<string>();
        for (var example = 0; example < 8; example++)
        {
            Assert.Equal(0, closed);
            Assert.False(Screen.HasOwnPlayback);
            Assert.DoesNotContain(Screen.Choices, card => card.IsMistake);
            Assert.True(Screen.Choices.Count == 0 || Screen.Choices.Any(card => card.IsRight));
            Assert.Equal(MascotMood.Happy, Screen.Mood);
            messages.Add(Screen.Message + Screen.Comment);
            Screen.NextCommand.Execute(null);
        }

        Assert.DoesNotContain(messages, text => text.Contains("Bez odpowiedzi"));
        Assert.Equal(1, closed);
        Assert.False(Exam.IsSheet || Screen.IsExam);
        Assert.Equal((0, 0), (_results.Count, _review.Stars));
        Assert.Empty(_book.Solved);
    }

    // W zestawie kadencja brzmi najwyżej 6 razy, a w kluczu widać ją w całości i można posłuchać samego basu
    [Fact]
    public void Cadence_is_heard_in_the_sheet_and_shown_in_the_key()
    {
        (_sheet.Class, _sheet.IsLimited) = (6, true);
        _sheet.Tasks.Clear();
        _sheet.Tasks.Add(new WorksheetTask { Kind = "WriteCadence", Count = 1 });
        Screen.OpenSheet(_sheet, 5, isKey: false);
        Exam.StartCommand.Execute(null);
        Assert.Equal(("▶  Posłuchaj", 0, false), (Screen.PlayButtonText, Screen.Fragments.Count, Screen.HasSolution));
        var heard = ((BuildExample)Exam.Session!.Current).Assignment.Heard;
        for (var play = 1; play <= 7; play++)
        {
            Assert.Equal(play <= 6, Screen.TogglePlaybackCommand.CanExecute(null));
            if (play <= 6)
            {
                Screen.TogglePlaybackCommand.Execute(null);
                Assert.Equal(heard, Screen.LastScore);
                Screen.StopPlayback();
            }
        }

        Screen.SelectByDigit(1);
        Assert.False(Screen.HasOwnPlayback);

        Screen.OpenSheet(_sheet, 5, isKey: true);
        Assert.True(Screen.IsExamReview && Screen.HasSolution);
        Assert.Equal("Sam bas", Assert.Single(Screen.Fragments).Label);
        Assert.StartsWith("To kadencja", Screen.Comment);
    }

    [Fact]
    public void Key_disappears_when_the_teacher_opens_something_else()
    {
        var closed = 0;
        Exam.KeyClosed += () => closed++;
        Screen.OpenSheet(_sheet, 5, isKey: true);
        Assert.All(Exam.Rows, row => Assert.True(row.CanOpen && row.Points is null && row.Dots.All(dot => dot.Mark is null)));
        Screen.ShowGalleryCommand.Execute(null);
        Assert.False(Exam.IsSheet);
        Assert.True(Exam.IsIntro);
        Assert.Equal(0, closed);
    }

    [Fact]
    public void Pupil_sheet_waits_when_the_pupil_looks_elsewhere()
    {
        Start();
        Choose(isRight: true);
        Screen.ShowGalleryCommand.Execute(null);
        Assert.True(Screen.IsExamOffered && Exam.IsRunning);
        Screen.OpenExamCommand.Execute(null);
        Assert.True(Session.Current.IsAnswered && Screen.IsExamRunning);
        Exam.StopCommand.Execute(null);
        Exam.StopCommand.Execute(null);
        Assert.True(Exam.IsSheet && Exam.IsIntro && Screen.IsExamOffered);
    }

    [Fact]
    public async System.Threading.Tasks.Task Code_can_be_copied()
    {
        string? copied = null;
        var before = TextCopier.Write;
        try
        {
            TextCopier.Write = text =>
            {
                copied = text;
                return System.Threading.Tasks.Task.CompletedTask;
            };
            Start();
            Finish();
            await Exam.CopyCodeCommand.ExecuteAsync(null);
            Assert.Equal((Exam.Code, "Skopiowane!"), (copied, Exam.CopyText));
            TextCopier.Write = _ => throw new InvalidOperationException();
            await Exam.CopyCodeCommand.ExecuteAsync(null);
            Assert.Equal("Przepisz kod", Exam.CopyText);
        }
        finally
        {
            TextCopier.Write = before;
        }
    }
}
