using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.Worksheets;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.ViewModels;

/// <summary>Koło kwintowe przed odpowiedzią i po niej, gdy można klikać tonacje.</summary>
[DisplayName("9. Koło kwintowe: przebieg")]
public sealed class CircleTests
{
    private readonly Student _student = new(6, DictationKind.CircleOfFifths);

    private DictationViewModel Screen => _student.Screen;

    private void Click(string key) => Screen.SelectKeyCommand.Execute(CirclePlace.Of(Textbook.GetKey(key)));

    private IEnumerable<string> GetSignatures() => Screen.Signatures.Select(signature => signature.Name);

    [Fact]
    public void Solved_circle_replaces_the_empty_one()
    {
        for (var number = 1; number <= 10; number++)
        {
            var question = Screen.Question!;
            Assert.True(Screen.IsCircleShown);
            Assert.Same(question.Circle, Screen.Circle);
            Assert.Equal((0, false, false), (Screen.Signatures.Count, Screen.IsCircleHintShown, Screen.SelectKeyCommand.CanExecute(null)));

            _student.Answer(isRight: number % 2 == 0);
            Assert.Same(question.SolvedCircle, Screen.Circle);
            Assert.Equal((true, true, false), (Screen.IsCircleHintShown, Screen.SelectKeyCommand.CanExecute(null), Screen.IsSolutionBelow));

            // Nad każdym zapisem stoi nazwa jego tonacji
            Assert.Equal(question.Solution!.Cast<SheetStaffRow>().Select(row => row.Tonality.Name), GetSignatures());
            Assert.All(Screen.Signatures, signature => Assert.Equal(new[] { false, true }, Assert.IsType<SheetStaffRow>(Assert.Single(signature.Rows)).BassClefs));
            Screen.NextCommand.Execute(null);
        }
    }

    [Fact]
    public void Nothing_happens_before_the_answer()
    {
        var (circle, message) = (Screen.Circle, Screen.Message);
        Click("C-dur");
        Click("a-moll");
        Assert.Same(circle, Screen.Circle);
        Assert.Equal((message, string.Empty, 0), (Screen.Message, Screen.Comment, Screen.Signatures.Count));
    }

    [Fact]
    public void Clicked_key_shows_its_signs()
    {
        _student.Answer(isRight: true);
        var solved = Screen.Circle!;
        Click("A-dur");
        Assert.Equal(CircleExercise.Describe(Textbook.GetKey("A-dur")), Screen.Comment);
        Assert.Equal(new[] { "A-dur" }, GetSignatures());

        // Zaznaczenie dochodzi do rozwiązania i zmienia się przy następnym kliknięciu
        Assert.Equal(solved.Marks.Append(new CircleMark(new CirclePlace(3, true), CircleDiagram.AskedColor)), Screen.Circle!.Marks);
        Click("d-moll");
        Assert.Equal(solved.Marks.Append(new CircleMark(new CirclePlace(11, false), CircleDiagram.AskedColor)), Screen.Circle!.Marks);
        Assert.Equal(new[] { "d-moll" }, GetSignatures());

        Screen.NextCommand.Execute(null);
        Assert.Equal((0, string.Empty), (Screen.Signatures.Count, Screen.Comment));
        Assert.Same(Screen.Question!.Circle, Screen.Circle);
    }

    // Na dole koła w jednym miejscu są dwie tonacje
    [Fact]
    public void Next_click_shows_the_other_key()
    {
        _student.Answer(isRight: true);
        foreach (var name in new[] { "H-dur", "Ces-dur", "H-dur" })
        {
            Click("H-dur");
            Assert.Equal(new[] { name }, GetSignatures());
            Assert.StartsWith($"{name}: ", Screen.Comment);
        }

        // Po wyjściu na inne miejsce zaczyna się znowu od tej, która ma mniej znaków
        Click("C-dur");
        Click("H-dur");
        Assert.Equal(new[] { "H-dur" }, GetSignatures());
    }

    [Fact]
    public void Unknown_keys_cannot_be_clicked()
    {
        var student = new Student(4, DictationKind.CircleOfFifths);
        student.Answer(isRight: true);
        var before = (student.Screen.Circle, student.Screen.Comment);
        student.Screen.SelectKeyCommand.Execute(new CirclePlace(6, true));
        Assert.Equal(before, (student.Screen.Circle, student.Screen.Comment));
        student.Screen.SelectKeyCommand.Execute(new CirclePlace(0, true));
        Assert.Equal("C-dur", Assert.Single(student.Screen.Signatures).Name);
    }

    [Fact]
    public void Circle_disappears_with_the_exercise()
    {
        _student.Answer(isRight: true);
        _student.Open(DictationKind.Epochs);
        Assert.Equal((false, false, 0), (Screen.IsCircleShown, Screen.IsCircleHintShown, Screen.Signatures.Count));
        _student.Answer(isRight: true);
        Assert.Equal((false, false, 0), (Screen.IsCircleShown, Screen.IsCircleHintShown, Screen.Signatures.Count));
    }

    // W zestawie i w teście wybraną kartę można jeszcze zmienić, więc koło nie może zdradzić odpowiedzi
    [Fact]
    public void Sheet_shows_the_solution_only_at_the_end()
    {
        Screen.ShowGalleryCommand.Execute(null);
        Screen.OpenSheet(Sheets.Create(5, (DictationKind.CircleOfFifths, 2), (DictationKind.Epochs, 1)), 5, isKey: false);
        Screen.Exam.StartCommand.Execute(null);
        for (var number = 1; number <= 2; number++)
        {
            var question = ((CardExample)Screen.Exam.Session!.Current).Question;
            _student.Answer(isRight: true);
            Click("C-dur");
            Assert.Same(question.Circle, Screen.Circle);
            Assert.Equal((0, false), (Screen.Signatures.Count, Screen.IsCircleHintShown));
            Screen.NextCommand.Execute(null);
        }

        Assert.False(Screen.IsCircleShown);
    }

    [Fact]
    public void Solutions_of_a_sheet_have_the_whole_circle()
    {
        Screen.ShowGalleryCommand.Execute(null);
        Screen.OpenSheet(Sheets.Create(5, (DictationKind.CircleOfFifths, 2)), 5, isKey: true);
        var question = ((CardExample)Screen.Exam.Session!.Current).Question;
        Assert.Same(question.SolvedCircle, Screen.Circle);
        Assert.NotEmpty(Screen.Signatures);
        Click("G-dur");
        Assert.Equal(new[] { "G-dur" }, GetSignatures());
    }
}
