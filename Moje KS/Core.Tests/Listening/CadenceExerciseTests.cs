using System;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Listening;

[DisplayName("2. Kadencje")]
public sealed class CadenceExerciseTests
{
    private const string Triad = "trójdźwięk (D)";
    private const string Seventh = "z septymą (D7)";
    private const string Mixed = "raz D, raz D7";

    private readonly CadenceExercise _exercise = new(new Random(1));

    /// <summary>Usłyszane funkcje, np. „T S D T”.</summary>
    private static string Listen(EarQuestion question) => string.Join(
        " ", Reader.GetChords(question.Score).Select(chord => Textbook.RecognizeFunction(Reader.GetChordRow(question).Tonality, chord) ?? "?"));

    [Theory]
    [InlineData("mała", "doskonała mała", "T D T, T T D T")]
    [InlineData("wielka", "doskonała wielka", "T S D T")]
    [InlineData("zawieszona", "zawieszona", "T S D, T T D, T T S D")]
    [InlineData("plagalna", "plagalna", "T S T, T T S T")]
    [InlineData("zwodnicza", "zwodnicza", "T D TVI, T S D TVI")]
    public void Cadence_sounds_like_its_name(string topic, string answer, string progressions)
    {
        var questions = Ask.Questions(_exercise, 6, 40, Triad, new[] { topic });
        Assert.All(questions, question => Assert.Equal(answer, question.Correct.Title));
        Assert.Equal(progressions, string.Join(", ", questions.Select(Listen).Distinct().Order(StringComparer.Ordinal)));
    }

    // Septyma wymaga rozwiązania, więc kadencja zawieszona zawsze kończy się zwykłą dominantą
    [Fact]
    public void Dominant_has_a_seventh_only_when_it_resolves() => Assert.All(Ask.Questions(_exercise, 6, 100, Seventh), question =>
    {
        var functions = Listen(question).Split(' ');
        Assert.DoesNotContain("D", functions.SkipLast(1));
        Assert.Equal(question.Correct.Title switch { "zawieszona" => "D", "zwodnicza" => "TVI", _ => "T" }, functions[^1]);
    });

    [Fact]
    public void Mixed_setting_uses_both_dominants()
    {
        var heard = Ask.Questions(_exercise, 6, 40, Mixed, new[] { "wielka" }).Select(Listen).Distinct();
        Assert.Equal(new[] { "T S D T", "T S D7 T" }, heard.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Notation_shows_the_played_chords() => Assert.All(Ask.Questions(_exercise, 6, 60), question =>
    {
        var row = Reader.GetChordRow(question);
        Assert.Equal(Reader.GetChords(question.Score), Reader.GetChords(row));

        // Te same oznaczenia są pod nutami i w zdaniu, np. „°T – °S – D7 – °T”
        Assert.EndsWith($"w {row.Tonality}: {string.Join(" – ", row.Chords.Select(chord => chord.Caption))}.", question.Explanation);
    });

    [Theory]
    [InlineData(5, "mała, wielka, zawieszona", Triad)]
    [InlineData(6, "mała, wielka, zawieszona, plagalna, zwodnicza", Mixed)]
    public void Material_grows_with_the_class(int classNumber, string topics, string setting)
    {
        var selected = Ask.GetTopics(_exercise, classNumber).Where(topic => topic.IsSelected).Select(topic => topic.Title);
        Assert.Equal(topics, string.Join(", ", selected));
        Assert.Equal(setting, _exercise.GetSetting(Ask.Class(classNumber)).Default.Name);
    }
}
