using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.ViewModels;
using KsztalcenieSluchu.Tests.Views;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Knowledge;

/// <summary>Czy w tańcu naprawdę słychać jego metrum, tempo, rytm i akcenty.</summary>
[DisplayName("23c. Tańce narodowe")]
public sealed class DancesTests
{
    private const int Count = 50;

    private static readonly string[] Names = { "krakowiak", "kujawiak", "mazur", "oberek", "polonez" };

    /// <summary>To, co ma być słychać: długość taktu w sekundach, a rytm i akcenty w ósemkach.</summary>
    private sealed record Expected(string Metre, double From, double To, string Typical, double[] Accents, int Bars, bool IsMinor, string Features);

    private static readonly Dictionary<string, Expected> Dances = new()
    {
        ["krakowiak"] = new("2/4", 0.8, 1.05, "1 2 1", new[] { 0d, 1 }, 16, false, "na dwa, szybki, z synkopami"),
        ["kujawiak"] = new("3/4", 1.6, 2.1, "1 1 2 2", new[] { 0d }, 8, true, "na trzy, wolny i śpiewny, często w moll"),
        ["mazur"] = new("3/4", 0.95, 1.2, "1.5 0.5 2 2", new[] { 2d, 4 }, 8, false, "na trzy, szybki, z akcentem na drugiej albo trzeciej mierze"),
        ["oberek"] = new("3/8", 0.5, 0.7, "0.5 0.5 1 1", new[] { 0d }, 16, false, "na trzy, najszybszy ze wszystkich, wirowy"),
        ["polonez"] = new("3/4", 1.8, 2.1, "1 0.5 0.5 1 1 1 1", new[] { 0d }, 8, false, "na trzy, uroczysty, w umiarkowanym tempie")
    };

    private static IReadOnlyList<EarQuestion> GetQuestions(int seed = 9) => Ask.Questions(new DancesExercise(new Random(seed)), 5, Count);

    private static List<NoteSound.ScoreTone> GetMelody(IEnumerable<NoteSound.ScoreTone> score) => score.Where(tone => tone.Timbre == NoteTimbre.Violin).ToList();

    private static List<NoteSound.ScoreTone> GetAccompaniment(IEnumerable<NoteSound.ScoreTone> score) => score.Where(tone => tone.Timbre is null).ToList();

    /// <summary>Długość ósemki w sekundach: z długości całego towarzyszenia, bo ono się powtarza.</summary>
    private static double GetEighth(EarQuestion question)
    {
        var dance = Dances[question.Correct.Title];
        return GetBar(question) / (dance.Metre == "2/4" ? 4 : dance.Metre == "3/8" ? 3 : 6);
    }

    // Najniższy dźwięk na początku taktu wraca co takt, więc odstęp między początkami akordów w następnych taktach to długość taktu
    private static double GetBar(EarQuestion question)
    {
        var starts = GetAccompaniment(question.Score).Select(tone => Math.Round(tone.Start, 5)).Distinct().Order().ToList();
        return starts[starts.Count / Dances[question.Correct.Title].Bars];
    }

    [Fact]
    public void Dances_start_in_the_fifth_class()
    {
        Assert.Empty(Ask.GetTopics(new DancesExercise(), 4));
        Assert.Equal(Names, Ask.GetTopics(new DancesExercise(), 5).Select(topic => topic.Title));
        Assert.All(Ask.GetTopics(new DancesExercise(), 6), topic => Assert.Equal(Dances[topic.Title].Features, topic.Description));
    }

    [Fact]
    public void Every_dance_comes_equally_often()
    {
        var questions = GetQuestions();
        Assert.All(questions, question =>
        {
            Assert.Equal("Jaki to taniec?", question.Text);
            Assert.Equal(Names, question.Answers.Select(answer => answer.Title));

            // Karty nie podpowiadają, na co zwrócić uwagę
            Assert.All(question.Answers, answer => Assert.Empty(answer.Description));
            Assert.Equal($"To {question.Correct.Title}: {Dances[question.Correct.Title].Features}.", question.Explanation);
        });
        Assert.All(Names, name => Assert.Equal(Count / 5, questions.Count(question => question.Correct.Title == name)));
        Assert.True(questions.Select(question => string.Join(" ", Reader.GetKeys(question.Score))).Distinct().Count() == Count);
    }

    [Fact]
    public void Metre_and_tempo_are_typical_for_the_dance()
    {
        foreach (var question in GetQuestions())
        {
            var dance = Dances[question.Correct.Title];
            var bar = GetBar(question);
            Assert.InRange(bar, dance.From, dance.To);

            // W każdym takcie jest to samo towarzyszenie, a bas na początku
            var accompaniment = GetAccompaniment(question.Score);
            var patterns = accompaniment.GroupBy(tone => (int)Math.Floor(tone.Start / bar + 0.001))
                .Select(group => string.Join(" ", group.Select(tone => Math.Abs(Math.Round(tone.Start / bar - group.Key, 3))))).ToList();
            Assert.Equal(dance.Bars, patterns.Count);
            Assert.Single(patterns.Distinct());
            var lowest = accompaniment.Where(tone => Math.Abs(tone.Start / bar - Math.Round(tone.Start / bar)) < 0.001).ToList();
            Assert.Equal(dance.Bars, lowest.Count);
            Assert.InRange(question.Score.Max(tone => tone.Start + tone.Seconds), 8, 18);
        }
    }

