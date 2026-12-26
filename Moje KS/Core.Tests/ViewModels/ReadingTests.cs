using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.ViewModels;

/// <summary>Czytanie nut: seria pytań w dziale „Teoria” i te same rzeczy na kartach „Nauki z sową”.</summary>
[DisplayName("8. Trójdźwięki, gamy i tonacje z zapisu: przebieg")]
public sealed class ReadingTests
{
    private const int LastQuestion = 10;

    public static TheoryData<DictationKind> Kinds =>
        new(DictationKindInfo.All.Where(info => info.Mode == DictationMode.Reading).Select(info => info.Kind));

    /// <summary>Tylko ćwiczenia, w których każde pytanie to zapis nutowy.</summary>
    public static TheoryData<DictationKind> NoteKinds =>
        new(DictationKindInfo.All.Where(info => info.Group == ExerciseGroup.Reading).Select(info => info.Kind));

    /// <summary>Ćwiczenia, do których są karty w „Nauce z sową”.</summary>
    public static TheoryData<DictationKind> OwlKinds =>
        new(DictationKindInfo.All.Where(info => info.Mode == DictationMode.Reading && info.Kind != DictationKind.ReadSequences).Select(info => info.Kind));

    // ---- Seria ----

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Ten_right_answers_finish_the_series(DictationKind kind)
    {
        var student = new Student(6, kind);
        var screen = student.Screen;
        for (var number = 1; number <= LastQuestion; number++)
        {
            Assert.Equal((screen.Question!.Text, string.Empty), (screen.Message, screen.Comment));
            student.Answer(isRight: true);

            // Pytanie zostaje na ekranie, a pod nim staje wyjaśnienie
            Assert.Equal(screen.Question.Text, screen.Message);
            Assert.StartsWith($"Brawo! {screen.Question.Explanation}", screen.Comment);
            if (number < LastQuestion)
            {
                screen.NextCommand.Execute(null);
            }
        }

        Assert.EndsWith(" Koniec serii: 10 z 10. Gwiazdki: +3.", screen.Comment);
        Assert.Equal("Nowa seria", screen.NextButtonText);
        var results = student.Results.Get(StudyExercise.Get(kind, isRhythmOnly: false));
        Assert.Equal((10, 10), (results.Sum(answer => answer.Right), results.Sum(answer => answer.Total)));
    }

    [Theory]
    [MemberData(nameof(NoteKinds))]
    public void Notes_are_visible_from_the_beginning_and_the_solution_replaces_them(DictationKind kind)
    {
        var student = new Student(6, kind);
        var screen = student.Screen;
        var question = screen.Question!;
        Assert.True(screen.IsSheetShown);
        Assert.Equal(question.IsWide, screen.IsSheetWide);
        Assert.Same(question.Sheet, screen.Rows);

        student.Answer(isRight: false);

        Assert.Equal((question.Text, question.Explanation), (screen.Message, screen.Comment));
        Assert.Equal(MascotMood.Comforting, screen.Mood);
        Assert.Same(question.Solution, screen.Rows);
        Assert.False(screen.HasSolution);

        screen.NextCommand.Execute(null);
        Assert.Same(screen.Question!.Sheet, screen.Rows);
        Assert.Equal((string.Empty, MascotMood.Asking), (screen.Comment, screen.Mood));
    }

    // Inaczej wystarczyłoby posłuchać
    [Theory]
    [MemberData(nameof(NoteKinds))]
    public void Sound_is_available_after_the_answer(DictationKind kind)
    {
        var student = new Student(6, kind);
        Assert.False(student.Screen.TogglePlaybackCommand.CanExecute(null));
        Assert.Empty(student.Screen.Fragments);
        Assert.False(student.Screen.IsSlowerVisible);
        student.Answer(isRight: true);
        Assert.True(student.Screen.TogglePlaybackCommand.CanExecute(null));
        student.Screen.NextCommand.Execute(null);
        Assert.False(student.Screen.TogglePlaybackCommand.CanExecute(null));
    }

    [Fact]
    public void Mistake_is_recorded_with_both_names()
    {
        var student = new Student(4, DictationKind.ReadFunctions);
        var (right, wrong) = (student.RightCard, student.WrongCard);
        wrong.SelectCommand.Execute(null);
        var mistake = Assert.Single(student.Results.Get(StudyExercise.Get(DictationKind.ReadFunctions, isRhythmOnly: false)));
        Assert.Equal((0, right.Answer!.Name, wrong.Answer!.Name), (mistake.Right, mistake.Asked, mistake.Given));
    }

