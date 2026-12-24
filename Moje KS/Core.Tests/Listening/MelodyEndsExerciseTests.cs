using System;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Listening;

[DisplayName("5. Początek i koniec melodii")]
public sealed class MelodyEndsExerciseTests
{
    private const string Both = "początek i koniec";
    private const string Beginning = "tylko początek";
    private const string Ending = "tylko koniec";

    private readonly MelodyEndsExercise _exercise = new(new Random(1));

    [Theory]
    [InlineData(Beginning, false)]
    [InlineData(Beginning, true)]
    [InlineData(Ending, false)]
    [InlineData(Ending, true)]
    public void Melody_starts_or_ends_with_the_interval(string place, bool bass)
    {
        var topics = Ask.GetTopics(_exercise, 6).Select(topic => topic.Title).ToList();
        var questions = Ask.Questions(_exercise, 6, 3 * topics.Count, place, topics, bass: bass);
        Assert.All(questions, question =>
        {
            var row = Reader.GetRow(question);
            var notes = Reader.GetNotes(row);
            var first = place == Beginning ? 0 : notes.Count - 2;
            var (from, to) = (notes[first].Note, notes[first + 1].Note);
            var interval = MusicInterval.All.Single(item => item.Symbol == question.Correct.Title);
            Assert.Equal(interval.Semitones, Math.Abs(to.MidiKey - from.MidiKey));
            Assert.Equal(interval.Degrees, Math.Abs(to.Number - from.Number) + 1);
            Assert.Equal(place == Beginning ? "Jaki interwał zaczyna melodię?" : "Jaki interwał kończy melodię?", question.Text);
            Assert.StartsWith($"Melodię {(place == Beginning ? "zaczyna" : "kończy")} {interval.FullName} ({notes[first].Caption})", question.Explanation);

            // Słychać i widać to samo, a wyróżniony jest tylko szukany interwał
            Assert.Equal(Reader.GetKeys(notes), Reader.GetKeys(question.Score));
            Assert.Equal(new[] { from.MidiKey, to.MidiKey }, Reader.GetKeys(Reader.GetPart(question, "Sam interwał")));
            Assert.Equal(new[] { first, first + 1 }, Enumerable.Range(0, notes.Count).Where(index => notes[index].Color is not null));
        });
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Ending_leads_to_the_tonic(bool bass)
    {
        var topics = Ask.GetTopics(_exercise, 6).Select(topic => topic.Title).ToList();
        Assert.All(
            Ask.Questions(_exercise, 6, 3 * topics.Count, Ending, topics, bass: bass),
            question => Assert.Equal(0, Textbook.AboveTonic(Reader.GetRow(question).Tonality, Reader.GetKeys(question.Score)[^1])));
    }

    [Fact]
    public void Default_setting_asks_about_both_ends()
    {
        Assert.Equal(Both, _exercise.GetSetting(Ask.Class(6)).Default.Name);
        Assert.Equal(2, Ask.Questions(_exercise, 6, 30, Both).Select(question => question.Text).Distinct().Count());
    }

    // Tryton nie kończy melodii, a pryma i septymy są dla chętnych
    [Fact]
    public void Rare_intervals_are_optional()
    {
        var topics = Ask.GetTopics(_exercise, 6);
        Assert.Equal("1 2> 2 3> 3 4 5 6> 6 7 7< 8", string.Join(" ", topics.Select(topic => topic.Title)));
        Assert.Equal("1 7 7<", string.Join(" ", topics.Where(topic => !topic.IsSelected).Select(topic => topic.Title)));
    }
}
