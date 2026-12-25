using System;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Results;

/// <summary>Zapamiętywanie odpowiedzi w przeglądarce.</summary>
[DisplayName("20. Co już umiem: zapamiętywanie odpowiedzi")]
public sealed class StudyResultsTests : IDisposable
{
    private const string DamagedKey = StudyResults.Key + "-uszkodzone";

    private static readonly DateOnly Day = new(2026, 12, 24);
    private static readonly StudyExercise Intervals = StudyExercise.Get(DictationKind.Intervals, isRhythmOnly: false);
    private static readonly StudyExercise Rhythm = StudyExercise.Get(DictationKind.Rhythm, isRhythmOnly: true);

    private readonly Storage _storage = new();

    public void Dispose() => _storage.Dispose();

    private static StudyResults Load(DateOnly today)
    {
        var results = StudyResults.Load();
        results.Today = () => today;
        return results;
    }

    private static StudyAnswer[] CreateAnswers(int from, int count) =>
        Enumerable.Range(from, count).Select(number => StudyAnswer.Create($"pytanie {number}", null)).ToArray();

    [Fact]
    public void Answers_come_back_after_restart()
    {
        Load(Day).Add(Intervals, StudyAnswer.Create("kwarta czysta", null), StudyAnswer.Create("kwinta czysta", "kwarta czysta"));
        Load(Day.AddDays(2)).Add(
            Rhythm, new StudyAnswer { Right = 7, Total = 9, RhythmMistakes = 2, PitchMistakes = 1, MissedRhythms = new() { "dwie ósemki" } });

        var results = Load(Day.AddDays(3));
        Assert.Equal(3, results.Count);
        Assert.Equal(
            new[] { (Day, "kwarta czysta", null, 1, 1), (Day, "kwinta czysta", (string?)"kwarta czysta", 0, 1) },
            results.Get(Intervals).Select(answer => (answer.Day, answer.Asked!, answer.Given, answer.Right, answer.Total)));
        var dictation = Assert.Single(results.Get(Rhythm));
        Assert.Equal((Day.AddDays(2), null, 7, 9), (dictation.Day, dictation.Asked, dictation.Right, dictation.Total));
        Assert.Equal((2, 1, "dwie ósemki"), (dictation.RhythmMistakes, dictation.PitchMistakes, Assert.Single(dictation.MissedRhythms!)));
        Assert.Empty(results.Get(StudyExercise.Get(ReviewKind.Notes)));
    }

    [Fact]
    public void Only_the_newest_answers_stay()
    {
        var results = Load(Day);
        results.Add(Intervals, CreateAnswers(1, StudyResults.Limit - 1));
        results.Add(Rhythm, CreateAnswers(1, 3));
        results.Add(Intervals, CreateAnswers(StudyResults.Limit, 4));

        var answers = Load(Day).Get(Intervals);
        Assert.Equal(StudyResults.Limit, answers.Count);
        Assert.Equal("pytanie 4", answers[0].Asked);
        Assert.Equal($"pytanie {StudyResults.Limit + 3}", answers[^1].Asked);
        Assert.Equal(3, Load(Day).Get(Rhythm).Count);
    }

    [Fact]
    public void Exam_results_come_back_after_restart()
    {
        Load(Day).AddExam(31, 50);
        Load(Day.AddDays(7)).AddExam(44, 50);
        Assert.Equal(
            new[] { (Day, 31, 50), (Day.AddDays(7), 44, 50) }, Load(Day.AddDays(8)).Exams.Select(exam => (exam.Day, exam.Points, exam.MaxPoints)));

        // Stara wersja programu zapisywała wyniki bez testów
        _storage.Saved[StudyResults.Key] = """{"Exercises":{}}""";
        Assert.Empty(StudyResults.Load().Exams);
        _storage.Saved[StudyResults.Key] = """{"Exercises":{},"Exams":[{"Day":"2026-12-24","Points":51,"MaxPoints":50}]}""";
        Assert.Empty(StudyResults.Load().Exams);
        Assert.True(_storage.Saved.ContainsKey(DamagedKey));
    }

