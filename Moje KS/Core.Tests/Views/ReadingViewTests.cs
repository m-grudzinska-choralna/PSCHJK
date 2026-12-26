using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Views;

/// <summary>Czytanie nut na ekranie: pięciolinia, karty i „Nauka z sową”.</summary>
[DisplayName("8. Trójdźwięki, gamy i tonacje z zapisu: ekran")]
public sealed class ReadingViewTests : ScreenTests
{
    // Bez miejsca na postępy sowa pokazuje dodatkowe ostrzeżenie
    private readonly Storage _storage = new();

    public ReadingViewTests() => Main.SelectExerciseCommand.Execute("Teoria");

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
        _storage.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;
    private DictationView Exercise => GetView<DictationView>();
    private SheetCanvas Sheet => Find<SheetCanvas>(Exercise, "QuestionSheet");
    private ItemsControl Answers => Find<ItemsControl>(Exercise, "Answers");
    private ScrollViewer Work => Find<ScrollViewer>(Exercise, "Work");

    /// <summary>Każde ustawienie każdego ćwiczenia, bo od niego zależy długość zapisu.</summary>
    public static TheoryData<DictationKind, string?> Cases
    {
        get
        {
            var cases = new TheoryData<DictationKind, string?>();
            foreach (var kind in AllKinds)
            {
                var settings = TopicExercise.Create(kind).GetSetting(Ask.Class(6))?.Items.Select(item => (string?)item.Name) ?? new string?[] { null };
                foreach (var setting in settings.Where(item => item != "znakach albo melodii"))
                {
                    cases.Add(kind, setting);
                }
            }

            return cases;
        }
    }

    public static TheoryData<DictationKind> Kinds => new(AllKinds.Where(kind => kind != DictationKind.ReadSequences));

    private static IEnumerable<DictationKind> AllKinds => DictationKindInfo.All.Where(info => info.Group == ExerciseGroup.Reading).Select(info => info.Kind);

    private void Open(DictationKind kind, string? setting = null)
    {
        Screen.SelectedLevel = Ask.Class(6);
        Screen.Kinds.Single(tile => tile.Info.Kind == kind).SelectCommand.Execute(null);
        if (setting is not null)
        {
            Screen.SelectedSetting = Screen.Setting!.Items.Single(item => item.Name == setting);
        }
    }

