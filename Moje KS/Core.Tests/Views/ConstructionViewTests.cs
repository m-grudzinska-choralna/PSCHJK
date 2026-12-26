using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.Theory;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Views;

/// <summary>Dział „Teoria” na ekranie: menu, pięciolinia, przyciski i klawiatura.</summary>
[DisplayName("7. Zbuduj na pięciolinii: ekran")]
public sealed class ConstructionViewTests : ScreenTests
{
    public ConstructionViewTests() => Main.SelectExerciseCommand.Execute("Teoria");

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;
    private DictationView Exercise => GetView<DictationView>();
    private SheetCanvas Staff => Find<SheetCanvas>(Exercise, "Staff");
    private ScrollViewer Work => Find<ScrollViewer>(Exercise, "Work");

    public static TheoryData<DictationKind> Kinds =>
        new(DictationKindInfo.All.Where(info => info.Mode == DictationMode.Construction).Select(info => info.Kind));

    private void Open(DictationKind kind)
    {
        Screen.SelectedLevel = Ask.Class(6);
        Screen.Kinds.Single(tile => tile.Info.Kind == kind).SelectCommand.Execute(null);
    }

    private Task Open(DictationKind kind, int width, int height)
    {
        Open(kind);
        return Show(width, height);
    }

    /// <summary>Wszystkie tematy, także te dla chętnych, bo od nich zależy długość poleceń i liczba miejsc.</summary>
    private void SelectAllTopics()
    {
        foreach (var topic in Screen.Topics)
        {
            topic.IsSelected = true;
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task Staff_and_buttons_are_visible(DictationKind kind)
    {
        Open(kind);
        SelectAllTopics();
        await InEveryWindow(async () =>
        {
            var place = GetPlace(Staff);
            for (var number = 1; number <= 5; number++)
            {
                AssertVisible();
                Assert.True(Staff.Bounds.Height > 100, $"Pięciolinia ma tylko {Staff.Bounds.Height}");

                // Podpowiedź i wyjaśnienie nie przesuwają pięciolinii
                WriteWrongNotes();
                Screen.CheckCommand.Execute(null);
                await Settle();
                Assert.False(Screen.IsFinished);
                AssertVisible();
                Assert.Equal(place.Y, GetPlace(Staff).Y);

                Screen.ShowSolutionCommand.Execute(null);
                await Settle();
                AssertTextsFit(Exercise);
                AssertFits(Find<Panel>(Exercise, "TaskSolution"), Work, "Rozwiązanie");
                if (kind is DictationKind.Transposition or DictationKind.WriteSequence)
                {
                    // Melodię, zapis i rozwiązanie porównuje się bez przewijania
                    Assert.True(Work.Extent.Height <= Work.Viewport.Height + 1, $"Nie mieści się: {Work.Extent.Height} w {Work.Viewport.Height}, okno {Exercise.Bounds}");
                }

                Screen.NextCommand.Execute(null);
                await Settle();
                Assert.Equal(0, Work.Offset.Y);
                Assert.Equal(place.Y, GetPlace(Staff).Y);
            }
        });

        void AssertVisible()
        {
            AssertTextsFit(Exercise);
            AssertFits(Staff, Work, "Pięciolinia");
            AssertFits(Find<WrapPanel>(Exercise, "TaskPalette"), Exercise, "Przyciski znaków");
            foreach (var button in Exercise.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible))
            {
                AssertFits(button, Exercise, $"Przycisk {button.Content}");
            }
        }
    }

    private Point GetPlace(Visual control) => control.TranslatePoint(default, Exercise)!.Value;

    private void WriteWrongNotes()
    {
        var task = Screen.Assignment!;
        for (var slot = 0; slot < task.Slots.Count; slot++)
        {
            foreach (var note in Writer.GetNeeded(task, slot))
            {
                Screen.PlaceNoteCommand.Execute(new SheetPlace(slot, note.Number + 1));
            }
        }
    }

    // Polecenia, wskazówki i wyjaśnienia mają różną długość, a pięciolinia stoi zawsze w tym samym miejscu
    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task Longest_texts_do_not_move_the_staff(DictationKind kind)
    {
        Open(kind);
        var longest = GetTexts(kind).OrderByDescending(pair => pair.Message.Length + pair.Comment.Length).Take(60).ToList();
        await InEveryWindow(() =>
        {
            var bubble = Exercise.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains("message"));
            SetMessage(bubble, "Dopisz nutę.", string.Empty);
            var place = GetPlace(Staff);
            var highest = (bubble.Bounds.Size, Text: string.Empty);
            foreach (var (message, comment) in longest)
            {
                SetMessage(bubble, message, comment);
                if (bubble.Bounds.Height > highest.Size.Height)
                {
                    highest = (bubble.Bounds.Size, $"„{message}” „{comment}”");
                }
            }

            Assert.True(highest.Size.Height <= bubble.MinHeight, $"Dymek {highest.Size}, a miejsca jest na {bubble.MinHeight}: {highest.Text}");
            Assert.Equal(place.Y, GetPlace(Staff).Y);
            return Task.CompletedTask;
        });
    }

