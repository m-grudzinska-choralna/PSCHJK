using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.Rhythm;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Views;

/// <summary>Ekran „Własne dyktanda” i długie dyktando nauczyciela w oknach każdej wielkości.</summary>
[DisplayName("22. Własne dyktanda: ekran")]
public sealed class OwnDictationsViewTests : ScreenTests
{
    private readonly Files _files = new();

    public OwnDictationsViewTests() => Main.SelectExerciseCommand.Execute("Dyktanda");

    public override void Dispose()
    {
        foreach (var row in Teacher.Rows.ToList())
        {
            row.DeleteCommand.Execute(null);
            row.DeleteCommand.Execute(null);
        }

        Main.Dictation.ShowGalleryCommand.Execute(null);
        _files.Dispose();
        base.Dispose();
    }

    private OwnDictationsViewModel Teacher => Main.OwnDictations;
    private OwnDictationsView Dialog => GetView<OwnDictationsView>();
    private DictationView Exercise => GetView<DictationView>();

    private Button FindButton(string text) =>
        View.GetVisualDescendants().OfType<Button>().First(button => button.IsEffectivelyVisible && button.Content is string content && content == text);

    private void Open(OwnDictation dictation, DictationKind kind)
    {
        // Tak samo jak link od nauczyciela
        Main.OpenOwn(new OwnDictationTask(dictation, kind, dictation.IsRhythmOnly));
        Assert.Same(dictation.Bars, Main.Dictation.Dictation!.Bars);
    }

    private async Task Load(OwnDictation dictation)
    {
        var notes = dictation == OwnDictationTests.Longest ? "C4 1, D4 1, E4 1, F4 1" : "C4 1, D4 1, E4 2";
        _files.ChosenBytes = ("plik.musicxml", MusicXml.ToBytes(MusicXml.Create(
            Enumerable.Repeat(MusicXml.Notes(notes), dictation.Bars.Count - 1).Prepend(MusicXml.Attributes(fifths: 7) + MusicXml.Notes(notes)).ToArray())
            .Replace("<work-title>Dyktando 1", $"<work-title>{dictation.Title}")));
        await Teacher.LoadCommand.ExecuteAsync(null);
    }

    [Fact]
    public async Task Teacher_screen_fits_in_every_window()
    {
        await InEveryWindow(async () =>
        {
            Click(FindButton("Własne dyktanda"));
            await Settle();
            Assert.True(Main.HasDialog);
            AssertDialog();
            foreach (var dictation in new[] { OwnDictationTests.Longest, OwnDictationTests.Plain, OwnDictationTests.Melody })
            {
                await Load(dictation);
            }

            Assert.Equal(3, Teacher.Rows.Count);
            await Settle();
            AssertDialog();
            Find<ScrollViewer>(Dialog, "Scroll").ScrollToEnd();
            await Settle();
            AssertDialog();

            // Najwięcej wyjaśnień naraz
            _files.ChosenBytes = ("Bardzo długa nazwa pliku z dyktandem dla klasy szóstej.musicxml", MusicXml.ToBytes(MusicXml.Create(
                Enumerable.Repeat("<note><grace/><pitch><step>D</step><octave>4</octave></pitch></note>" + MusicXml.Notes("C2 4"), 9).Prepend(MusicXml.Attributes() + MusicXml.Notes("C4 4")).ToArray())));
            await Teacher.LoadCommand.ExecuteAsync(null);
            await Settle();
            Assert.Equal(6, Teacher.Problems.Split('\n').Length);
            AssertDialog();
            Assert.True(Find<ScrollViewer>(Dialog, "Scroll").Bounds.Height >= 100);
            Press(Key.Escape, Find<Control>(Dialog, "Card"));
            await Settle();
            Assert.False(Main.HasDialog);
        });
    }

    private void AssertDialog()
    {
        AssertTextsFit(Dialog);
        AssertFits(FindButton("Zamknij"), Dialog, "Zamknij");
        AssertFits(FindButton("Wczytaj plik"), Dialog, "Wczytaj plik");
        AssertFits(Find<Control>(Dialog, "Card"), View, "Okienko");
        var card = Find<Control>(Dialog, "Scroll");
        foreach (var button in card.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible))
        {
            var right = button.TranslatePoint(new Point(button.Bounds.Width, 0), card)!.Value.X;
            Assert.True(right <= card.Bounds.Width, $"Przycisk {button.Content} wystaje z prawej: {right}");
        }
    }

    [Theory]
    [InlineData(DictationKind.MelodyRhythm)]
    [InlineData(DictationKind.Gaps)]
    [InlineData(DictationKind.Errors)]
    [InlineData(DictationKind.Memory)]
    public async Task Long_dictation_can_be_written_in_every_window(DictationKind kind)
    {
        await InEveryWindow(async () =>
        {
            Open(OwnDictationTests.Longest, kind);
            await Settle();
            AssertTextsFit(Exercise);
            var work = Find<ScrollViewer>(Exercise, "Work");
            var written = Find<SheetCanvas>(Exercise, "Written");
            Assert.True(work.Bounds.Height >= 80, $"{work.Bounds.Height}");
            Assert.True(written.Bounds.Width <= work.Bounds.Width + 1, "Nuty wystają z boku");
            foreach (var name in new[] { "Sprawdź", "Następne" })
            {
                AssertFits(FindButton(name), Exercise, name);
            }

            // Po odpowiedzi do końca rozwiązania da się przewinąć
            Main.Dictation.ShowSolutionCommand.Execute(null);
            await Settle();
            AssertTextsFit(Exercise);
            work.ScrollToEnd();
            await Settle();
            Assert.True(Main.Dictation.IsFinished);
        });
    }

    [Theory]
    [InlineData(DictationKind.Puzzle)]
    [InlineData(DictationKind.Choice)]
    public async Task Cards_with_own_melody_fit(DictationKind kind)
    {
        await InEveryWindow(async () =>
        {
            Open(OwnDictationTests.Plain, kind);
            await Settle();
            AssertTextsFit(Exercise);
            Assert.True(FindButton("Następne").IsEffectivelyVisible);
        });
    }

    [Fact]
    public async Task Options_show_the_chosen_dictation()
    {
        await Show(1024, 700);
        await Load(OwnDictationTests.Longest);
        Teacher.Rows[0].Buttons[0].Command.Execute(null);
        await Settle();
        var options = GetView<DictationOptionsView>();
        var list = Find<ComboBox>(options, "OwnList");
        Assert.True(list.IsEffectivelyVisible);
        Assert.Equal(Main.Dictation.SelectedOwn, list.SelectedItem);
        AssertFits(list, options, "Lista dyktand");
        AssertTextsFit(options);
        Click(FindButton("Kopiuj link dla uczniów"));
        await Settle();
        AssertTextsFit(options);
        Assert.DoesNotContain(options.GetVisualDescendants().OfType<TextBlock>(), text => text.IsEffectivelyVisible && text.Text is "Tonacja" or "Metrum" or "Liczba taktów" && text.IsEffectivelyVisible);
    }
}
