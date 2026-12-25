using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.ViewModels;

/// <summary>To, co po odpowiedziach ucznia trafia na ekran „Co już umiem”.</summary>
[DisplayName("20. Co już umiem: wyniki z ćwiczeń")]
public sealed class RecordedResultsTests
{
    private static IReadOnlyList<StudyAnswer> GetAnswers(Student student, bool isRhythmOnly = false) =>
        student.Results.Get(StudyExercise.Get(student.Screen.Kind.Kind, isRhythmOnly));

    public static TheoryData<DictationKind> Series =>
        new(DictationKindInfo.All.Where(info => info.Mode == DictationMode.Series).Select(info => info.Kind));

    [Theory]
    [MemberData(nameof(Series))]
    public void Every_question_of_a_series_is_recorded(DictationKind kind)
    {
        var student = new Student(6, kind);
        for (var question = 0; question < 4; question++)
        {
            var isRight = question != 2;
            var (asked, wrong) = (student.Screen.Question!.Asked, student.WrongCard.Answer!.Name);

            // Nie każda karta mówi, z czym uczeń pomylił to, co słyszał, np. „różne”
            wrong = wrong.Length == 0 ? null : wrong;
            student.Answer(isRight);

            // Drugie kliknięcie po odpowiedzi już się nie liczy
            student.Answer(isRight: true);
            var answers = GetAnswers(student);
            Assert.Equal(question + 1, answers.Count);
            Assert.Equal((asked, isRight ? null : wrong, isRight ? 1 : 0, 1), (answers[^1].Asked, answers[^1].Given, answers[^1].Right, answers[^1].Total));
            Assert.NotEmpty(asked);
            Assert.NotEqual(asked, wrong);
            student.Screen.NextCommand.Execute(null);
        }
    }

    [Fact]
    public void Found_interval_is_recorded()
    {
        var student = new Student(6, DictationKind.IntervalSearch);
        var search = student.Screen.Search!;
        Click(search.Pairs[0]);
        AssertLast(search.TargetShortName, null);

        student.Screen.NextCommand.Execute(null);
        while (student.Screen.Search!.Pairs.Contains(0))
        {
            student.Screen.IsBass = !student.Screen.IsBass;
        }

        search = student.Screen.Search!;
        Click(0);
        AssertLast(search.TargetShortName, search.DescribeFully(0));
        Assert.Equal(2, GetAnswers(student).Count);

        void Click(int first)
        {
            student.Screen.SelectMelodyNoteCommand.Execute(first);
            student.Screen.SelectMelodyNoteCommand.Execute(first + 1);
        }

        void AssertLast(string asked, string? given)
        {
            var answer = GetAnswers(student)[^1];
            Assert.Equal((asked, given, given is null ? 1 : 0, 1), (answer.Asked, answer.Given, answer.Right, answer.Total));
        }
    }

