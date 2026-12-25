using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.Knowledge;

/// <summary>Czy to, co słychać, naprawdę jest głośniejsze, szybsze albo krótsze.</summary>
[DisplayName("10. Znaki i określenia: sposób zagrania ze słuchu")]
public sealed class PerformanceExerciseTests
{
    private const int Count = 24;

    private static IReadOnlyList<EarQuestion> GetQuestions(string topic, int classNumber = 6, int seed = 5) =>
        Ask.Questions(new PerformanceExercise(new Random(seed)), classNumber, Count, topics: new[] { topic });

    // Bez ostatniej nuty, która jest dłuższa
    private static List<double> GetGaps(IReadOnlyList<NoteSound.ScoreTone> score) =>
        score.Zip(score.Skip(1), (first, second) => second.Start - first.Start).ToList();

    [Theory]
    [InlineData(1, "głośność, szybkość")]
    [InlineData(3, "głośność, szybkość, artykulacja, crescendo")]
    [InlineData(4, "głośność, szybkość, artykulacja, crescendo, zmiany tempa, rodzaj tempa")]
    public void Topics_of_the_class(int classNumber, string topics) =>
        Assert.Equal(topics, string.Join(", ", Ask.GetTopics(new PerformanceExercise(), classNumber).Select(topic => topic.Title)));

    [Theory]
    [InlineData("głośność", "głośniej ciszej")]
    [InlineData("szybkość", "szybciej wolniej")]
    [InlineData("artykulacja", "legato staccato")]
    [InlineData("crescendo", "crescendo diminuendo bez_zmian")]
    [InlineData("zmiany tempa", "accelerando ritardando bez_zmian")]
    [InlineData("rodzaj tempa", "wolne umiarkowane szybkie")]
    public void Every_answer_is_right_equally_often(string topic, string answers)
    {
        var titles = answers.Split(' ').Select(answer => answer.Replace('_', ' ')).ToList();
        var questions = GetQuestions(topic);
        Assert.All(questions, question => Assert.Equal(titles, question.Answers.Select(answer => answer.Title)));
        Assert.All(titles, title => Assert.Equal(Count / titles.Count, questions.Count(question => question.Correct.Title == title)));

        // Same ćwierćnuty z długą nutą na końcu, bez pauz
        Assert.All(questions, question =>
        {
            var score = question.Parts.Count > 0 ? question.Parts[0].Score : question.Score;
            Assert.InRange(score.Count, 4, 9);
            Assert.True(score.Select(tone => tone.MidiKey).Distinct().Count() > 1);
        });
        Assert.True(questions.Select(question => string.Join(" ", Reader.GetKeys(question.Score))).Distinct().Count() > Count / 2);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(6)]
    public void Second_time_is_louder_or_softer(int classNumber)
    {
        foreach (var question in GetQuestions("głośność", classNumber))
        {
            var (first, second) = (Reader.GetPart(question, "Pierwszy raz"), Reader.GetPart(question, "Drugi raz"));
            Assert.Equal(first.Select(tone => (tone.MidiKey, tone.Start)), second.Select(tone => (tone.MidiKey, tone.Start)));
            var ratio = second[0].Gain / first[0].Gain;
            Assert.True(question.Correct.Title == "głośniej" ? ratio > 3 : ratio < 1.0 / 3);
            Assert.Equal($"Za drugim razem było {question.Correct.Title}.", question.Explanation);
            Assert.Equal(first.Concat(second).Select(tone => (tone.MidiKey, tone.Gain)), question.Score.OrderBy(tone => tone.Start).Select(tone => (tone.MidiKey, tone.Gain)));
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(6)]
    public void Second_time_is_faster_or_slower(int classNumber)
    {
        foreach (var question in GetQuestions("szybkość", classNumber))
        {
            var (first, second) = (Reader.GetPart(question, "Pierwszy raz"), Reader.GetPart(question, "Drugi raz"));
            Assert.Equal(first.Select(tone => (tone.MidiKey, tone.Gain)), second.Select(tone => (tone.MidiKey, tone.Gain)));
            var ratio = GetGaps(first)[0] / GetGaps(second)[0];
            Assert.True(question.Correct.Title == "szybciej" ? ratio > 1.5 : ratio < 1 / 1.5);
            Assert.Equal($"Za drugim razem było {question.Correct.Title}.", question.Explanation);
        }
    }

    // „Graj wolniej” zmieniałoby odpowiedź na pytanie o tempo
    [Fact]
    public void It_is_always_played_in_the_right_tempo()
    {
        var student = new Student(5, DictationKind.Intervals);
        Assert.True(student.Screen.IsSlowerVisible);
        student.Screen.IsSlower = true;
        student.Open(DictationKind.Performance);
        Assert.False(student.Screen.IsSlowerVisible);
        student.Screen.TogglePlaybackCommand.Execute(null);
        Assert.Equal(student.Screen.Question!.Score, student.Screen.LastScore);
    }

    [Fact]
    public void Articulation_changes_only_the_length_of_the_notes()
    {
        foreach (var question in GetQuestions("artykulacja"))
        {
            var share = question.Score[0].Seconds / GetGaps(question.Score)[0];
            Assert.True(question.Correct.Title == "legato" ? share >= 1 : share < 0.35);
            Assert.Equal(question.Correct.Title == "legato" ? "To legato, czyli płynnie." : "To staccato, czyli krótko, z przerwami.", question.Explanation);
        }
    }

    [Fact]
    public void Loudness_changes_in_one_direction()
    {
        foreach (var question in GetQuestions("crescendo"))
        {
            var gains = question.Score.Select(tone => tone.Gain).ToList();
            switch (question.Correct.Title)
            {
                case "crescendo":
                    Assert.Equal(gains.Order(), gains);
                    Assert.True(gains[^1] > 5 * gains[0]);
                    break;
                case "diminuendo":
                    Assert.Equal(gains.OrderDescending(), gains);
                    Assert.True(gains[0] > 5 * gains[^1]);
                    break;
                default:
                    Assert.Single(gains.Distinct());
                    Assert.Equal("Od początku do końca nic się nie zmieniło.", question.Explanation);
                    break;
            }
        }
    }

    [Fact]
    public void Tempo_changes_in_one_direction()
    {
        foreach (var question in GetQuestions("zmiany tempa"))
        {
            var gaps = GetGaps(question.Score);
            switch (question.Correct.Title)
            {
                case "accelerando":
                    Assert.Equal(gaps.OrderDescending(), gaps);
                    Assert.True(gaps[0] > 1.5 * gaps[^1]);
                    break;
                case "ritardando":
                    Assert.Equal(gaps.Order(), gaps);
                    Assert.True(gaps[^1] > 1.5 * gaps[0]);
                    break;
                default:
                    Assert.All(gaps, gap => Assert.Equal(gaps[0], gap, precision: 6));
                    break;
            }
        }
    }

    [Fact]
    public void Kind_of_tempo_is_easy_to_tell()
    {
        foreach (var question in GetQuestions("rodzaj tempa"))
        {
            var tempo = 60 / GetGaps(question.Score)[0];
            var (from, to) = question.Correct.Title switch { "wolne" => (40, 60), "umiarkowane" => (76, 108), _ => (140, 180) };
            Assert.InRange(tempo, from, to);
            Assert.StartsWith($"To tempo {question.Correct.Title}, np. ", question.Explanation);
        }
    }
}