    // Rytm towarzyszenia poloneza to ósemka, dwie szesnastki i cztery ósemki
    [Theory]
    [InlineData("krakowiak", "0 1 2 3")]
    [InlineData("kujawiak", "0 2 4")]
    [InlineData("mazur", "0 2 4")]
    [InlineData("oberek", "0 1 2")]
    [InlineData("polonez", "0 1 1.5 2 3 4 5")]
    public void Accompaniment_has_the_right_rhythm(string name, string starts)
    {
        var question = GetQuestions().First(question => question.Correct.Title == name);
        var (bar, eighth) = (GetBar(question), GetEighth(question));
        Assert.Equal(starts, string.Join(" ", GetAccompaniment(question.Score).Where(tone => tone.Start < bar - 0.001).Select(tone => Math.Round(tone.Start / eighth, 2)).Distinct()));
    }

    [Fact]
    public void Typical_rhythm_comes_back_and_accents_are_heard()
    {
        foreach (var question in GetQuestions())
        {
            var dance = Dances[question.Correct.Title];
            var (bar, eighth) = (GetBar(question), GetEighth(question));
            var melody = GetMelody(question.Score);
            Assert.InRange(melody.Min(tone => tone.MidiKey), 60, 80);
            Assert.InRange(melody.Max(tone => tone.MidiKey), 64, 80);
            var bars = melody.GroupBy(tone => (int)Math.Floor(tone.Start / bar + 0.001)).OrderBy(group => group.Key).ToList();
            Assert.Equal(dance.Bars, bars.Count);
            for (var index = 0; index < bars.Count; index++)
            {
                var starts = bars[index].Select(tone => Math.Round((tone.Start - index * bar) / eighth, 2)).ToList();
                var length = Math.Round(bar / eighth);
                var rhythm = string.Join(" ", starts.Skip(1).Append(length).Zip(starts, (next, start) => Math.Round(next - start, 2)));

                // Pierwszy i trzeci takt każdego zdania
                Assert.True(index % 2 == 1 || rhythm == dance.Typical, $"{question.Correct.Title}, takt {index + 1}: {rhythm}");
                Assert.All(bars[index].Zip(starts), pair => Assert.Equal(dance.Accents.Contains(pair.Second), pair.First.Gain > 0.8));
            }

            Assert.Contains(melody, tone => tone.Gain < 0.7);
        }
    }

    [Fact]
    public void Tune_is_a_period_in_the_right_mode()
    {
        foreach (var question in GetQuestions())
        {
            var dance = Dances[question.Correct.Title];
            var bar = GetBar(question);
            var melody = GetMelody(question.Score);

            // Drugie zdanie zaczyna się tak samo jak pierwsze: dwa takty z czterech
            Assert.Equal(GetBars(0, 2), GetBars(4, 6));
            var tonic = melody[^1].MidiKey % 12;
            var middle = melody.Last(tone => tone.Start < 4 * bar - 0.001).MidiKey % 12;
            Assert.Equal(7, (middle - tonic + 12) % 12);

            // Na końcu brzmi trójdźwięk toniczny, więc po tercji widać tryb
            var last = GetAccompaniment(question.Score).Where(tone => tone.Start > (dance.Bars - 1) * bar - 0.001).Select(tone => (tone.MidiKey - tonic + 120) % 12).Distinct().Order();
            Assert.Equal(new[] { 0, dance.IsMinor ? 3 : 4, 7 }, last);

            string GetBars(int from, int to) => string.Join(
                " ", melody.Where(tone => tone.Start > from * bar - 0.001 && tone.Start < to * bar - 0.001).Select(tone => $"{tone.MidiKey}:{Math.Abs(Math.Round(tone.Start - from * bar, 3))}"));
        }
    }

    [Fact]
    public void Melody_and_accompaniment_can_be_heard_separately()
    {
        foreach (var question in GetQuestions())
        {
            var bar = GetBar(question);
            Assert.Empty(question.Parts);
            Assert.Equal(new[] { "Melodia", "Towarzyszenie" }, question.SolutionParts.Select(part => part.Label));
            Assert.Equal(GetMelody(question.Score).Where(tone => tone.Start < 8 * bar - 0.001), Reader.GetPart(question, "Melodia"));
            Assert.Equal(GetAccompaniment(question.Score).Where(tone => tone.Start < 4 * bar - 0.001), Reader.GetPart(question, "Towarzyszenie"));
        }
    }

