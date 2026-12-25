using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.Views;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Drawing = KsztalcenieSluchu.Tests.Views.Drawing;
using Xunit;

namespace KsztalcenieSluchu.Tests.Knowledge;

/// <summary>Znaki narysowane na pięciolinii, karty z grupy „Wiedza o muzyce” i ich „Nauka z sową”.</summary>
[DisplayName("10. Znaki i określenia: ekran")]
public sealed class KnowledgeViewTests : ScreenTests
{
    private readonly Storage _storage = new();

    public KnowledgeViewTests() => Main.SelectExerciseCommand.Execute("Teoria");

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

    private static IEnumerable<DictationKind> AllKinds => DictationKindInfo.All.Where(info => info.Group == ExerciseGroup.Knowledge).Select(info => info.Kind);

    public static TheoryData<DictationKind> Kinds => new(AllKinds);

    public static TheoryData<DictationKind, string?> Cases
    {
        get
        {
            var cases = new TheoryData<DictationKind, string?>();
            foreach (var kind in AllKinds)
            {
                var settings = TopicExercise.Create(kind).GetSetting(Ask.Class(6))?.Items.Select(item => (string?)item.Name) ?? new string?[] { null };
                foreach (var setting in settings)
                {
                    cases.Add(kind, setting);
                }
            }

            return cases;
        }
    }

    private void Open(DictationKind kind, string? setting = null)
    {
        Screen.SelectedLevel = Ask.Class(6);
        Screen.Kinds.Single(tile => tile.Info.Kind == kind).SelectCommand.Execute(null);
        if (setting is not null)
        {
            Screen.SelectedSetting = Screen.Setting!.Items.Single(item => item.Name == setting);
        }
    }

    // ---- Rysunki ----

    /// <summary>Przykład narysowany z dala od brzegów, żeby było widać, czy nic nie wystaje poza swoje miejsce.</summary>
    private sealed class SignPicture : Control
    {
        public const int Left = 200;
        public const int Top = 60;
        public const int Spacing = 20;

        private readonly SignStaff _staff;

        public SignPicture(string code, string caption = "") => _staff = new SignStaff(new SheetSignRow(code, caption));

        public static double RightEdge => Left + SignStaff.Width * Spacing;

        public static double BottomEdge => Top + SignStaff.Height * Spacing;

        public override void Render(DrawingContext context) => _staff.Draw(context, Left, Top, Spacing, TextElement.GetFontFamily(this));
    }

    public static TheoryData<string> Signs => new(MusicSign.All.Select(sign => sign.Code));

    [Theory]
    [MemberData(nameof(Signs))]
    public void Sign_stays_in_its_place(string code)
    {
        foreach (var caption in new[] { string.Empty, MusicSign.Get(code).Name })
        {
            var picture = new SignPicture(code, caption);
            var drawing = new Drawing(picture, 1000, 400);
            var rows = Enumerable.Range(0, 400).Where(row => drawing.GetPixels(row).Any()).ToList();
            Assert.InRange(rows[0], SignPicture.Top, 400);
            Assert.InRange(rows[^1], 0, SignPicture.BottomEdge);
            var columns = rows.SelectMany(drawing.GetPixels).ToHashSet();
            Assert.InRange(columns.Min(), SignPicture.Left - 2, 1000);
            Assert.InRange(columns.Max(), 0, SignPicture.RightEdge + 2);

            // Znak, o który chodzi, jest niebieski, a reszta przykładu czarna
            Assert.True(drawing.BlueCount > 30, $"Niebieskich punktów: {drawing.BlueCount}");
        }
    }

    [Fact]
    public void Every_sign_looks_different()
    {
        var pictures = MusicSign.All.GroupBy(sign =>
        {
            var drawing = new Drawing(new SignPicture(sign.Code), 1000, 400);
            return string.Join(" ", Enumerable.Range(0, 400).Select(row => drawing.GetPixels(row).Aggregate(17, HashCode.Combine)));
        });
        Assert.All(pictures, group => Assert.True(group.Count() == 1, string.Join(", ", group.Select(sign => sign.Name))));
    }

    // Ten sam przykład widać w „Rozpoznawaniu symboli”
    [Fact]
    public void Symbols_show_the_signs()
    {
        var symbols = SymbolQuestionGenerator.AllSymbols.Where(symbol => symbol.Sign is not null).ToList();
        Assert.All(symbols, symbol => Assert.True(new Drawing(new SymbolCanvas { Symbol = symbol }, 700, 400).Count > 2000, symbol.Name));
    }

