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

/// <summary>Porządek w takcie: ekran, miejsca do klikania i rysunek.</summary>
[DisplayName("11. Porządek w takcie: ekran")]
public sealed class BarViewTests : ScreenTests
{
    public BarViewTests()
    {
        Main.SelectExerciseCommand.Execute("Teoria");
        Screen.SelectedLevel = Ask.Class(6);
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.BarOrder).SelectCommand.Execute(null);
    }

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;
    private DictationView Exercise => GetView<DictationView>();
    private SheetCanvas Sheet => Find<SheetCanvas>(Exercise, "Bars");
    private ScrollViewer Work => Find<ScrollViewer>(Exercise, "Work");

    private void Select(string title)
    {
        foreach (var isSelected in new[] { true, false })
        {
            foreach (var topic in Screen.Topics.Where(topic => topic.Topic.Title == title == isSelected))
            {
                topic.IsSelected = isSelected;
            }
        }
    }

    [Theory]
    [InlineData("kreski taktowe")]
    [InlineData("belki")]
    [InlineData("brak nuty")]
    [InlineData("brak pauzy")]
    public async Task Everything_is_visible_before_and_after_the_answer(string topic)
    {
        Select(topic);
        await InEveryWindow(async () =>
        {
            for (var number = 1; number <= 6; number++)
            {
                await Settle();
                AssertVisible();
                AssertFits(Sheet, Work, "Rytm");
                Screen.ShowSolutionCommand.Execute(null);
                await Settle();
                AssertVisible();

                // Rozwiązanie jest ważniejsze niż zapis ucznia, więc w małym oknie to ono jest na wierzchu
                AssertFits(Find<StackPanel>(Exercise, "Solution"), Work, "Rozwiązanie");
                Screen.NextCommand.Execute(null);
            }
        });

        void AssertVisible()
        {
            AssertTextsFit(Exercise);
            Assert.True(Sheet.Bounds.Height >= 60, $"Rytm ma wysokość {Sheet.Bounds.Height}");
            foreach (var button in Exercise.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible))
            {
                AssertFits(button, Exercise, $"Przycisk {button.Content}");
            }
        }
    }

    // Triole mają cyfrę nad belką, więc dwie linie z nimi są najwyższe
    [Fact]
    public async Task Longest_rhythm_fits_with_the_values()
    {
        Select("brak nuty");
        var bar = RhythmicValue.Parse("8t 8t 8t 8t 8t 8t 8t 8t 8t 8t 8t 8t").Select(value => DictationNote.Create(DictationNote.MiddleTreble, "none", value)).ToList();
        var task = new BarTask(BarTaskKind.Values, Metre.All.Single(metre => metre.ToString() == "4/4"), new[] { bar, bar, bar }, "", "", "") { Asked = "" };
        await InEveryWindow(async () =>
        {
            await Settle();
            Sheet.SetCurrentValue(SheetCanvas.RowsProperty, new BarAnswer(task).CreateRows(isEditable: true, isMarked: false));
            await Settle();
            Assert.True(Screen.AreBarValuesVisible);
            AssertFits(Sheet, Work, "Rytm");
        });
    }

    // Uczeń klika palcem, więc miejsce nie może być węższe niż kilkanaście punktów
    [Theory]
    [InlineData("kreski taktowe")]
    [InlineData("belki")]
    public async Task Every_gap_can_be_clicked(string topic)
    {
        Select(topic);
        await InEveryWindow(async () =>
        {
            for (var number = 1; number <= 4; number++)
            {
                await Settle();
                Assert.Equal(Screen.BarAssignment!.Gaps, GetWidths().Keys.Order());
                Assert.All(GetWidths().Values, width => Assert.True(width >= 16, $"Miejsce ma szerokość {width}"));

                // Kliknięcie niczego nie przesuwa na tyle, żeby w tym samym miejscu było już co innego
                Screen.ToggleGapCommand.Execute(Screen.BarAssignment.Gaps[0]);
                await Settle();
                Assert.Equal(Screen.BarAssignment.Gaps, GetWidths().Keys.Order());
                Screen.ShowSolutionCommand.Execute(null);
                await Settle();
                Assert.Empty(GetWidths());
                Screen.NextCommand.Execute(null);
            }
        });
    }

    private Dictionary<int, int> GetWidths()
    {
        // Miejsca nie zachodzą na siebie, więc każde kliknięcie trafia w to, które widać
        Assert.All(Sheet.GapAreas, gap => Assert.All(
            new[] { gap.Area.Center, gap.Area.TopLeft + new Vector(1, 1), gap.Area.BottomRight - new Vector(1, 1) },
            point => Assert.Equal(gap.Index, Sheet.FindGap(point))));
        return Sheet.GapAreas.ToDictionary(gap => gap.Index, gap => (int)gap.Area.Width);
    }

    // ---- Rysunek ----

    private const int Width = 700;
    private const int Height = 120;

    private static string Draw(BarAnswer work, bool isMarked = false, bool canClick = true) => CreateDrawing(work, isMarked, canClick).Hash;

    private static Drawing CreateDrawing(BarAnswer work, bool isMarked = false, bool canClick = true) => new(new SheetCanvas
    {
        Rows = work.CreateRows(isEditable: true, isMarked), FixedSpacing = 14, SelectGapCommand = canClick ? new CommunityToolkit.Mvvm.Input.RelayCommand(() => { }) : null
    }, Width, Height);

    private static BarTask GetTask(string topic, Func<BarTask, bool>? isWanted = null)
    {
        var exercise = new BarExercise(new Random(3));
        var request = Ask.CreateRequest(exercise, 4, null, new[] { topic }, null, bass: false);
        return Enumerable.Range(0, 60).Select(_ => exercise.Create(request)).First(isWanted ?? (_ => true));
    }

    [Theory]
    [InlineData("kreski taktowe")]
    [InlineData("belki")]
    public void Marks_change_the_picture(string topic)
    {
        var task = GetTask(topic, task => task.Joined.Count == 0);
        var work = new BarAnswer(task);
        var pictures = new List<string> { Draw(work), Draw(work, canClick: false) };
        work.Toggle(task.Gaps[0]);
        pictures.Add(Draw(work));
        work.Clear();
        work.Toggle(task.Gaps[1]);
        pictures.Add(Draw(work));
        pictures.Add(Draw(work, isMarked: true));
        Assert.Equal(5, pictures.Distinct().Count());
    }

    // Uczeń widzi, gdzie można kliknąć i czego brakuje
    [Theory]
    [InlineData("belki")]
    [InlineData("brak nuty")]
    [InlineData("brak pauzy")]
    public void Places_to_fill_are_visible(string topic)
    {
        var work = new BarAnswer(GetTask(topic, task => task.Joined.Count == 0));
        var empty = CreateDrawing(work);
        Assert.True(empty.LightBlueCount > 20);
        Assert.Equal(0, empty.BlueCount);

        // Dopisane wartości też są niebieskie, ale ciemniejsze
        work.Solve();
        var solved = CreateDrawing(work, canClick: false);
        Assert.Equal(solved.BlueCount > 0, topic != "belki");
        Assert.True(topic != "belki" || solved.LightBlueCount == 0);
    }

    [Fact]
    public void Blank_is_replaced_by_the_note()
    {
        var work = new BarAnswer(GetTask("brak nuty"));
        var pictures = new List<string> { Draw(work) };
        work.SetValue(RhythmicValue.Quarter);
        pictures.Add(Draw(work));
        work.MoveSelection(-1);
        work.SetValue(RhythmicValue.Quarter * 2);
        pictures.Add(Draw(work));
        pictures.Add(Draw(work, isMarked: true));
        Assert.Equal(4, pictures.Distinct().Count());
    }

    // Miejsce na kreskę jest od początku, więc nuty stoją tak samo z kreskami i bez nich
    [Fact]
    public void Lines_do_not_move_the_notes()
    {
        var task = GetTask("kreski taktowe");
        var work = new BarAnswer(task);
        var before = GetSize(work);
        foreach (var gap in task.Gaps)
        {
            work.Toggle(gap);
        }

        Assert.Equal(before, GetSize(work));

        static Size GetSize(BarAnswer work)
        {
            var sheet = new SheetCanvas { Rows = work.CreateRows(isEditable: true, isMarked: false), FixedSpacing = 14 };
            sheet.Measure(new Size(5000, 5000));
            return sheet.DesiredSize;
        }
    }
}
