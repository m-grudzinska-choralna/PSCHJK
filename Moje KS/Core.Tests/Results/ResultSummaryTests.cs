using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Results;

/// <summary>Liczenie wyniku i podpowiedzi z ostatnich odpowiedzi.</summary>
[DisplayName("20. Co już umiem: podsumowanie i podpowiedzi")]
public sealed class ResultSummaryTests
{
    private static readonly DateOnly Day = new(2026, 12, 24);

    private static StudyAnswer[] Right(int count) => Enumerable.Range(0, count).Select(_ => StudyAnswer.Create("dur", null)).ToArray();

    /// <summary>Same różne pomyłki, z których nie wynika żadna podpowiedź.</summary>
    private static StudyAnswer[] Wrong(int count) =>
        Enumerable.Range(0, count).Select(number => StudyAnswer.Create($"pytanie {number}", $"odpowiedź {number}")).ToArray();

    private static ResultSummary Summarize(params StudyAnswer[][] answers) => ResultSummary.Create(answers.SelectMany(part => part).ToList());

    private static StudyAnswer Dictation(int right, int total, int rhythm = 0, int pitch = 0, params string[] missed) =>
        new() { Day = Day, Right = right, Total = total, RhythmMistakes = rhythm, PitchMistakes = pitch, MissedRhythms = missed.Length > 0 ? missed.ToList() : null };

    [Fact]
    public void Without_answers_there_is_nothing_to_say()
    {
        var summary = Summarize();
        Assert.Equal((0, 0, 0.0, false, string.Empty), (summary.Right, summary.Total, summary.Share, summary.IsImproving, summary.Hint));
        Assert.Null(summary.LastDay);
    }

    // Uczeń, który się poprawił, nie może ciągnąć za sobą dawnych błędów
    [Fact]
    public void Only_recent_answers_count()
    {
        var answers = Wrong(20).Concat(Right(30)).ToList();
        answers[^1].Day = Day;
        var summary = ResultSummary.Create(answers);
        Assert.Equal((30, 30, 1.0), (summary.Right, summary.Total, summary.Share));
        Assert.Equal(Day, summary.LastDay);

        summary = Summarize(Right(30), Wrong(3));
        Assert.Equal((27, 30), (summary.Right, summary.Total));
    }

    [Fact]
    public void Dictations_are_counted_by_notes()
    {
        var summary = ResultSummary.Create(Enumerable.Range(0, 5).Select(number => Dictation(number, 14)).ToList());

        // Trzy ostatnie dyktanda, bo dwa mają razem mniej niż 30 nut
        Assert.Equal((2 + 3 + 4, 42), (summary.Right, summary.Total));
    }

    [Theory]
    [InlineData(15, 24, true)]
    [InlineData(24, 27, true)]
    [InlineData(24, 26, false)]
    [InlineData(24, 24, false)]
    [InlineData(24, 15, false)]
    public void Clear_improvement_is_noticed(int before, int now, bool isImproving) =>
        Assert.Equal(isImproving, Summarize(Wrong(30 - before), Right(before), Wrong(30 - now), Right(now)).IsImproving);

    [Fact]
    public void Few_answers_do_not_show_improvement()
    {
        Assert.False(Summarize(Wrong(14), Right(30)).IsImproving);
        Assert.True(Summarize(Wrong(15), Right(30)).IsImproving);
    }

    // „dur>moll” to pytanie o dur i odpowiedź moll, a samo „dur” to dobra odpowiedź
    [Theory]
    [InlineData("dur>moll", "")]
    [InlineData("dur>moll, dur>moll", "Mylisz: dur i moll.")]
    [InlineData("dur>moll, moll>dur", "Mylisz: dur i moll.")]
    [InlineData("moll>dur, moll>dur, dur, dur, dur, moll, moll", "Mylisz: dur i moll.")]
    [InlineData("zm>zw, zw>zm, dur>moll, moll>dur, dur>moll", "Mylisz: dur i moll.")]
    [InlineData("zw>dur, zw>moll", "Poćwicz: zw.")]
    [InlineData("zw>dur, zw>moll, zw, zw, zw", "Poćwicz: zw.")]
    [InlineData("zw>dur, zw>moll, zw, zw, zw, zw", "")]
    [InlineData("a>1, a>2, b>3, b>4, b, c>5, c>6, d>7, d>8, d, d", "Poćwicz: c, a, b.")]
    [InlineData("dur, moll, zm, zw", "")]
    public void Repeated_mistakes_become_a_hint(string answers, string hint)
    {
        var list = answers.Split(", ").Select(item => item.Split('>')).Select(parts => StudyAnswer.Create(parts[0], parts.ElementAtOrDefault(1))).ToArray();
        Assert.Equal(hint, Summarize(list).Hint);

        // Po trzydziestu dobrych odpowiedziach podpowiedź znika
        Assert.Equal(string.Empty, Summarize(list, Right(30)).Hint);
    }

    public static TheoryData<string, string> Dictations => new()
    {
        { "10/12", "" },
        { "10/12 r2 ósemka z kropką i szesnastka", "" },
        { "10/12 r2 ósemka z kropką i szesnastka; 9/12 r3 ósemka z kropką i szesnastka", "Poćwicz rytm: ósemka z kropką i szesnastka." },
        { "8/12 r4 dwie ósemki; 11/12 r1 cztery szesnastki", "Najwięcej pomyłek jest w rytmie." },
        { "6/12 r1 w5 dwie ósemki; 6/12 r1 w5 dwie ósemki", "Najwięcej pomyłek jest w wysokości dźwięków." },
        { "9/12 w3", "" },
        { "8/12 w4", "Najwięcej pomyłek jest w wysokości dźwięków." },
        { "5/12 r3 w4", "" }
    };

    [Theory]
    [MemberData(nameof(Dictations))]
    public void Dictations_show_whether_rhythm_or_pitch_is_harder(string dictations, string hint) =>
        Assert.Equal(hint, ResultSummary.Create(dictations.Split("; ").Select(Read).ToList()).Hint);

    /// <summary>Np. „9/12 r1 w2 dwie ósemki”: 9 nut z 12, jeden błąd w rytmie, dwa w wysokości i grupa zapisana źle.</summary>
    private static StudyAnswer Read(string text)
    {
        var words = text.Split(' ');
        var counts = words[0].Split('/').Select(int.Parse).ToArray();
        int Find(char letter) => words.Skip(1).Where(word => word[0] == letter && word.Length == 2 && char.IsDigit(word[1])).Sum(word => word[1] - '0');
        var missed = string.Join(' ', words.Skip(1).Where(word => !(word.Length == 2 && char.IsDigit(word[1]))));
        return missed.Length > 0 ? Dictation(counts[0], counts[1], Find('r'), Find('w'), missed) : Dictation(counts[0], counts[1], Find('r'), Find('w'));
    }
}
