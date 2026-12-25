using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.Worksheets;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.ViewModels;

/// <summary>Porządek w takcie: przebieg serii, poprawianie, wyniki i zestawy.</summary>
[DisplayName("11. Porządek w takcie: przebieg")]
public sealed class BarTests
{
    private readonly Student _student = new(4, DictationKind.BarOrder);

    private DictationViewModel Screen => _student.Screen;
    private BarTask Task => Screen.BarAssignment!;

    private void Select(string topic) => _student.Select(topic);

    private IReadOnlyList<StudyAnswer> Recorded => _student.Results.Get(StudyExercise.Get(DictationKind.BarOrder, isRhythmOnly: false));

    private IEnumerable<SheetNote> Written => Screen.Rows!.OfType<SheetBarsRow>().Single().Bars.SelectMany(bar => bar.Notes);

    [Fact]
    public void Exercise_belongs_to_theory()
    {
        var info = Screen.Kind;
        Assert.Equal(("Porządek w takcie", 2, StudyArea.Rhythm, ExerciseGroup.Building), (info.Title, info.FromClass, info.Area, info.Group));
        Assert.Equal((true, true, false, false, true), (Screen.IsBars, Screen.IsTheory, Screen.IsConstruction, Screen.IsWriting, Screen.HasTopics));
        Assert.Equal("Ćwiczę", Screen.TopicsTitle);
        Assert.Equal((true, true, false), (Screen.HasCheckButton, Screen.HasClearButton, Screen.HasRemoveButton));
        Assert.Equal((false, false, false), (Screen.IsClefVisible, Screen.IsSlowerVisible, Screen.IsTonalityVisible));
    }

    [Theory]
    [InlineData("kreski taktowe")]
    [InlineData("belki")]
    [InlineData("brak nuty")]
    [InlineData("brak pauzy")]
    public void Whole_series_can_be_solved(string topic)
    {
        Select(topic);
        for (var number = 1; number <= 10; number++)
        {
            Assert.Equal((Task.Text, Task.Hint), (Screen.Message, Screen.Comment));
            Assert.Equal((false, false, false), (Screen.CheckCommand.CanExecute(null), Screen.NextCommand.CanExecute(null), Screen.TogglePlaybackCommand.CanExecute(null)));
            Assert.Equal(Task.Kind == BarTaskKind.Values, Screen.AreBarValuesVisible);
            _student.Arrange();
            Screen.CheckCommand.Execute(null);
            Assert.Equal((true, MascotMood.Happy, false), (Screen.IsFinished, Screen.Mood, Screen.HasSolution));
            Assert.StartsWith($"Brawo! {Task.Explanation}", Screen.Comment);
            Assert.False(Screen.AreBarValuesVisible);
            Assert.True(Screen.TogglePlaybackCommand.CanExecute(null));
            Assert.Equal((number, Task.Asked), (Recorded.Count, Recorded[^1].Asked));
            Assert.Equal(Recorded[^1].Total, Recorded[^1].Right);
            if (number < 10)
            {
                Screen.NextCommand.Execute(null);
            }
        }

        Assert.EndsWith("Koniec serii: 10 z 10. Gwiazdki: +3.", Screen.Comment);
        Assert.Equal("Nowa seria", Screen.NextButtonText);
    }

