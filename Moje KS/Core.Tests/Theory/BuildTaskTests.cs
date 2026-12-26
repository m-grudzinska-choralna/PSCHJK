using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Theory;

/// <summary>To, co mają wspólnego wszystkie zadania na pięciolinii, w każdej klasie, kluczu i ustawieniu.</summary>
[DisplayName("7. Zbuduj na pięciolinii: zadania")]
public sealed class BuildTaskTests
{
    private const int TasksInCase = 40;

    internal static readonly (Func<BuildExercise> Create, int FromClass)[] Exercises =
    {
        (() => new WriteNotesExercise(new Random(7)), 1),
        (() => new WriteScaleExercise(new Random(7)), 1),
        (() => new BuildIntervalExercise(new Random(7)), 2),
        (() => new KeyChordsExercise(new Random(7)), 2),
        (() => new BuildChordExercise(new Random(7)), 3),
        (() => new ResolvedIntervalsExercise(new Random(7)), 5),
        (() => new TranspositionExercise(new Random(7)), 4),
        (() => new WriteSequenceExercise(new Random(7)), 6)
    };

    public static TheoryData<int, int, bool> Cases
    {
        get
        {
            var cases = new TheoryData<int, int, bool>();
            for (var exercise = 0; exercise < Exercises.Length; exercise++)
            {
                for (var classNumber = Exercises[exercise].FromClass; classNumber <= 6; classNumber++)
                {
                    cases.Add(exercise, classNumber, false);
                    cases.Add(exercise, classNumber, true);
                }
            }

            return cases;
        }
    }

    // Wszystkie tematy, także te dla chętnych, w każdym ustawieniu
    private static IEnumerable<BuildTask> CreateAll(int index, int classNumber, bool bass) => CreateAll(Exercises[index].Create(), classNumber, bass);

