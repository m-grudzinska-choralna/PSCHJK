using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.Listening;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.ViewModels;

/// <summary>Uczeń zapisuje usłyszane kadencje.</summary>
[DisplayName("24. Zapisywanie kadencji: na ekranie")]
public sealed class CadenceWritingTests
{
    private readonly Student _student = new(6, DictationKind.WriteCadence);

    private DictationViewModel Screen => _student.Screen;

    private IReadOnlyList<StudyAnswer> Results => _student.Results.Get(StudyExercise.Get(DictationKind.WriteCadence, isRhythmOnly: false));

    public static TheoryData<string> Settings => WriteCadenceExerciseTests.Settings;

    [Fact]
    public void Exercise_is_among_the_dictations()
    {
        var info = Screen.Kind;
        Assert.Equal((ExerciseGroup.Writing, 5, StudyArea.Chords), (info.Group, info.FromClass, info.Area));
        Assert.Equal(("Ćwiczę", false, true, true), (Screen.TopicsTitle, Screen.IsClefVisible, Screen.IsTonalityVisible, Screen.IsSlowerVisible));
        Assert.Equal("Przykład 1 z 5", Screen.Details);
    }

    // Tu najpierw się słucha, a własny zapis gra osobny przycisk
    [Theory]
    [MemberData(nameof(Settings))]
    public void Example_can_be_heard_before_writing(string setting)
    {
        _student.Choose(setting);
        Assert.Equal("▶  Posłuchaj", Screen.PlayButtonText);
        Assert.True(Screen.TogglePlaybackCommand.CanExecute(null));
        Assert.False(Screen.HasOwnPlayback);
        Screen.TogglePlaybackCommand.Execute(null);
        Assert.Equal(Screen.Assignment!.Heard, Screen.LastScore);

        _student.Build();
        Assert.True(Screen.HasOwnPlayback);
        Screen.TogglePlaybackCommand.Execute(null);
        Screen.TogglePlaybackCommand.Execute(null);
        Assert.Equal(Screen.Assignment!.Heard, Screen.LastScore);
        Screen.PlayOwnCommand.Execute(null);
        Assert.Equal(Screen.Assignment!.CreateOwnScore!(Screen.Work!), Screen.LastScore);
    }

    [Fact]
    public void Slower_playback_works_for_both_versions()
    {
        Screen.IsSlower = true;
        Screen.TogglePlaybackCommand.Execute(null);
        Assert.True(Screen.LastScore![^1].Start > Screen.Assignment!.Heard![^1].Start * 1.3);
        _student.Build();
        Screen.PlayOwnCommand.Execute(null);
        Assert.True(Screen.LastScore![^1].Start > Screen.Assignment!.Heard![^1].Start * 1.3);
    }

    [Fact]
    public void Next_example_plays_by_itself()
    {
        _student.Build();
        Screen.CheckCommand.Execute(null);
        Screen.IsSoundEnabled = true;
        Screen.NextCommand.Execute(null);
        Assert.Equal(Screen.Assignment!.Heard, Screen.LastScore);
        Screen.StopPlayback();
    }

    [Theory]
    [MemberData(nameof(Settings))]
    public void Right_answer_shows_the_whole_cadence(string setting)
    {
        _student.Choose(setting);
        _student.Build();
        Screen.CheckCommand.Execute(null);
        Assert.StartsWith("Brawo! To kadencja", Screen.Comment);
        Assert.True(Screen.IsFinished);

        // Na dwóch pięcioliniach wszystko już widać
        Assert.Equal(setting != WriteCadenceExerciseTests.Chords, Screen.HasSolution);
        Assert.NotEmpty(Screen.Fragments);
        Assert.NotEmpty(Results);
        Assert.All(Results, answer => Assert.Equal(1, answer.Right));
        Screen.NextCommand.Execute(null);
        Assert.Equal((false, 0, "Przykład 2 z 5 · dobrze: 1 z 1"), (Screen.HasSolution, Screen.Fragments.Count, Screen.Details));
    }

    [Fact]
    public void Help_appears_after_the_first_mistake()
    {
        Assert.Empty(Screen.Fragments);
        foreach (var _ in Enumerable.Range(0, 3))
        {
            Screen.SelectByDigit(4);
        }

        Screen.CheckCommand.Execute(null);
        Assert.False(Screen.IsFinished);
        var help = Assert.Single(Screen.Fragments);
        Assert.Equal("Sam bas", help.Label);
        help.PlayCommand.Execute(null);
        Assert.Equal(Screen.Assignment!.Aids[0].Score, Screen.LastScore);
        Assert.Equal(Screen.Assignment.Explain(Screen.Work!.Check()), Screen.Comment);

        _student.Build();
        Screen.CheckCommand.Execute(null);
        Assert.StartsWith("Teraz jest dobrze!", Screen.Comment);
    }

    [Fact]
    public void Digits_choose_functions()
    {
        Assert.Equal(5, Screen.SymbolKeys.Count);
        Assert.Equal("tonika (klawisz 1)", Screen.SymbolKeys[0].Tip);
        foreach (var digit in new[] { 2, 5, 6, 3 })
        {
            Screen.SelectByDigit(digit);
        }

        Assert.Equal(new[] { 1, 4, 2 }.Select(index => Screen.SymbolKeys[index].Symbol.Text), new[] { 3, 5, 7 }.Select(slot => Screen.Work!.GetSymbol(slot)));
    }

    [Fact]
    public void Missing_answers_are_counted()
    {
        Assert.False(Screen.CheckCommand.CanExecute(null));
        Assert.False(Screen.RemoveCommand.CanExecute(null));
        Screen.SelectByDigit(1);
        Assert.True(Screen.RemoveCommand.CanExecute(null));
        Screen.CheckCommand.Execute(null);
        Assert.Equal("Podpisz jeszcze 2 akordy.", Screen.Comment);
        Screen.SelectByDigit(1);
        Screen.CheckCommand.Execute(null);
        Assert.Equal("Podpisz jeszcze 1 akord.", Screen.Comment);
        Assert.Empty(Results);

        _student.Choose(WriteCadenceExerciseTests.BassLine);
        Screen.EnterLetter('c');
        Screen.CheckCommand.Execute(null);
        Assert.Equal("Brakuje jeszcze 2 nut.", Screen.Comment);
    }

    [Fact]
    public void Buttons_fit_the_way_of_writing()
    {
        Assert.Equal((true, "Usuń funkcję"), (Screen.HasSymbols, Screen.RemoveButtonText));
        _student.Choose(WriteCadenceExerciseTests.TopLine);
        Assert.Equal((false, "Usuń nutę"), (Screen.HasSymbols, Screen.RemoveButtonText));
        Assert.Empty(Screen.SymbolKeys);
        _student.Open(DictationKind.KeyChords);
        Assert.Equal((false, "▶  Mój zapis"), (Screen.HasSymbols, Screen.PlayButtonText));
    }

    [Fact]
    public void Solution_shows_every_voice()
    {
        Screen.ShowSolutionCommand.Execute(null);
        Assert.Equal(Screen.Assignment!.Whole, Screen.SolutionRows);
        Assert.Single(Screen.Fragments);
        Assert.StartsWith("To kadencja", Screen.Comment);
        Assert.Empty(Results);
        Assert.All(Assert.IsType<SheetSlotsRow>(Screen.Rows![1]).Slots, slot => Assert.Null(slot.Index));
    }
}