    [Fact]
    public void Mistake_is_explained_and_can_be_corrected()
    {
        Select("kreski taktowe");
        var wrong = Task.Gaps.Except(Task.BarEnds).First();
        Screen.ToggleGapCommand.Execute(wrong);
        Assert.True(Screen.CheckCommand.CanExecute(null));
        Screen.CheckCommand.Execute(null);
        Assert.Equal((false, MascotMood.Comforting, Screen.BarWork!.Check().Advice), (Screen.IsFinished, Screen.Mood, Screen.Comment));
        Assert.StartsWith("Takt 1 trwa tyle co ", Screen.Comment);
        Assert.Equal("#D32F2F", Written.Single(note => note.Gap?.Index == wrong).Gap!.Color);
        Assert.Equal((1, 0), (Recorded.Count, Recorded[0].Right));

        // Po zmianie kolory znikają, a wyjaśnienie zostaje
        Screen.ToggleGapCommand.Execute(wrong);
        Assert.Equal((MascotMood.Asking, "#1257A8"), (Screen.Mood, Written.Single(note => note.Gap?.Index == wrong).Gap!.Color));
        Assert.StartsWith("Takt 1 trwa tyle co ", Screen.Comment);
        _student.Arrange();
        Screen.CheckCommand.Execute(null);
        Assert.StartsWith("Teraz jest dobrze!", Screen.Comment);
        Assert.Single(Recorded);
        Assert.Contains("dobrze: 0 z 1", Screen.Details);

        // Skończonego zadania nie da się zmienić
        var before = Screen.Rows;
        Screen.ToggleGapCommand.Execute(wrong);
        Assert.Same(before, Screen.Rows);
    }

    [Fact]
    public void Every_blank_must_be_filled()
    {
        Select("brak nuty");
        Screen.BarValues[0].SelectCommand.Execute(null);
        Screen.CheckCommand.Execute(null);
        Assert.Equal((false, "Wypełnij jeszcze 2 puste miejsca."), (Screen.IsFinished, Screen.Comment));
        Screen.SelectByDigit(1);
        Screen.CheckCommand.Execute(null);
        Assert.Equal("Wypełnij jeszcze 1 puste miejsce.", Screen.Comment);
        Assert.Empty(Recorded);
        Screen.ClearCommand.Execute(null);
        Assert.Equal((3, false, Task.Hint), (Screen.BarWork!.MissingCount, Screen.ClearCommand.CanExecute(null), Screen.Comment));
    }