    // ---- Seria ----

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Cards_are_visible_without_scrolling(DictationKind kind, string? setting)
    {
        Open(kind, setting);
        await InEveryWindow(async () =>
        {
            for (var number = 1; number <= 8; number++)
            {
                AssertVisible();
                var before = (Sheet.TranslatePoint(default, Exercise), Sheet.Bounds.Size, Answers.TranslatePoint(default, Exercise));
                Screen.Choices[0].SelectCommand.Execute(null);
                await Settle();
                AssertVisible();
                Assert.Equal(before, (Sheet.TranslatePoint(default, Exercise), Sheet.Bounds.Size, Answers.TranslatePoint(default, Exercise)));
                Screen.NextCommand.Execute(null);
                await Settle();
                Assert.Equal(0, Work.Offset.Y);
            }
        });

        void AssertVisible()
        {
            AssertTextsFit(Exercise);
            AssertFits(Answers, Work, "Karty");
            Assert.Equal(Screen.Question!.Sheet is not null, Sheet.IsEffectivelyVisible);
            if (Sheet.IsEffectivelyVisible)
            {
                AssertFits(Sheet, Work, "Pięciolinia");
                Assert.True(Sheet.Bounds.Height > 100, $"Pięciolinia ma tylko {Sheet.Bounds.Height}");
            }

            foreach (var button in Exercise.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible))
            {
                AssertFits(button, Exercise, $"Przycisk {button.Content}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Longest_explanations_do_not_move_the_cards(DictationKind kind, string? setting)
    {
        Open(kind, setting);
        var longest = Ask.Questions((ReadingExercise)TopicExercise.Create(kind), 6, 300, setting)
            .DistinctBy(question => (question.Text, question.Explanation))
            .OrderByDescending(question => question.Text.Length + question.Explanation.Length).Take(60).ToList();
        // Po odpowiedzi obok wiadomości dochodzi wynik i zostaje na nią mniej miejsca, a najdłuższa jest na końcu serii
        await InEveryWindow(() =>
        {
            var bubble = Exercise.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains("message"));
            foreach (var question in longest)
            {
                Screen.Details = "Przykład 1 z 10";
                SetMessage(bubble, question.Text, string.Empty);
                var place = Answers.TranslatePoint(default, Exercise);
                Screen.Details = "Przykład 10 z 10 · dobrze: 10 z 10";
                SetMessage(bubble, question.Text, $"Brawo! {question.Explanation} Koniec serii: 10 z 10. Gwiazdki: +3.");
                Assert.True(Answers.TranslatePoint(default, Exercise) == place, $"Karty przesunęły się przez: {question.Text} {question.Explanation}");
            }

            return Task.CompletedTask;
        });
    }

    // Nie każdy znak i nie każde pojęcie słychać, ale do następnego pytania zawsze da się przejść
    [Theory]
    [MemberData(nameof(Kinds))]
    public void Sound_is_available_when_there_is_one(DictationKind kind)
    {
        Open(kind);
        var heard = new HashSet<bool>();
        for (var number = 0; number < 120 && heard.Count < 2; number++)
        {
            Assert.False(Screen.TogglePlaybackCommand.CanExecute(null));
            var hasSound = Screen.Question!.Score.Count > 0;
            Screen.Choices.Single(card => card.Answer == Screen.Question.Correct).SelectCommand.Execute(null);
            Assert.Equal(hasSound, Screen.TogglePlaybackCommand.CanExecute(null));
            heard.Add(hasSound);
            Assert.True(Screen.NextCommand.CanExecute(null));
            Screen.NextCommand.Execute(null);
        }

        // Gamę słychać po każdym pytaniu o tonację
        Assert.Equal(kind == DictationKind.CircleOfFifths ? 1 : 2, heard.Count);
    }

    // ---- Nauka z sową ----

    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task Owl_shows_the_sign_or_the_word(DictationKind kind)
    {
        Open(kind);
        Main.IsReview = true;
        var (scroll, sheet, tiles) = (Find<ScrollViewer>(View, "ReviewScroll"), Find<SheetCanvas>(View, "ReviewSheet"), Find<Grid>(View, "ReviewTiles"));
        var word = Find<TextBlock>(View, "ReviewWord");
        var exercise = (ReadingExercise)TopicExercise.Create(kind);
        var all = exercise.CreateCards(Ask.CreateRequest(exercise, 6, setting: null, topics: null, tonality: null, bass: false));
        var cards = all.OrderByDescending(card => card.CreateChoices(4, NoteNameMode.Full, new Random(1)).Max(choice => choice.Title.Length)).Take(12)
            .Concat(all.Where(card => card.Answer(NoteNameMode.Full).Sheet is not null).Take(3)).ToList();
        await InEveryWindow(async () =>
        {
            foreach (var card in cards)
            {
                // Najdłuższe podpisy kafelków, a nie to, co się akurat wylosuje
                Main.Review.Reset(exercise.Review, new[] { card });
                await Settle();
                AssertVisible();
                Main.Review.Choices.First(choice => !choice.IsCorrect).SelectCommand.Execute(null);
                await Settle();
                AssertVisible();
            }
        });

        void AssertVisible()
        {
            Assert.Equal(sheet.IsEffectivelyVisible, string.IsNullOrEmpty(word.Text));
            Assert.Equal(Main.Review.Word ?? string.Empty, word.Text ?? string.Empty);
            Assert.True(scroll.Extent.Height <= scroll.Viewport.Height + 1, $"Nie mieści się: {scroll.Extent.Height} w {scroll.Viewport.Height}");
            Control content = sheet.IsEffectivelyVisible ? sheet : word;
            AssertFits(content, Find<Panel>(View, "ReviewArea"), $"Pytanie {word.Text}");

            // Źle wyśrodkowane słowo wychodzi poza swoje miejsce i znika
            Assert.All(word.TextLayout.TextLines, line => Assert.InRange(line.Start + line.Width, 0, word.Bounds.Width + 1));
            Assert.True(content == sheet || word.Bounds.Width > 100);
            AssertFits(tiles, scroll, "Kafelki");
            foreach (var text in tiles.GetVisualDescendants().OfType<TextBlock>().Where(text => text.IsEffectivelyVisible && text.Text?.Length > 0))
            {
                AssertFits(text, text.FindAncestorOfType<Button>()!, $"„{text.Text}”");

                // Napis zmniejszony do kafelka ma być jeszcze czytelny
                var height = text.Bounds.Height * text.TransformToVisual(View)!.Value.M22;
                Assert.True(height > 14, $"„{text.Text}” ma tylko {height}");
            }

            var pictures = tiles.GetVisualDescendants().OfType<SheetCanvas>().Where(picture => picture.IsEffectivelyVisible).ToList();
            Assert.Equal(Main.Review.Choices.Count(choice => choice.Answer.Sheet is not null), pictures.Count);
            foreach (var picture in pictures)
            {
                AssertFits(picture, picture.FindAncestorOfType<Button>()!, "Rysunek na kafelku");
            }
        }
    }

    // ---- Rozpoznawanie symboli ----

    [Fact]
    public async Task Signs_can_be_added_to_the_symbols()
    {
        Main.SelectExerciseCommand.Execute("Rozpoznawanie symboli");
        await InEveryWindow(() =>
        {
            var boxes = Find<ItemsControl>(View, "SignGroups").GetVisualDescendants().OfType<CheckBox>().ToList();
            Assert.Equal(SignGroup.All.Select(group => group.Title), boxes.Select(box => (string)box.Content!));
            Assert.All(boxes, box => Assert.True(box.IsEffectivelyVisible));
            Assert.All(boxes, box => Assert.False(box.IsChecked));
            return Task.CompletedTask;
        });

        Find<ItemsControl>(View, "SignGroups").GetVisualDescendants().OfType<CheckBox>().Single(box => (string)box.Content! == "dynamika").IsChecked = true;
        var names = new HashSet<string>();
        for (var number = 0; number < 200; number++)
        {
            names.Add(Main.CurrentSymbol!.Name);
            Main.GoNextCommand.Execute(null);
        }

        Assert.Superset(MusicSign.All.Where(sign => sign.Group == SignGroup.Dynamics).Select(sign => sign.Name).ToHashSet(), names);
        Assert.DoesNotContain("fermata", names);

        // Sowa pyta o te same symbole
        Main.IsReview = true;
        await Settle();
        Assert.Contains(Main.Review.Choices, choice => choice.Answer.Title.Length > 0);
    }
}
