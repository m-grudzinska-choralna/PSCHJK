using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Views;

/// <summary>Ekran „Co już umiem” na wierzchu programu.</summary>
[DisplayName("20. Co już umiem: ekran")]
public sealed class ResultsViewTests : ScreenTests
{
    // Tworzy się przed programem, który od razu wczytuje wyniki
    private readonly Storage _storage = CreateStorage();

    private ResultsView Panel => GetView<ResultsView>();
    private IEnumerable<ResultRow> Rows => Main.Results.Areas.SelectMany(area => area.Rows);

    public override void Dispose()
    {
        base.Dispose();
        _storage.Dispose();
    }

    /// <summary>Wyniki ze wszystkich ćwiczeń, z najdłuższymi podpowiedziami.</summary>
    private static Storage CreateStorage()
    {
        var storage = new Storage();
        var results = new StudyResults();
        foreach (var exercise in StudyExercise.All)
        {
            results.Add(exercise, Enumerable.Range(0, 35)
                .Select(number => StudyAnswer.Create("septyma zmniejszona w górę", number % 3 == 0 ? "synkopa: szesnastka, ósemka, szesnastka" : null)).ToArray());
        }

        return storage;
    }

    private async Task Open(int width, int height)
    {
        Main.Study.SelectedLevel = Ask.Class(6);
        await Show(width, height);
        Click(GetHeaderButton());
        await Settle();
    }

    private Button GetHeaderButton() => View.GetVisualDescendants().OfType<Button>().Single(button => button.Command == Main.Results.OpenCommand);

    [Theory]
    [InlineData(1400, 900, 2)]
    [InlineData(1280, 593, 2)]
    [InlineData(1024, 700, 2)]
    [InlineData(800, 600, 1)]
    public async Task All_results_can_be_reached(int width, int height, int columns)
    {
        await Open(width, height);
        AssertFits(Find<Border>(Panel, "Card"), View, "Karta wyników");
        AssertTextsFit(Panel);
        Assert.Equal(StudyExercise.All.Count, Rows.Count());

        // Przyciski pod listą widać od razu, a listę przewija się od początku
        foreach (var text in new[] { "Zapisz w pliku", "Wczytaj z pliku", "Zamknij" })
        {
            AssertFits(GetButton(text), View, text);
        }

        var scroll = Find<ScrollViewer>(Panel, "Scroll");
        Assert.Equal(0, scroll.Offset.Y);
        var content = (Control)scroll.Content!;
        var buttons = content.GetVisualDescendants().OfType<Button>().ToList();
        Assert.Equal(Rows.Count(), buttons.Count);
        Assert.All(buttons, button => AssertFits(button, content, ((ResultRow)button.DataContext!).Title));

        var bars = content.GetVisualDescendants().OfType<ResultBar>().Where(bar => bar.IsEffectivelyVisible).ToList();
        Assert.Equal(Rows.Count() + Main.Results.Areas.Count, bars.Count);
        Assert.All(bars, bar => Assert.True(bar.Bounds is { Width: > 60, Height: > 5 }, bar.Bounds.ToString()));

        // Karty działów nie zachodzą na siebie i stoją w równych kolumnach
        var panel = content.GetVisualDescendants().OfType<ColumnsPanel>().Single();
        var cards = panel.Children.Select(child => child.Bounds).ToList();
        Assert.Equal(columns, cards.Select(card => Math.Round(card.X)).Distinct().Count());
        Assert.Single(cards.Select(card => Math.Round(card.Width)).Distinct());
        Assert.DoesNotContain(cards.SelectMany((card, index) => cards.Skip(index + 1).Select(other => card.Intersects(other))), isOver => isOver);
    }

    [Theory]
    [InlineData(1400, 900)]
    [InlineData(1024, 700)]
    public async Task Header_button_does_not_cover_the_menu(int width, int height)
    {
        await Show(width, height);
        var button = GetHeaderButton();
        AssertFits(button, View, "Przycisk „Co już umiem”");
        var bottom = button.TranslatePoint(new Point(0, button.Bounds.Height), View)!.Value.Y;
        var menu = View.GetVisualDescendants().OfType<Button>().Single(item => item.Command == Main.SelectExerciseCommand && item.CommandParameter is "Dyktanda");
        Assert.True(menu.TranslatePoint(default, View)!.Value.Y >= bottom, "Przycisk zachodzi na menu");
    }

