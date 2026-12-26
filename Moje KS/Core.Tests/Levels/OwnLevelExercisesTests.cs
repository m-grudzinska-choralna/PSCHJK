using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.ViewModels;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.Levels;

/// <summary>
/// Losowe własne zakresy we wszystkich ćwiczeniach. Nauczyciel może zaznaczyć cokolwiek, więc program ma albo ułożyć zadanie z tego materiału,
/// albo od razu powiedzieć, że się nie da.
/// </summary>
[DisplayName("16. Własny zakres w ćwiczeniach")]
public sealed class OwnLevelExercisesTests
{
    private const int Ranges = 12;

    public static TheoryData<int> Seeds => new(Enumerable.Range(1, Ranges));

    /// <summary>Zakres z przypadkowym materiałem, często bardzo skąpym.</summary>
    private static StudyLevel CreateRandom(int seed)
    {
        var random = new Random(seed);
        List<string> Draw(IEnumerable<string> codes, int atLeast)
        {
            var all = codes.ToArray();
            random.Shuffle(all);
            return all.Take(random.Next(3) == 0 ? atLeast : random.Next(atLeast, all.Length + 1)).ToList();
        }

        return Ask.Own(random.Next(1, 7), own =>
        {
            own.Tonalities = Draw(StudyLevel.AllTonalities.Select(tonality => tonality.Name), 1);
            own.Metres = Draw(StudyLevel.AllMetreItems.Select(metre => metre.ToString()), 1);
            own.Intervals = Draw(StudyLevel.AllIntervals.Select(interval => interval.Symbol), 0);
            own.Chords = Draw(HarmonyAnswer.AllChords.Select(chord => chord.Code), 0);
            own.Rhythms = Draw(RhythmCell.All.Select(cell => cell.Code), 0);
            own.TrebleFrom = random.Next(20, 40);
            own.TrebleTo = random.Next(own.TrebleFrom + 1, 45);
            own.BassFrom = random.Next(0, 22);
            own.BassTo = random.Next(own.BassFrom + 1, 27);
        });
    }

    private static string Describe(StudyLevel level) =>
        $"klasa {level.Number}, {string.Join(" ", level.Tonalities)}, {string.Join(" ", level.Metres)}, {string.Join(" ", level.Intervals.Select(item => item.Symbol))}, "
        + $"{string.Join(" ", level.Chords.Select(chord => chord.Code))}, {string.Join(" | ", level.Rhythms)}";

    /// <summary>Czy takt da się złożyć z grup rytmicznych zakresu.</summary>
    private static bool IsBuiltFrom(IReadOnlyList<int> durations, IReadOnlyList<RhythmCell> cells) =>
        durations.Count == 0 || cells.Any(cell =>
            durations.Take(cell.Durations.Count).SequenceEqual(cell.Durations) && IsBuiltFrom(durations.Skip(cell.Durations.Count).ToList(), cells));

    private static List<int> GetDurations(IEnumerable<DictationNote> bar) => bar.Select(note => note.IsRest ? -note.Duration : note.Duration).ToList();

    [Theory]
    [MemberData(nameof(Seeds))]
    public void Dictations_use_only_the_chosen_material(int seed)
    {
        var level = CreateRandom(seed);
        var generator = new DictationGenerator(new Random(seed));
        var simple = level.Rhythms.Where(cell => !cell.IsCompound).ToList();
        var compound = level.Rhythms.Where(cell => cell.IsCompound).ToList();
        foreach (var kind in new[] { DictationKind.Rhythm, DictationKind.Melody, DictationKind.MelodyRhythm, DictationKind.TwoVoices, DictationKind.Gaps })
        {
            foreach (var bars in new[] { 2, 4, 8 })
            {
                var dictation = generator.Create(
                    new DictationRequest(kind, level, Tonality: null, Metre: null, bars, Bass: seed % 2 == 0, IsRhythmOnly: kind == DictationKind.Rhythm));
                Assert.Contains(dictation.Tonality, level.Tonalities);
                Assert.Contains(dictation.Metre, DictationGenerator.GetMetres(kind, level));
                Assert.Equal(bars, dictation.Bars.Count);
                Assert.All(dictation.Bars, bar => Assert.Equal(dictation.Metre.Length, bar.Sum(note => note.Duration)));
                if (kind != DictationKind.Melody)
                {
                    var known = dictation.Metre.Unit == 8 ? compound : simple;
                    Assert.All(dictation.Bars.SkipLast(1), bar => Assert.True(
                        IsBuiltFrom(GetDurations(bar), known), $"{Describe(level)}: {string.Join(" ", GetDurations(bar))}"));
                }
            }
        }
    }

