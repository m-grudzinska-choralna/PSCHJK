using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Views;

/// <summary>Śpiewanie z nut w oknach każdej wielkości: nie da się naraz śpiewać i przewijać, więc musi być widać wszystkie nuty.</summary>
[DisplayName("18a. Zaśpiewaj z nut: ekran")]
public sealed class SingingViewTests : ScreenTests
{
    public SingingViewTests()
    {
        Main.SelectExerciseCommand.Execute("Dyktanda");
        Screen.SelectedLevel = Ask.Class(6);
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.Singing).SelectCommand.Execute(null);
    }

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;
    private DictationView Exercise => GetView<DictationView>();
    private SheetCanvas Sung => Find<SheetCanvas>(Exercise, "Sung");
    private ScrollViewer Work => Find<ScrollViewer>(Exercise, "Work");

    private string[] Buttons => Exercise.GetVisualDescendants().OfType<Button>()
        .Where(button => button.IsEffectivelyVisible && button.Content is string).Select(button => (string)button.Content!).ToArray();

    [Theory]
    [InlineData("z nut", 8, false)]
    [InlineData("z pamięci", 8, true)]
    [InlineData("w innej tonacji", 4, false)]
    public async Task All_notes_are_visible_in_every_window(string way, int bars, bool isBass)
    {
        Screen.SelectedSetting = Screen.Setting!.Items.Single(item => item.Name == way);
        Screen.SelectedBarCount = bars;
        Screen.IsBass = isBass;
        await InEveryWindow(async () =>
        {
            Screen.NextCommand.Execute(null);
            await Settle();
            AssertVisible();
            var staff = Sung.Bounds.Height;
            if (Screen.SingingStepText == "Schowaj nuty")
            {
                Screen.MoveSingingCommand.Execute(null);
                await Settle();
                AssertVisible();
                Assert.False(Sung.ShowNotes);
                Assert.Contains("Pokaż nuty", Buttons);
            }

            Screen.MoveSingingCommand.Execute(null);
            Screen.StopPlayback();
            await Settle();
            AssertVisible();
            Assert.True(Sung.ShowNotes);
            Assert.Subset(Buttons.ToHashSet(), new[] { "▶  Wzór", "Odliczanie", "Tonacja", "Wszystko się zgadzało", "Było kilka pomyłek", "Jeszcze ćwiczę", "Następne" }.ToHashSet());
            Assert.DoesNotContain("Śpiewam jeszcze raz", Buttons);
            if (way != "w innej tonacji")
            {
                // Nazwy pod nutami i oceny mają od początku swoje miejsce
                Assert.Equal(staff, Sung.Bounds.Height, 1);
            }

            Screen.SelectByDigit(2);
            await Settle();
            AssertVisible();
            Assert.Contains("Śpiewam jeszcze raz", Buttons);
            Assert.DoesNotContain("Jeszcze ćwiczę", Buttons);
        });
    }

    // Opis tonacji i polecenie są raz krótsze, raz dłuższe, a rytm raz łatwiejszy, raz gęstszy
    [Theory]
    [InlineData("z nut", 8)]
    [InlineData("w innej tonacji", 4)]
    public async Task No_melody_moves_the_staff_or_is_cut_in_a_small_window(string way, int bars)
    {
        await Show(1024, 700);
        Screen.SelectedSetting = Screen.Setting!.Items.Single(item => item.Name == way);
        Screen.SelectedBarCount = bars;
        var places = new HashSet<double>();
        for (var index = 0; index < 40; index++)
        {
            Screen.IsBass = index % 2 == 0;
            Screen.NextCommand.Execute(null);
            await Settle();
            places.Add(Work.Bounds.Height);
            Screen.MoveSingingCommand.Execute(null);
            Screen.StopPlayback();
            await Settle();
            places.Add(Work.Bounds.Height);
            AssertFits(Sung, Work, $"{Screen.Details}, {Screen.Singing!.Written.Metre}: nuty");
        }

        Assert.Single(places);
    }

    private void AssertVisible()
    {
        AssertTextsFit(Exercise);
        AssertFits(Sung, Work, "Nuty");
        foreach (var button in Exercise.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible))
        {
            AssertFits(button, Exercise, $"Przycisk {button.Content}");
        }
    }

    [Fact]
    public async Task Keyboard_is_enough()
    {
        await Show(1400, 900);
        Press(Key.Enter);
        Screen.StopPlayback();
        Assert.True(Screen.IsRatingVisible);
        Press(Key.D3);
        Assert.True(Screen.IsFinished);
        await Settle();
        Click(Find<Button>(Exercise, "SingingStep"));
        Assert.False(Screen.IsFinished);
    }
}