    [Fact]
    public void Every_interval_of_a_chain_is_an_answer()
    {
        var student = new Student(6, DictationKind.IntervalChain);
        var screen = student.Screen;
        var steps = screen.Chain!.Steps;
        var wrong = Enter(steps[0], isRight: false);
        foreach (var step in steps.Skip(1))
        {
            Enter(step, isRight: true);
        }

        screen.CheckCommand.Execute(null);
        Assert.Equal(steps.Select((step, index) => (step.Name, index == 0 ? wrong.Name : null)), GetAnswers(student).Select(answer => (answer.Asked!, answer.Given)));

        // Poprawka po sprawdzeniu nie zmienia wyniku
        screen.Slots[0].SelectCommand.Execute(null);
        Enter(steps[0], isRight: true);
        screen.CheckCommand.Execute(null);
        Assert.True(screen.IsFinished);
        Assert.Equal(steps.Count, GetAnswers(student).Count);

        IntervalStep Enter(IntervalStep step, bool isRight)
        {
            var key = screen.IntervalKeys.SelectMany(pair => new[] { pair.Up, pair.Down }).OfType<IntervalKey>().First(key => key.Step.SoundsLike(step) == isRight);
            key.EnterCommand.Execute(null);
            return key.Step;
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Solution_of_a_chain_counts_only_entered_intervals(int entered)
    {
        var student = new Student(6, DictationKind.IntervalChain);
        var keys = student.Screen.IntervalKeys.SelectMany(pair => new[] { pair.Up, pair.Down }).OfType<IntervalKey>().ToList();
        foreach (var step in student.Screen.Chain!.Steps.Take(entered))
        {
            keys.First(key => key.Step.SoundsLike(step)).EnterCommand.Execute(null);
        }

        student.Screen.ShowSolutionCommand.Execute(null);
        Assert.Equal(entered, GetAnswers(student).Count);
        Assert.All(GetAnswers(student), answer => Assert.Equal(1, answer.Right));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void Chosen_melody_is_recorded(bool isRhythmOnly, bool isRight)
    {
        var student = new Student(3, DictationKind.Choice);
        student.Screen.IsRhythmOnly = isRhythmOnly;
        var dictation = student.Screen.Dictation!;
        student.Screen.Choices.First(card => dictation.IsSame(dictation.Variants[card.Index]) == isRight).SelectCommand.Execute(null);
        var answer = Assert.Single(GetAnswers(student, isRhythmOnly));
        Assert.Equal((null, null, isRight ? 1 : 0, 1), (answer.Asked, answer.Given, answer.Right, answer.Total));
        Assert.Empty(GetAnswers(student, !isRhythmOnly));
    }

    [Fact]
    public void Puzzle_counts_bars_of_the_first_check()
    {
        var student = new Student(3, DictationKind.Puzzle);
        var screen = student.Screen;
        var dictation = screen.Dictation!;

        // Odwrotna kolejność; taki sam takt w innym miejscu też jest dobry
        foreach (var card in screen.Pool.OrderByDescending(card => card.Index).ToList())
        {
            card.SelectCommand.Execute(null);
        }

        var right = screen.Placed.Where((card, place) => dictation.IsSameBar(dictation.Bars[card.Index], dictation.Bars[place])).Count();
        screen.CheckCommand.Execute(null);
        var answer = Assert.Single(GetAnswers(student));
        Assert.Equal((right, dictation.Bars.Count), (answer.Right, answer.Total));

        screen.ClearCommand.Execute(null);
        foreach (var card in screen.Pool.OrderBy(card => card.Index).ToList())
        {
            card.SelectCommand.Execute(null);
        }

        screen.CheckCommand.Execute(null);
        Assert.True(screen.IsFinished);
        Assert.Single(GetAnswers(student));
    }

    public static TheoryData<DictationKind, bool> Written => new()
    {
        { DictationKind.Rhythm, true },
        { DictationKind.Melody, false },
        { DictationKind.MelodyRhythm, false },
        { DictationKind.Song, false },
        { DictationKind.Memory, false },
        { DictationKind.Memory, true },
        { DictationKind.TwoVoices, false },
        { DictationKind.Gaps, false },
        { DictationKind.Gaps, true }
    };

    [Theory]
    [MemberData(nameof(Written))]
    public void Written_dictation_without_mistakes_is_recorded(DictationKind kind, bool isRhythmOnly)
    {
        var student = new Student(5, kind);
        student.Screen.IsRhythmOnly = isRhythmOnly;
        student.Write();
        student.Screen.CheckCommand.Execute(null);
        Assert.True(student.Screen.IsFinished, student.Screen.Message);
        var answer = Assert.Single(GetAnswers(student, isRhythmOnly));
        Assert.Equal(answer.Total, answer.Right);
        Assert.InRange(answer.Total, 1, student.Screen.Dictation!.Bars.Sum(bar => bar.Count));
        Assert.Equal((0, 0, null), (answer.RhythmMistakes, answer.PitchMistakes, answer.MissedRhythms));
    }

    [Fact]
    public void Wrong_pitch_is_told_from_wrong_rhythm()
    {
        // Bez łuków, bo dwie połączone nuty liczyłyby się jak jedna
        var student = new Student(Ask.Own(5, own => own.Features = new()), DictationKind.MelodyRhythm);
        student.Screen.GiveFirstNote = false;
        var total = student.Screen.Dictation!.Bars.Sum(bar => bar.Count);
        var first = student.Screen.Dictation.Bars[0][0];
        var wrong = student.Screen.Pitches.First(pitch => pitch.Note.Number != first.Note.Number).Note;
        student.Write((bar, notes) => bar > 0 ? notes : notes.Skip(1).Prepend(DictationNote.Create(wrong.Number, wrong.ChromaticSign, first.Duration)).ToList());
        student.Screen.CheckCommand.Execute(null);
        var answer = Assert.Single(GetAnswers(student));
        Assert.Equal((total - 1, total, 0, 1), (answer.Right, answer.Total, answer.RhythmMistakes, answer.PitchMistakes));

        // Poprawianie po sprawdzeniu nie jest nowym wynikiem
        student.Screen.ClearCommand.Execute(null);
        student.Write();
        student.Screen.CheckCommand.Execute(null);
        Assert.True(student.Screen.IsFinished);
        Assert.Single(GetAnswers(student));
    }

    [Fact]
    public void Missed_rhythm_is_named()
    {
        // Zakres z jednym trudnym rytmem, żeby na pewno był w dyktandzie
        var level = Ask.Own(5, own =>
        {
            own.Rhythms = new() { "8. 16" };
            own.Metres = new() { "2/4" };
            own.Features = new();
        });
        var student = new Student(level, DictationKind.Rhythm);
        while (!student.Screen.Dictation!.Bars.Take(3).Any(IsDotted))
        {
            student.Screen.NextCommand.Execute(null);
        }

        var dotted = student.Screen.Dictation!.Bars.ToList().FindIndex(IsDotted);
        var quarter = DictationNote.Create(DictationNote.MiddleTreble, "none", RhythmicValue.Quarter);
        student.Write((bar, notes) => bar == dotted ? new[] { quarter, quarter } : notes);
        student.Screen.CheckCommand.Execute(null);
        var answer = Assert.Single(GetAnswers(student));
        Assert.True(answer.Right < answer.Total);
        Assert.Equal(new[] { "ósemka z kropką i szesnastka" }, answer.MissedRhythms!);

        // W samym rytmie nie ma czego porównywać z wysokością
        Assert.Equal((0, 0), (answer.RhythmMistakes, answer.PitchMistakes));

        static bool IsDotted(IReadOnlyList<DictationNote> notes) => notes.Any(note => note.Note.IsDotted);
    }

    [Fact]
    public void Solution_counts_only_when_something_was_written()
    {
        var student = new Student(4, DictationKind.Rhythm);
        student.Screen.ShowSolutionCommand.Execute(null);
        Assert.Equal(0, student.Results.Count);

        student.Screen.NextCommand.Execute(null);
        while (student.Screen.Dictation!.Bars[0][0].IsTied)
        {
            student.Screen.NextCommand.Execute(null);
        }

        // Nuty połączone łukiem to jeden dźwięk
        var total = DictationSound.Find(student.Screen.Dictation, student.Screen.Dictation.Bars).Count;
        var first = student.Screen.Dictation.Bars[0][0];
        student.Screen.Values.Single(value => value.Duration == first.Duration && value.IsRest == first.IsRest).SelectCommand.Execute(null);
        student.Screen.ShowSolutionCommand.Execute(null);
        var answer = Assert.Single(GetAnswers(student));
        Assert.Equal((1, total), (answer.Right, answer.Total));

        // Rozwiązanie po sprawdzeniu nie dopisuje drugiego wyniku
        student.Screen.NextCommand.Execute(null);
        student.Screen.Values.Single(value => value is { Duration: RhythmicValue.Quarter, IsRest: false }).SelectCommand.Execute(null);
        student.Screen.CheckCommand.Execute(null);
        student.Screen.ShowSolutionCommand.Execute(null);
        Assert.Equal(2, GetAnswers(student).Count);
    }

    // Prawie wszystkie nuty są tu dobre od początku, więc udział dobrych nut nic by nie mówił
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Finding_mistakes_counts_corrected_bars(bool isRhythmOnly)
    {
        var student = new Student(5, DictationKind.Errors);
        student.Screen.IsRhythmOnly = isRhythmOnly;
        student.Screen.ShowSolutionCommand.Execute(null);
        Assert.Equal(0, student.Results.Count);

        for (var round = 1; round <= 6; round++)
        {
            student.Screen.NextCommand.Execute(null);
            var dictation = student.Screen.Dictation!;
            var mistaken = Enumerable.Range(0, dictation.Bars.Count).Where(bar => !dictation.IsSameBar(dictation.Bars[bar], dictation.Mistaken![bar])).ToList();
            student.Rewrite(mistaken[0]);
            student.Screen.CheckCommand.Execute(null);
            Assert.Equal(mistaken.Count == 1, student.Screen.IsFinished);
            var answers = GetAnswers(student, isRhythmOnly);
            Assert.Equal((round, 1, mistaken.Count), (answers.Count, answers[^1].Right, answers[^1].Total));
        }
    }

    [Theory]
    [InlineData(ReviewKind.Notes, NoteNameMode.Letter)]
    [InlineData(ReviewKind.Notes, NoteNameMode.Solmization)]
    [InlineData(ReviewKind.Keys, NoteNameMode.Letter)]
    [InlineData(ReviewKind.Symbols, NoteNameMode.Letter)]
    [InlineData(ReviewKind.Intervals, NoteNameMode.Letter)]
    public void Lessons_with_the_owl_are_recorded(ReviewKind kind, NoteNameMode names)
    {
        var results = new StudyResults();
        var review = new ReviewViewModel(results) { IsSoundEnabled = false, NameMode = names };
        var range = new NoteRangeSettings();
        IReadOnlyList<ReviewCard> cards = kind switch
        {
            ReviewKind.Notes => ReviewDeck.ForNotes(range),
            ReviewKind.Keys => ReviewDeck.ForKeys(range),
            ReviewKind.Symbols => ReviewDeck.ForSymbols(SymbolQuestionGenerator.AllSymbols),
            _ => ReviewDeck.ForIntervals(range, MusicInterval.All)
        };
        review.Reset(kind, cards, range);
        for (var question = 1; question <= 3; question++)
        {
            var isRight = question != 2;
            var choice = review.Choices.First(choice => choice.IsCorrect == isRight);
            choice.SelectCommand.Execute(null);
            choice.SelectCommand.Execute(null);
            var answers = results.Get(StudyExercise.Get(kind));
            Assert.Equal((question, isRight ? 1 : 0, 1), (answers.Count, answers[^1].Right, answers[^1].Total));
            Assert.Equal(isRight, answers[^1].Given is null);
            Assert.NotEmpty(answers[^1].Asked!);
            Assert.NotEqual(answers[^1].Asked, answers[^1].Given);

            // Nazwa z podpowiedzi jest tą samą, którą sowa podaje po błędzie
            Assert.True(isRight || review.Message.EndsWith($"To jest {answers[^1].Asked}.", StringComparison.Ordinal), review.Message);
            review.NextCommand.Execute(null);
        }
    }
}
