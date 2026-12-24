using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Views;

/// <summary>Ekran układania własnego zakresu na wierzchu programu.</summary>
[DisplayName("16. Własny zakres: ekran")]
public sealed class StudyLevelViewTests : ScreenTests
{
    private StudyLevelView Panel => GetView<StudyLevelView>();
    private StudyLevelEditor Editor => Main.Study.Editor!;

    private async Task Open(int width, int height, int classNumber = 6)
    {
        Main.Study.SelectedLevel = Ask.Class(classNumber);
        await Show(width, height);
        Main.Study.EditCommand.Execute(null);
        await Settle();
    }

    [Theory]
    [InlineData(1400, 900)]
    [InlineData(1280, 593)]
    [InlineData(1024, 700)]
    public async Task Whole_range_can_be_reached(int width, int height)
    {
        await Open(width, height);
        AssertFits(Find<Border>(Panel, "Card"), View, "Karta zakresu");
        AssertTextsFit(Panel);
        foreach (var button in Panel.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible && button is not ToggleButton))
        {
            AssertFits(button, View, $"Przycisk „{button.Content}”");
        }

        // Każdą pozycję widać w całości: albo od razu, albo po przewinięciu
        var scroll = Find<ScrollViewer>(Panel, "Scroll");
        var toggles = scroll.GetVisualDescendants().OfType<ToggleButton>().Where(button => button.DataContext is StudyToggle).ToList();
        Assert.Equal(Editor.Sections.Sum(section => section.Items.Count), toggles.Count);
        var content = (Control)scroll.Content!;
        Assert.All(toggles, toggle => AssertFits(toggle, content, $"„{((StudyToggle)toggle.DataContext!).Description}”"));
        Assert.Equal(0, scroll.Offset.Y);
    }

    [Fact]
    public async Task Rhythms_are_drawn_with_notes()
    {
        await Open(1400, 900);
        var icons = Panel.GetVisualDescendants().OfType<RhythmGroupIcon>().Where(icon => icon.IsEffectivelyVisible).ToList();
        Assert.Equal(RhythmCell.All, icons.Select(icon => icon.Rhythm));
        Assert.All(icons, icon =>
        {
            Assert.True(icon.Bounds.Height > 20, icon.Rhythm!.Code);
            Assert.True(icon.Bounds.Width > icon.Rhythm!.Durations.Length * 7, icon.Rhythm.Code);
            AssertFits(icon, icon.FindAncestorOfType<ToggleButton>()!, icon.Rhythm.Name);
        });
    }

    // Podczas wpisywania nazwy spacja i litery nie mogą sterować ćwiczeniem pod spodem
    [Fact]
    public async Task Keys_do_not_reach_the_exercise()
    {
        Main.SelectExerciseCommand.Execute("Rozpoznawanie nut");
        await Open(1400, 900);
        var question = Main.CurrentQuestion;
        var name = Find<TextBox>(Panel, "NameBox");
        name.Focus();
        var space = new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Space };
        name.RaiseEvent(space);
        Assert.False(space.Handled);
        Assert.Same(question, Main.CurrentQuestion);
        name.RaiseEvent(new TextInputEventArgs { RoutedEvent = InputElement.TextInputEvent, Text = " a" });
        Assert.Contains(" a", Editor.Name);
        Press(Key.Right, name);
        Assert.Same(question, Main.CurrentQuestion);

        Press(Key.Escape, name);
        Assert.False(Main.Study.IsEditing);
        Press(Key.Right);
        Assert.NotSame(question, Main.CurrentQuestion);
    }

    [Fact]
    public async Task Enter_in_the_name_saves_the_range()
    {
        await Open(1400, 900, classNumber: 2);
        var name = Find<TextBox>(Panel, "NameBox");
        name.Text = "Zosia i Staś";
        name.Focus();
        Press(Key.Enter, name);
        await Settle();
        Assert.False(Main.Study.IsEditing);
        Assert.Equal("Zosia i Staś", Main.Study.SelectedLevel.Name);

        // Lista w opcjach pokazuje nowy zakres, a pozostałe klasy są przed nim
        var list = View.GetVisualDescendants().OfType<ComboBox>().Single(box => box.IsEffectivelyVisible && box.SelectedItem is StudyLevel);
        Assert.Same(Main.Study.SelectedLevel, list.SelectedItem);
        Assert.Equal(7, list.ItemCount);
    }

    // Lista na chwilę traci wybór, gdy jej pozycje się zmieniają. Zakres nie może przez to wrócić do klasy ani stracić nut
    [Fact]
    public async Task Opening_and_saving_changes_nothing_by_itself()
    {
        await Open(1400, 900, classNumber: 3);
        Main.Study.SaveLevelCommand.Execute(null);
        await Settle();
        Assert.True(Main.Study.SelectedLevel.IsOwn);
        Main.Study.EditCommand.Execute(null);
        await Settle();
        var boxes = Panel.GetVisualDescendants().OfType<ComboBox>().Select(box => box.SelectedItem?.ToString()).ToList();
        Assert.Equal(new[] { "Klasa 3", "g małe", "c trzykreślne", "g wielkie", "e razkreślne" }, boxes);
        Assert.Equal(Ask.Class(3).Rhythms.Select(cell => cell.Code).Order(), Editor.Sections.SelectMany(section => section.Items)
            .Where(item => item.HasRhythm && item.IsSelected).Select(item => item.Code).Order());
    }

    [Theory]
    [InlineData(1400, 900)]
    [InlineData(1024, 700)]
    public async Task Existing_range_shows_all_buttons_and_asks_before_deleting(int width, int height)
    {
        await Open(width, height, classNumber: 4);
        Main.Study.SaveLevelCommand.Execute(null);
        Main.Study.EditCommand.Execute(null);
        await Settle();
        Assert.Equal(new[] { "Zaznacz jak w klasie", "Usuń", "Utwórz kopię", "Anuluj", "Zapisz zakres" }, GetButtons());
        AssertTextsFit(Panel);

        Editor.Name = string.Empty;
        await Settle();
        AssertTextsFit(Panel);

        Editor.AskDeleteCommand.Execute(null);
        await Settle();
        Assert.Equal(new[] { "Zaznacz jak w klasie", "Nie usuwaj", "Usuń zakres" }, GetButtons());
        AssertTextsFit(Panel);
        Main.Study.DeleteLevelCommand.Execute(null);
        await Settle();
        Assert.Equal("Klasa 4", Main.Study.SelectedLevel.Name);
        Assert.Empty(GetButtons());
    }

    private string[] GetButtons() => Panel.GetVisualDescendants().OfType<Button>()
        .Where(button => button.IsEffectivelyVisible && button is not ToggleButton && button.Content is string)
        .Select(button => (string)button.Content!)
        .ToArray();
}