    private static IEnumerable<(string Message, string Comment)> GetTexts(DictationKind kind)
    {
        foreach (var task in BuildTaskTests.CreateAll((BuildExercise)TopicExercise.Create(kind), 6, bass: false))
        {
            yield return (task.Text, task.Hint);
            yield return (task.Text, $"Brawo! {task.Explanation}");
            yield return (task.Text, Explain(task, 1, null));
            yield return (task.Text, Explain(task, 0, "flat"));
        }

        static string Explain(BuildTask task, int shift, string? sign)
        {
            var answer = new BuildAnswer(task);
            Writer.SetKey(answer, task.SolutionKey);
            foreach (var (slot, note) in Enumerable.Range(0, task.Slots.Count).SelectMany(slot => Writer.GetNeeded(task, slot).Select(note => (slot, note))))
            {
                answer.Place(slot, note.Number + shift);
                if (sign is not null)
                {
                    answer.SetSign(sign);
                }
            }

            // Gdy w rozwiązaniu są same bemole, dopisanie ich wszędzie jest dobrą odpowiedzią i nie ma czego wyjaśniać
            var check = answer.Check();
            return check.IsRight ? task.Explanation : task.Explain(check);
        }
    }

    // Skala zależy od okna, a nie od pytania
    [Theory]
    [InlineData(DictationKind.KeyChords)]
    [InlineData(DictationKind.WriteScale)]
    [InlineData(DictationKind.BuildInterval)]
    public async Task Scale_is_the_same_in_every_task(DictationKind kind)
    {
        await Open(kind, 1024, 700);
        var heights = new HashSet<double>();
        for (var number = 0; number < 8; number++)
        {
            heights.Add(Math.Round(Staff.Bounds.Height));
            Screen.ShowSolutionCommand.Execute(null);
            await Settle();
            heights.Add(Math.Round(Staff.Bounds.Height));
            Screen.NextCommand.Execute(null);
            await Settle();
        }

        Assert.Single(heights);
    }