    [Fact]
    public void Exam_results_are_in_the_file()
    {
        var results = Load(Day);
        results.AddExam(31, 50);
        var other = Load(Day.AddDays(1));
        other.AddExam(2, 50);
        other.Replace(ResultsFile.Parse(ResultsFile.Create(results, new ReviewProgress()))!.Results);
        Assert.Equal((Day, 31, 50), Assert.Single(other.Exams.Select(exam => (exam.Day, exam.Points, exam.MaxPoints))));
        Assert.Single(StudyResults.Load().Exams);
    }

    // Np. dyktando, w którym jedyna nuta była podana
    [Fact]
    public void Dictation_with_nothing_to_write_is_not_counted()
    {
        var results = Load(Day);
        results.Add(Intervals, new StudyAnswer { Right = 0, Total = 0 });
        Assert.Equal(0, results.Count);
        Assert.Empty(results.Exercises);
        Assert.Empty(_storage.Saved);
    }

    [Theory]
    [InlineData("to nie są wyniki")]
    [InlineData("null")]
    [InlineData("""{"Exercises":null}""")]
    [InlineData("""{"Exercises":{"Intervals":null}}""")]
    [InlineData("""{"Exercises":{"Intervals":[null]}}""")]
    [InlineData("""{"Exercises":{"Intervals":[{"Day":"2026-12-24","Right":3,"Total":2}]}}""")]
    [InlineData("""{"Exercises":{"Intervals":[{"Day":"2026-12-24","Right":-1,"Total":2}]}}""")]
    [InlineData("""{"Exercises":{"Intervals":[{"Day":"2026-12-24","Right":0,"Total":0}]}}""")]
    [InlineData("""{"Exercises":{"Intervals":[{"Day":"wczoraj","Right":1,"Total":1}]}}""")]
    public void Damaged_results_are_put_aside(string text)
    {
        _storage.Saved[StudyResults.Key] = text;
        var results = Load(Day);
        Assert.Equal(0, results.Count);
        Assert.Equal(text, _storage.Saved[DamagedKey]);

        results.Add(Intervals, CreateAnswers(1, 1));
        Assert.Single(Load(Day).Get(Intervals));
        Assert.Equal(text, _storage.Saved[DamagedKey]);
    }

    [Fact]
    public void Browser_without_permission_to_save_is_reported()
    {
        var results = Load(Day);
        _storage.CanWrite = false;
        results.Add(Intervals, CreateAnswers(1, 2));
        Assert.True(results.IsSaveFailing);
        Assert.Equal(2, results.Get(Intervals).Count);

        _storage.CanWrite = true;
        results.Add(Intervals, CreateAnswers(3, 1));
        Assert.False(results.IsSaveFailing);
        Assert.Equal(3, Load(Day).Get(Intervals).Count);
    }

    // W Windows i w testach nie ma pamięci przeglądarki, więc nie ma też o czym ostrzegać
    [Fact]
    public void Program_without_storage_remembers_until_it_is_closed()
    {
        (ReviewStorage.Read, ReviewStorage.Write) = (null, null);
        var results = Load(Day);
        results.Add(Intervals, CreateAnswers(1, 2));
        Assert.Equal(2, results.Get(Intervals).Count);
        Assert.False(results.IsSaveFailing);
        Assert.Empty(Load(Day).Get(Intervals));
    }

    [Fact]
    public void Today_is_the_real_date_unless_a_test_sets_it()
    {
        // Wczytanie nie może zgubić daty: generator JSON ustawiałby tu null
        Load(Day).Add(Intervals, CreateAnswers(1, 1));
        var before = DateOnly.FromDateTime(DateTime.Now);
        var today = StudyResults.Load().Today();
        Assert.InRange(today, before, DateOnly.FromDateTime(DateTime.Now));
    }
}
