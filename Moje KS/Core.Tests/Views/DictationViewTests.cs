using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Views;

/// <summary>Cały ekran programu w dużym oknie i na małym laptopie.</summary>
[DisplayName("Wygląd i klawiatura")]
public sealed class DictationViewTests : IDisposable
{
    private readonly MainViewModel _main = new() { IsSoundEnabled = false };
    private readonly MainView _view;

    public DictationViewTests()
    {
        Recordings.Load();
        _main.SelectExerciseCommand.Execute("Dyktanda");
        _view = new MainView { DataContext = _main };
    }

    public void Dispose()
    {
        Screen.ShowGallery();
        TestApp.Results.Stage.Child = null;
    }

    private DictationViewModel Screen => _main.Dictation;

    /// <summary>Każde ćwiczenie słuchu w obu oknach. Drugie to przeglądarka na najmniejszym używanym laptopie.</summary>
    public static TheoryData<DictationKind, int, int> Cases
    {
        get
        {
            var cases = new TheoryData<DictationKind, int, int>();
            foreach (var info in DictationKindInfo.All.Where(info => info.IsRecognition))
            {
                cases.Add(info.Kind, 1400, 900);
                cases.Add(info.Kind, 1280, 593);
            }

            return cases;
        }
    }

    private async Task Show(DictationKind kind, int width, int height)
    {
        (_view.Width, _view.Height) = (width, height);
        TestApp.Results.Stage.Child = _view;
        Screen.SelectedLevel = Ask.Class(6);
        Screen.RecognitionKinds.Single(tile => tile.Info.Kind == kind).SelectCommand.Execute(null);
        await Settle();

        // Okienko powitalne zasłaniałoby podgląd
        _view.GetVisualDescendants().OfType<Button>().Single(button => button.Content is "OK").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Settle();
    }

    /// <summary>Czeka, aż ekran się ułoży. Do rozwiązania przewija się dopiero potem, dlatego są dwa przebiegi.</summary>
    private async Task Settle()
    {
        for (var pass = 0; pass < 2; pass++)
        {
            _view.UpdateLayout();
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
        }
    }

    private T Find<T>(string name) where T : Control =>
        _view.GetVisualDescendants().OfType<DictationView>().Single().FindControl<T>(name)!;

    /// <summary>Miejsce kontrolki w widocznej części ćwiczenia.</summary>
    private Rect GetPlace(Control control, Control parent) => new Rect(control.Bounds.Size).TransformToAABB(control.TransformToVisual(parent)!.Value);

    private void AssertFits(Control control, Control parent, string name)
    {
        const double tolerance = 1;
        var place = GetPlace(control, parent);
        Assert.True(
            new Rect(parent.Bounds.Size).Inflate(tolerance).Contains(place), $"{name} wystaje poza widoczną część: {place} w {parent.Bounds.Size}");
    }

    /// <summary>Napisy mieszczą się w swoich przyciskach i nie są ucięte.</summary>
    private void AssertTextsFit()
    {
        var texts = _view.GetVisualDescendants().OfType<DictationView>().Single().GetVisualDescendants().OfType<TextBlock>()
            .Where(text => text.IsEffectivelyVisible && !string.IsNullOrEmpty(text.Text));
        foreach (var text in texts)
        {
            Assert.True(text.TextLayout.Width <= text.Bounds.Width + 1, $"Ucięty napis „{text.Text}”");
            if (text.FindAncestorOfType<Button>() is { } button)
            {
                AssertFits(text, button, $"„{text.Text}”");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Question_and_solution_are_visible_without_scrolling(DictationKind kind, int width, int height)
    {
        // Tyle jest zaznaczonych cech melodii, a każda ma inne karty
        const int questions = 5;
        await Show(kind, width, height);
        var work = Find<ScrollViewer>("Work");
        for (var number = 1; number <= questions; number++)
        {
            Control content = Screen.IsSeries
                ? _view.GetVisualDescendants().OfType<EqualWrapPanel>().Single(panel => panel.IsEffectivelyVisible)
                : Find<SheetCanvas>("Melody");
            Assert.True(content.Bounds.Height > 20);
            AssertFits(content, work, "Pytanie");
            AssertTextsFit();

            Answer();
            await Settle();
            AssertTextsFit();
            if (Screen.HasSolution)
            {
                AssertFits(Find<StackPanel>("Solution"), work, "Rozwiązanie");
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

    private void Press(Key key) => _view.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key });

    [Fact]
    public async Task Menu_opens_the_chosen_exercise()
    {
        await Show(DictationKind.Intervals, 1400, 900);
        Screen.ShowGallery();
        await Settle();
        var tiles = _view.GetVisualDescendants().OfType<Button>()
            .Where(button => button.IsEffectivelyVisible && button.DataContext is DictationKindTile { Info.IsRecognition: true })
            .Select(button => (Tile: (DictationKindTile)button.DataContext!, Button: button))
            .ToList();
        var expected = new Dictionary<string, string>
        {
            ["Interwały"] = "od klasy 1", ["Trójdźwięki"] = "od klasy 1", ["Stopnie gamy"] = "od klasy 1", ["Cechy melodii"] = "od klasy 1",
            ["Jaki to instrument?"] = "od klasy 1", ["Łańcuszek interwałów"] = "od klasy 2", ["Znajdź interwał"] = "od klasy 2", ["Gamy"] = "od klasy 3",
            ["Funkcje harmoniczne"] = "od klasy 4", ["Początek i koniec"] = "od klasy 4", ["Kadencje"] = "od klasy 5"
        };
        Assert.Equal(expected, tiles.ToDictionary(item => item.Tile.Info.Title, item => item.Tile.Info.ClassText));

        tiles.Single(item => item.Tile.Info.Title == "Gamy").Button.Command!.Execute(null);
        Assert.Equal("Jaka to gama?", Screen.Message);
    }
}
