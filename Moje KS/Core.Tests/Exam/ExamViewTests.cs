using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.Views;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Exam;

/// <summary>Próbny test na ekranie: przycisk nad ćwiczeniami, zasady, arkusz z zegarem i wynik.</summary>
[DisplayName("19. Próbny test CEA: ekran")]
public sealed class ExamViewTests : ScreenTests
{
    public ExamViewTests()
    {
        Recordings.Load();
        Main.SelectExerciseCommand.Execute("Dyktanda");
        Screen.SelectedLevel = Ask.Class(6);
    }

    public override void Dispose()
    {
        Exam.StopCommand.Execute(null);
        Exam.StopCommand.Execute(null);
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;
    private ExamViewModel Exam => Screen.Exam;
    private DictationView Exercise => GetView<DictationView>();
    private ScrollViewer Work => Find<ScrollViewer>(Exercise, "Work");

    private void Start(int number)
    {
        Exam.NextNumber = number;
        Screen.OpenExamCommand.Execute(null);
        Exam.StartCommand.Execute(null);
    }

    private Button FindButton(string text) =>
        View.GetVisualDescendants().OfType<Button>().Single(button => button.IsEffectivelyVisible && button.Content is string content && content == text);

    [Fact]
    public async Task Rules_fit_in_every_window()
    {
        Start(1);
        Exam.Now = () => DateTime.UtcNow.AddHours(1);
        Exam.Tick();
        Exam.RestartCommand.Execute(null);
        await InEveryWindow(async () =>
        {
            Screen.ShowGalleryCommand.Execute(null);
            await Settle();
            var button = Find<Button>(Exercise, "ExamButton");
            AssertFits(button, Exercise, "Przycisk testu");
            Click(button);
            await Settle();
            Assert.False(Find<Control>(Exercise, "Exercise").IsVisible);
            var exam = GetView<ExamView>();
            foreach (var text in new[] { "Zaczynam", "Wróć do ćwiczeń" })
            {
                AssertFits(FindButton(text), exam, text);
            }

            Assert.Contains(exam.GetVisualDescendants().OfType<TextBlock>(), text => text.IsEffectivelyVisible && text.Text == "Ostatni wynik: 0 z 50 punktów (dzisiaj).");
            AssertTextsFit(exam);
            Assert.False(Main.IsExamSheetVisible);
            Assert.True(View.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == "Opcje" && text.IsEffectivelyVisible));
        });
    }

    /// <summary>Każdy przykład zestawu mieści się w oknie razem z arkuszem, a po teście także z rozwiązaniem.</summary>
    [Theory]
    [InlineData(1, 1366, 633)]
    [InlineData(2, 1280, 593)]
    [InlineData(3, 1024, 700)]
    [InlineData(4, 1024, 700)]
    [InlineData(5, 1280, 593)]
    [InlineData(6, 1024, 768)]
    [InlineData(7, 1280, 593)]
    [InlineData(8, 1024, 700)]
    public async Task Every_example_fits(int number, int width, int height)
    {
        await Show(width, height);
        Start(number);
        await Settle();
        Assert.True(Main.IsExamSheetVisible);
        Assert.False(View.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == "Opcje" && text.IsEffectivelyVisible));
        while (Exam.IsRunning)
        {
            var session = Exam.Session!;
            if (session.Current is CardExample { Question.Order: null } && session.ExampleIndex == 0)
            {
                Press(Key.D1);
            }

            await Named($"{Screen.Kind.Kind}, przykład {session.ExampleIndex + 1}", async () =>
            {
                await Settle();
                AssertExample();

                // Ostrzeżenie też się mieści
                var place = (session.TaskIndex, session.ExampleIndex);
                Press(Key.Enter);
                await Settle();
                if (Exam.IsRunning && place == (session.TaskIndex, session.ExampleIndex))
                {
                    AssertExample();
                    Press(Key.Enter);
                }
            });
        }

        await Settle();
        AssertResult();
        Click(FindTaskButton(0));
        while (Exam.IsReviewing)
        {
            await Named($"Rozwiązanie: {Screen.Kind.Kind}, przykład {Exam.Session!.ExampleIndex + 1}", async () =>
            {
                await Settle();
                Assert.True(Main.IsExamSheetVisible);
                AssertExample();
                Press(Key.Enter);
            });
        }

