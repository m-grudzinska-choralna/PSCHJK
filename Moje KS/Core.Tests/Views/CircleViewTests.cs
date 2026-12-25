using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Views;

/// <summary>Koło kwintowe obok kart i jego rysunek.</summary>
[DisplayName("9. Koło kwintowe: ekran")]
public sealed class CircleViewTests : ScreenTests
{
    public CircleViewTests()
    {
        Main.SelectExerciseCommand.Execute("Teoria");
        Screen.SelectedLevel = Ask.Class(6);
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.CircleOfFifths).SelectCommand.Execute(null);
    }

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;
    private DictationView Exercise => GetView<DictationView>();
    private CircleCanvas Circle => Find<CircleCanvas>(Exercise, "Circle");
    private ScrollViewer Work => Find<ScrollViewer>(Exercise, "Work");
    private StackPanel Signatures => Find<StackPanel>(Exercise, "Signatures");

    [Fact]
    public async Task Everything_is_visible_before_and_after_the_answer() => await InEveryWindow(async () =>
    {
        await Settle();
        var place = GetPlace();
        for (var number = 1; number <= 12; number++)
        {
            AssertVisible();
            Assert.Equal(0, Signatures.GetVisualDescendants().OfType<SheetCanvas>().Count());
            Screen.Choices[number % Screen.Choices.Count].SelectCommand.Execute(null);
            await Settle();
            AssertVisible();
            AssertSignatures();

            // Tonacje z siedmioma znakami mają najszerszy zapis i najdłuższy opis
            foreach (var key in new[] { "Cis-dur", "Cis-dur", "as-moll", "as-moll" })
            {
                Screen.SelectKeyCommand.Execute(CirclePlace.Of(Textbook.GetKey(key)));
                await Settle();
                AssertVisible();
                AssertSignatures();
            }

            Screen.NextCommand.Execute(null);
            await Settle();
        }

        Rect GetPlace() => new Rect(Circle.Bounds.Size).TransformToAABB(Circle.TransformToVisual(Exercise)!.Value);

        void AssertVisible()
        {
            const double smallest = 275;
            Assert.Equal(place, GetPlace());
            Assert.True(Circle.Bounds.Width >= smallest && Circle.Bounds.Height >= smallest, $"Koło ma tylko {Circle.Bounds.Size}");
            AssertFits(Circle, Exercise, "Koło");
            Assert.True(Work.Bounds.Right <= Circle.Bounds.Left, "Koło zasłania karty");
            AssertTextsFit(Exercise);
            AssertFits(Find<ItemsControl>(Exercise, "Answers"), Work, "Karty");
            foreach (var button in Exercise.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible))
            {
                AssertFits(button, Exercise, $"Przycisk {button.Content}");
            }
        }

        void AssertSignatures()
        {
            const double smallest = 40;
            AssertFits(Signatures, Work, $"Zapis znaków {string.Join(", ", Screen.Signatures.Select(signature => signature.Name))}");
            var sheets = Signatures.GetVisualDescendants().OfType<SheetCanvas>().ToList();
            Assert.Equal(Screen.Signatures.Count, sheets.Count);
            Assert.All(sheets, sheet => Assert.True(sheet.Bounds.Height >= smallest && sheet.Bounds.Width >= smallest, $"Pięciolinia ma {sheet.Bounds.Size}"));
        }
    });

    // Dwie tonacje z siedmioma znakami obok siebie
    [Fact]
    public async Task Widest_signatures_fit() => await InEveryWindow(async () =>
    {
        Screen.Choices[0].SelectCommand.Execute(null);
        foreach (var keys in new[] { ("Cis-dur", "ais-moll"), ("as-moll", "Ces-dur"), ("Fis-dur", "Cis-dur") })
        {
            Screen.SolutionRows = CircleExercise.CreateSignature(Textbook.GetKey(keys.Item1), Textbook.GetKey(keys.Item2));
            await Settle();
            AssertFits(Signatures, Work, $"Zapis znaków {keys}: {string.Join("; ", Signatures.GetVisualDescendants().OfType<SheetCanvas>().Select(sheet => sheet.Bounds.Size))}");
        }

        Screen.NextCommand.Execute(null);
        await Settle();
    });

    [Fact]
    public async Task Longest_descriptions_do_not_move_the_cards()
    {
        var question = Ask.Questions(new CircleExercise(new Random(2)), 6, 200).Select(item => item.Text).MaxBy(text => text.Length)!;
        await InEveryWindow(() =>
        {
            var answers = Find<ItemsControl>(Exercise, "Answers");
            var bubble = Exercise.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains("message"));
            Screen.Details = "Przykład 10 z 10 · dobrze: 10 z 10";
            SetMessage(bubble, question, string.Empty);
            var place = answers.TranslatePoint(default, Exercise);
            foreach (var key in Tonality.All)
            {
                SetMessage(bubble, question, CircleExercise.Describe(key));
                Assert.True(answers.TranslatePoint(default, Exercise) == place, $"Karty przesunęły się przez opis: {key}");
            }

            return Task.CompletedTask;
        });
    }

    // ---- Rysunek ----

    private const int Size = 400;

    private static CircleCanvas Create(CircleDiagram diagram)
    {
        var circle = new CircleCanvas { Diagram = diagram };
        _ = new Drawing(circle, Size, Size);
        return circle;
    }

    private static CircleDiagram Whole => new(Tonality.All, Array.Empty<CircleMark>()) { ShowsSigns = true };

    /// <param name="hour">Godzina na tarczy zegara.</param>
    private static Point GetPoint(double hour, double radius)
    {
        var angle = Math.PI * hour / 6;
        return new Point(Size / 2d + Math.Sin(angle) * radius * Size / 2, Size / 2d - Math.Cos(angle) * radius * Size / 2);
    }

    [Fact]
    public void Every_place_can_be_clicked()
    {
        var circle = Create(Whole);
        for (var hour = 0; hour < 12; hour++)
        {
            foreach (var shift in new[] { -0.4, 0, 0.4 })
            {
                Assert.Equal(new CirclePlace(hour, true), circle.GetPlace(GetPoint(hour + shift, 0.74)));
                Assert.Equal(new CirclePlace(hour, false), circle.GetPlace(GetPoint(hour + shift, 0.46)));
            }

            Assert.Null(circle.GetPlace(GetPoint(hour, 0.2)));
            Assert.Null(circle.GetPlace(GetPoint(hour, 0.95)));
        }

        Assert.Null(circle.GetPlace(new Point(Size / 2d, Size / 2d)));
    }

    [Fact]
    public void Signs_are_drawn_around_the_solved_circle()
    {
        Assert.Equal(0, CountAbove(Whole with { ShowsSigns = false }));
        Assert.True(CountAbove(Whole) > 10);

        // Nic nie wychodzi poza obrazek, także podwójne liczby na dole
        var drawing = new Drawing(new CircleCanvas { Diagram = Whole }, Size, Size);
        Assert.Empty(drawing.GetPixels(Size - 1));
        Assert.All(Enumerable.Range(0, Size), row => Assert.DoesNotContain(drawing.GetPixels(row), column => column is 0 or Size - 1));

        // Pasek nad pierścieniem: ma tam stać tylko liczba znaków C-dur
        static int CountAbove(CircleDiagram diagram)
        {
            var drawing = new Drawing(new CircleCanvas { Diagram = diagram }, Size, Size);
            return Enumerable.Range(0, (int)(0.12 * Size / 2)).Sum(row => drawing.GetPixels(row).Count());
        }
    }

    [Fact]
    public void Names_and_marks_change_the_picture()
    {
        var empty = new CircleDiagram(Array.Empty<Tonality>(), Array.Empty<CircleMark>());
        var pictures = new[]
        {
            empty,
            empty with { Keys = new[] { Textbook.GetKey("G-dur") } },
            empty with { Keys = new[] { Textbook.GetKey("e-moll") } },
            empty with { Marks = new[] { new CircleMark(new CirclePlace(1, true), CircleDiagram.AskedColor) } },
            empty with { Marks = new[] { new CircleMark(new CirclePlace(1, true), CircleDiagram.AskedColor, "?") } },
            empty with { Marks = new[] { new CircleMark(new CirclePlace(1, true), CircleDiagram.RightColor) } }
        }.Select(diagram => new Drawing(new CircleCanvas { Diagram = diagram }, Size, Size).Hash).ToList();
        Assert.Equal(pictures.Count, pictures.Distinct().Count());
    }

    [Theory]
    [InlineData("Fis-dur", "Fis")]
    [InlineData("fis-moll", "fis")]
    [InlineData("C-dur", "C")]
    public void Mode_is_shown_by_the_size_of_the_letter(string key, string name) => Assert.Equal(name, CircleCanvas.GetShortName(Textbook.GetKey(key)));
}
