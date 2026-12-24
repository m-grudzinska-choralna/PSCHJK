using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.ViewModels;

[DisplayName("5. Łańcuszek interwałów: odpowiadanie")]
public sealed class ChainTests
{
    private readonly Student _student = new(6, DictationKind.IntervalChain);

    private DictationViewModel Screen => _student.Screen;
    private IReadOnlyList<IntervalStep> Steps => Screen.Chain!.Steps;

    private IEnumerable<IntervalKey> Keys => Screen.IntervalKeys.SelectMany(pair => new[] { pair.Up, pair.Down }).OfType<IntervalKey>();

    private IReadOnlyList<SheetNote> Written => Reader.GetNotes(Assert.IsType<SheetBarsRow>(Assert.Single(Screen.Rows!)));

    /// <summary>Naciska przycisk, który brzmi jak ten interwał.</summary>
    private void Press(IntervalStep step) => Keys.Single(key => key.Step.SoundsLike(step)).EnterCommand.Execute(null);

    private void PressWrong(IntervalStep step) => Keys.First(key => !key.Step.SoundsLike(step)).EnterCommand.Execute(null);

    private void PressAll(IEnumerable<IntervalStep> steps)
    {
        foreach (var step in steps)
        {
            Press(step);
        }
    }

    [Fact]
    public void Chain_without_mistakes_gives_three_stars()
    {
        Assert.Equal(6, Screen.Slots.Count);
        Assert.StartsWith($"Posłuchaj i zapisz kolejne interwały. Pierwszy dźwięk to {Screen.Chain!.Notes[0].FullName}.", Screen.Message);
        Assert.False(Screen.CheckCommand.CanExecute(null));

        PressAll(Steps);
        Screen.Confirm();

        Assert.True(Screen.IsFinished);
        Assert.Equal("Brawo, bezbłędnie! Gwiazdki: +3.", Screen.Message);
        Assert.Equal(3, _student.Review.Stars);
        Assert.All(Screen.Slots, slot => Assert.True(slot.IsRight));
    }

    // Tryton wpisuje się jednym przyciskiem, a w nutach musi stać tam, gdzie naprawdę leży dźwięk
    [Fact]
    public void Written_intervals_appear_as_the_right_notes()
    {
        const int chains = 25;
        for (var index = 0; index < chains; index++)
        {
            PressAll(Steps);
            Assert.All(Written, note => Assert.True(note.IsVisible));
            Assert.Equal(Screen.Chain!.Notes.Select(note => note.FullName), Written.Select(note => note.Note.FullName));
            Assert.Equal(Steps.Select(step => step.WrittenText).Append(string.Empty), Written.Select(note => note.Caption));
            Screen.NextCommand.Execute(null);
        }
    }

    [Fact]
    public void Mistake_is_marked_and_can_be_corrected()
    {
        PressWrong(Steps[0]);
        PressAll(Steps.Skip(1));
        Screen.CheckCommand.Execute(null);

        Assert.False(Screen.IsFinished);
        Assert.Equal("Dobrze: 5 z 6. Popraw interwały zaznaczone na czerwono.", Screen.Message);
        Assert.Equal(new[] { true, false, false, false, false, false }, Screen.Slots.Select(slot => slot.IsMistake));
        Assert.True(Screen.Slots[0].IsSelected);

        Press(Steps[0]);
        Screen.CheckCommand.Execute(null);

        Assert.Equal("Brawo, wszystko poprawione! Gwiazdki: +1.", Screen.Message);
        Assert.Equal(1, _student.Review.Stars);
    }

    [Fact]
    public void Remove_and_clear_empty_the_slots()
    {
        PressAll(Steps.Take(3));
        Assert.True(Screen.Slots[3].IsSelected);
        Screen.RemoveCommand.Execute(null);
        Assert.Equal(new[] { true, true, false, false, false, false }, Screen.Slots.Select(slot => slot.Step is not null));
        Assert.True(Screen.Slots[2].IsSelected);

        Screen.ClearCommand.Execute(null);
        Assert.All(Screen.Slots, slot => Assert.Null(slot.Step));
        Assert.True(Screen.Slots[0].IsSelected);
        Assert.False(Screen.RemoveCommand.CanExecute(null));
    }

    // Bez środkowego interwału nie wiadomo, gdzie leżą dalsze dźwięki
    [Fact]
    public void Notes_are_shown_up_to_the_first_gap()
    {
        Press(Steps[0]);
        Screen.Slots[2].SelectCommand.Execute(null);
        Press(Steps[2]);
        Assert.Equal(new[] { true, true, false, false, false, false, false }, Written.Select(note => note.IsVisible));
    }

    [Fact]
    public void Solution_gives_no_stars()
    {
        Assert.False(Screen.HasOwnPlayback);
        Screen.ShowSolutionCommand.Execute(null);
        var solution = Reader.GetNotes(Assert.IsType<SheetBarsRow>(Assert.Single(Screen.SolutionRows!)));
        Assert.True(Screen.IsFinished);
        Assert.True(Screen.HasOwnPlayback);
        Assert.False(Screen.AreIntervalKeysVisible);
        Assert.Equal(0, _student.Review.Stars);
        Assert.Equal(Screen.Chain!.Notes, solution.Select(note => note.Note));
        Assert.Equal(Steps.Select(step => step.WrittenText).Append(string.Empty), solution.Select(note => note.Caption));
    }

    [Fact]
    public void Chosen_length_and_clef_are_used()
    {
        Screen.SelectedChainLength = 8;
        Screen.IsBass = true;
        Assert.Equal(8, Screen.Slots.Count);
        Assert.Equal(8, Screen.Fragments.Count);
        Assert.True(Screen.Chain!.Bass);
        Assert.EndsWith("· 8 interwałów", Screen.Details);
    }
}
