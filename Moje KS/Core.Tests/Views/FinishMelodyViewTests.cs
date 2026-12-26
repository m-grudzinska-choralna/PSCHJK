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

/// <summary>Dopisywanie następnika: poprzednik, przyciski i przykład w oknach każdej wielkości.</summary>
[DisplayName("13. Dokończ melodię: ekran")]
public sealed class FinishMelodyViewTests : ScreenTests
{
    public FinishMelodyViewTests()
    {
        Main.SelectExerciseCommand.Execute("Teoria");
        Screen.SelectedLevel = Ask.Class(6);
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.FinishMelody).SelectCommand.Execute(null);
    }

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;
    private DictationView Exercise => GetView<DictationView>();
    private SheetCanvas Written => Find<SheetCanvas>(Exercise, "Written");
    private ScrollViewer Work => Find<ScrollViewer>(Exercise, "Work");

    private IEnumerable<string?> Buttons => Exercise.GetVisualDescendants().OfType<Button>()
        .Where(button => button.IsEffectivelyVisible).Select(button => button.Content as string);

    /// <summary>Wpisuje przyciskami przykładowy następnik.</summary>
    private async Task Write()
    {
        var notes = Screen.Dictation!.Bars.Skip(Screen.Dictation.ConsequentStart).SelectMany(bar => bar).ToList();
        foreach (var note in notes)
        {
            if (note == notes[^1])
            {
                // Po ostatniej nucie nie ma już taktu do pisania, a mimo to ma ją być widać
                Work.Offset = default;
            }

            Screen.Values.Single(value => value.Duration == note.Duration && value.IsRest == note.IsRest).SelectCommand.Execute(null);
            if (!note.IsRest)
            {
                Screen.Pitches.Single(pitch => pitch.Note.IsSame(note.Note)).SelectCommand.Execute(null);
            }

            // Zapis przewija się po każdej nucie
            await Settle();
        }
    }

    // Trzy znaki przy kluczu i obie postacie VI i VII stopnia, czyli najwięcej przycisków i najszersze takty
    [Theory]
    [InlineData(4, false)]
    [InlineData(4, true)]
    [InlineData(8, false)]
    [InlineData(8, true)]
    public async Task Everything_can_be_used_in_every_window(int bars, bool isBass)
    {
        Screen.IsBass = isBass;
        Screen.SelectedBarCount = bars;
        Screen.SelectedTonality = Screen.Tonalities.Single(option => option.Name == "fis-moll");
        Screen.SelectedMetre = Screen.Metres.Single(option => option.Name == "4/4");
        await InEveryWindow(async () =>
        {
            Screen.NextCommand.Execute(null);
            await Settle();
            AssertVisible();
            Assert.Contains("▶  Poprzednik", Buttons);
            Assert.Contains("Pokaż przykład", Buttons);
            Assert.DoesNotContain("Mój zapis", Buttons);

            // Pierwszy takt do napisania widać od razu, bez przewijania
            AssertBarVisible(bars / 2);

            await Write();
            AssertVisible();
            AssertBarVisible(bars - 1);
            Assert.Contains("Mój zapis", Buttons);

            Screen.CheckCommand.Execute(null);
            await Settle();
            Assert.True(Screen.IsFinished);
            AssertVisible();
            Assert.Contains("▶  Przykład", Buttons);
            var solution = Find<StackPanel>(Exercise, "Solution");
            AssertFits(solution, Work, "Przykład");
            Assert.Equal("Przykładowe zakończenie", solution.GetVisualDescendants().OfType<TextBlock>().First().Text);
            Screen.NextCommand.Execute(null);
            await Settle();
        });

        void AssertBarVisible(int bar)
        {
            var area = Written.FindBarArea(bar)!.Value.TransformToAABB(Written.TransformToVisual(Work)!.Value);

            // W najniższym oknie z tyloma przyciskami nie ma miejsca na numer taktu. Tak jest we wszystkich dyktandach
            var visible = System.Math.Min(area.Bottom, Work.Bounds.Height) - System.Math.Max(area.Top, 0);
            Assert.True(visible >= System.Math.Min(area.Height, Work.Bounds.Height) - 1, $"Takt {bar + 1}: {area} w {Work.Bounds.Size}");
        }

        void AssertVisible()
        {
            AssertTextsFit(Exercise);
            foreach (var button in Exercise.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible))
            {
                AssertFits(button, Exercise, $"Przycisk {button.Content}");
            }
        }
    }

    [Fact]
    public async Task Option_with_the_first_bar_is_only_here()
    {
        await Show(1400, 900);
        Assert.Equal(1, CountOptions());
        AssertTextsFit(GetView<DictationOptionsView>());
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.Gaps).SelectCommand.Execute(null);
        await Settle();
        Assert.Equal(0, CountOptions());

        int CountOptions() => GetView<DictationOptionsView>().GetVisualDescendants().OfType<TextBlock>()
            .Count(text => text.IsEffectivelyVisible && text.Text == "Podaj pierwszy takt następnika");
    }
}