    [Fact]
    public void Tonality_can_be_chosen_for_functions()
    {
        var student = new Student(5, DictationKind.ReadFunctions);
        Assert.True(student.Screen.IsTonalityVisible);
        student.Screen.SelectedTonality = student.Screen.Tonalities.Single(option => option.Name == "c-moll");
        Assert.All(Enumerable.Range(0, 6), _ =>
        {
            Assert.EndsWith(" w c-moll?", student.Screen.Message);
            student.Answer(isRight: true);
            student.Screen.NextCommand.Execute(null);
        });

        foreach (var kind in new[] { DictationKind.ReadChords, DictationKind.ReadKeys, DictationKind.ReadScales })
        {
            Assert.False(new Student(5, kind).Screen.IsTonalityVisible);
        }
    }

    // ---- Nauka z sową ----

    private static MainViewModel Open(DictationKind kind, int classNumber = 6)
    {
        var main = new MainViewModel { IsSoundEnabled = false };
        main.Study.SelectedLevel = Ask.Class(classNumber);
        main.SelectExerciseCommand.Execute("Teoria");
        main.Dictation.Kinds.Single(tile => tile.Info.Kind == kind).SelectCommand.Execute(null);
        return main;
    }

    private static string GetPrefix(DictationKind kind) => kind switch
    {
        DictationKind.ReadChords => "akord|",
        DictationKind.ReadKeys => "tonacja|",
        DictationKind.ReadFunctions => "funkcja|",
        DictationKind.Signs => "znak|",
        DictationKind.Terms => "slowo|",
        DictationKind.WorkElements => "dzielo|",
        DictationKind.Epochs => "epoka|",
        DictationKind.CircleOfFifths => "kolo|",
        _ => "gama|"
    };

    [Theory]
    [MemberData(nameof(OwlKinds))]
    public void Owl_asks_about_the_same_material(DictationKind kind)
    {
        var main = Open(kind);
        Assert.Equal((true, false, true), (main.IsReviewAvailable, main.IsReviewVisible, main.IsLessonVisible));

        main.IsReview = true;
        Assert.Equal((true, false), (main.IsReviewVisible, main.IsLessonVisible));
        for (var number = 0; number < 12; number++)
        {
            var review = main.Review;
            // W miejscu nut może też stać słowo
            Assert.True(review.IsSheetQuestion ^ review.Word is not null);
            Assert.Equal(review.Question!.Word?.Asked, review.Word);
            Assert.False(review.IsStaffQuestion || review.IsKeyQuestion || review.IsSymbolQuestion);
            Assert.Same(review.Question.Sheet, review.SheetRows);
            Assert.Equal(review.Question.Text, review.Message);
            Assert.InRange(review.Choices.Count, 3, 4);
            var isRight = number % 3 != 0;
            var chosen = review.Choices.First(choice => choice.IsCorrect == isRight);
            var correct = review.Choices.Single(choice => choice.IsCorrect).Answer;
            chosen.SelectCommand.Execute(null);
            Assert.Same(review.Question.Solution, review.SheetRows);
            Assert.Equal(review.Question.Word?.Solved, review.Word);
            if (!isRight && StudyExercise.Get(kind, isRhythmOnly: false).Kind!.Group == ExerciseGroup.Knowledge)
            {
                Assert.EndsWith($" {review.Question.Explanation}", review.Message);
            }
            else if (!isRight)
            {
                Assert.EndsWith(
                    $" To jest {(correct.Subtitle.Length == 0 ? correct.Title : $"{correct.Title} ({correct.Subtitle})")}.", review.Message);
            }

            review.NextCommand.Execute(null);
            review.CloseRewardCommand.Execute(null);
        }

        Assert.All(main.Review.Progress.Cards.Keys, key => Assert.StartsWith(GetPrefix(kind), key));
        Assert.NotEmpty(main.Review.Progress.Cards);

        // Po wyłączeniu wraca seria pytań
        main.IsReview = false;
        Assert.Equal((false, true), (main.IsReviewVisible, main.IsLessonVisible));
        Assert.NotNull(main.Dictation.Question);
    }

    [Fact]
    public void Owl_uses_the_options_of_the_exercise()
    {
        var main = Open(DictationKind.ReadChords);
        main.IsReview = true;
        foreach (var topic in main.Dictation.Topics)
        {
            topic.IsSelected = topic.Topic.Title is "D7" or "zm";
        }

        var asked = new HashSet<string>();
        for (var number = 0; number < 8; number++)
        {
            asked.Add(main.Review.Choices.Single(choice => choice.IsCorrect).Answer.Title);
            main.Review.Choices.Single(choice => choice.IsCorrect).SelectCommand.Execute(null);
            main.Review.NextCommand.Execute(null);
            if (main.Review.IsFinished)
            {
                main.Review.ContinueCommand.Execute(null);
            }
        }

        Assert.Equal(new[] { "D7", "zm" }, asked.Order(StringComparer.Ordinal));

        // Klucz basowy to osobne karty
        main.Dictation.IsBass = true;
        Assert.True(Assert.IsType<SheetSlotsRow>(Assert.Single(main.Review.SheetRows!)).Bass);

        foreach (var topic in main.Dictation.Topics)
        {
            topic.IsSelected = false;
        }

        Assert.True(main.Review.IsEmpty);
        Assert.Equal("Najpierw wybierz coś do nauki w panelu „Opcje”.", main.Review.Message);
    }