    // Każdą linię i każde pole da się kliknąć także w najmniejszym oknie
    [Theory]
    [MemberData(nameof(Kinds))]
    public async Task Every_line_and_space_can_be_clicked(DictationKind kind)
    {
        const double smallest = 4;
        const int step = 3;
        Open(kind);
        SelectAllTopics();
        await InEveryWindow(async () =>
        {
            for (var number = 0; number < 2; number++)
            {
                await Settle();
                Draw();
                var task = Screen.Assignment!;

                // Melodia do przepisania stoi nad zapisem i nie można w nią klikać
                var middle = Staff.Bounds.Height * (task.Pattern is null ? 1 : 2) / 3;
                var columns = Enumerable.Range(0, (int)Staff.Bounds.Width / step)
                    .Select(index => (X: index * step, Staff.GetPlace(new Point(index * step, middle))?.BarIndex))
                    .Where(item => item.BarIndex is not null)
                    .ToLookup(item => item.BarIndex!.Value, item => item.X);
                Assert.Equal(Enumerable.Range(0, task.Slots.Count).Where(slot => task.Slots[slot].IsEditable), columns.Select(item => item.Key));
                Assert.All(columns, column => Assert.True(column.Count() * step >= 24, $"Miejsce {column.Key} ma szerokość {column.Count() * step}"));
                foreach (var column in new[] { columns.First(), columns.Last() })
                {
                    var x = column.ElementAt(column.Count() / 2);
                    var numbers = Enumerable.Range(0, (int)Staff.Bounds.Height).Select(y => Staff.GetPlace(new Point(x, y))?.NoteNumber).OfType<int>().ToList();
                    Assert.Equal(numbers.OrderDescending(), numbers);
                    Assert.Empty(Enumerable.Range(task.Range.From, task.Range.To - task.Range.From + 1).Except(numbers));

                    // Wysokość jednego stopnia w pikselach
                    Assert.True((double)numbers.Count / numbers.Distinct().Count() >= smallest, $"{numbers.Count} pikseli na {numbers.Distinct().Count()} stopni");
                }

                Screen.ShowSolutionCommand.Execute(null);
                Screen.NextCommand.Execute(null);
            }
        });
    }

    // Miejsca na nuty są znane dopiero po narysowaniu, a przeglądarka robi to w swoim czasie
    private void Draw()
    {
        using var picture = new RenderTargetBitmap(PixelSize.FromSize(Staff.Bounds.Size, 1));
        picture.Render(Staff);
    }

    [Fact]
    public async Task Task_can_be_done_with_the_keyboard()
    {
        await Open(DictationKind.BuildInterval, 1400, 900);
        for (var number = 1; number <= 10; number++)
        {
            var target = Screen.Assignment!.Slots[1].Notes[0];
            var letter = Enum.Parse<Key>(target.BaseLetterName.ToUpperInvariant());
            Press(letter);
            if (Screen.Work!.SelectedNote!.Number != target.Number)
            {
                Press(letter);
            }

            while (Screen.Work.SelectedNote!.ChromaticSign != target.ChromaticSign)
            {
                Press(target.MidiKey > Screen.Work.SelectedNote.MidiKey ? Key.Up : Key.Down, KeyModifiers.Shift);
            }

            Press(Key.Enter);
            Assert.StartsWith("Brawo!", Screen.Comment);
            Press(Key.Enter);
        }

        Assert.Equal("Przykład 1 z 10", Screen.Details);
    }

    [Fact]
    public async Task Keys_change_and_remove_notes()
    {
        // Tu nie ma podanych nut, które mogłyby zająć to miejsce
        await Open(DictationKind.WriteNotes, 1400, 900);
        Screen.PlaceNoteCommand.Execute(new SheetPlace(0, 33));
        Press(Key.Down);
        Assert.NotEqual(33, Screen.Work!.SelectedNote!.Number);
        Press(Key.Up);
        Assert.Equal(33, Screen.Work.SelectedNote!.Number);
        Press(Key.Escape);
        Assert.Null(Screen.Work.SelectedNote);
        Press(Key.Left);
        Assert.Equal(33, Screen.Work.SelectedNote!.Number);
        Press(Key.Back);
        Assert.False(Screen.Work.HasNotes);
    }

