using System;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Listening;

[DisplayName("3. Stopnie gamy")]
public sealed class DegreeExerciseTests
{
    private const string Scale = "gama";
    private const string Chord = "trójdźwięk toniczny";
    private const string Triad = "triada harmoniczna";

    private static readonly string[] Degrees = { "I", "II", "III", "IV", "V", "VI", "VII" };

    private readonly DegreeExercise _exercise = new(new Random(1));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Asked_note_is_the_degree_of_the_key(bool bass) => Assert.All(Ask.Questions(_exercise, 6, 140, Scale, bass: bass), question =>
    {
        var row = Reader.GetRow(question);
        var asked = question.Score.MaxBy(tone => tone.Start)!;
        Assert.Equal(
            Textbook.GetHarmonicScale(row.Tonality)[Array.IndexOf(Degrees, question.Correct.Title)], Textbook.AboveTonic(row.Tonality, asked.MidiKey));
        Assert.Equal(new[] { asked.MidiKey }, Reader.GetKeys(Reader.GetPart(question, "Sam dźwięk")));
        Assert.All(row.Bars, bar => Assert.Equal(bass, bar.Bass));

        // Dźwięk z pytania zaczyna się dopiero wtedy, gdy umilknie utrwalenie tonacji
        Assert.True(asked.Start > question.Score.Where(tone => tone != asked).Max(tone => tone.Start + tone.Seconds));
    });

    [Fact]
    public void Key_is_established_by_the_scale() => Assert.All(Ask.Questions(_exercise, 6, 60, Scale), question =>
    {
        var tonality = Reader.GetRow(question).Tonality;
        var chords = Reader.GetChords(Reader.GetPart(question, "Tonacja"));
        var scale = chords.SkipLast(1).Select(chord => Assert.Single(chord)).ToList();
        Assert.Equal(Textbook.GetHarmonicScale(tonality).Append(12), scale.Select(key => key - scale[0]));
        Assert.Equal(0, Textbook.AboveTonic(tonality, scale[0]));
        Assert.Equal("T", Textbook.RecognizeFunction(tonality, chords[^1]));
    });

    [Fact]
    public void Key_is_established_by_the_tonic_chord() => Assert.All(Ask.Questions(_exercise, 6, 60, Chord), question =>
    {
        var tonality = Reader.GetRow(question).Tonality;
        var keys = Reader.GetKeys(Reader.GetPart(question, "Tonacja")).Order().ToList();
        Assert.Equal("T", Textbook.RecognizeFunction(tonality, keys));
    });

    [Fact]
    public void Key_is_established_by_the_triad() => Assert.All(Ask.Questions(_exercise, 6, 60, Triad), question =>
    {
        var tonality = Reader.GetRow(question).Tonality;
        var functions = Reader.GetChords(Reader.GetPart(question, "Tonacja")).Select(chord => Textbook.RecognizeFunction(tonality, chord));
        Assert.Equal(new[] { "T", "S", "D", "T" }, functions);
    });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Solution_leads_to_the_tonic(bool bass) => Assert.All(Ask.Questions(_exercise, 6, 140, Scale, bass: bass), question =>
    {
        var row = Reader.GetRow(question);
        var notes = Reader.GetNotes(row);
        var keys = Reader.GetKeys(notes);
        Assert.Equal(question.Score.MaxBy(tone => tone.Start)!.MidiKey, keys[0]);
        Assert.Equal(0, Textbook.AboveTonic(row.Tonality, keys[^1]));

        // Cały ton albo półton: w moll droga omija sekundę zwiększoną między VI a VII stopniem
        Assert.All(keys.Zip(keys.Skip(1)), pair => Assert.InRange(Math.Abs(pair.First - pair.Second), 1, 2));
        Assert.Equal(
            keys.Select(key => Degrees[Array.IndexOf(Textbook.GetHarmonicScale(row.Tonality), Textbook.AboveTonic(row.Tonality, key))]),
            notes.Select(note => note.Caption));
        if (question.Correct.Title == "I")
        {
            Assert.Empty(question.SolutionParts);
        }
        else
        {
            Assert.Equal(keys, Reader.GetKeys(Reader.GetPart(question, "Droga do toniki")));
        }
    });

    [Theory]
    [InlineData("I", "To I stopień, tonika: w a-moll jest to a.")]
    [InlineData("II", "To II stopień: w a-moll jest to h.")]
    [InlineData("III", "To III stopień: w a-moll jest to c.")]
    [InlineData("IV", "To IV stopień, subdominanta: w a-moll jest to d.")]
    [InlineData("V", "To V stopień, dominanta: w a-moll jest to e.")]
    [InlineData("VI", "To VI stopień: w a-moll jest to f.")]
    [InlineData("VII", "To VII stopień, dźwięk prowadzący: w a-moll jest to gis.")]
    public void Explanation_names_the_degree(string degree, string expected)
    {
        var question = Assert.Single(Ask.Questions(_exercise, 6, 1, topics: new[] { degree }, tonality: Textbook.GetKey("a-moll")));
        Assert.Equal(expected, question.Explanation);
    }

    [Theory]
    [InlineData(1, "I, III, V", Scale)]
    [InlineData(2, "I, II, III, IV, V", Scale)]
    [InlineData(3, "I, II, III, IV, V, VI, VII", Scale)]
    [InlineData(4, "I, II, III, IV, V, VI, VII", Triad)]
    [InlineData(6, "I, II, III, IV, V, VI, VII", Triad)]
    public void Material_grows_with_the_class(int classNumber, string topics, string intro)
    {
        var selected = Ask.GetTopics(_exercise, classNumber).Where(topic => topic.IsSelected).Select(topic => topic.Title);
        Assert.Equal(topics, string.Join(", ", selected));
        Assert.Equal(intro, _exercise.GetSetting(Ask.Class(classNumber)).Default.Name);
    }
}