    [Fact]
    public void First_bars_are_written_after_the_answer()
    {
        foreach (var question in GetQuestions())
        {
            Assert.Null(question.Sheet);
            var dance = Dances[question.Correct.Title];
            var row = Reader.GetRow(question);
            Assert.Equal(dance.Metre, row.Metre!.ToString());
            Assert.Equal(4, row.Bars.Count);
            var notes = Reader.GetNotes(row);
            Assert.Equal(GetMelody(question.Score).Take(notes.Count).Select(tone => tone.MidiKey), Reader.GetKeys(notes));

            // Kolor ma tylko typowy rytm, czyli pierwszy i trzeci takt
            Assert.All(row.Bars.Select((bar, index) => (bar, index)), item =>
            {
                var colours = Reader.GetNotes(row with { Bars = new[] { item.bar } }).Select(note => note.Color is not null).Distinct();
                Assert.Equal(new[] { item.index % 2 == 0 }, colours);
            });
        }
    }

    [Fact]
    public void Only_chosen_dances_are_asked()
    {
        var questions = Ask.Questions(new DancesExercise(new Random(2)), 6, 12, topics: new[] { "mazur", "oberek" });
        Assert.All(questions, question => Assert.Equal(new[] { "mazur", "oberek" }, question.Answers.Select(answer => answer.Title)));
        Assert.Equal(2, questions.Select(question => question.Correct.Title).Distinct().Count());
    }

    // „Graj wolniej” zmieniałoby tempo, po którym poznaje się taniec
    [Fact]
    public void Dance_is_always_played_in_its_tempo()
    {
        var student = new Student(5, DictationKind.Intervals);
        student.Screen.IsSlower = true;
        student.Open(DictationKind.Dances);
        Assert.False(student.Screen.IsSlowerVisible);
        student.Screen.TogglePlaybackCommand.Execute(null);
        Assert.Equal(student.Screen.Question!.Score, student.Screen.LastScore);
        student.Screen.IsSlower = false;
    }

    // ---- Pojęcia ----

    private static readonly Dictionary<string, string> Tunes = new()
    {
        ["„Albośmy to jacy tacy”"] = "krakowiak", ["„Krakowiaczek jeden”"] = "krakowiak", ["„Mazurek Dąbrowskiego”"] = "mazur", ["„Bóg się rodzi”"] = "polonez"
    };

    [Fact]
    public void Known_tunes_belong_to_the_dances()
    {
        var questions = Ask.Questions(new WorkElementsExercise(new Random(4)), 5, 80, "przykłady", new[] { "tańce polskie" });
        Assert.Equal(Tunes.Keys.Order(), questions.Select(question => question.Word!.Value.Asked).Distinct().Order());
        Assert.All(questions, question =>
        {
            var tune = question.Word!.Value.Asked;
            Assert.Equal($"Jaki to taniec: {tune}?", question.Text);
            Assert.Equal(Tunes[tune], question.Correct.Title);
            Assert.All(question.Answers, answer => Assert.Contains(answer.Title, Names));
            Assert.Equal(4, question.Answers.Count);
        });
    }

    [Fact]
    public void Dance_is_heard_after_the_question_about_its_name()
    {
        var questions = Ask.Questions(new WorkElementsExercise(new Random(4)), 6, 40, topics: new[] { "tańce polskie" });
        Assert.Equal(Names, questions.Select(question => question.Correct.Code).Distinct().Order());
        Assert.All(questions, question =>
        {
            var dance = Dances[question.Correct.Code];
            var starts = GetAccompaniment(question.Score).Select(tone => Math.Round(tone.Start, 5)).Distinct().Order().ToList();
            Assert.InRange(starts[starts.Count / dance.Bars], dance.From, dance.To);
            Assert.Equal(dance.Bars * dance.Typical.Split(' ').Length / 2 > 0, GetMelody(question.Score).Count > 0);
        });
    }
}

[DisplayName("23c. Tańce narodowe: ekran")]
public sealed class DancesViewTests : ScreenTests
{
    private readonly Storage _storage = new();

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
        _storage.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;

    [Fact]
    public async Task Cards_and_notes_are_visible_without_scrolling()
    {
        Main.SelectExerciseCommand.Execute("Dyktanda");
        Screen.SelectedLevel = Ask.Class(5);
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.Dances).SelectCommand.Execute(null);
        await InEveryWindow(async () =>
        {
            for (var number = 1; number <= 5; number++)
            {
                AssertVisible("Answers");
                Screen.Choices[number % Screen.Choices.Count].SelectCommand.Execute(null);
                await Settle();

                // W niskim oknie nuty przewijają się na wierzch zamiast kart
                AssertVisible("Solution");
                Screen.NextCommand.Execute(null);
                await Settle();
            }
        });

        void AssertVisible(string name)
        {
            var exercise = GetView<DictationView>();
            AssertTextsFit(exercise);
            AssertFits(Find<Control>(exercise, name), Find<ScrollViewer>(exercise, "Work"), name);
        }
    }
}
