using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.ViewModels;

[DisplayName("5. Znajdź interwał: odpowiadanie")]
public sealed class SearchTests
{
    private readonly Student _student = new(6, DictationKind.IntervalSearch);

    private DictationViewModel Screen => _student.Screen;
    private IntervalSearch Search => Screen.Search!;

    private IReadOnlyList<SheetNote> Notes => Reader.GetNotes(Assert.IsType<SheetBarsRow>(Assert.Single(Screen.Rows!)));

    private void Click(params int?[] notes)
    {
        foreach (var note in notes)
        {
            Screen.SelectMelodyNoteCommand.Execute(note);
        }
    }

    /// <summary>Numery nut w podanym kolorze.</summary>
    private IEnumerable<int> Find(string color) => Enumerable.Range(0, Notes.Count).Where(index => Notes[index].Color == color);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Two_neighbouring_notes_are_the_answer(bool isForward)
    {
        Assert.StartsWith($"Znajdź w melodii: {Search.TargetName} ({Search.TargetSymbol}). Kliknij dwie sąsiednie nuty.", Screen.Message);
        Assert.Equal(Search.Pairs.Count > 1, Screen.Message.Contains("Takich miejsc jest więcej"));
        var place = Search.Pairs[0];
        Click(isForward ? place : place + 1, isForward ? place + 1 : place);

        Assert.Equal($"Brawo! To {Search.TargetName}.", Screen.Message);
        Assert.Equal("Przykład 1 z 10 · dobrze: 1 z 1", Screen.Details);

        // Zielone są wszystkie takie miejsca, a nie tylko wskazane
        Assert.Equal(Search.Pairs.SelectMany(pair => new[] { pair, pair + 1 }).Distinct().Order(), Find(EarSheet.Right));
        Assert.Empty(Find(EarSheet.Wrong));
        Assert.Equal(Search.Pairs, Enumerable.Range(0, Notes.Count).Where(index => Notes[index].Caption != string.Empty));
    }

    [Fact]
    public void Wrong_place_is_red_and_the_right_one_green()
    {
        // Szukane miejsce i sąsiednie nuty wykluczone, żeby kolory się nie nakładały
        while (!GetDistantPlaces().Any())
        {
            _student.Screen.IsBass = !_student.Screen.IsBass;
        }

        var wrong = GetDistantPlaces().First();
        Click(wrong, wrong + 1);

        Assert.StartsWith($"Tu jest {Search.DescribeFully(wrong)}. Zielone nuty to {Search.TargetName}.", Screen.Message);
        Assert.Equal(new[] { wrong, wrong + 1 }, Find(EarSheet.Wrong));
        Assert.Equal(Search.Pairs.SelectMany(pair => new[] { pair, pair + 1 }).Distinct().Order(), Find(EarSheet.Right));
        Assert.Equal("Przykład 1 z 10 · dobrze: 0 z 1", Screen.Details);

        IEnumerable<int> GetDistantPlaces() =>
            Enumerable.Range(0, Search.Notes.Count - 1).Where(index => Search.Pairs.All(pair => System.Math.Abs(pair - index) > 1));
    }

    [Fact]
    public void Choice_can_be_changed_before_the_second_note()
    {
        Click(0);
        Assert.Equal(new[] { 0 }, GetMarked());

        // Dalsza nuta zaczyna wybór od nowa, a druga taka sama go cofa
        Click(3);
        Assert.Equal(new[] { 3 }, GetMarked());
        Click(3);
        Assert.Empty(GetMarked());
        Click(2, null);
        Assert.Empty(GetMarked());
        Assert.False(Screen.IsFinished);

        IEnumerable<int> GetMarked() => Enumerable.Range(0, Notes.Count).Where(index => Notes[index].IsActive);
    }

    [Fact]
    public void Ten_found_intervals_finish_the_series()
    {
        for (var number = 1; number <= 10; number++)
        {
            Click(Search.Pairs[0], Search.Pairs[0] + 1);
            if (number < 10)
            {
                Screen.Confirm();
            }
        }

        Assert.EndsWith("Koniec serii: 10 z 10. Gwiazdki: +3.", Screen.Message);
        Assert.Equal(3, _student.Review.Stars);
    }

    [Fact]
    public void Only_selected_intervals_are_searched()
    {
        _student.Select("4");
        for (var number = 1; number <= 5; number++)
        {
            Assert.Equal("4", Search.TargetSymbol);
            Click(Search.Pairs[0], Search.Pairs[0] + 1);
            Screen.NextCommand.Execute(null);
        }

        _student.Select();
        Assert.Equal("Wybierz w panelu „Opcje” co najmniej jedną pozycję.", Screen.Message);
        Assert.Null(Screen.Rows);
    }
}
