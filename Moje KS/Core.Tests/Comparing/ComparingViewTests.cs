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
using KsztalcenieSluchu.Tests.Views;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Comparing;

/// <summary>Nuty na kartach, numery i rozwiązania na ekranie.</summary>
[DisplayName("25. Porównaj z zapisem: ekran")]
public sealed class ComparingViewTests : ScreenTests
{
    public ComparingViewTests() => Main.SelectExerciseCommand.Execute("Dyktanda");

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;
    private DictationView Exercise => GetView<DictationView>();
    private SheetCanvas Sheet => Find<SheetCanvas>(Exercise, "QuestionSheet");
    private ItemsControl Answers => Find<ItemsControl>(Exercise, "Answers");
    private ScrollViewer Work => Find<ScrollViewer>(Exercise, "Work");
    private Control Solution => Find<StackPanel>(Exercise, "Solution");

    /// <summary>Każde ustawienie każdego ćwiczenia, bo od niego zależy długość zapisu.</summary>
    public static TheoryData<DictationKind, string> Cases
    {
        get
        {
            var cases = new TheoryData<DictationKind, string>();
            foreach (var kind in DictationKindInfo.All.Where(info => info.Group == ExerciseGroup.Comparing).Select(info => info.Kind))
            {
                foreach (var item in DictationViewModel.CreateExercise(kind).GetSetting(Ask.Class(6))!.Items)
                {
                    cases.Add(kind, item.Name);
                }
            }

            return cases;
        }
    }

    private void Open(DictationKind kind, string? setting = null, int classNumber = 6)
    {
        Screen.SelectedLevel = Ask.Class(classNumber);
        Screen.Kinds.Single(tile => tile.Info.Kind == kind).SelectCommand.Execute(null);
        if (setting is not null)
        {
            Screen.SelectedSetting = Screen.Setting!.Items.Single(item => item.Name == setting);
        }
    }

    private Point GetPlace(Visual control) => control.TranslatePoint(default, Exercise)!.Value;

