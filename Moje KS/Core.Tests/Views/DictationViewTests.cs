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

/// <summary>Cały ekran programu w dużym oknie i na małym laptopie.</summary>
[DisplayName("Wygląd i klawiatura")]
public sealed class DictationViewTests : ScreenTests
{
    public DictationViewTests()
    {
        Recordings.Load();
        Main.SelectExerciseCommand.Execute("Dyktanda");
    }

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;
    private DictationView Exercise => GetView<DictationView>();

    /// <summary>Każde ćwiczenie słuchu w obu oknach. Drugie to przeglądarka na najmniejszym używanym laptopie.</summary>
    public static TheoryData<DictationKind, int, int> Cases
    {
        get
        {
            var cases = new TheoryData<DictationKind, int, int>();
            foreach (var info in DictationKindInfo.All.Where(info => info.Group == ExerciseGroup.Listening))
            {
                cases.Add(info.Kind, 1400, 900);
                cases.Add(info.Kind, 1280, 593);
            }

            return cases;
        }
    }

    private async Task Show(DictationKind kind, int width, int height)
    {
        Screen.SelectedLevel = Ask.Class(6);
        Screen.Kinds.Single(tile => tile.Info.Kind == kind).SelectCommand.Execute(null);
        await Show(width, height);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Question_and_solution_are_visible_without_scrolling(DictationKind kind, int width, int height)
    {
        // Tyle jest zaznaczonych cech melodii, a każda ma inne karty
        const int questions = 5;
        await Show(kind, width, height);
        var work = Find<ScrollViewer>(Exercise, "Work");
        for (var number = 1; number <= questions; number++)
        {
            Control content = Screen.IsSeries
                ? View.GetVisualDescendants().OfType<EqualWrapPanel>().Single(panel => panel.IsEffectivelyVisible)
                : Find<SheetCanvas>(Exercise, "Melody");
            Assert.True(content.Bounds.Height > 20);
            AssertFits(content, work, "Pytanie");
            AssertTextsFit(Exercise);

            Answer();
            await Settle();
            AssertTextsFit(Exercise);
            if (Screen.HasSolution)
            {
                AssertFits(Find<StackPanel>(Exercise, "Solution"), work, "Rozwiązanie");
            }

            Screen.NextCommand.Execute(null);
            await Settle();
            Assert.Equal(0, work.Offset.Y);
        }
    }

    private void Answer()
    {
        if (Screen.IsSeries)
        {
            Screen.Choices[0].SelectCommand.Execute(null);
        }
        else if (Screen.IsSearch)
        {
            Screen.SelectMelodyNoteCommand.Execute(Screen.Search!.Pairs[0]);
            Screen.SelectMelodyNoteCommand.Execute(Screen.Search.Pairs[0] + 1);
        }
        else
        {
            Screen.ShowSolutionCommand.Execute(null);
        }
    }

    [Fact]
    public async Task Exercise_can_be_done_with_the_keyboard()
    {
        await Show(DictationKind.Scales, 1400, 900);
        var question = Screen.Question!;
        var right = question.Answers.ToList().IndexOf(question.Correct);
        Press(Key.Enter);
        Assert.False(Screen.IsFinished);

        Press(Key.D1 + right);
        Assert.StartsWith("Brawo!", Screen.Message);

        Press(Key.Enter);
        Assert.NotSame(question, Screen.Question);
        Assert.Equal("Przykład 2 z 10 · dobrze: 1 z 1", Screen.Details);
    }

    [Fact]
    public async Task Backspace_removes_an_interval_from_the_chain()
    {
        await Show(DictationKind.IntervalChain, 1400, 900);
        Screen.IntervalKeys[0].Up.EnterCommand.Execute(null);
        Assert.NotNull(Screen.Slots[0].Step);
        Press(Key.Back);
        Assert.Null(Screen.Slots[0].Step);
    }

    // Lista pokazuje tylko tyle napisu, ile się w niej mieści
    [Fact]
    public async Task Options_are_not_cut_off()
    {
        await Show(DictationKind.Intervals, 1400, 900);
        var options = GetView<DictationOptionsView>();
        foreach (var tile in Screen.Kinds)
        {
            Main.SelectExerciseCommand.Execute(tile.Info.Group.Section.Title);
            tile.SelectCommand.Execute(null);
            foreach (var item in Screen.Setting?.Items.Cast<EarSettingItem?>() ?? new EarSettingItem?[] { null })
            {
                Screen.SelectedSetting = item;
                await Settle();
                AssertTextsFit(options);
            }
        }
    }

    [Fact]
    public async Task Menu_opens_the_chosen_exercise()
    {
        await Show(DictationKind.Intervals, 1400, 900);
        Screen.ShowGalleryCommand.Execute(null);
        await Settle();
        var tiles = View.GetVisualDescendants().OfType<Button>()
            .Where(button => button.IsEffectivelyVisible && button.DataContext is DictationKindTile tile && tile.Info.Group == ExerciseGroup.Listening)
            .Select(button => (Tile: (DictationKindTile)button.DataContext!, Button: button))
            .ToList();
        var expected = new Dictionary<string, string>
        {
            ["Interwały"] = "od klasy 1", ["Trójdźwięki"] = "od klasy 1", ["Stopnie gamy"] = "od klasy 1", ["Cechy melodii"] = "od klasy 1",
            ["Jaki to instrument?"] = "od klasy 1", ["Jak to zagrano?"] = "od klasy 1", ["Łańcuszek interwałów"] = "od klasy 2", ["Znajdź interwał"] = "od klasy 2", ["Gamy"] = "od klasy 3",
            ["Funkcje harmoniczne"] = "od klasy 4", ["Początek i koniec"] = "od klasy 4", ["Kadencje"] = "od klasy 5", ["Faktura i forma"] = "od klasy 4", ["Tańce narodowe"] = "od klasy 5", ["Jaka to epoka?"] = "od klasy 5", ["Głosy i zespoły"] = "od klasy 4", ["Instrumenty ludowe"] = "od klasy 5"
        };
        Assert.Equal(expected, tiles.ToDictionary(item => item.Tile.Info.Title, item => item.Tile.Info.ClassText));

        // Kafelki mają stałą wysokość, więc za długi opis wypchnąłby klasę poza brzeg
        Assert.All(View.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible && button.DataContext is DictationKindTile), button =>
            Assert.All(button.GetVisualDescendants().OfType<TextBlock>(), text =>
                Assert.InRange(text.TranslatePoint(new Point(0, text.Bounds.Height), button)!.Value.Y, 0, button.Bounds.Height)));

        tiles.Single(item => item.Tile.Info.Title == "Gamy").Button.Command!.Execute(null);
        Assert.Equal("Jaka to gama?", Screen.Message);
    }
}