    /// <summary>Całe ćwiczenie tak, jak widzi je uczeń: pytanie, zła odpowiedź i następne pytanie albo wyjaśnienie, dlaczego go nie ma.</summary>
    [Theory]
    [MemberData(nameof(Seeds))]
    public void Every_exercise_works_or_explains_the_problem(int seed)
    {
        var level = CreateRandom(seed);
        var student = new Student(level, DictationKind.Intervals);
        var screen = student.Screen;
        var missing = new List<DictationKind>();
        foreach (var kind in DictationKindInfo.All.Select(info => info.Kind))
        {
            foreach (var isRhythmOnly in new[] { false, true })
            {
                // Sam rytm zamiast melodii można wybrać tylko w niektórych dyktandach
                if (isRhythmOnly && !screen.IsMaterialVisible)
                {
                    continue;
                }

                var watch = Stopwatch.StartNew();
                screen.IsRhythmOnly = isRhythmOnly;
                student.Open(kind);
                Assert.True(watch.Elapsed < TimeSpan.FromSeconds(8), $"{kind}, {Describe(level)}: {watch.Elapsed.TotalSeconds:F1} s");
                if (screen is { Dictation: null, Question: null, Search: null, Chain: null, Assignment: null, BarAssignment: null, Pattern: null })
                {
                    Assert.True(screen.Message == DictationViewModel.NoMaterial, $"{kind}, {Describe(level)}: {screen.Message}");
                    Assert.Empty(screen.Choices);
                    Assert.Empty(screen.Fragments);
                    Assert.False(screen.TogglePlaybackCommand.CanExecute(null));
                    Assert.False(screen.CheckCommand.CanExecute(null));
                    Assert.False(screen.ShowSolutionCommand.CanExecute(null));
                    missing.Add(kind);
                    continue;
                }

                Assert.NotEqual(DictationViewModel.NoMaterial, screen.Message);
                CheckMaterial(screen, level);
                if (screen.IsOrder)
                {
                    screen.ShowSolutionCommand.Execute(null);
                    Assert.True(screen.IsFinished);
                    screen.NextCommand.Execute(null);
                }
                else if (screen.IsSeries)
                {
                    student.Answer(isRight: false);
                    screen.NextCommand.Execute(null);
                }
                else if (screen.IsSearch)
                {
                    screen.SelectMelodyNoteCommand.Execute(screen.Search!.Pairs[0]);
                    screen.SelectMelodyNoteCommand.Execute(screen.Search.Pairs[0] + 1);
                    Assert.True(screen.IsFinished);
                }
                else if (screen.HasCheckButton)
                {
                    screen.ShowSolutionCommand.Execute(null);
                    Assert.True(screen.IsFinished);
                }
            }
        }

        // Te ćwiczenia zawsze da się ułożyć: miara wypełnia każdy takt, a tonacja jest co najmniej jedna
        Assert.DoesNotContain(missing, kind => kind is DictationKind.Rhythm or DictationKind.Melody or DictationKind.MelodyRhythm
            or DictationKind.Gaps or DictationKind.Memory or DictationKind.TwoVoices or DictationKind.Song or DictationKind.Instruments);
    }

    private static void CheckMaterial(DictationViewModel screen, StudyLevel level)
    {
        // Młodsza klasa dostaje w ćwiczeniu dla starszych materiał klasy, w której się ono zaczyna
        if (!screen.Kind.IsDictation && level.Number < screen.Kind.FromClass)
        {
            return;
        }

        if (screen.Chain is { } chain)
        {
            Assert.All(chain.Steps, step => Assert.Contains(level.Intervals, interval => interval.Semitones == step.Interval.Semitones));
        }

        if (screen.Pattern is { } pattern)
        {
            Assert.All(pattern.Bars.SelectMany(bar => bar), note => Assert.Contains(level.GetValues(pattern.Metre), value => value == note.Duration));
        }

        if (screen.BarAssignment is { } bars)
        {
            Assert.Contains(bars.Metre, level.Metres);

            // Pauza do dopisania stoi w miejscu nuty, więc zakres nie musi jej mieć
            Assert.All(bars.Notes.Where((_, index) => !bars.Blanks.Contains(index)), note => Assert.Contains(
                level.GetValues(bars.Metre), value => value == (note.IsRest ? -note.Duration : note.Duration)));
        }

        if (screen.Search is { } search)
        {
            Assert.Contains(level.Intervals, interval => search.TargetSymbol.Contains(interval.Symbol));
        }

        if (screen.Kind.Kind == DictationKind.Intervals)
        {
            Assert.All(screen.Choices, card => Assert.Contains(level.Intervals, interval => card.Title.Contains(interval.Symbol)));
        }

        if (screen.Kind.Kind is DictationKind.Chords or DictationKind.ReadChords)
        {
            Assert.All(screen.Choices, card => Assert.Contains(level.Chords, chord => chord.Title == card.Title));
        }

        if (screen.Kind.Kind is DictationKind.ReadKeys or DictationKind.ReadFunctions or DictationKind.ReadScales or DictationKind.ReadSequences)
        {
            // Gdy zakres nie ma tonacji w potrzebnym trybie, zastępuje ją równoległa
            var key = screen.Rows![0] switch { SheetSlotsRow row => row.Tonality, SheetBarsRow row => row.Tonality, _ => null };
            Assert.Contains(level.Tonalities, tonality => tonality == key || tonality.Relative == key);
        }

        if (screen.Kind.Group == ExerciseGroup.Comparing)
        {
            CheckComparison(screen, level);
        }

        if (screen.Assignment is { } task)
        {
            CheckTask(screen.Kind.Kind, task, level);
        }
    }

