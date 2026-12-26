using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Listening;

/// <summary>Zasady wspólne dla wszystkich ćwiczeń z odpowiedziami na kartach.</summary>
[DisplayName("Wspólne zasady ćwiczeń")]
public sealed class EarExerciseTests
{
    private const string Features = "Cechy melodii";
    private const string Playing = "Jak to zagrano?";
    private const string Works = "Faktura i forma";

    private static readonly Dictionary<string, Func<Random, EarExercise>> Exercises = new()
    {
        ["Interwały"] = random => new HarmonyExercise(isChords: false, random),
        ["Trójdźwięki"] = random => new HarmonyExercise(isChords: true, random),
        ["Gamy"] = random => new ScaleExercise(random),
        ["Stopnie gamy"] = random => new DegreeExercise(random),
        ["Funkcje harmoniczne"] = random => new FunctionExercise(random),
        ["Kadencje"] = random => new CadenceExercise(random),
        [Features] = random => new MelodyFeatureExercise(random),
        ["Początek i koniec"] = random => new MelodyEndsExercise(random),
        ["Jaki to instrument?"] = random => new InstrumentExercise(random),
        ["Prawda czy fałsz?"] = random => new TrueOrFalseExercise(random),
        ["Który zapis?"] = random => new WhichNotationExercise(random),
        ["Takie same czy różne?"] = random => new SameOrDifferentExercise(random),
        ["Ile razy?"] = random => new HowManyExercise(random),
        [Playing] = random => new PerformanceExercise(random),
        [Works] = random => new WorkExercise(random),
        ["Głosy i zespoły"] = random => new VoicesExercise(random),
        ["Tańce narodowe"] = random => new DancesExercise(random),
        ["Jaka to epoka?"] = random => new EpochSoundsExercise(random),
        ["Instrumenty ludowe"] = random => new FolkExercise(random)
    };

    /// <summary>Każde ćwiczenie we wszystkich klasach, dla których jest przeznaczone.</summary>
    public static TheoryData<string, int> Cases => CreateCases(_ => true);

    /// <summary>Tylko te, w których odpowiedzi to pozycje listy „Pytaj o”, a nie np. „Prawda” i „Fałsz”.</summary>
    public static TheoryData<string, int> RecognitionCases => CreateCases(info => info.Group == ExerciseGroup.Listening);

    private static TheoryData<string, int> CreateCases(Func<DictationKindInfo, bool> isIncluded)
    {
        var cases = new TheoryData<string, int>();
        foreach (var info in Exercises.Keys.Select(name => DictationKindInfo.All.Single(kind => kind.Title == name)).Where(isIncluded))
        {
            for (var number = info.FromClass; number <= 6; number++)
            {
                cases.Add(info.Title, number);
            }
        }

        return cases;
    }

    private static bool IsListOfQuestions(string name) => name is Features or Playing or Works;

    private static EarExercise Create(string name) => Exercises[name](new Random(1));

    private static IReadOnlyList<string?> GetSettings(EarExercise exercise, int classNumber) =>
        exercise.GetSetting(Ask.Class(classNumber))?.Items.Select(item => (string?)item.Name).ToList() ?? new List<string?> { null };

    private static IReadOnlyList<string> GetAllTopics(EarExercise exercise, int classNumber, string? setting = null) =>
        Ask.GetTopics(exercise, classNumber, setting).Select(topic => topic.Title).ToList();

    // Nowe ćwiczenie trzeba dopisać do listy powyżej
    [Fact]
    public void Every_series_from_the_menu_is_tested() => Assert.Equal(
        DictationKindInfo.All.Where(kind => kind.Mode == DictationMode.Series).Select(kind => kind.Title).Order(), Exercises.Keys.Order());

    [Theory]
    [MemberData(nameof(Cases))]
    public void Question_is_complete(string name, int classNumber)
    {
        const int count = 6;
        var exercise = Create(name);
        foreach (var setting in GetSettings(exercise, classNumber))
        {
            var topics = GetAllTopics(exercise, classNumber, setting);
            foreach (var bass in exercise.HasClef ? new[] { false, true } : new[] { false })
            {
                Assert.All(Ask.Questions(exercise, classNumber, count, setting, topics, bass: bass), question =>
                {
                    Assert.Single(question.Answers, answer => answer == question.Correct);
                    Assert.True(question.Answers.Count >= 2);
                    Assert.Equal(question.Answers.Count, question.Answers.Select(answer => answer.Title).Distinct().Count());
                    Assert.EndsWith("?", question.Text);
                    Assert.EndsWith(".", question.Explanation);
                    Assert.True(question.IsRead || question.Score.Count > 0);
                    AssertPlayable(question.Score);
                    Assert.All(question.Parts.Concat(question.SolutionParts), part => AssertPlayable(part.Score));
                });
            }
        }
    }

    private static void AssertPlayable(IReadOnlyList<NoteSound.ScoreTone> score)
    {
        Assert.Equal(0, score.Select(tone => tone.Start).DefaultIfEmpty().Min());
        Assert.All(score, tone =>
        {
            Assert.True(tone.Seconds > 0);
            Assert.InRange(tone.Gain, 0.01, 1);

            // Klawiatura fortepianu; nagranie nie ma jednej wysokości
            Assert.True(tone.Clip is not null || tone.MidiKey is >= 21 and <= 108);
        });
    }

    [Theory]
    [MemberData(nameof(RecognitionCases))]
    public void Topics_come_equally_often_and_never_twice_in_a_row(string name, int classNumber)
    {
        const int rounds = 3;
        var exercise = Create(name);
        var topics = GetAllTopics(exercise, classNumber);

        // W cechach melodii i w sposobie grania pozycją listy jest samo pytanie, a w pozostałych ćwiczeniach odpowiedź
        var asked = Ask.Questions(exercise, classNumber, rounds * topics.Count, topics: topics)
            .Select(question => IsListOfQuestions(name) ? question.Text + question.Answers[0].Code : question.Correct.Code)
            .ToList();
        Assert.Equal(Enumerable.Repeat(rounds, topics.Count), asked.GroupBy(topic => topic).Select(group => group.Count()));
        Assert.DoesNotContain(asked.Zip(asked.Skip(1)), pair => pair.First == pair.Second);
    }

    [Theory]
    [MemberData(nameof(RecognitionCases))]
    public void Only_selected_topics_are_asked(string name, int classNumber)
    {
        var exercise = Create(name);
        var available = Ask.GetTopics(exercise, classNumber);
        var selected = IsListOfQuestions(name) ? available.Take(1).ToList() : new List<EarTopic> { available[0], available[^1] };
        var questions = Ask.Questions(exercise, classNumber, 8, topics: selected.Select(topic => topic.Title).ToList());
        if (IsListOfQuestions(name))
        {
            Assert.Single(questions.Select(question => question.Text).Distinct());
            return;
        }

        Assert.All(questions, question => Assert.Equal(selected.Select(topic => topic.Code), question.Answers.Select(answer => answer.Code)));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Exercise_starts_without_changing_options(string name, int classNumber)
    {
        var exercise = Create(name);
        Assert.All(GetSettings(exercise, classNumber), setting =>
        {
            var topics = Ask.GetTopics(exercise, classNumber, setting);
            Assert.True(topics.Count(topic => topic.IsSelected) >= exercise.MinTopics);
            Assert.Equal(topics.Count, topics.Select(topic => topic.Title).Distinct().Count());
        });

        if (exercise.GetSetting(Ask.Class(classNumber)) is { } options)
        {
            Assert.Contains(options.Default, options.Items);
        }
    }
}