    [Fact]
    public void Blank_is_chosen_with_mouse_and_arrows()
    {
        Select("brak pauzy");
        Assert.All(Screen.BarValues, option => Assert.True(option.IsRest));
        Screen.SelectNoteCommand.Execute(Task.Blanks[2]);
        Assert.Equal(Task.Blanks[2], Written.Single(note => note.IsActive).Index);
        Screen.MoveSelection(-1);
        Assert.Equal(Task.Blanks[1], Written.Single(note => note.IsActive).Index);
        Screen.SelectNoteCommand.Execute(null);
        Assert.Equal(Task.Blanks[1], Screen.BarWork!.Selected);
        Screen.SelectByDigit(2);
        Assert.Equal(Screen.BarValues[1].Duration, Written.Single(note => note.Index == Task.Blanks[1]).Note.Duration);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Solution_is_shown_under_the_rhythm(bool hasTried)
    {
        Select("belki");
        if (hasTried)
        {
            Screen.ToggleGapCommand.Execute(Task.Gaps[0]);
        }

        Screen.ShowSolutionCommand.Execute(null);
        Assert.Equal((true, true, true, MascotMood.Comforting), (Screen.IsFinished, Screen.HasSolution, Screen.IsSolutionBelow, Screen.Mood));
        Assert.StartsWith(Task.Explanation, Screen.Comment);
        Assert.Equal(hasTried ? 1 : 0, Recorded.Count);
        Screen.NextCommand.Execute(null);
        Assert.Equal((false, false, Task.Hint), (Screen.IsFinished, Screen.HasSolution, Screen.Comment));
    }

    [Fact]
    public void Values_disappear_with_the_exercise()
    {
        Select("brak nuty");
        Assert.True(Screen.AreBarValuesVisible);
        _student.Open(DictationKind.WriteNotes);
        Assert.Equal((false, false, 0), (Screen.IsBars, Screen.AreBarValuesVisible, Screen.BarValues.Count));
        Assert.Null(Screen.BarAssignment);
        _student.Open(DictationKind.BarOrder);
        Select("kreski taktowe");
        Assert.False(Screen.AreBarValuesVisible);
    }

    [Fact]
    public void Topic_without_material_is_skipped()
    {
        var level = Ask.Own(3, own =>
        {
            own.Rhythms.Clear();
            own.Metres = new List<string> { "2/4" };
        });
        var student = new Student(level, DictationKind.BarOrder);
        student.Select("belki");
        Assert.Null(student.Screen.BarAssignment);
        Assert.False(student.Screen.CheckCommand.CanExecute(null));
    }

    // W zestawie nic nie zdradza, co jest dobrze, a punkty są także za część zadania
    [Fact]
    public void Sheet_counts_points_and_shows_solutions_at_the_end()
    {
        Screen.ShowGalleryCommand.Execute(null);
        Screen.OpenSheet(Sheets.Create(5, (DictationKind.BarOrder, 4)), 5, isKey: false);
        Screen.Exam.StartCommand.Execute(null);
        var session = Screen.Exam.Session!;
        for (var number = 0; number < 4; number++)
        {
            var example = Assert.IsType<BarExample>(session.Current);
            Assert.Equal((2, false, false, false), (example.Task.Points, example.IsAnswered, example.IsComplete, Screen.HasCheckButton));
            Assert.Same(example.Assignment, Screen.BarAssignment);
            if (number != 1)
            {
                _student.Arrange();
                Assert.Equal((true, true, true, 2), (example.IsAnswered, example.IsComplete, example.IsRight, example.Points));
                Assert.True(Screen.IsNextReady);
            }

            Assert.DoesNotContain(Written, note => note.Color is "#1F7A3D" or "#D32F2F" || note.Gap is { IsWrong: true });
            Screen.NextCommand.Execute(null);
            if (number == 3)
            {
                // Program ostrzega przed końcem, że jedno zadanie jest puste. Po zmianie odpowiedzi ostrzega jeszcze raz
                Screen.ClearCommand.Execute(null);
                _student.Arrange();
                Screen.NextCommand.Execute(null);
                Assert.True(Screen.IsExamRunning);
                Screen.NextCommand.Execute(null);
            }
        }

        Assert.Equal(6, session.Points);
        Assert.Equal(3, Recorded.Count);
        Screen.Exam.Rows[0].OpenCommand.Execute(null);
        for (var number = 0; number < 4; number++)
        {
            var example = (BarExample)session.Current;
            Assert.Equal((true, number == 1), (Screen.IsFinished, Screen.HasSolution));
            Assert.Equal((number == 1 ? "Bez odpowiedzi. " : "Dobrze! ") + example.Assignment.Explanation, Screen.Comment);
            Screen.NextCommand.Execute(null);
        }
    }

    [Fact]
    public void Example_with_an_empty_place_is_not_complete()
    {
        Select("brak nuty");
        var example = new BarExample(new ExamTask(DictationKind.BarOrder, 1, 2), Task);
        example.Work.SetValue(Task.Values[0]);
        Assert.Equal((true, false), (example.IsAnswered, example.IsComplete));
        foreach (var _ in Task.Blanks.Skip(1))
        {
            example.Work.SetValue(Task.Values[0]);
        }

        Assert.True(example.IsComplete);
    }

    [Fact]
    public void Key_has_only_the_solutions()
    {
        Screen.ShowGalleryCommand.Execute(null);
        var sheet = Sheets.Create(5, (DictationKind.BarOrder, 2));
        Screen.OpenSheet(sheet, 5, isKey: true);
        var example = (BarExample)Screen.Exam.Session!.Current;
        Assert.Equal((true, example.Assignment.Explanation), (Screen.HasSolution, Screen.Comment));
        Assert.DoesNotContain(Written, note => note.Color == "#D32F2F" || note.Gap is { IsWrong: true });
        Assert.Contains(System.Net.WebUtility.HtmlEncode($"{example.Assignment.Text} {example.Assignment.Describe()}."), WorksheetPage.CreatePupilKey(sheet, 5));
        var beam = System.Net.WebUtility.HtmlEncode("wspólna belka");
        Assert.Contains(beam, WorksheetPage.CreateKey(sheet, Array.Empty<string>()));
        Assert.DoesNotContain(beam, WorksheetPage.CreateKey(Sheets.Create(5, (DictationKind.Epochs, 2)), Array.Empty<string>()));
    }
}
