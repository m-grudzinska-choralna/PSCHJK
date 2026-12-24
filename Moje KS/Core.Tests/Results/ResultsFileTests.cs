using System;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Results;

/// <summary>Plik, który przenosi wyniki na inne urządzenie.</summary>
[DisplayName("20. Co już umiem: plik z wynikami")]
public sealed class ResultsFileTests
{
    private static readonly DateOnly Day = new(2026, 12, 24);

    private static string Create()
    {
        var results = new StudyResults { Today = () => Day };
        results.Add(StudyExercise.Get(DictationKind.Intervals, false), StudyAnswer.Create("tercja wielka w górę", "sekunda mała"));
        results.Add(
            StudyExercise.Get(DictationKind.Memory, true),
            new StudyAnswer { Right = 8, Total = 11, RhythmMistakes = 3, MissedRhythms = new() { "ósemka z kropką i szesnastka" } });
        var review = new ReviewProgress { Stars = 23 };
        review.Stickers["sowa"] = 2;
        review.Finished["Notes"] = Day.AddDays(-1);
        review.Cards["umiane"] = new ReviewCardState { Stage = 5, IsLearning = false, Due = Day.AddDays(11), IsMastered = true };
        review.Cards["nowe"] = new ReviewCardState { Steps = 1, Due = Day };
        return ResultsFile.Create(results, review);
    }

    [Fact]
    public void File_contains_everything()
    {
        var file = ResultsFile.Parse(Create())!;
        Assert.Equal(Day, file.Saved);
        Assert.Equal(new[] { "Intervals", "Memory|rytm" }, file.Results.Exercises.Keys);
        var interval = Assert.Single(file.Results.Get(StudyExercise.Get(DictationKind.Intervals, false)));
        Assert.Equal((Day, "tercja wielka w górę", "sekunda mała", 0, 1), (interval.Day, interval.Asked!, interval.Given!, interval.Right, interval.Total));
        var dictation = Assert.Single(file.Results.Get(StudyExercise.Get(DictationKind.Memory, true)));
        Assert.Equal((8, 11, 3, 0), (dictation.Right, dictation.Total, dictation.RhythmMistakes, dictation.PitchMistakes));
        Assert.Equal(new[] { "ósemka z kropką i szesnastka" }, dictation.MissedRhythms!);

        Assert.Equal(23, file.Review.Stars);
        Assert.Equal(2, file.Review.Stickers["sowa"]);
        Assert.Equal(Day.AddDays(-1), file.Review.Finished["Notes"]);

        // Karta umiana na pamięć nie może po wczytaniu wrócić do nauki
        var known = file.Review.Cards["umiane"];
        Assert.Equal((5, false, 0, Day.AddDays(11), true), (known.Stage, known.IsLearning, known.Steps, known.Due, known.IsMastered));
        var learned = file.Review.Cards["nowe"];
        Assert.Equal((0, true, 1, Day, false), (learned.Stage, learned.IsLearning, learned.Steps, learned.Due, learned.IsMastered));
    }

    [Fact]
    public void File_can_be_read_by_a_teacher()
    {
        var text = Create();
        Assert.Contains("ósemka z kropką", text);
        Assert.DoesNotContain("\\u", text);
        Assert.True(text.Split('\n').Length > 20);
    }

    [Theory]
    [InlineData("")]
    [InlineData("to nie jest plik z wynikami")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    public void Foreign_file_is_rejected(string text) => Assert.Null(ResultsFile.Parse(text));

    [Theory]
    [InlineData("\"Program\": \"Moje KS\"", "\"Program\": \"Inny program\"")]
    [InlineData("\"Version\": 1", "\"Version\": 2")]
    [InlineData("\"Right\": 8", "\"Right\": 80")]
    [InlineData("\"Stars\": 23", "\"Stars\": -1")]
    [InlineData("\"sowa\": 2", "\"sowa\": \"dwie\"")]
    [InlineData("\"Saved\": \"2026-12-24\"", "\"Saved\": \"dzisiaj\"")]
    public void Changed_file_is_rejected(string from, string to)
    {
        var text = Create();
        Assert.Contains(from, text);
        Assert.NotNull(ResultsFile.Parse(text));
        Assert.Null(ResultsFile.Parse(text.Replace(from, to)));
    }

    [Theory]
    [InlineData("Results")]
    [InlineData("Review")]
    [InlineData("Stickers")]
    [InlineData("Cards")]
    [InlineData("umiane")]
    [InlineData("Finished")]
    [InlineData("Exercises")]
    public void File_with_a_missing_part_is_rejected(string part)
    {
        var node = System.Text.Json.Nodes.JsonNode.Parse(Create())!;
        var parent = new[] { node, node["Results"]!, node["Review"]!, node["Review"]!["Cards"]! }.Single(item => item.AsObject().ContainsKey(part));
        parent[part] = null;
        Assert.Null(ResultsFile.Parse(node.ToJsonString()));
    }
}
