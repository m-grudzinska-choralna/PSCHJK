using System;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Listening;

/// <summary>Interwały i trójdźwięki, które przeszły na wspólne serie pytań z punktów 1–6.</summary>
[DisplayName("Interwały i trójdźwięki")]
public sealed class HarmonyExerciseTests
{
    private const string Upwards = "kolejno w górę";

    /// <summary>Nazwa na karcie i odległości kolejnych dźwięków od najniższego w półtonach.</summary>
    public static TheoryData<bool, string, int[]> Answers => new()
    {
        { false, "1", new[] { 0 } }, { false, "2>", new[] { 1 } }, { false, "2", new[] { 2 } }, { false, "3>", new[] { 3 } },
        { false, "3", new[] { 4 } }, { false, "4", new[] { 5 } }, { false, "4< 5>", new[] { 6 } }, { false, "5", new[] { 7 } },
        { false, "6>", new[] { 8 } }, { false, "6", new[] { 9 } }, { false, "7", new[] { 10 } }, { false, "7<", new[] { 11 } },
        { false, "8", new[] { 12 } },
        { true, "dur", new[] { 4, 7 } }, { true, "moll", new[] { 3, 7 } }, { true, "zm", new[] { 3, 6 } }, { true, "zw", new[] { 4, 8 } },
        { true, "dur 6", new[] { 3, 8 } }, { true, "moll 6", new[] { 4, 9 } }, { true, "dur 6/4", new[] { 5, 9 } },
        { true, "moll 6/4", new[] { 5, 8 } }, { true, "D7", new[] { 4, 7, 10 } }
    };

    [Theory]
    [MemberData(nameof(Answers))]
    public void Notes_match_the_answer(bool isChords, string title, int[] expected)
    {
        foreach (var bass in new[] { false, true })
        {
            Assert.All(Ask.Questions(new HarmonyExercise(isChords, new Random(1)), 6, 20, Upwards, new[] { title }, bass: bass), question =>
            {
                var keys = Reader.GetKeys(question.Score);
                Assert.Equal(expected, keys.Skip(1).Select(key => key - keys[0]));
                Assert.Equal(keys, Reader.GetKeys(Reader.GetNotes(Reader.GetRow(question))));
            });
        }
    }

    [Theory]
    [InlineData("kolejno w górę", 2)]
    [InlineData("kolejno w dół", 2)]
    [InlineData("razem", 1)]
    [InlineData("kolejno, potem razem", 3)]
    public void Setting_changes_the_way_of_playing(string setting, int sounds)
    {
        var questions = Ask.Questions(new HarmonyExercise(isChords: false, new Random(1)), 6, 20, setting, new[] { "3", "5" });
        Assert.All(questions, question =>
        {
            Assert.Equal(sounds, Reader.GetChords(question.Score).Count);
            var keys = Reader.GetKeys(question.Score);
            Assert.Equal(setting == "kolejno w dół", keys[0] > keys[1]);
        });
    }

    // Młodszy uczeń nie przeczytałby zapisu w rodzaju des – as
    [Theory]
    [InlineData(false, 1)]
    [InlineData(false, 3)]
    [InlineData(true, 1)]
    [InlineData(true, 3)]
    public void Notation_is_simple_in_classes_1_to_3(bool isChords, int classNumber) => Assert.All(
        Ask.Questions(new HarmonyExercise(isChords, new Random(1)), classNumber, 200),
        question => Assert.True(Reader.GetNotes(Reader.GetRow(question)).Count(note => note.Note.ChromaticSign != "none") <= 1));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Notes_are_never_spelled_oddly(bool isChords) => Assert.All(
        Ask.Questions(new HarmonyExercise(isChords, new Random(1)), 6, 300),
        question => Assert.DoesNotContain(
            Reader.GetNotes(Reader.GetRow(question)), note => note.Note.LetterName is "ces" or "fes" or "eis" or "his" || note.Note.ChromaticSign.StartsWith("double")));
}
