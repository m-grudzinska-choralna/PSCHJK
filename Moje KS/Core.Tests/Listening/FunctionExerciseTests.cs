using System;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Listening;

[DisplayName("2. Funkcje harmoniczne")]
public sealed class FunctionExerciseTests
{
    private readonly FunctionExercise _exercise = new(new Random(1));

    [Fact]
    public void Asked_chord_follows_the_triad_and_has_the_answered_function() => Assert.All(Ask.Questions(_exercise, 6, 100), question =>
    {
        var tonality = Reader.GetChordRow(question).Tonality;
        var functions = Reader.GetChords(question.Score).Select(chord => Textbook.RecognizeFunction(tonality, chord));
        Assert.Equal(new[] { "T", "S", "D", "T", question.Correct.Title }, functions);
    });

    // Dominanta domaga się rozwiązania, więc po odpowiedzi słychać i widać też tonikę
    [Fact]
    public void Solution_resolves_the_chord() => Assert.All(Ask.Questions(_exercise, 6, 100), question =>
    {
        var row = Reader.GetChordRow(question);
        var written = Reader.GetChords(row);
        Assert.Equal(Reader.GetChords(Reader.GetPart(question, "Sam akord")).Single(), written[0]);
        if (question.Correct.Title == "T")
        {
            Assert.Single(written);
            Assert.Empty(question.SolutionParts);
            return;
        }

        Assert.Equal("T", Textbook.RecognizeFunction(row.Tonality, written[1]));
        Assert.Equal(written, Reader.GetChords(Reader.GetPart(question, "Rozwiązanie")));
    });

    [Theory]
    [InlineData(4, "T, S, D")]
    [InlineData(5, "T, S, D, D7")]
    [InlineData(6, "T, S, D, D7")]
    public void Dominant_seventh_joins_in_class_5(int classNumber, string expected) =>
        Assert.Equal(expected, string.Join(", ", Ask.GetTopics(_exercise, classNumber).Select(topic => topic.Title)));

    [Theory]
    [InlineData("T", "To tonika (°T) w e-moll.")]
    [InlineData("S", "To subdominanta (°S) w e-moll.")]
    [InlineData("D", "To dominanta (D) w e-moll.")]
    [InlineData("D7", "To dominanta septymowa (D7) w e-moll.")]
    public void Chosen_key_is_used(string topic, string expected)
    {
        var question = Assert.Single(Ask.Questions(_exercise, 6, 1, topics: new[] { topic }, tonality: Textbook.GetKey("e-moll")));
        Assert.Equal(expected, question.Explanation);
    }
}
