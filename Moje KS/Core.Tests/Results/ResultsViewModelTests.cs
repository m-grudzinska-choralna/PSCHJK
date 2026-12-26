using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.Results;

/// <summary>To, co pokazuje i podpowiada ekran „Co już umiem”.</summary>
[DisplayName("20. Co już umiem: wyniki i podpowiedzi sowy")]
public sealed class ResultsViewModelTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 12, 24);

    private readonly Storage _storage = new();
    private readonly Files _files = new();
    private readonly StudyResults _results = new();
    private readonly StudyViewModel _study = new();
    private readonly ReviewViewModel _review;
    private readonly ResultsViewModel _screen;

    public ResultsViewModelTests()
    {
        _review = new ReviewViewModel(_results);
        _screen = new ResultsViewModel(_results, _study, _review);
    }

    public void Dispose()
    {
        _files.Dispose();
        _storage.Dispose();
    }

    private IEnumerable<ResultRow> Rows => _screen.Areas.SelectMany(area => area.Rows);

    private ResultRow GetRow(string title) => Rows.Single(row => row.Title == title);

    private void Open(int classNumber)
    {
        _study.SelectedLevel = Ask.Class(classNumber);
        _screen.OpenCommand.Execute(null);
    }

    /// <summary>Same dobre odpowiedzi i na początku tyle złych, ile brakuje do <paramref name="total"/>.</summary>
    private void Add(DictationKind kind, int right, int total, int daysAgo = 0, bool isRhythmOnly = false) =>
        Add(StudyExercise.Get(kind, isRhythmOnly), right, total, daysAgo);

    private void Add(StudyExercise exercise, int right, int total, int daysAgo = 0)
    {
        _results.Today = () => Today.AddDays(-daysAgo);
        _results.Add(exercise, Enumerable.Range(0, total).Select(number => new StudyAnswer { Right = number < total - right ? 0 : 1, Total = 1 }).ToArray());
        _results.Today = () => Today;
    }

    [Theory]
    [InlineData(1, 23)]
    [InlineData(2, 39)]
    [InlineData(3, 46)]
    [InlineData(4, 58)]
    [InlineData(5, 67)]
    [InlineData(6, 69)]
    public void New_pupil_sees_exercises_of_the_class(int classNumber, int count)
    {
        Open(classNumber);
        Assert.True(_screen.IsOpen);
        Assert.Equal(count, Rows.Count());
        Assert.Equal(
            StudyExercise.All.Where(exercise => exercise.FromClass <= classNumber && !exercise.IsRhythmOnly).ToHashSet(),
            Rows.Select(row => row.Exercise).ToHashSet());
        Assert.All(Rows, row => Assert.Equal(("jeszcze bez wyniku", "", false, ResultMark.Unknown), (row.Details, row.Score, row.HasResult, row.Mark)));
        Assert.All(_screen.Areas, area => Assert.False(area.HasResult));
        var areas = new[] { "Nuty i znaki", "Interwały", "Trójdźwięki i harmonia", "Gamy i tonacje", "Rytm", "Melodia", "Śpiewanie", "Porównywanie i liczenie", "Wiedza o muzyce" };
        Assert.Equal(areas.Where(area => classNumber > 1 || area != "Porównywanie i liczenie"), _screen.Areas.Select(area => area.Title));
        Assert.Equal("Tu zobaczysz, co już umiesz. Wybierz ćwiczenie i zaczynamy!", _screen.Message);
        Assert.Null(_screen.Suggestion);
        Assert.Equal("0 gwiazdek", _screen.StarsText);
    }

    [Fact]
    public void Practised_exercises_are_shown_in_every_class()
    {
        Add(DictationKind.Cadences, 3, 4);
        Add(DictationKind.Gaps, 5, 5, isRhythmOnly: true);
        Open(1);
        Assert.Equal(25, Rows.Count());
        Assert.Equal("3 z 4", GetRow("Kadencje").Score);
        Assert.Equal("5 z 5", GetRow("Uzupełnianka (sam rytm)").Score);
        Assert.Equal("Rytm", _screen.Areas.Single(area => area.Rows.Contains(GetRow("Uzupełnianka (sam rytm)"))).Title);
        Assert.False(GetRow("Uzupełnianka").HasResult);
    }

    [Theory]
    [InlineData(4, 4, ResultMark.Unknown)]
    [InlineData(0, 4, ResultMark.Unknown)]
    [InlineData(5, 5, ResultMark.Good)]
    [InlineData(17, 20, ResultMark.Good)]
    [InlineData(16, 20, ResultMark.Fair)]
    [InlineData(12, 20, ResultMark.Fair)]
    [InlineData(11, 20, ResultMark.Weak)]
    [InlineData(0, 20, ResultMark.Weak)]
    public void Colour_depends_on_right_answers(int right, int total, ResultMark mark)
    {
        Add(DictationKind.Intervals, right, total);
        Open(1);
        var row = GetRow("Interwały");
        Assert.Equal((mark, $"{right} z {total}"), (row.Mark, row.Score));
        Assert.Equal((double)right / total, row.Summary.Share);
        Assert.Equal(mark, _screen.Areas.Single(area => area.Rows.Contains(row)).Mark);
    }

    [Fact]
    public void Area_adds_its_exercises_together()
    {
        Add(DictationKind.Intervals, 9, 10);
        Add(DictationKind.IntervalSearch, 1, 5);
        Open(3);
        var area = _screen.Areas.Single(area => area.Title == "Interwały");
        Assert.True(area.HasResult);
        Assert.Equal(10 / 15.0, area.Share);
        Assert.Equal(ResultMark.Fair, area.Mark);
        Assert.False(_screen.Areas.Single(area => area.Title == "Rytm").HasResult);
    }

    [Fact]
    public void Details_say_when_and_how_it_goes()
    {
        Add(DictationKind.Chords, 10, 30, daysAgo: 8);
        Add(DictationKind.Chords, 28, 30, daysAgo: 1);
        Add(DictationKind.Degrees, 28, 30, daysAgo: 40);
        Add(StudyExercise.Get(ReviewKind.Notes), 3, 3);
        _review.Progress.Cards[ReviewDeck.GetKeyPrefix(ReviewKind.Notes) + "wiolinowy|23|none"] = new ReviewCardState { IsMastered = true };
        _review.Progress.Cards[ReviewDeck.GetKeyPrefix(ReviewKind.Notes) + "wiolinowy|24|none"] = new ReviewCardState { IsMastered = false };
        _review.Progress.Cards[ReviewDeck.GetKeyPrefix(ReviewKind.Keys) + "23|none"] = new ReviewCardState { IsMastered = true };
        Open(4);
        Assert.Equal("wczoraj · coraz lepiej", GetRow("Trójdźwięki").Details);
        Assert.Equal("14 listopada", GetRow("Stopnie gamy").Details);
        Assert.Equal("dzisiaj · na pamięć: 1", GetRow("Nauka z sową: nuty").Details);
        Assert.Equal("jeszcze bez wyniku", GetRow("Nauka z sową: klawisze").Details);
    }

    [Fact]
    public void Owl_suggests_the_weakest_exercise()
    {
        Add(DictationKind.Intervals, 9, 10);
        Add(DictationKind.Rhythm, 7, 10);
        _results.Add(StudyExercise.Get(DictationKind.Chords, false), Enumerable.Range(0, 6)
            .Select(number => StudyAnswer.Create("zwiększony", number < 2 ? null : "durowy")).ToArray());

        // Za mało odpowiedzi, żeby mówić, że to słabe
        Add(DictationKind.Instruments, 0, 4);
        Open(3);
        Assert.Equal("Poćwicz jeszcze: Trójdźwięki. Mylisz: durowy i zwiększony.", _screen.Message);
        Assert.Same(GetRow("Trójdźwięki"), _screen.Suggestion);
        Assert.Equal(MascotMood.Asking, _screen.Mood);
    }

    [Fact]
    public void Few_answers_are_not_praised()
    {
        Add(DictationKind.Intervals, 0, 3, daysAgo: 1);
        Add(DictationKind.Rhythm, 4, 4, daysAgo: 2);
        Open(5);
        Assert.Equal("Dobry początek! Ćwicz dalej: Interwały.", _screen.Message);
        Assert.Same(GetRow("Interwały"), _screen.Suggestion);
        Assert.Equal(MascotMood.Asking, _screen.Mood);
    }

    [Fact]
    public void Owl_suggests_something_new_and_then_the_oldest_exercise()
    {
        Add(DictationKind.Intervals, 9, 10);
        Open(3);

        // W klasie 3 dochodzą gamy i znana piosenka, która jest na liście pierwsza
        Assert.Equal("Świetnie Ci idzie! Spróbuj czegoś nowego: Znana piosenka.", _screen.Message);
        Assert.Equal(MascotMood.Happy, _screen.Mood);

        foreach (var exercise in Rows.Where(row => !row.HasResult).Select(row => row.Exercise).ToList())
        {
            Add(exercise, 10, 10, daysAgo: exercise.Kind?.Kind == DictationKind.Puzzle ? 5 : 2);
        }

        Open(3);
        Assert.Equal("Świetnie Ci idzie! Do powtórki: Układanka.", _screen.Message);
        Assert.Same(GetRow("Układanka"), _screen.Suggestion);
    }

    [Fact]
    public void Practising_closes_the_screen()
    {
        StudyExercise? practised = null;
        _screen.Practising += exercise => practised = exercise;
        Open(2);
        GetRow("Znajdź interwał").PractiseCommand.Execute(null);
        Assert.False(_screen.IsOpen);
        Assert.Equal(StudyExercise.Get(DictationKind.IntervalSearch, false), practised);
    }

    [Fact]
    public void Browser_without_permission_to_save_is_reported()
    {
        Open(1);
        Assert.False(_screen.IsSaveFailing);
        _storage.CanWrite = false;
        Add(DictationKind.Intervals, 1, 1);
        Open(1);
        Assert.True(_screen.IsSaveFailing);
    }

    // ---- Plik ----

    [Fact]
    public void Results_are_moved_in_a_file()
    {
        Add(DictationKind.Intervals, 7, 10, daysAgo: 3);
        _review.AddOutsideStars(22);
        Open(1);
        _screen.SaveFileCommand.Execute(null);
        var (name, text) = Assert.Single(_files.Saved);
        Assert.Equal("Moje KS wyniki 2026-12-24.json", name);
        Assert.Equal("Plik „Moje KS wyniki 2026-12-24.json” jest w pobranych. Na drugim urządzeniu otwórz ten ekran i kliknij „Wczytaj z pliku”.", _screen.FileMessage);

        // Drugie urządzenie ma już trochę swoich wyników
        using var storage = new Storage();
        var results = new StudyResults { Today = () => Today };
        results.Add(StudyExercise.Get(DictationKind.Chords, false), StudyAnswer.Create("durowy", null));
        var review = new ReviewViewModel(results);
        review.AddOutsideStars(1);
        var screen = new ResultsViewModel(results, new StudyViewModel(), review);
        screen.OpenCommand.Execute(null);
        _files.Chosen = text;
        screen.OpenFileCommand.Execute(null);
        Assert.True(screen.IsReplacing);
        Assert.Equal(
            "W pliku z 24 grudnia: 22 gwiazdki i 10 wyników. Zastąpi to, co jest na tym urządzeniu: 1 gwiazdka i 1 wynik.", screen.FileMessage);
        Assert.Equal((1, 1), (results.Count, review.Stars));

        screen.ReplaceCommand.Execute(null);
        Assert.False(screen.IsReplacing);
        Assert.Equal("Wczytano wyniki z pliku.", screen.FileMessage);
        Assert.Equal("22 gwiazdki", screen.StarsText);
        Assert.Equal(new[] { "7 z 10" }, screen.Areas.SelectMany(area => area.Rows).Where(row => row.HasResult).Select(row => row.Score));
        Assert.Equal(_review.Album.Select(slot => (slot.Code, slot.Count)), review.Album.Select(slot => (slot.Code, slot.Count)));

        // Zamiana od razu jest zapisana, więc zostaje po zamknięciu programu
        Assert.Equal(10, StudyResults.Load().Count);
        Assert.Equal(22, new ReviewViewModel().Stars);

        // Następne odpowiedzi dopisują się do wczytanych
        results.Add(StudyExercise.Get(DictationKind.Intervals, false), StudyAnswer.Create("tercja mała", null));
        Assert.Equal(11, StudyResults.Load().Count);
    }

    [Fact]
    public void Loading_can_be_cancelled()
    {
        Add(DictationKind.Intervals, 7, 10);
        Open(1);

        // Zamknięte okno wyboru pliku
        _screen.OpenFileCommand.Execute(null);
        Assert.Equal((false, ""), (_screen.IsReplacing, _screen.FileMessage));

        _files.Chosen = ResultsFile.Create(new StudyResults(), new ReviewProgress());
        _screen.OpenFileCommand.Execute(null);
        Assert.True(_screen.IsReplacing);
        _screen.CancelReplacingCommand.Execute(null);
        Assert.Equal((false, ""), (_screen.IsReplacing, _screen.FileMessage));
        _screen.ReplaceCommand.Execute(null);
        Assert.Equal(10, _results.Count);

        // Ponowne otwarcie ekranu też anuluje pytanie
        _screen.OpenFileCommand.Execute(null);
        _screen.CloseCommand.Execute(null);
        Open(1);
        Assert.Equal((false, ""), (_screen.IsReplacing, _screen.FileMessage));
        _screen.ReplaceCommand.Execute(null);
        Assert.Equal(10, _results.Count);
    }

    [Fact]
    public void Wrong_files_and_errors_are_explained()
    {
        Add(DictationKind.Intervals, 7, 10);
        Open(1);
        _files.Chosen = "{\"cos\": 1}";
        _screen.OpenFileCommand.Execute(null);
        Assert.Equal((false, "To nie jest plik z wynikami z tego programu."), (_screen.IsReplacing, _screen.FileMessage));

        _files.CanOpen = false;
        _screen.OpenFileCommand.Execute(null);
        Assert.Equal((false, "Nie udało się otworzyć pliku."), (_screen.IsReplacing, _screen.FileMessage));

        _files.CanSave = false;
        _screen.SaveFileCommand.Execute(null);
        Assert.Equal("Nie udało się zapisać pliku.", _screen.FileMessage);
        Assert.Equal(10, _results.Count);
    }
}