    private void Press(Key key, KeyModifiers modifiers) =>
        View.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, KeyModifiers = modifiers });

    [Fact]
    public async Task Menu_opens_the_section()
    {
        await Show(1400, 900);
        Assert.Equal("Teoria", GetHeading());
        Assert.Equal(new[] { "Zbuduj i zapisz", "Rozpoznaj w zapisie", "Wiedza o muzyce" }, GetGroups());
        Assert.Equal(
            new[]
            {
                "Zapisz nuty", "Zapisz gamę", "Zbuduj interwał", "Akordy w tonacji", "Zbuduj trójdźwięk", "Rozwiąż interwał", "Porządek w takcie", "Dokończ melodię",
                "Transpozycja", "Dopisz progresję",
                "Trójdźwięki w zapisie", "Jaka to tonacja?", "Funkcje w zapisie", "Gamy w zapisie", "Progresja w zapisie",
                "Znaki w nutach", "Włoskie określenia", "Koło kwintowe", "Elementy i formy", "Epoki i kompozytorzy"
            }, GetTiles());
        Assert.Equal(new[] { "Teoria" }, GetActiveMenu());
        AssertTextsFit(Exercise);

        Main.SelectExerciseCommand.Execute("Dyktanda");
        await Settle();
        Assert.Equal("Dyktanda", GetHeading());
        Assert.Equal(new[] { "Zapisz, co słyszysz", "Rozpoznaj ze słuchu", "Porównaj i policz", "Śpiewaj i stukaj" }, GetGroups());
        Assert.Equal(36, GetTiles().Count());
        Assert.Equal(new[] { "Dyktanda" }, GetActiveMenu());
        AssertTextsFit(Exercise);

        IEnumerable<string> GetTiles() => Exercise.GetVisualDescendants().OfType<Button>()
            .Where(button => button.IsEffectivelyVisible && button.DataContext is DictationKindTile).Select(button => ((DictationKindTile)button.DataContext!).Info.Title);

        IEnumerable<string?> GetGroups() => Exercise.GetVisualDescendants().OfType<TextBlock>()
            .Where(text => text.IsEffectivelyVisible && text.Classes.Contains("group")).Select(text => text.Text);

        string? GetHeading() => Exercise.GetVisualDescendants().OfType<TextBlock>().First(text => text.IsEffectivelyVisible && text.FontSize == 28).Text;
    }

    private IEnumerable<string?> GetActiveMenu() => View.GetVisualDescendants().OfType<Button>()
        .Where(button => button.Classes.Contains("menu") && button.Classes.Contains("active"))
        .Select(button => button.GetVisualDescendants().OfType<TextBlock>().First().Text);

    // Menu z nowym działem ma się mieścić bez zmniejszania, tak jak dotąd
    [Fact]
    public async Task Menu_fits_in_one_row()
    {
        await Show(1366, 700);
        foreach (var name in new[] { "Rozpoznawanie interwałów", "Teoria" })
        {
            Main.SelectExerciseCommand.Execute(name);
            await Settle();
            var buttons = View.GetVisualDescendants().OfType<Button>().Where(button => button.Classes.Contains("menu") && button.IsEffectivelyVisible)
                .Where(button => button.FindAncestorOfType<Viewbox>() is not null).ToList();
            Assert.Equal(9, buttons.Count);
            Assert.All(buttons, button => AssertFits(button, View, "Przycisk menu"));
            var scale = buttons[0].TransformToVisual(View)!.Value.M11;
            Assert.True(scale > 0.99, $"Menu zmniejszone do {scale:P0}");
        }
    }

    // Klawisze ćwiczenia nie mogą działać w innym dziale
    [Fact]
    public async Task Next_exercise_of_the_section_opens_from_the_gallery()
    {
        await Open(DictationKind.WriteNotes, 1400, 900);
        Main.SelectExerciseCommand.Execute("Dyktanda");
        Assert.True(Screen.IsGallery);
        Main.SelectExerciseCommand.Execute("Teoria");
        Assert.True(Screen.IsGallery);
        Assert.Equal(ExerciseSection.Theory, Screen.Section);
        Main.SelectExerciseCommand.Execute("Rozpoznawanie nut");
        Assert.False(Main.IsLesson);
        Assert.True(Main.AreExerciseOptionsVisible);
    }
}
