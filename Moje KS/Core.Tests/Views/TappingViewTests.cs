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
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Views;

/// <summary>Wystukiwanie rytmu w oknach każdej wielkości: wszystkie nuty i pola do stukania widać bez przewijania.</summary>
[DisplayName("17. Wystukaj rytm: ekran")]
public sealed class TappingViewTests : ScreenTests
{
    private readonly Taps _browser = new();

    public TappingViewTests()
    {
        Main.SelectExerciseCommand.Execute("Dyktanda");
        Screen.SelectedLevel = Ask.Class(6);
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.Tapping).SelectCommand.Execute(null);
    }

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        _browser.Dispose();
        base.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;
    private DictationView Exercise => GetView<DictationView>();
    private SheetCanvas Sheet => Find<SheetCanvas>(Exercise, "Sung");
    private ScrollViewer Work => Find<ScrollViewer>(Exercise, "Work");
    private Border LeftPad => Find<Border>(Exercise, "LeftPad");
    private Border RightPad => Find<Border>(Exercise, "RightPad");

    private void Choose(string way) => Screen.SelectedSetting = Screen.Setting!.Items.Single(item => item.Name == way);

    [Theory]
    [InlineData("z nut", 8)]
    [InlineData("na dwie ręce", 4)]
    public async Task Notes_and_pads_are_visible_in_every_window(string way, int bars)
    {
        Choose(way);
        Screen.SelectedBarCount = bars;
        await InEveryWindow(async () =>
        {
            var places = new HashSet<double>();
            for (var index = 0; index < 6; index++)
            {
                Screen.NextCommand.Execute(null);
                await Settle();
                AssertVisible();
                places.Add(Work.Bounds.Height);

                // Wszystkie znaki i najdłuższa rada naraz
                var onsets = Screen.Tapping!.GetOnsets(Screen.Tempo)[0];
                _browser.Tap(onsets.Select((time, number) => time + 0.15 + (number % 5) switch { 1 => -0.17, 3 => 0.17, _ => 0 }).Where((_, number) => number % 7 != 4));
                await Screen.TapCommand.ExecuteAsync(null);
                await Settle();
                Assert.True(Screen.IsFinished);
                AssertVisible();
                places.Add(Work.Bounds.Height);
            }

            Assert.Single(places);
        });
    }

    private void AssertVisible()
    {
        AssertTextsFit(Exercise);
        AssertFits(Sheet, Work, "Nuty");
        AssertFits(RightPad, Exercise, "Prawe pole");
        Assert.True(RightPad.Bounds.Height >= 50 && RightPad.Bounds.Width >= 250);
        Assert.Equal(Screen.HasTwoHands, LeftPad.IsVisible);
        if (Screen.HasTwoHands)
        {
            AssertFits(LeftPad, Exercise, "Lewe pole");
            Assert.Equal(LeftPad.Bounds.Width, RightPad.Bounds.Width, 1);
            Assert.True(LeftPad.Bounds.Right <= RightPad.Bounds.Left);
        }

        foreach (var button in Exercise.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible))
        {
            AssertFits(button, Exercise, $"Przycisk {button.Content}");
        }
    }

    [Fact]
    public async Task Longest_advice_does_not_move_the_notes()
    {
        await Show(1024, 700);
        var bubble = Exercise.GetVisualDescendants().OfType<Border>().Single(border => border.Classes.Contains("message"));
        var height = Work.Bounds.Height;
        SetMessage(bubble, "Trafione nuty: 28 z 38. Posłuchaj wzoru i spróbuj jeszcze raz.",
            "Cały czas trochę za późno. Kliknij „Dopasuj dźwięk”. ←\u00A0za\u00A0wcześnie, →\u00A0za\u00A0późno, ×\u00A0brak\u00A0uderzenia.");
        Assert.Equal(height, Work.Bounds.Height, 1);
        SetMessage(bubble, "Górny rytm stuka prawa ręka, a dolny lewa.", "Zacznij po dwóch taktach. Lewa ręka: klawisz F, prawa: J. Możesz też stukać w pola.");
        Assert.Equal(height, Work.Bounds.Height, 1);
    }

    [Fact]
    public async Task Every_key_is_a_tap_while_recording()
    {
        await Show(1400, 900);
        Choose("na dwie ręce");
        await Settle();
        var middle = Screen.GetPadMiddle!();
        var window = TopLevel.GetTopLevel(View)!;
        var corner = RightPad.TranslatePoint(default, window)!.Value;
        Assert.InRange(middle, corner.X - 1, corner.X + 1);
        Assert.True(middle > LeftPad.TranslatePoint(default, window)!.Value.X + 200);

        _browser.IsHeld = true;
        Press(Key.Enter);
        Assert.True(Screen.IsRecording);
        await Settle();
        Assert.False(Exercise.GetVisualDescendants().OfType<Button>().Single(button => button.Content is "▶  Wzór").IsEffectivelyEnabled);
        Assert.True(LeftPad.Classes.Contains("active") && RightPad.Classes.Contains("active"));
        var rhythm = Screen.Tapping;
        Press(Key.F);
        Assert.Equal((true, false, true), (Screen.IsLeftDown, Screen.IsRightDown, LeftPad.Classes.Contains("down")));
        Press(Key.Space);
        Press(Key.Enter);
        Press(Key.D2, Exercise);
        Assert.Equal((true, true, false, true), (Screen.IsRightDown, Screen.IsRecording, Screen.IsPlaying, ReferenceEquals(rhythm, Screen.Tapping)));
        View.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyUpEvent, Key = Key.J });
        Assert.Equal((true, false), (Screen.IsLeftDown, Screen.IsRightDown));

        Press(Key.Escape);
        Assert.False(Screen.IsRecording || Screen.IsLeftDown);
        Press(Key.Space);
        Assert.True(Screen.IsPlaying);
        Screen.StopPlayback();
    }
}
