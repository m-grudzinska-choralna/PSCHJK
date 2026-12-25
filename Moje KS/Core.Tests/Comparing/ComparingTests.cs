using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.ViewModels;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.Comparing;

/// <summary>Odpowiadanie, poprawianie i wyniki. Zwykły przebieg serii sprawdzają testy wspólne dla wszystkich ćwiczeń.</summary>
[DisplayName("25. Porównaj z zapisem: przebieg ćwiczenia")]
public sealed class ComparingTests
{
    private static Student CreateOrder(int classNumber = 6) => new(classNumber, DictationKind.SoundOrder);

    private static DictationCard GetCard(Student student, int place) =>
        student.Screen.Choices.Single(card => card.Answer == student.Screen.Question!.Order![place]);

    /// <summary>Klika karty w podanej kolejności, licząc od 0 według dobrego rozwiązania.</summary>
    private static void Click(Student student, params int[] places)
    {
        foreach (var place in places)
        {
            GetCard(student, place).SelectCommand.Execute(null);
        }
    }

    private static IReadOnlyList<int?> GetPlaces(Student student) => Enumerable.Range(0, 4).Select(place => GetCard(student, place).Place).ToList();

    private static IReadOnlyList<StudyAnswer> GetResults(Student student) => student.Results.Get(StudyExercise.Get(student.Screen.Kind.Kind, isRhythmOnly: false));

    // ---- Jaka kolejność? ----

    [Fact]
    public void Five_right_orders_finish_the_series()
    {
        var student = CreateOrder();
        var screen = student.Screen;
        for (var number = 1; number <= 5; number++)
        {
            var question = screen.Question!;
            Assert.StartsWith($"Przykład {number} z 5", screen.Details);
            Assert.Equal("Posłuchaj i klikaj karty w takiej kolejności, w jakiej je słyszysz.", screen.Message);
            Assert.Equal(new[] { "1.", "2.", "3.", "4." }, screen.Fragments.Select(fragment => fragment.Label));
            Assert.True(screen.TogglePlaybackCommand.CanExecute(null));
            Assert.False(screen.NextCommand.CanExecute(null));
            Click(student, 0, 1, 2);
            Assert.Equal("Która karta jest następna?", screen.Message);
            Assert.False(screen.CheckCommand.CanExecute(null));

            // Enter bez kompletu numerów nic nie robi
            screen.Confirm();
            Assert.Empty(GetResults(student).Skip(4 * (number - 1)));
            Click(student, 3);
            Assert.Equal("Gotowe? Kliknij „Sprawdź”. Kliknięta karta traci numer.", screen.Message);
            Assert.Equal(new int?[] { 1, 2, 3, 4 }, GetPlaces(student));
            screen.Confirm();
            Assert.True(screen.IsFinished);
            Assert.Equal(MascotMood.Happy, screen.Mood);
            Assert.StartsWith($"Brawo! {question.Explanation}", screen.Message);
            Assert.All(screen.Choices, card => Assert.Equal((true, false), (card.IsRight, card.IsMistake)));
            Assert.Equal(4 * number, GetResults(student).Count);
            Assert.All(GetResults(student), answer => Assert.Equal((1, 1, null), (answer.Right, answer.Total, answer.Given)));
            if (number < 5)
            {
                screen.Confirm();
                Assert.NotSame(question, screen.Question);
                Assert.All(screen.Choices, card => Assert.False(card.HasPlace));
            }
        }

        Assert.EndsWith(" Koniec serii: 5 z 5. Gwiazdki: +3.", screen.Message);
        Assert.Equal("Nowa seria", screen.NextButtonText);
    }

    [Fact]
    public void Clicked_card_loses_its_number_and_the_next_one_takes_it()
    {
        var student = CreateOrder();
        Click(student, 0, 1, 2);
        Click(student, 1);
        Assert.Equal(new int?[] { 1, null, 3, null }, GetPlaces(student));
        Click(student, 3, 1);
        Assert.Equal(new int?[] { 1, 4, 3, 2 }, GetPlaces(student));
    }

    [Fact]
    public void Backspace_and_clear_remove_numbers()
    {
        var student = CreateOrder();
        var screen = student.Screen;
        Assert.False(screen.RemoveCommand.CanExecute(null));
        Assert.False(screen.ClearCommand.CanExecute(null));
        Assert.True(screen.HasCheckButton);
        Assert.False(screen.HasRemoveButton);
        Click(student, 2, 0, 1);
        screen.RemoveCommand.Execute(null);
        Assert.Equal(new int?[] { 2, null, 1, null }, GetPlaces(student));
        screen.ClearCommand.Execute(null);
        Assert.Equal(new int?[] { null, null, null, null }, GetPlaces(student));
        Assert.False(screen.ClearCommand.CanExecute(null));
        Assert.Empty(GetResults(student));
    }

