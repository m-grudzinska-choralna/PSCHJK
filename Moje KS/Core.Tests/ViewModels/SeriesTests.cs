using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.ViewModels;

/// <summary>Serie dziesięciu pytań z odpowiedziami na kartach.</summary>
[DisplayName("Serie pytań")]
public sealed class SeriesTests
{
    private const int LastQuestion = 10;

    public static TheoryData<DictationKind> Kinds =>
        new(DictationKindInfo.All.Where(info => info.Mode == DictationMode.Series).Select(info => info.Kind));

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Ten_right_answers_finish_the_series(DictationKind kind)
    {
        var student = new Student(6, kind);
        var screen = student.Screen;
        for (var number = 1; number <= LastQuestion; number++)
        {
            var progress = number == 1 ? string.Empty : $" · dobrze: {number - 1} z {number - 1}";
            Assert.Equal($"Przykład {number} z 10{progress}", screen.Details);
            Assert.Equal(screen.Question!.Text, screen.Message);
            student.Answer(isRight: true);
            Assert.StartsWith($"Brawo! {screen.Question.Explanation}", screen.Message);
            if (number < LastQuestion)
            {
                Assert.Equal("Dalej", screen.NextButtonText);
                screen.NextCommand.Execute(null);
            }
        }

        Assert.EndsWith(" Koniec serii: 10 z 10. Gwiazdki: +3.", screen.Message);
        Assert.Equal("Nowa seria", screen.NextButtonText);
        screen.NextCommand.Execute(null);
        Assert.Equal("Przykład 1 z 10", screen.Details);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Mistake_shows_the_right_card_and_the_solution(DictationKind kind)
    {
        var student = new Student(6, kind);
        var screen = student.Screen;
        var question = screen.Question!;
        var (right, wrong) = (student.RightCard, student.WrongCard);
        Assert.False(screen.HasSolution);
        Assert.Equal(question.Parts.Select(part => part.Label), screen.Fragments.Select(fragment => fragment.Label));

        wrong.SelectCommand.Execute(null);

        Assert.Equal($"{question.Explanation} Posłuchaj jeszcze raz.", screen.Message);
        Assert.Equal(MascotMood.Comforting, screen.Mood);
        Assert.Same(question.Solution, screen.SolutionRows);
        Assert.Equal(
            question.Parts.Concat(question.SolutionParts).Select(part => part.Label), screen.Fragments.Select(fragment => fragment.Label));
        Assert.All(screen.Choices, card =>
        {
            Assert.Equal(card == right, card.IsRight);
            Assert.Equal(card == wrong, card.IsMistake);
            Assert.Equal(card != right && card != wrong, card.IsFaded);
        });
    }

    [Theory]
    [InlineData(10, 3)]
    [InlineData(9, 3)]
    [InlineData(8, 2)]
    [InlineData(3, 1)]
    [InlineData(2, 0)]
    public void Every_three_right_answers_give_a_star(int right, int stars)
    {
        var student = new Student(6, DictationKind.Intervals);
        for (var number = 1; number <= LastQuestion; number++)
        {
            Assert.Equal(0, student.Review.Stars);
            student.Answer(number <= right);
            if (number < LastQuestion)
            {
                student.Screen.NextCommand.Execute(null);
            }
        }

        Assert.Equal(stars, student.Review.Stars);
        Assert.Contains($"Koniec serii: {right} z 10.", student.Screen.Message);
        Assert.Equal(stars > 0, student.Screen.Message.EndsWith($" Gwiazdki: +{stars}."));
    }

    [Fact]
    public void Only_the_first_answer_counts()
    {
        var student = new Student(6, DictationKind.Scales);
        student.Answer(isRight: false);
        var message = student.Screen.Message;
        student.Answer(isRight: true);
        Assert.Equal(message, student.Screen.Message);
        Assert.Equal("Przykład 1 z 10 · dobrze: 0 z 1", student.Screen.Details);
    }

    [Fact]
    public void Next_question_waits_for_the_answer()
    {
        var student = new Student(6, DictationKind.Degrees);
        var question = student.Screen.Question;
        Assert.False(student.Screen.NextCommand.CanExecute(null));
        student.Screen.Confirm();
        Assert.Same(question, student.Screen.Question);

        student.Answer(isRight: true);
        student.Screen.Confirm();
        Assert.NotSame(question, student.Screen.Question);
        Assert.False(student.Screen.HasSolution);
    }

    [Fact]
    public void Digit_chooses_the_card_with_this_number()
    {
        var student = new Student(6, DictationKind.Cadences);
        student.Screen.SelectByDigit(6);
        Assert.False(student.Screen.IsFinished);
        student.Screen.SelectByDigit(student.RightCard.Index + 1);
        Assert.StartsWith("Brawo!", student.Screen.Message);
    }

    [Theory]
    [InlineData(DictationKind.Scales, "co najmniej dwie pozycje", "dur, naturalna")]
    [InlineData(DictationKind.MelodyFeatures, "co najmniej jedną pozycję", "metrum")]
    [InlineData(DictationKind.Instruments, "co najmniej dwie pozycje", "flet, tuba")]
    public void Too_few_topics_are_explained(DictationKind kind, string expected, string enough)
    {
        var student = new Student(6, kind);
        var topics = enough.Split(", ");
        student.Select(topics.Skip(1).ToArray());
        Assert.Equal($"Wybierz w panelu „Opcje” {expected}.", student.Screen.Message);
        Assert.Empty(student.Screen.Choices);
        Assert.False(student.Screen.TogglePlaybackCommand.CanExecute(null));

        student.Select(topics);
        Assert.Equal("Przykład 1 z 10", student.Screen.Details);
        Assert.NotNull(student.Screen.Question);
    }

    [Theory]
    [InlineData(DictationKind.Degrees)]
    [InlineData(DictationKind.Functions)]
    [InlineData(DictationKind.Cadences)]
    public void Chosen_key_is_used(DictationKind kind)
    {
        var student = new Student(6, kind);
        student.Screen.SelectedTonality = student.Screen.Tonalities.Single(option => option.Name == "g-moll");
        for (var number = 1; number <= 5; number++)
        {
            Assert.Contains("g-moll", student.Screen.Question!.Explanation);
            student.Answer(isRight: true);
            student.Screen.NextCommand.Execute(null);
        }
    }

    [Fact]
    public void Setting_and_topics_survive_changes()
    {
        const string melody = "melodia w tej gamie";
        var student = new Student(6, DictationKind.Scales);
        student.Choose(melody);
        Assert.Equal("W jakiej gamie jest ta melodia?", student.Screen.Message);

        // Ustawienie wraca po innym ćwiczeniu, a odznaczona pozycja nie wraca po zmianie ustawienia
        student.Open(DictationKind.Intervals);
        student.Open(DictationKind.Scales);
        Assert.Equal(melody, student.Screen.SelectedSetting!.Name);
        student.Screen.Topics.Single(topic => topic.Topic.Title == "naturalna").IsSelected = false;
        student.Choose("gama w górę i w dół");
        Assert.Equal(
            new[] { "dur", "harmoniczna", "dorycka", "melodyczna" }, student.Screen.Topics.Where(topic => topic.IsSelected).Select(topic => topic.Topic.Title));
    }

    // Uczeń klasy 1 może spróbować ćwiczenia dla starszych: dostaje wtedy materiał klasy, w której się ono zaczyna
    [Theory]
    [InlineData(DictationKind.Scales, "dur, naturalna, harmoniczna")]
    [InlineData(DictationKind.Functions, "T, S, D")]
    [InlineData(DictationKind.Cadences, "mała, wielka, zawieszona")]
    public void Younger_class_gets_the_first_material(DictationKind kind, string expected)
    {
        var student = new Student(1, kind);
        var selected = student.Screen.Topics.Where(topic => topic.IsSelected).Select(topic => topic.Topic.Title);
        Assert.Equal(expected, string.Join(", ", selected));
        Assert.True(student.Screen.RecognitionKinds.Single(tile => tile.Info.Kind == kind).IsLater);
    }

    [Fact]
    public void Class_is_remembered_between_visits()
    {
        var saved = new Dictionary<string, string>();
        var (read, write) = (ReviewStorage.Read, ReviewStorage.Write);
        try
        {
            ReviewStorage.Read = saved.GetValueOrDefault;
            ReviewStorage.Write = (key, text) =>
            {
                saved[key] = text;
                return true;
            };
            _ = new DictationViewModel(new ReviewViewModel()) { SelectedLevel = Ask.Class(4) };
            Assert.Equal(4, new DictationViewModel(new ReviewViewModel()).SelectedLevel.Number);
        }
        finally
        {
            (ReviewStorage.Read, ReviewStorage.Write) = (read, write);
        }
    }
}