    [Fact]
    public void Owl_is_available_only_where_it_has_cards()
    {
        var main = Open(DictationKind.ReadKeys);
        main.IsReview = true;
        Assert.True(main.IsReviewVisible);

        // Na ekranie wyboru nie ma czego powtarzać
        main.Dictation.ShowGalleryCommand.Execute(null);
        Assert.Equal((false, false, true), (main.IsReviewAvailable, main.IsReviewVisible, main.IsLessonVisible));

        main.Dictation.Kinds.Single(tile => tile.Info.Kind == DictationKind.BuildInterval).SelectCommand.Execute(null);
        Assert.Equal((false, false, true), (main.IsReviewAvailable, main.IsReviewVisible, main.IsLessonVisible));

        // Do progresji nie ma kart, choć to też czytanie nut
        main.Dictation.ShowGalleryCommand.Execute(null);
        main.Dictation.Kinds.Single(tile => tile.Info.Kind == DictationKind.ReadSequences).SelectCommand.Execute(null);
        Assert.Equal((false, false, true), (main.IsReviewAvailable, main.IsReviewVisible, main.IsLessonVisible));

        main.Dictation.ShowGalleryCommand.Execute(null);
        main.Dictation.Kinds.Single(tile => tile.Info.Kind == DictationKind.ReadScales).SelectCommand.Execute(null);
        Assert.True(main.IsReviewVisible);
        Assert.Equal("Jaka to gama?", main.Review.Message);

        main.SelectExerciseCommand.Execute("Rozpoznawanie nut");
        Assert.True(main.IsReviewVisible);
        Assert.Equal("Jaka to nuta?", main.Review.Message);
        Assert.False(main.Review.IsSheetQuestion);

        main.SelectExerciseCommand.Execute("Dyktanda");
        main.Dictation.Kinds.Single(tile => tile.Info.Kind == DictationKind.Chords).SelectCommand.Execute(null);
        Assert.False(main.IsReviewAvailable);
        main.Dictation.ShowGalleryCommand.Execute(null);
    }

    [Theory]
    [MemberData(nameof(OwlKinds))]
    public void Results_open_the_series_or_the_owl(DictationKind kind)
    {
        var main = new MainViewModel { IsSoundEnabled = false };
        main.Study.SelectedLevel = Ask.Class(6);
        var info = DictationKindInfo.All.Single(item => item.Kind == kind);
        foreach (var isReview in new[] { true, false, true })
        {
            var exercise = StudyExercise.All.Single(item => isReview ? item.ReviewSource == info : item.Kind == info);
            main.Results.OpenCommand.Execute(null);
            main.Results.Areas.SelectMany(area => area.Rows).Single(row => row.Exercise == exercise).PractiseCommand.Execute(null);
            Assert.Equal("Teoria", main.SelectedExercise);
            Assert.Equal(info, main.Dictation.Kind);
            Assert.Equal((true, isReview), (main.Dictation.IsExercise, main.IsReviewVisible));
            if (isReview)
            {
                Assert.Equal(exercise.Review, main.Dictation.ReviewKind);
                Assert.True(main.Review.IsSheetQuestion ^ main.Review.Word is not null);
            }
        }

        main.Dictation.ShowGalleryCommand.Execute(null);
    }

    // Słowa w dwóch wierszach, a symbol akordu w jednym. Opis znaku ma najwyżej trzy
    [Theory]
    [InlineData("pauza ósemkowa", 2)]
    [InlineData("moll harmoniczna", 2)]
    [InlineData("moll 6/4", 1)]
    [InlineData("D7", 1)]
    [InlineData("łączy dwie nuty w jeden dźwięk", 3)]
    [InlineData("graj krótko, odrywaj dźwięki", 3)]
    public void Long_names_take_more_lines(string title, int lines) =>
        Assert.Equal(lines, new ReviewChoice(new ReviewAnswer(title), isCorrect: true, _ => { }).TitleLines.Count);

    [Theory]
    [InlineData("da capo al fine", "da capo/al fine")]
    [InlineData("pauza ósemkowa", "pauza/ósemkowa")]
    [InlineData("łączy dwie nuty w jeden dźwięk", "łączy dwie/nuty w jeden/dźwięk")]
    public void Lines_are_evenly_long(string title, string lines) =>
        Assert.Equal(lines, string.Join("/", new ReviewChoice(new ReviewAnswer(title), isCorrect: true, _ => { }).TitleLines));
}