    // Pytania są tylko o to, co jest w zakresie. Przy liczeniu wokół mogą być też inne akordy i interwały
    private static void CheckComparison(DictationViewModel screen, StudyLevel level)
    {
        var names = screen.Kind.Kind == DictationKind.HowMany
            ? new[] { screen.Question!.Asked }
            : screen.Question!.Answers.Select(answer => answer.Name).Where(name => name.Length > 0).Append(screen.Question.Asked);
        Assert.All(names, name => Assert.True(
            level.Chords.Any(chord => chord.Name == name)
            || level.Intervals.Any(interval => interval.FullName == name || (name == "tryton" && interval.Semitones == 6)), name));
    }

    private static void CheckTask(DictationKind kind, BuildTask task, StudyLevel level)
    {
        var notes = task.Slots.SelectMany(slot => slot.Notes).ToList();
        var (from, to) = task.Bass ? level.BassNotes : level.TrebleNotes;
        switch (kind)
        {
            case DictationKind.WriteNotes:
                Assert.All(notes, note => Assert.InRange(note.Number, from, to));
                break;
            case DictationKind.BuildInterval:
                // Kwarta zwiększona w zakresie oznacza też kwintę zmniejszoną
                Assert.Contains(level.Intervals, interval =>
                    task.Text.Contains($"({interval.Symbol})") || (interval.Symbol == "4<" && task.Text.Contains("(5>)")));
                break;
            case DictationKind.Transposition:
                // Nowa tonacja może być spoza zakresu
                Assert.Contains(level.Tonalities, tonality => tonality == task.Pattern!.Tonality);
                break;
            case DictationKind.BuildChord:
                Assert.Contains(TheoryChords.Identify(notes), level.Chords);
                break;
            default:
                // Gdy zakres nie ma tonacji w potrzebnym trybie, zastępuje ją równoległa
                Assert.Contains(level.Tonalities, tonality => tonality == task.Tonality || tonality.Relative == task.Tonality);
                break;
        }
    }

    // Jedna jedyna grupa rytmiczna nie wystarcza na układankę ani na trzy różne zapisy, i to trzeba powiedzieć szybko
    [Theory]
    [InlineData(DictationKind.Choice)]
    [InlineData(DictationKind.Errors)]
    [InlineData(DictationKind.Puzzle)]
    public void Too_little_rhythm_is_explained_quickly(DictationKind kind)
    {
        var level = Ask.Own(4, own =>
        {
            own.Metres = new List<string> { "2/4" };
            own.Rhythms.Clear();
        });
        var student = new Student(level, DictationKind.Intervals);
        student.Screen.IsRhythmOnly = true;
        var watch = Stopwatch.StartNew();
        student.Open(kind);
        Assert.Equal(DictationViewModel.NoMaterial, student.Screen.Message);
        Assert.Null(student.Screen.Rows);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(3), $"{watch.Elapsed.TotalSeconds:F1} s");

        // Po dodaniu materiału ćwiczenie wraca
        student.Screen.SelectedLevel = Ask.Class(4);
        Assert.NotEqual(DictationViewModel.NoMaterial, student.Screen.Message);
        Assert.NotNull(student.Screen.Dictation);
    }

    [Theory]
    [InlineData(DictationKind.Intervals)]
    [InlineData(DictationKind.Chords)]
    [InlineData(DictationKind.IntervalChain)]
    public void Range_without_intervals_and_chords_is_explained(DictationKind kind)
    {
        var level = Ask.Own(5, own =>
        {
            own.Intervals.Clear();
            own.Chords.Clear();
        });
        Assert.Equal(DictationViewModel.NoMaterial, new Student(level, kind).Screen.Message);
    }

    // Oktawa kończąca melodię na tonice G-dur nie mieści się w zakresie głosu klasy 4, a kwinta tak
    [Fact]
    public void Impossible_topic_is_skipped()
    {
        var level = Ask.Own(4, own =>
        {
            own.Tonalities = new List<string> { "G-dur" };
            own.Intervals = new List<string> { "5", "8" };
        });
        var student = new Student(level, DictationKind.MelodyEnds);
        student.Choose("tylko koniec");
        for (var number = 1; number <= 10; number++)
        {
            Assert.Equal($"Przykład {number} z 10", student.Screen.Details.Split(" · ")[0]);
            Assert.NotNull(student.Screen.Question);
            student.Answer(isRight: true);
            student.Screen.NextCommand.Execute(null);
        }
    }
}