    private Point GetPlace(Visual control) => control.TranslatePoint(default, Exercise)!.Value;

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Notes_and_cards_are_visible_without_scrolling(DictationKind kind, string? setting)
    {
        // Przy najgęstszych melodiach w najmniejszym oknie odstęp między liniami ma jeszcze około 8 pikseli
        const double smallest = 80;
        Open(kind, setting);
        await InEveryWindow(async () =>
        {
            var (place, size) = (GetPlace(Sheet), Sheet.Bounds.Size);
            for (var number = 1; number <= 6; number++)
            {
                AssertVisible();
                Assert.True(Sheet.Bounds.Height > smallest, $"Pięciolinia ma tylko {Sheet.Bounds.Height}");
                var before = (Place: GetPlace(Sheet), Sheet.Bounds.Size, Cards: GetPlace(Answers));

                Screen.Choices[0].SelectCommand.Execute(null);
                await Settle();

                // Wyjaśnienie niczego nie przesuwa, więc widać, co się zmieniło w nutach
                AssertVisible();
                Assert.Equal(before, (GetPlace(Sheet), Sheet.Bounds.Size, GetPlace(Answers)));

                Screen.NextCommand.Execute(null);
                await Settle();
                Assert.Equal(0, Work.Offset.Y);
                Assert.Equal(place.Y, GetPlace(Sheet).Y);

                // Melodie mają różną długość, a wszystko inne stoi zawsze tak samo
                if (Screen.Rows![0] is SheetSlotsRow)
                {
                    Assert.Equal((place, size), (GetPlace(Sheet), Sheet.Bounds.Size));
                }
            }
        });

        void AssertVisible()
        {
            AssertTextsFit(Exercise);
            AssertFits(Sheet, Work, "Pięciolinia");
            AssertFits(Answers, Work, "Karty");
            foreach (var button in Exercise.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible))
            {
                AssertFits(button, Exercise, $"Przycisk {button.Content}");
            }
        }
    }

    // Gdyby nuty podzieliły się na dwie linie, wypchnęłyby karty z małego okna
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Densest_melodies_fit_in_one_line(bool bass)
    {
        Open(DictationKind.ReadKeys, "melodii");
        var densest = Ask.Questions(new ReadKeysExercise(new Random(7)), 6, 400, "melodii", bass: bass)
            .Select(question => question.Sheet!)
            .OrderByDescending(rows => rows.OfType<SheetBarsRow>().Sum(row => row.Bars.Sum(bar => bar.Notes.Count)))
            .Take(12)
            .ToList();
        await InEveryWindow(() =>
        {
            foreach (var rows in densest)
            {
                Sheet.SetCurrentValue(SheetCanvas.RowsProperty, rows);
                View.UpdateLayout();
                AssertFits(Sheet, Work, "Pięciolinia");
                AssertFits(Answers, Work, "Karty");
            }

            return Task.CompletedTask;
        });
    }

    // Najdłuższe wyjaśnienia mieszczą się w miejscu, które jest na nie zostawione
    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Longest_explanations_do_not_move_the_notes(DictationKind kind, string? setting)
    {
        Open(kind, setting);
        var longest = Ask.Questions((EarExercise)TopicExercise.Create(kind), 6, 150, setting)
            .OrderByDescending(question => question.Text.Length + question.Explanation.Length).Take(25).ToList();
        await InEveryWindow(() =>
        {
            var bubble = Exercise.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains("message"));
            SetMessage(bubble, "Jaki to akord?", string.Empty);
            var place = GetPlace(Sheet);
            foreach (var question in longest)
            {
                SetMessage(bubble, question.Text, $"Brawo! {question.Explanation}");
                Assert.True(GetPlace(Sheet) == place, $"Nuty przesunęły się o {GetPlace(Sheet).Y - place.Y} przez: {question.Text} {question.Explanation}");
            }

            return Task.CompletedTask;
        });
    }

    [Theory]
    [InlineData(DictationKind.ReadChords)]
    [InlineData(DictationKind.ReadKeys)]
    public async Task Reading_can_be_done_with_the_keyboard(DictationKind kind)
    {
        Open(kind);
        await Show(1400, 900);
        var question = Screen.Question!;
        Press(Key.Space);
        Press(Key.Enter);
        Assert.False(Screen.IsFinished);
        Press(Key.D1 + question.Answers.ToList().IndexOf(question.Correct));
        Assert.StartsWith("Brawo!", Screen.Comment);
        Press(Key.Enter);
        Assert.NotSame(question, Screen.Question);
        Assert.False(Screen.IsFinished);
    }

    // ---- Nauka z sową ----

    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task Owl_shows_the_notes_and_the_tiles(DictationKind kind)
    {
        Open(kind);
        var (scroll, sheet, tiles) = (Find<ScrollViewer>(View, "ReviewScroll"), Find<SheetCanvas>(View, "ReviewSheet"), Find<Grid>(View, "ReviewTiles"));
        await InEveryWindow(async () =>
        {
            var toggle = View.GetVisualDescendants().OfType<ToggleButton>().Single(button => button.Classes.Contains("review"));
            Assert.True(toggle.IsEffectivelyVisible);
            toggle.IsChecked = true;
            await Settle();
            Assert.True(Main.IsReviewVisible);
            Assert.False(Exercise.IsEffectivelyVisible);
            await Continue();
            for (var number = 1; number <= 6; number++)
            {
                AssertVisible();
                var before = (sheet.TranslatePoint(default, View), sheet.Bounds.Size);
                Main.Review.Choices[0].SelectCommand.Execute(null);
                await Settle();
                AssertVisible();
                Assert.Equal(before, (sheet.TranslatePoint(default, View), sheet.Bounds.Size));
                Main.Review.NextCommand.Execute(null);
                Main.Review.CloseRewardCommand.Execute(null);
                await Continue();
            }

            toggle.IsChecked = false;
            await Settle();
            Assert.True(Exercise.IsEffectivelyVisible);
            AssertFits(Sheet, Work, "Pięciolinia");
            AssertFits(Answers, Work, "Karty");
        });

        // Po kilku dobrych odpowiedziach z rzędu może się skończyć nauka na dziś
        async Task Continue()
        {
            if (Main.Review.IsFinished)
            {
                Main.Review.ContinueCommand.Execute(null);
            }

            await Settle();
        }

        void AssertVisible()
        {
            Assert.True(sheet.IsEffectivelyVisible && sheet.Bounds.Height > 100, $"Pięciolinia ma {sheet.Bounds.Height}");
            Assert.True(scroll.Extent.Height <= scroll.Viewport.Height + 1, $"Nie mieści się: {scroll.Extent.Height} w {scroll.Viewport.Height}");
            AssertFits(sheet, scroll, "Pięciolinia");
            AssertFits(tiles, scroll, "Kafelki");
            foreach (var text in tiles.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible))
            {
                AssertFits(text, text.FindAncestorOfType<Button>()!, $"„{text.Text}”");
            }
        }
    }

    [Fact]
    public async Task Owl_answers_to_the_same_keys()
    {
        Open(DictationKind.ReadFunctions);
        await Show(1400, 900);
        Main.IsReview = true;
        await Settle();
        var question = Main.Review.Question;
        Press(Key.D1 + Main.Review.Choices.ToList().FindIndex(choice => choice.IsCorrect));
        Assert.True(Main.Review.IsAnswered);
        Assert.False(Screen.IsFinished);
        Press(Key.Enter);
        Assert.False(Main.Review.IsAnswered);
        Assert.NotSame(question, Main.Review.Question);
    }

    // Opcje zmienione podczas nauki działają też po powrocie do serii
    [Fact]
    public async Task Exercise_is_laid_out_again_after_the_owl()
    {
        Open(DictationKind.ReadChords);
        await Show(1024, 700);
        Main.IsReview = true;
        await Settle();
        Screen.SelectedLevel = Ask.Class(1);
        await Settle();
        Main.IsReview = false;
        await Settle();
        Assert.Equal(2, Answers.GetVisualDescendants().OfType<Button>().Count(button => button.IsEffectivelyVisible));
        AssertFits(Answers, Work, "Karty");
        AssertTextsFit(Exercise);
    }
}
