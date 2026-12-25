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
using KsztalcenieSluchu.Tests.Listening;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Views;

/// <summary>Kadencje na dwóch pięcioliniach, z podpisami, przyciskami funkcji i rozwiązaniem obok.</summary>
[DisplayName("24. Zapisywanie kadencji: wygląd")]
public sealed class CadenceWritingViewTests : ScreenTests
{
    public CadenceWritingViewTests()
    {
        Main.SelectExerciseCommand.Execute("Dyktanda");
        Screen.SelectedLevel = Ask.Class(6);
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.WriteCadence).SelectCommand.Execute(null);
    }

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;
    private DictationView Exercise => GetView<DictationView>();
    private SheetCanvas Staff => Find<SheetCanvas>(Exercise, "Staff");
    private ScrollViewer Work => Find<ScrollViewer>(Exercise, "Work");

    public static TheoryData<string> Settings => WriteCadenceExerciseTests.Settings;

    private void Choose(string setting) => Screen.SelectedSetting = Screen.Setting!.Items.Single(item => item.Name == setting);

    [Theory]
    [MemberData(nameof(Settings))]
    public async Task Everything_is_visible_before_and_after_the_answer(string setting)
    {
        Choose(setting);
        await InEveryWindow(async () =>
        {
            var place = GetPlace(Staff);

            // Najszersze są tonacje z trzema znakami przy kluczu i podwyższonym VII stopniem
            foreach (var name in new[] { "fis-moll", "c-moll", "Es-dur", "A-dur", "g-moll" })
            {
                Screen.SelectedTonality = Screen.Tonalities.Single(option => option.Name == name);
                await Settle();
                AssertVisible();
                AnswerWrongly();
                Screen.CheckCommand.Execute(null);
                await Settle();
                Assert.False(Screen.IsFinished);
                Assert.NotEmpty(Screen.Fragments);
                AssertVisible();
                Assert.Equal(place, GetPlace(Staff));

                // Całą kadencję widać obok, więc można ją porównać ze swoim zapisem bez przewijania
                Screen.ShowSolutionCommand.Execute(null);
                await Settle();
                AssertTextsFit(Exercise);
                var solution = Find<Panel>(Exercise, "TaskSolution");
                Assert.True(
                    GetPlace(solution).X >= GetPlace(Staff).X + Staff.Bounds.Width,
                    $"Rozwiązanie {solution.Bounds.Size} jest pod zapisem {Staff.Bounds.Size}, a miejsca jest {Work.Bounds.Width}: {Screen.Assignment!.Tonality}");
                AssertFits(solution, Work, "Rozwiązanie");
                AssertFits(Staff, Work, "Pięciolinia");
                Assert.Equal(0, Work.Offset.Y);
                Screen.NextCommand.Execute(null);
                await Settle();
                Assert.Equal(place, GetPlace(Staff));
            }
        });

        void AssertVisible()
        {
            AssertTextsFit(Exercise);
            AssertFits(Staff, Work, "Pięciolinia");
            AssertFits(Find<WrapPanel>(Exercise, "TaskPalette"), Exercise, "Przyciski");
            foreach (var button in Exercise.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible))
            {
                AssertFits(button, Exercise, $"Przycisk {button.Content}");
            }
        }
    }

    private Point GetPlace(Visual control) => control.TranslatePoint(default, Exercise)!.Value;

    private void AnswerWrongly()
    {
        var task = Screen.Assignment!;
        foreach (var slot in Enumerable.Range(0, task.Slots.Count).Where(slot => task.Slots[slot].Symbol is not null))
        {
            Screen.PlaceNoteCommand.Execute(new SheetPlace(slot, 0));
            Screen.SymbolKeys.First(key => key.Symbol.Text != task.Slots[slot].Symbol).EnterCommand.Execute(null);
        }

        foreach (var (slot, note) in Enumerable.Range(0, task.Slots.Count).SelectMany(slot => Writer.GetNeeded(task, slot).Select(note => (slot, note))))
        {
            Screen.PlaceNoteCommand.Execute(new SheetPlace(slot, note.Number + 1));
        }
    }

    // Polecenia i wyjaśnienia mają różną długość, a pięciolinia stoi zawsze w tym samym miejscu
    [Fact]
    public async Task Longest_texts_do_not_move_the_staff()
    {
        var exercise = new WriteCadenceExercise(new Random(3));
        var texts = new HashSet<(string Message, string Comment)>();
        foreach (var setting in new[] { "same funkcje", "bas", "najwyższy głos", "brakujące akordy" })
        {
            foreach (var classNumber in new[] { 5, 6 })
            {
                foreach (var tonality in exercise.GetTonalities(Ask.Class(classNumber)))
                {
                    foreach (var task in Ask.Tasks(exercise, classNumber, 6, setting, new[] { "zawieszona", "zwodnicza" }, tonality))
                    {
                        texts.Add((task.Text, task.Hint));
                        texts.Add((task.Text, $"Teraz jest dobrze! {task.Explanation}"));
                        texts.UnionWith(Explain(task).Select(comment => (task.Text, comment)));
                    }
                }
            }
        }

        var longest = texts.OrderByDescending(pair => pair.Message.Length + pair.Comment.Length).Take(80).ToList();
        await InEveryWindow(() =>
        {
            var bubble = Exercise.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains("message"));
            foreach (var (message, comment) in longest)
            {
                SetMessage(bubble, message, comment);
                Assert.True(bubble.Bounds.Height <= bubble.MinHeight, $"Dymek ma {bubble.Bounds.Height}, a miejsca jest {bubble.MinHeight}: {message} {comment}");
            }

            return Task.CompletedTask;
        });

        // Po jednym błędzie w każdym miejscu
        static IEnumerable<string> Explain(BuildTask task)
        {
            for (var wrong = 0; wrong < task.Slots.Count; wrong++)
            {
                if (task.Slots[wrong].Symbol is not null)
                {
                    foreach (var symbol in task.Symbols.Where(symbol => symbol.Text != task.Slots[wrong].Symbol))
                    {
                        var signed = Writer.Write(task);
                        signed.Place(wrong, 0);
                        signed.SetSymbol(symbol.Text);
                        yield return task.Explain(signed.Check());
                    }
                }
                else if (task.Slots[wrong].NeededCount > 0)
                {
                    var shift = task.Slots[wrong].Notes.Any(note => note.Number == task.GetSlotRange(wrong).To) ? -1 : 1;
                    foreach (var change in new Func<MusicNote, MusicNote>[]
                    {
                        note => new MusicNote(note.Number + shift),
                        note => note.ChromaticSign == "sharp" ? new MusicNote(note.Number) : new MusicNote(note.Number, "sharp")
                    })
                    {
                        var work = Writer.Write(task, (slot, notes) => slot == wrong ? notes.Select(change).ToList() : notes);
                        yield return task.Explain(work.Check());
                    }
                }
            }
        }
    }

    // Każdą linię i każde pole obu pięciolinii da się kliknąć także w najmniejszym oknie
    [Theory]
    [MemberData(nameof(Settings))]
    public async Task Every_line_and_space_can_be_clicked(string setting)
    {
        const double smallest = 4;
        const int step = 6;
        const int probe = 10;
        Choose(setting);
        await InEveryWindow(async () =>
        {
            await Settle();
            Draw();
            var task = Screen.Assignment!;
            var found = new HashSet<int>();
            for (var x = 0; x < Staff.Bounds.Width; x += step)
            {
                // Co piksel tylko tam, gdzie zaczyna się nowe miejsce na nuty, bo całość trwałaby kilka minut
                if (GetPlaces(x, probe).All(place => found.Contains(place.BarIndex)))
                {
                    continue;
                }

                var places = GetPlaces(x, 1);
                foreach (var column in places.GroupBy(place => place.BarIndex))
                {
                    if (!found.Add(column.Key) || task.Slots[column.Key].Symbol is not null)
                    {
                        continue;
                    }

                    var numbers = column.Select(place => place.NoteNumber).ToList();
                    Assert.Equal(numbers.OrderDescending(), numbers);
                    var (from, to) = task.GetSlotRange(column.Key);
                    Assert.Empty(Enumerable.Range(from, to - from + 1).Except(numbers));
                    Assert.True((double)numbers.Count / numbers.Distinct().Count() >= smallest, $"{numbers.Count} pikseli na {numbers.Distinct().Count()} stopni");
                }

                // Górna pięciolinia jest nad dolną
                Assert.True(!task.IsGrandStaff || places.Select(place => place.BarIndex % 2).Order().SequenceEqual(places.Select(place => place.BarIndex % 2)));
            }

            var editable = Enumerable.Range(0, task.Slots.Count).Where(slot => task.Slots[slot].IsEditable || (task.Slots.Count == 8
                && task.Slots[slot ^ 1].Symbol is not null)).ToList();
            Assert.Equal(editable, found.Order());
        });

        List<SheetPlace> GetPlaces(int x, int every) => Enumerable.Range(0, (int)Staff.Bounds.Height / every)
            .Select(y => Staff.GetPlace(new Point(x, y * every))).OfType<SheetPlace>().ToList();
    }

    // Miejsca na nuty są znane dopiero po narysowaniu, a przeglądarka robi to w swoim czasie
    private void Draw()
    {
        using var picture = new RenderTargetBitmap(PixelSize.FromSize(Staff.Bounds.Size, 1));
        picture.Render(Staff);
    }

    [Theory]
    [MemberData(nameof(Settings))]
    public async Task Scale_does_not_depend_on_the_example(string setting)
    {
        Choose(setting);
        await Show(1024, 700);
        var sizes = new HashSet<Size>();
        for (var number = 0; number < 8; number++)
        {
            sizes.Add(new Size(Math.Round(Staff.Bounds.Width), Math.Round(Staff.Bounds.Height)));
            Screen.ShowSolutionCommand.Execute(null);
            Screen.NextCommand.Execute(null);
            await Settle();
        }

        // Szerokość zależy od liczby znaków przy kluczu
        Assert.Single(sizes.Select(size => size.Height).Distinct());
    }

    // Kreski i klamra łączą pięciolinie, a nuty jednego akordu stoją jedna pod drugą
    [Fact]
    public void Staves_form_one_system()
    {
        const int width = 500;
        const int height = 260;
        const int spacing = 12;
        var task = Ask.Tasks(new WriteCadenceExercise(new Random(3)), 6, 1, "same funkcje", new[] { "wielka" }, Textbook.GetKey("C-dur"))[0];
        var answer = new BuildAnswer(task);
        var sheet = new SheetCanvas { FixedSpacing = spacing, Rows = answer.CreateRows(isEditable: true), PlaceNoteCommand = Screen.PlaceNoteCommand };
        _ = new Drawing(sheet, width, height);
        var places = Enumerable.Range(0, height)
            .Select(y => Enumerable.Range(0, width).Select(x => sheet.GetPlace(new Point(x, y))?.BarIndex).ToList()).ToList();
        var upper = places.First(row => row.Contains(2));
        var lower = places.Last(row => row.Contains(3));
        Assert.Equal(upper.Select(slot => slot / 2), lower.Select(slot => slot / 2));

        // W przerwie między pięcioliniami: klamra, kreska systemu, trzy kreski taktowe i podwójna na końcu
        // Tuż nad dolną pięciolinią, bo wyżej jest jeszcze ogonek klucza wiolinowego
        var drawing = new Drawing(new SheetCanvas { FixedSpacing = spacing, Rows = answer.CreateRows(isEditable: false) }, width, height);
        var bottom = Enumerable.Range(0, height).Last(y => drawing.GetPixels(y).Count() > width / 2);
        var gap = drawing.GetPixels(bottom - (int)(4.6 * spacing)).ToList();
        var lines = gap.Where((column, index) => index == 0 || column > gap[index - 1] + 1).ToList();
        Assert.True(lines.Count == 7, string.Join(", ", gap));
        Assert.True(lines[1] >= lines[0] + 10, $"Klamra zaczyna się w {lines[0]}, a kreska systemu w {lines[1]}");
    }

    [Fact]
    public void Functions_are_drawn_in_the_colour_of_the_answer()
    {
        var task = Ask.Tasks(new WriteCadenceExercise(new Random(3)), 6, 1, "same funkcje", new[] { "wielka" }, Textbook.GetKey("C-dur"))[0];
        var answer = new BuildAnswer(task);
        Assert.Equal(0, Draw().BlueCount);
        Writer.Sign(answer, 3, "S");
        Assert.True(Draw().BlueCount > 20);

        Drawing Draw() => new(new SheetCanvas { FixedSpacing = 12, Rows = answer.CreateRows(isEditable: false) }, 500, 260);
    }

    [Fact]
    public async Task Cadence_can_be_signed_with_the_keyboard()
    {
        await Show(1400, 900);
        for (var number = 1; number <= 5; number++)
        {
            foreach (var symbol in Screen.Assignment!.Slots.Select(slot => slot.Symbol).OfType<string>())
            {
                Press(Key.D1 + Screen.SymbolKeys.ToList().FindIndex(key => key.Symbol.Text == symbol));
            }

            Press(Key.Enter);
            Assert.StartsWith("Brawo!", Screen.Comment);
            Press(Key.Enter);
        }

        Assert.Equal("Przykład 1 z 5", Screen.Details);
    }

    [Fact]
    public async Task Function_buttons_are_shown_only_for_signing()
    {
        await Show(1024, 700);
        Assert.Equal(Screen.SymbolKeys.Select(key => key.Symbol.Text), GetKeys());
        Choose("bas");
        await Settle();
        Assert.Empty(GetKeys());

        IEnumerable<string> GetKeys() => Exercise.GetVisualDescendants().OfType<Button>()
            .Where(button => button.IsEffectivelyVisible && button.DataContext is SymbolKey).Select(button => ((SymbolKey)button.DataContext!).Symbol.Text);
    }
}
