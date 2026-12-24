using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Listening;

[DisplayName("5. Znajdź interwał")]
public sealed class IntervalSearchTests
{
    // Liczba stopni i półtonów. Tryton może być zapisany jako kwarta albo kwinta
    private static readonly Dictionary<string, (int[] Degrees, int Semitones)> Intervals = new()
    {
        ["2>"] = (new[] { 2 }, 1), ["2"] = (new[] { 2 }, 2), ["3>"] = (new[] { 3 }, 3), ["3"] = (new[] { 3 }, 4),
        ["4"] = (new[] { 4 }, 5), ["4< 5>"] = (new[] { 4, 5 }, 6), ["5"] = (new[] { 5 }, 7), ["6>"] = (new[] { 6 }, 8), ["6"] = (new[] { 6 }, 9),
        ["7"] = (new[] { 7 }, 10), ["7<"] = (new[] { 7 }, 11), ["8"] = (new[] { 8 }, 12)
    };

    // Te same melodie służą obu regułom, bo ich układanie trwa
    private static readonly Dictionary<int, IReadOnlyList<IntervalSearch>> Searches = new();

    /// <summary>Każdy interwał z klasy po dwa razy w obu kluczach.</summary>
    private static IReadOnlyList<IntervalSearch> GetSearches(int classNumber)
    {
        const int rounds = 2;
        if (!Searches.TryGetValue(classNumber, out var searches))
        {
            var generator = new IntervalSearchGenerator(new Random(1));
            var level = Ask.Class(classNumber);
            var codes = IntervalSearchGenerator.GetTopics(level).Select(topic => topic.Code).ToList();
            Searches[classNumber] = searches = new[] { false, true }
                .SelectMany(bass => Enumerable.Range(0, rounds * codes.Count).Select(_ => generator.Create(level, codes, bass)))
                .ToList();
        }

        return searches;
    }

    [Theory]
    [InlineData(2, "2> 2 3> 3 4 5 8")]
    [InlineData(3, "2> 2 3> 3 4 5 6> 6 7 7< 8")]
    [InlineData(6, "2> 2 3> 3 4 5 6> 6 7 7< 8 4< 5>")]
    public void Unison_is_not_searched(int classNumber, string expected) =>
        Assert.Equal(expected, string.Join(" ", IntervalSearchGenerator.GetTopics(Ask.Class(classNumber)).Select(topic => topic.Title)));

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void All_places_with_the_interval_are_known(int classNumber) => Assert.All(GetSearches(classNumber), search =>
    {
        var (degrees, semitones) = Intervals[search.TargetSymbol];
        var notes = search.Notes.Select(note => note.Note).ToList();
        var places = Enumerable.Range(0, notes.Count - 1)
            .Where(index => degrees.Contains(Math.Abs(notes[index].Number - notes[index + 1].Number) + 1)
                && Math.Abs(notes[index].MidiKey - notes[index + 1].MidiKey) == semitones)
            .ToList();
        Assert.Equal(places, search.Pairs);
        Assert.InRange(places.Count, 1, 3);
    });

    [Theory]
    [InlineData(2, 2)]
    [InlineData(3, 4)]
    [InlineData(6, 4)]
    public void Melody_fits_the_class(int classNumber, int bars) => Assert.All(GetSearches(classNumber), search =>
    {
        var (lowest, highest) = Ask.Class(classNumber).GetRange(search.Melody.Bass);
        Assert.Equal(bars, search.Melody.Bars.Count);
        Assert.All(search.Melody.Bars, bar => Assert.Equal(search.Melody.Metre.Length, bar.Sum(note => note.Duration)));
        Assert.All(search.Notes, note =>
        {
            Assert.False(note.IsRest);
            Assert.InRange(note.Note.Number, lowest, highest);
        });
    });

    [Fact]
    public void Interval_is_described_with_its_direction()
    {
        var search = GetSearches(2).First(item => item.TargetSymbol == "3");
        var place = search.Pairs[0];
        var isUp = search.Notes[place + 1].Note.MidiKey > search.Notes[place].Note.MidiKey;
        Assert.Equal(isUp ? "3↑" : "3↓", search.Describe(place));
        Assert.Equal("tercja wielka", search.DescribeFully(place));
        Assert.Equal("tercja wielka", search.TargetName);
    }
}