        await Settle();
        AssertResult();
    }

    private Button FindTaskButton(int index) => GetView<ExamView>().GetVisualDescendants().OfType<Button>()
        .First(button => button.DataContext is ExamRow row && row.Index == index && button.Content is "Zobacz");

    private void AssertExample()
    {
        var sheet = GetView<ExamSheetView>();
        Assert.True(sheet.IsEffectivelyVisible);
        AssertTextsFit(sheet);
        var scroll = sheet.FindAncestorOfType<ScrollViewer>()!;
        var tasks = sheet.GetVisualDescendants().OfType<Button>().ToList();
        Assert.Equal(14, tasks.Count);
        AssertFits(tasks[^1], scroll, "Ostatnie zadanie w arkuszu");

        // Po odpowiedzi ekran sam przewija się do rozwiązania. Długie rozwiązanie dyktanda przewija się tak jak w zwykłym ćwiczeniu
        foreach (var name in Screen.HasSolution ? new[] { Screen.IsWriting ? "Staff" : "Solution", "TaskSolution" } : new[] { "Answers", "QuestionSheet", "Staff" })
        {
            if (Find<Control>(Exercise, name) is { IsEffectivelyVisible: true } control)
            {
                AssertFits(control, Work, name);
            }
        }

        foreach (var button in Exercise.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible && button.Classes.Contains("action")))
        {
            AssertFits(button, Exercise, $"Przycisk {button.Content}");
        }

        Assert.False(Main.IsReviewAvailable);
    }

    private void AssertResult()
    {
        var exam = GetView<ExamView>();
        Assert.True(exam.IsEffectivelyVisible);
        AssertTextsFit(exam);
        foreach (var text in new[] { "Poćwicz najsłabsze", "Nowy test", "Wróć do ćwiczeń" })
        {
            AssertFits(FindButton(text), exam, text);
        }

        Assert.Equal(14, exam.GetVisualDescendants().OfType<Button>().Count(button => button.Content is "Zobacz"));
    }

    [Fact]
    public async Task Chosen_card_stands_out_and_the_sheet_shows_answers()
    {
        await Show(1366, 633);
        Start(1);
        await Settle();
        Press(Key.D2);
        await Settle();
        var chosen = Exercise.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("answer") && button.Classes.Contains("selected")).ToList();
        Assert.Equal(1, Assert.IsType<DictationCard>(Assert.Single(chosen).DataContext).Index);
        Assert.DoesNotContain(Exercise.GetVisualDescendants().OfType<Button>(), button => button.Classes.Contains("right") || button.Classes.Contains("mistake"));

        var dots = GetView<ExamSheetView>().GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Ellipse>().ToList();
        Assert.Equal(Exam.Session!.Plan.Tasks.Sum(task => task.Count), dots.Count);
        Assert.True(dots[0].Classes.Contains("answered") && dots[0].Classes.Contains("current"));
        Assert.DoesNotContain(dots.Skip(1), dot => dot.Classes.Contains("answered") || dot.Classes.Contains("current"));
    }

    [Fact]
    public async Task Buttons_of_the_usual_exercise_come_back()
    {
        await Show(1366, 633);
        Start(1);
        await Settle();
        Assert.False(View.GetVisualDescendants().OfType<Button>().Any(button => button.Content is "Inne ćwiczenie" && button.IsEffectivelyVisible));
        Click(FindButton("Przerwij test"));
        await Settle();
        Click(FindButton("Na pewno przerwać?"));
        await Settle();
        Assert.Equal((true, false), (Screen.IsGallery, Main.IsExamSheetVisible));
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.Intervals).SelectCommand.Execute(null);
        await Settle();
        Assert.True(FindButton("Inne ćwiczenie").IsEffectivelyVisible);
        Assert.DoesNotContain(View.GetVisualDescendants().OfType<Button>(), button => button is { IsEffectivelyVisible: true, Content: "Przerwij test" or "Na pewno przerwać?" });
    }

    [Fact]
    public async Task Theory_example_leaves_no_card_for_the_owl()
    {
        await Show(1366, 633);
        Start(1);
        while (Exam.Session!.TaskIndex < 10)
        {
            Exam.MoveNext();
            await Settle();
        }

        // W zwykłych „Tonacjach z nut” jest „Nauka z sową”, a w teście byłaby podpowiedzią
        Assert.True(Screen.IsReading);
        Assert.False(Main.IsReviewAvailable);
    }
}