    private IReadOnlyList<Button> Cards => Answers.GetVisualDescendants().OfType<Button>().ToList();

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Everything_is_visible_without_scrolling(DictationKind kind, string setting)
    {
        Open(kind, setting);
        await InEveryWindow(async () =>
        {
            for (var number = 1; number <= 4; number++)
            {
                AssertVisible();
                Assert.Equal(kind == DictationKind.TrueOrFalse, Sheet.IsEffectivelyVisible);
                var before = GetPlaces();
                Answer();
                await Settle();

                // Podpisy i numery niczego nie przesuwają
                AssertVisible();
                Assert.Equal(before, GetPlaces());
                Screen.NextCommand.Execute(null);
                await Settle();
                Assert.Equal(0, Work.Offset.Y);
            }
        });

        IReadOnlyList<(Point, Size)> GetPlaces() =>
            Cards.Cast<Control>().Append(Sheet).Where(control => control.IsEffectivelyVisible).Select(control => (GetPlace(control), control.Bounds.Size)).ToList();

        void AssertVisible()
        {
            AssertTextsFit(Exercise);
            AssertFits(Answers, Work, "Karty");
            if (Sheet.IsEffectivelyVisible)
            {
                AssertFits(Sheet, Work, "Pięciolinia");
                Assert.True(Sheet.Bounds.Height > 100, $"Pięciolinia ma tylko {Sheet.Bounds.Height}");
            }

            if (Screen.HasSolution)
            {
                AssertFits(Solution, Work, "Rozwiązanie");
            }

            foreach (var button in Exercise.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible))
            {
                AssertFits(button, Exercise, $"Przycisk {button.Content}");
            }

            foreach (var card in Cards)
            {
                foreach (var notes in card.GetVisualDescendants().OfType<SheetCanvas>().Where(canvas => canvas.IsEffectivelyVisible))
                {
                    AssertFits(notes, card, "Nuty na karcie");
                    Assert.True(notes.Bounds.Height > 80, $"Nuty na karcie mają tylko {notes.Bounds.Height}");
                }
            }
        }
    }

    // Najdłuższe wyjaśnienia mieszczą się w miejscu, które jest na nie zostawione
    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Longest_explanations_do_not_move_the_cards(DictationKind kind, string setting)
    {
        Open(kind, setting);
        var longest = Ask.Questions((EarExercise)DictationViewModel.CreateExercise(kind), 6, 150, setting)
            .OrderByDescending(question => question.Explanation.Length).Take(15).ToList();
        await InEveryWindow(() =>
        {
            var bubble = Exercise.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains("message"));
            SetMessage(bubble, "Posłuchaj.", string.Empty);
            var place = GetPlace(Answers);
            foreach (var question in longest)
            {
                SetMessage(bubble, $"{question.Explanation} Posłuchaj jeszcze raz.", string.Empty);
                Assert.True(GetPlace(Answers) == place, $"Karty przesunęły się o {GetPlace(Answers).Y - place.Y} przez: {question.Explanation}");
            }

            return Task.CompletedTask;
        });
    }

    private void Answer()
    {
        if (!Screen.IsOrder)
        {
            Screen.Choices[0].SelectCommand.Execute(null);
            return;
        }

        foreach (var card in Screen.Choices)
        {
            card.SelectCommand.Execute(null);
        }

        Screen.CheckCommand.Execute(null);
        Screen.ShowSolutionCommand.Execute(null);
    }

    // Trzy karty w rzędzie i jedna pod nimi wyglądałyby na pomyłkę
    [Fact]
    public async Task Four_cards_stand_in_equal_rows()
    {
        Open(DictationKind.WhichNotation, "gamy");
        await InEveryWindow(() =>
        {
            var rows = Cards.GroupBy(card => GetPlace(card).Y).Select(row => row.Count()).ToList();
            Assert.Contains(string.Join(" ", rows), new[] { "4", "2 2" });
            Assert.Single(Cards.Select(card => card.Bounds.Size).Distinct());
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task Number_is_shown_on_the_card()
    {
        Open(DictationKind.SoundOrder);
        await Show(1024, 700);
        Assert.Empty(GetNumbers());
        Press(Key.D3);
        Press(Key.D1);
        await Settle();
        Assert.Equal(new[] { (0, "2"), (2, "1") }, GetNumbers());
        Press(Key.Back);
        await Settle();
        Assert.Equal(new[] { (2, "1") }, GetNumbers());

        IEnumerable<(int, string)> GetNumbers() => Cards
            .SelectMany((card, index) => card.GetVisualDescendants().OfType<Border>()
                .Where(border => border.Classes.Contains("place") && border.IsEffectivelyVisible)
                .Select(border => (index, border.GetVisualDescendants().OfType<TextBlock>().Single().Text!)));
    }

    [Fact]
    public async Task Order_can_be_given_with_the_keyboard()
    {
        Open(DictationKind.SoundOrder);
        await Show(1400, 900);
        var question = Screen.Question!;
        foreach (var answer in question.Order!)
        {
            Press(Key.Enter);
            Assert.False(Screen.IsFinished);
            Press(Key.D1 + question.Answers.ToList().IndexOf(answer));
        }

        Press(Key.Enter);
        Assert.StartsWith("Brawo!", Screen.Message);
        Press(Key.Enter);
        Assert.NotSame(question, Screen.Question);
    }

    [Fact]
    public async Task Menu_opens_the_group()
    {
        await Show(1400, 900);
        var tiles = View.GetVisualDescendants().OfType<Button>()
            .Where(button => button.IsEffectivelyVisible && button.DataContext is DictationKindTile tile && tile.Info.Group == ExerciseGroup.Comparing)
            .Select(button => (Info: ((DictationKindTile)button.DataContext!).Info, Button: button))
            .ToList();
        Assert.Equal(
            new[] { "Prawda czy fałsz?", "Który zapis?", "Jaka kolejność?", "Takie same czy różne?", "Ile razy?" }, tiles.Select(tile => tile.Info.Title));
        Assert.All(tiles, tile => Assert.Equal("od klasy 2", tile.Info.ClassText));
        Click(tiles[1].Button);
        Assert.Equal("Posłuchaj. Które nuty słyszysz?", Screen.Message);
    }
}