    internal static IEnumerable<BuildTask> CreateAll(BuildExercise exercise, int classNumber, bool bass)
    {
        var settings = exercise.GetSetting(Ask.Class(classNumber))?.Items.Select(item => item.Name) ?? new string?[] { null };
        return settings.SelectMany(setting => Ask.Tasks(
            exercise, classNumber, TasksInCase, setting, Ask.GetTopics(exercise, classNumber, setting).Select(topic => topic.Title).ToList(), bass: bass));
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Solution_can_be_written_and_is_accepted(int index, int classNumber, bool bass)
    {
        foreach (var task in CreateAll(index, classNumber, bass))
        {
            Assert.Equal(bass, task.Bass);
            var answer = Writer.Write(task);
            Assert.True(answer.MissingCount == 0, task.Text);
            var check = answer.Check();
            Assert.True(check.IsRight, $"{task.Text}: {string.Join(" | ", answer.Notes.Select(Writer.GetNames))}");
            Assert.All(check.Slots, slot => Assert.Empty(slot.Wrong));
            Assert.All(task.CreateResults(check), result => Assert.Equal((1, 1, null), (result.Right, result.Total, result.Given)));
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Task_is_readable(int index, int classNumber, bool bass)
    {
        // Klucz wiolinowy: od dźwięku a małego do c trzykreślnego, basowy: od C wielkiego do f razkreślnego
        var (lowest, highest) = bass ? (9, 26) : (20, 37);
        foreach (var task in CreateAll(index, classNumber, bass))
        {
            Assert.EndsWith(".", task.Text);
            Assert.EndsWith(".", task.Hint);
            Assert.EndsWith(".", task.Explanation);
            Assert.InRange(task.Text.Length, 10, 95);
            Assert.DoesNotContain("  ", $"{task.Text}|{task.Hint}|{task.Explanation}");
            var notes = task.Slots.SelectMany(slot => slot.Notes).ToList();
            Assert.All(notes, note => Assert.InRange(note.Number, lowest, highest));
            Assert.True(task.HasDoubleSigns || notes.All(note => note.ChromaticSign is "none" or "sharp" or "flat"), task.Text);
            Assert.All(task.Slots, slot =>
            {
                Assert.Equal(slot.Notes.OrderBy(note => note.Number), slot.Notes);
                Assert.Equal(slot.Notes.Count, slot.Notes.Select(note => note.Number).Distinct().Count());
            });
            Assert.Equal(SheetBarLine.None, task.Slots.Take(task.Slots.Count - 1).Select(slot => slot.EndLine).Append(SheetBarLine.None)
                .FirstOrDefault(line => line == SheetBarLine.Final));
        }
    }

    // Uczeń musi mieć co wpisać, a podane nuty należą do rozwiązania
    [Theory]
    [MemberData(nameof(Cases))]
    public void Every_task_needs_notes(int index, int classNumber, bool bass)
    {
        foreach (var task in CreateAll(index, classNumber, bass))
        {
            Assert.True(new BuildAnswer(task).MissingCount > 0);
            Assert.All(task.Slots, slot => Assert.All(slot.Given, given => Assert.Contains(slot.Notes, given.IsSame)));
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Solution_sounds_like_the_notation(int index, int classNumber, bool bass)
    {
        foreach (var task in CreateAll(index, classNumber, bass))
        {
            var keys = Reader.GetKeys(task.CreateScore());
            var written = task.Slots.SelectMany(slot => slot.Notes).Select(note => note.MidiKey).ToList();
            Assert.Equal(written.Distinct().Order(), keys.Distinct().Order());
            var chords = Reader.GetChords(task.CreateScore());
            if (task.Playback == BuildPlayback.Harmony)
            {
                // Najpierw kolejno, a na końcu razem
                Assert.Equal(written.Order(), chords[^1]);
                Assert.All(chords.SkipLast(1), chord => Assert.Single(chord));
            }
            else
            {
                Assert.Equal(task.Slots.Select(slot => slot.Notes.Select(note => note.MidiKey)), chords);
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Solution_is_drawn_with_the_key_and_captions(int index, int classNumber, bool bass)
    {
        foreach (var task in CreateAll(index, classNumber, bass))
        {
            var rows = task.CreateSolution().Cast<SheetSlotsRow>().ToList();
            Assert.All(rows, row => Assert.Equal((bass, task.SolutionKey), (row.Bass, row.Tonality)));
            var slots = rows.SelectMany(row => row.Slots).ToList();
            Assert.Equal(task.Slots.Count, slots.Count);
            foreach (var (drawn, slot) in slots.Zip(task.Slots))
            {
                Assert.All(slot.Notes, note => Assert.Contains(drawn.Notes, item => item.Note.IsSame(note)));
                Assert.Null(drawn.Index);
            }
        }
    }

    // Bez tego ten sam temat trafiałby się kilka razy pod rząd, a inny wcale
    [Theory]
    [MemberData(nameof(Cases))]
    public void Consecutive_tasks_are_different(int index, int classNumber, bool bass)
    {
        var exercise = Exercises[index].Create();
        var texts = Ask.Tasks(exercise, classNumber, TasksInCase, bass: bass).Select(task => task.Text).ToList();
        var repeated = texts.Zip(texts.Skip(1)).Count(pair => pair.First == pair.Second);

        // W klasie 1 jest tylko jedna gama, więc musi się powtarzać
        if (texts.Distinct().Count() > 2)
        {
            Assert.InRange(repeated, 0, TasksInCase / 8);
        }
    }

    [Fact]
    public void Exercises_begin_in_the_class_from_the_programme()
    {
        var kinds = DictationKindInfo.All.Where(info => info.Mode == DictationMode.Construction).ToList();
        Assert.Equal(
            new[]
            {
                (DictationKind.WriteNotes, 1), (DictationKind.WriteScale, 1), (DictationKind.BuildInterval, 2), (DictationKind.KeyChords, 2),
                (DictationKind.BuildChord, 3), (DictationKind.ResolvedIntervals, 5), (DictationKind.Transposition, 4), (DictationKind.WriteSequence, 6)
            },
            kinds.Select(info => (info.Kind, info.FromClass)));
        Assert.All(kinds, info => Assert.Equal((ExerciseSection.Theory, ExerciseGroup.Building), (info.Group.Section, info.Group)));
    }

    /// <summary>To, co jest na liście i co z niej jest od razu zaznaczone (bez nawiasu), w kolejnych klasach.</summary>
    [Theory]
    [InlineData(0, 1, "bez znaków, (z krzyżykiem), (z bemolem)")]
    [InlineData(0, 2, "bez znaków, z krzyżykiem, z bemolem")]
    [InlineData(0, 5, "bez znaków, z krzyżykiem, z bemolem, (podwójne)")]
    [InlineData(1, 1, "dur")]
    [InlineData(1, 2, "dur")]
    [InlineData(1, 3, "dur, naturalna, harmoniczna, dorycka, (melodyczna)")]
    [InlineData(1, 6, "dur, naturalna, harmoniczna, dorycka, (melodyczna)")]
    [InlineData(2, 2, "1, 2>, 2, 3>, 3, 4, 5, 8")]
    [InlineData(2, 3, "1, 2>, 2, 3>, 3, 4, 5, 6>, 6, 7, 7<, 8")]
    [InlineData(2, 4, "1, 2>, 2, 3>, 3, 4, 4<, 5>, 5, 6>, 6, 7, 7<, 8")]
    [InlineData(2, 5, "1, 2>, 2, 3>, 3, 4, 4<, 5>, 5, 6>, 6, 7, 7<, 8, (1<), (2<), (4>), (5<), (7>)")]
    [InlineData(3, 2, "triada")]
    [InlineData(3, 4, "triada")]
    [InlineData(3, 5, "triada, D7 i T")]
    [InlineData(3, 6, "triada, D7 i T, stopnie, (przewroty D7)")]
    [InlineData(5, 5, "4<, 5>, 2<, 7>, 4>, 5<")]
    [InlineData(7, 6, "o sekundę, o tercję")]
    public void List_grows_with_the_class(int index, int classNumber, string expected)
    {
        var topics = Ask.GetTopics(Exercises[index].Create(), classNumber);
        Assert.Equal(expected, string.Join(", ", topics.Select(topic => topic.IsSelected ? topic.Title : $"({topic.Title})")));
    }

    // Tyle trwają serie: nut i gam pisze się w jednym zadaniu więcej niż w interwale
    [Fact]
    public void Series_are_shorter_when_a_task_is_longer() =>
        Assert.Equal(new[] { 5, 5, 10, 5, 10, 5, 5, 5 }, Exercises.Select(item => item.Create().SeriesLength));
}