    [Fact]
    public async Task Keys_do_not_reach_the_exercise()
    {
        Main.SelectExerciseCommand.Execute("Rozpoznawanie nut");
        await Open(1400, 900);
        Assert.True(Main.Results.IsOpen);
        Assert.True(Find<Border>(Panel, "Card").IsFocused);
        var question = Main.CurrentQuestion;
        Press(Key.Right, Find<Border>(Panel, "Card"));
        Press(Key.Space, Find<Border>(Panel, "Card"));
        Assert.Same(question, Main.CurrentQuestion);

        Press(Key.Escape, Find<Border>(Panel, "Card"));
        await Settle();
        Assert.False(Main.Results.IsOpen);
        Press(Key.Right);
        Assert.NotSame(question, Main.CurrentQuestion);
    }

    [Fact]
    public async Task Loading_a_file_asks_first()
    {
        using var files = new Files { Chosen = ResultsFile.Create(new StudyResults(), new ReviewProgress { Stars = 1234 }) };
        await Open(1024, 700);
        Click(GetButton("Wczytaj z pliku"));
        await Settle();
        Assert.Equal(new[] { "Zastąp", "Zostaw bez zmian" }, GetFooter());
        AssertTextsFit(Panel);
        Click(GetButton("Zastąp"));
        await Settle();
        Assert.Equal(new[] { "Zapisz w pliku", "Wczytaj z pliku", "Zamknij" }, GetFooter());
        Assert.DoesNotContain(Rows, row => row.HasResult);
        AssertTextsFit(Panel);

        IEnumerable<string> GetFooter() => Panel.GetVisualDescendants().OfType<Button>()
            .Where(button => button.IsEffectivelyVisible && button.Content is string and not "Ćwicz").Select(button => (string)button.Content!);
    }

    [Fact]
    public async Task Practise_opens_the_exercise()
    {
        await Show(1400, 900);
        Main.Study.SelectedLevel = Ask.Class(6);
        foreach (var exercise in StudyExercise.All)
        {
            await Named(exercise.Code, () => CheckPractise(exercise));
        }
    }

    private async Task CheckPractise(StudyExercise exercise)
    {
        Click(GetHeaderButton());
        await Settle();
        Click(Panel.GetVisualDescendants().OfType<Button>().Single(button => button.DataContext is ResultRow row && row.Exercise == exercise));
        await Settle();
        Assert.False(Main.HasDialog);
        Assert.Equal((exercise.Kind ?? exercise.ReviewSource) is not null, Main.IsLesson);
        Assert.Equal(exercise.Review is not null, Main.IsReviewVisible);
        if ((exercise.Kind ?? exercise.ReviewSource) is { } kind)
        {
            Assert.Equal((kind, false), (Main.Dictation.Kind, Main.Dictation.IsGallery));
            Assert.Equal(kind.Group.Section.Title, Main.SelectedExercise);
            Assert.Equal(kind.Group.Section, Main.Dictation.Section);
            Assert.True(!kind.IsMelodyOrRhythm || Main.Dictation.IsRhythmOnly == exercise.IsRhythmOnly);
            Assert.NotEqual(DictationViewModel.NoMaterial, Main.Dictation.Message);
        }
        else
        {
            Assert.Equal($"Rozpoznawanie {exercise.Review switch { ReviewKind.Notes => "nut", ReviewKind.Keys => "klawiszy", ReviewKind.Symbols => "symboli", _ => "interwałów" }}", Main.SelectedExercise);
        }

        Assert.True(exercise.Review is null || Main.Review.Choices.Count > 0);
    }

    private Button GetButton(string text) =>
        Panel.GetVisualDescendants().OfType<Button>().Single(button => button.IsEffectivelyVisible && button.Content is string content && content == text);
}