    [Fact]
    public void Wrong_cards_can_be_corrected_but_only_the_first_check_counts()
    {
        var student = CreateOrder();
        var screen = student.Screen;
        var question = screen.Question!;
        var names = question.Order!.Select(answer => answer.Name).ToList();
        Click(student, 0, 2, 1, 3);
        screen.CheckCommand.Execute(null);
        Assert.False(screen.IsFinished);
        Assert.Equal("Na swoim miejscu: 2 z 4. Posłuchaj jeszcze raz i popraw czerwone karty.", screen.Message);
        Assert.Equal(new[] { true, false, false, true }, Enumerable.Range(0, 4).Select(place => GetCard(student, place).IsRight));
        Assert.Equal(new[] { false, true, true, false }, Enumerable.Range(0, 4).Select(place => GetCard(student, place).IsMistake));

        // Asked to miejsce w kolejności, a Given to karta, którą uczeń tam postawił
        var results = GetResults(student);
        Assert.Equal(
            new[] { (names[0], null), (names[2], names[1]), (names[1], names[2]), (names[3], null) }.OrderBy(pair => pair.Item1),
            results.Select(answer => (answer.Asked!, answer.Given)).OrderBy(pair => pair.Item1));
        Assert.All(screen.Choices, card => Assert.Same(card.Answer!.Sheet, card.Rows));

        // Czerwone karty od razu czekają na nowe numery, a zielone zostają
        Click(student, 1);
        Assert.Equal(new int?[] { 1, 2, null, 4 }, GetPlaces(student));
        Assert.All(screen.Choices, card => Assert.False(card.IsMistake));
        Click(student, 2);
        screen.CheckCommand.Execute(null);
        Assert.True(screen.IsFinished);
        Assert.StartsWith($"Teraz jest dobrze! {question.Explanation}", screen.Message);
        Assert.Equal("Przykład 1 z 5 · dobrze: 0 z 1", screen.Details);
        Assert.Equal(4, GetResults(student).Count);
        Assert.All(screen.Choices, card => Assert.Same(card.Answer!.Solution, card.Rows));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void Solution_numbers_all_cards(int clicked)
    {
        var student = CreateOrder();
        var screen = student.Screen;
        Click(student, new[] { 1, 0 }.Take(clicked).ToArray());
        screen.ShowSolutionCommand.Execute(null);
        Assert.True(screen.IsFinished);
        Assert.Equal(new int?[] { 1, 2, 3, 4 }, GetPlaces(student));
        Assert.All(screen.Choices, card => Assert.Equal((true, false), (card.IsRight, card.IsMistake)));
        Assert.All(screen.Choices, card => Assert.Same(card.Answer!.Solution, card.Rows));
        Assert.StartsWith(screen.Question!.Explanation, screen.Message);
        Assert.Equal("Przykład 1 z 5 · dobrze: 0 z 1", screen.Details);

        // Kto od razu ogląda rozwiązanie, ten jeszcze nie odpowiadał
        Assert.Equal(clicked, GetResults(student).Count);
        Assert.All(GetResults(student), answer => Assert.Equal(0, answer.Right));

        // Po rozwiązaniu numerów nie da się zmienić
        Click(student, 0);
        Assert.Equal(new int?[] { 1, 2, 3, 4 }, GetPlaces(student));
        Assert.False(screen.RemoveCommand.CanExecute(null));
        Assert.False(screen.CheckCommand.CanExecute(null));
        Assert.True(screen.NextCommand.CanExecute(null));
    }

    [Fact]
    public void Solution_after_a_check_does_not_change_the_result()
    {
        var student = CreateOrder();
        Click(student, 1, 0, 2, 3);
        student.Screen.CheckCommand.Execute(null);
        student.Screen.ShowSolutionCommand.Execute(null);
        Assert.Equal(new[] { 0, 0, 1, 1 }, GetResults(student).Select(answer => answer.Right).Order());

        // Następne pytanie liczy sprawdzenia od nowa
        student.Screen.NextCommand.Execute(null);
        Click(student, 0, 1, 2, 3);
        student.Screen.CheckCommand.Execute(null);
        Assert.StartsWith("Brawo!", student.Screen.Message);
        Assert.Equal(8, GetResults(student).Count);
    }

    // Z dwóch pozycji każda jest na dwóch kartach, od różnych nut. Pomylenie takich samych interwałów nie mówi, co się komu myli
    [Fact]
    public void Two_topics_fill_four_cards()
    {
        var student = CreateOrder(2);
        student.Select("3", "3>");
        var order = student.Screen.Question!.Order!;
        Assert.Equal(new[] { 2, 2 }, order.GroupBy(answer => answer.Name).Select(group => group.Count()));
        var second = Enumerable.Range(1, 3).First(place => order[place].Name == order[0].Name);
        var others = Enumerable.Range(1, 3).Where(place => place != second).ToArray();
        var places = new int[4];
        (places[0], places[second], places[others[0]], places[others[1]]) = (second, 0, others[0], others[1]);
        Click(student, places);
        student.Screen.CheckCommand.Execute(null);
        Assert.Equal("Na swoim miejscu: 2 z 4. Posłuchaj jeszcze raz i popraw czerwone karty.", student.Screen.Message);
        Assert.Equal(2, GetResults(student).Count(answer => answer.Right == 0));
        Assert.All(GetResults(student), answer => Assert.Null(answer.Given));
    }

    [Fact]
    public void Digits_number_the_cards()
    {
        var student = CreateOrder();
        student.Screen.SelectByDigit(3);
        student.Screen.SelectByDigit(1);
        student.Screen.SelectByDigit(5);
        Assert.Equal(new int?[] { 2, null, 1, null }, student.Screen.Choices.Select(card => card.Place));
    }

    // ---- Pozostałe ----

    [Fact]
    public void Cards_with_notes_get_captions_after_the_answer()
    {
        var student = new Student(6, DictationKind.WhichNotation);
        Assert.All(student.Screen.Choices, card => Assert.Equal((true, true), (card.HasRows, ReferenceEquals(card.Answer!.Sheet, card.Rows))));
        student.Answer(isRight: false);
        Assert.All(student.Screen.Choices, card => Assert.Same(card.Answer!.Solution, card.Rows));
        Assert.Equal(new[] { "A", "B", "C", "D" }, student.Screen.Fragments.Select(fragment => fragment.Label));
    }

    [Theory]
    [InlineData(DictationKind.TrueOrFalse, "Prawda", "Fałsz")]
    [InlineData(DictationKind.SameOrDifferent, "takie same", "różne")]
    public void Only_a_card_that_names_the_mistake_goes_to_the_results(DictationKind kind, string yes, string no)
    {
        var student = new Student(6, kind);
        var seen = new HashSet<string>();
        for (var number = 1; number <= 10; number++)
        {
            var right = student.RightCard.Title;
            seen.Add(right);
            student.Answer(isRight: false);
            var result = GetResults(student)[^1];
            Assert.Equal((0, 1), (result.Right, result.Total));
            Assert.NotEmpty(result.Asked!);
            Assert.Equal(right == yes, result.Given is null);
            Assert.NotEqual(result.Asked, result.Given);
            student.Screen.NextCommand.Execute(null);
        }

        Assert.Equal(new[] { yes, no }.ToHashSet(), seen);
    }

    // Wyniki podpowiadają, co się z czym myli
    [Fact]
    public void Hint_names_confused_chords()
    {
        var student = new Student(3, DictationKind.SameOrDifferent);
        student.Select("dur", "moll");
        for (var number = 1; number <= 10; number++)
        {
            student.Screen.Choices[0].SelectCommand.Execute(null);
            student.Screen.NextCommand.Execute(null);
        }

        var summary = ResultSummary.Create(GetResults(student));
        Assert.Equal((5, 10), (summary.Right, summary.Total));
        Assert.StartsWith("Mylisz: ", summary.Hint);
    }

    [Theory]
    [InlineData(DictationKind.TrueOrFalse)]
    [InlineData(DictationKind.WhichNotation)]
    [InlineData(DictationKind.SoundOrder)]
    [InlineData(DictationKind.SameOrDifferent)]
    [InlineData(DictationKind.HowMany)]
    public void Options_have_the_clef_and_slower_playing(DictationKind kind)
    {
        var student = new Student(2, kind);
        var screen = student.Screen;
        Assert.True(screen.IsClefVisible && screen.IsSlowerVisible && screen.HasSetting && screen.HasTopics);
        Assert.False(screen.IsTonalityVisible || screen.IsMetreVisible || screen.IsTonicVisible);
        screen.IsBass = true;
        student.Answer(isRight: false);
        if (screen.IsOrder)
        {
            screen.ShowSolutionCommand.Execute(null);
        }

        var rows = screen.Rows ?? screen.SolutionRows ?? screen.Choices[0].Rows;
        Assert.True(rows![0] switch { SheetSlotsRow row => row.Bass, SheetBarsRow row => row.Bars[0].Bass, _ => false });
    }

    // Ćwiczenie jest od klasy 2, więc młodszy uczeń dostaje jej materiał
    [Fact]
    public void Class_one_gets_the_material_of_class_two()
    {
        var student = new Student(1, DictationKind.TrueOrFalse);
        Assert.True(student.Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.TrueOrFalse).IsLater);
        Assert.Equal(
            Ask.GetTopics(new TrueOrFalseExercise(), 2).Select(topic => topic.Title), student.Screen.Topics.Select(topic => topic.Topic.Title));
        Assert.NotNull(student.Screen.Question);
    }
}
