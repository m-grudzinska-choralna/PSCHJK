using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Ocena, od której zależy kolor paska.</summary>
public enum ResultMark
{
    /// <summary>Odpowiedzi jest za mało, żeby coś powiedzieć.</summary>
    Unknown,
    Weak,
    Fair,
    Good
}

/// <summary>Jedno ćwiczenie na ekranie „Co już umiem”.</summary>
public partial class ResultRow
{
    private readonly Action<StudyExercise> _practise;

    public ResultRow(StudyExercise exercise, ResultSummary summary, string details, Action<StudyExercise> practise)
    {
        Exercise = exercise;
        Summary = summary;
        Details = details;
        _practise = practise;
    }

    public StudyExercise Exercise { get; }
    public ResultSummary Summary { get; }
    public string Title => Exercise.Title;

    /// <summary>Kiedy było ćwiczone i czy idzie coraz lepiej.</summary>
    public string Details { get; }

    public bool HasResult => Summary.Total > 0;
    public bool HasHint => Summary.Hint.Length > 0;
    public string Score => HasResult ? $"{Summary.Right} z {Summary.Total}" : string.Empty;
    public ResultMark Mark => ResultArea.GetMark(Summary.Right, Summary.Total);

    [RelayCommand]
    private void Practise() => _practise(Exercise);
}

/// <summary>Dział z ćwiczeniami, np. interwały.</summary>
public sealed record ResultArea(string Title, IReadOnlyList<ResultRow> Rows)
{
    private int Right => Rows.Sum(row => row.Summary.Right);
    private int Total => Rows.Sum(row => row.Summary.Total);

    public bool HasResult => Total > 0;
    public double Share => Total == 0 ? 0 : (double)Right / Total;
    public ResultMark Mark => GetMark(Right, Total);

    public static ResultMark GetMark(int right, int total) => total < ResultSummary.Enough ? ResultMark.Unknown
        : (double)right / total is var share && share >= ResultSummary.Good ? ResultMark.Good
        : share >= ResultSummary.Weak ? ResultMark.Fair
        : ResultMark.Weak;
}

/// <summary>Ekran „Co już umiem”: wyniki ostatnich ćwiczeń, podpowiedź, co poćwiczyć, i przenoszenie wyników w pliku.</summary>
public partial class ResultsViewModel : ViewModelBase
{
    private static readonly (StudyArea Area, string Title)[] AreaTitles =
    {
        (StudyArea.Notes, "Nuty i znaki"),
        (StudyArea.Intervals, "Interwały"),
        (StudyArea.Chords, "Trójdźwięki i harmonia"),
        (StudyArea.Scales, "Gamy i tonacje"),
        (StudyArea.Rhythm, "Rytm"),
        (StudyArea.Melody, "Melodia"),
        (StudyArea.Singing, "Śpiewanie"),
        (StudyArea.Comparing, "Porównywanie i liczenie"),
        (StudyArea.Music, "Wiedza o muzyce")
    };

    private readonly StudyResults _results;
    private readonly StudyViewModel _study;
    private readonly ReviewViewModel _review;
    private ResultsFile? _loaded;

    public ResultsViewModel(StudyResults results, StudyViewModel study, ReviewViewModel review)
    {
        _results = results;
        _study = study;
        _review = review;
    }

    /// <summary>Uczeń chce poćwiczyć wybrane ćwiczenie.</summary>
    public event Action<StudyExercise>? Practising;

    [ObservableProperty]
    private bool _isOpen;

    [ObservableProperty]
    private IReadOnlyList<ResultArea> _areas = Array.Empty<ResultArea>();

    [ObservableProperty]
    private string _message = string.Empty;

    [ObservableProperty]
    private MascotMood _mood;

    /// <summary>Ćwiczenie, które poleca sowa.</summary>
    [ObservableProperty]
    private ResultRow? _suggestion;

    [ObservableProperty]
    private string _starsText = string.Empty;

    [ObservableProperty]
    private bool _isSaveFailing;

    /// <summary>Wynik zapisania albo wczytania pliku.</summary>
    [ObservableProperty]
    private string _fileMessage = string.Empty;

    /// <summary>Wczytany plik czeka na zgodę na zastąpienie wyników.</summary>
    [ObservableProperty]
    private bool _isReplacing;

    [RelayCommand]
    private void Open()
    {
        FileMessage = string.Empty;
        CancelReplacing();
        Refresh();
        IsOpen = true;
    }

    [RelayCommand]
    public void Close() => IsOpen = false;

    private void Practise(StudyExercise exercise)
    {
        Close();
        Practising?.Invoke(exercise);
    }

    // ---- Podsumowanie ----

    private void Refresh()
    {
        var today = _results.Today();
        var rows = StudyExercise.All
            .Select(exercise => (Exercise: exercise, Summary: ResultSummary.Create(_results.Get(exercise))))
            // Ćwiczenia dla starszych i warianty z samym rytmem pojawiają się dopiero z wynikami
            .Where(item => item.Summary.Total > 0 || (item.Exercise.FromClass <= _study.SelectedLevel.Number && !item.Exercise.IsRhythmOnly))
            .Select(item => new ResultRow(item.Exercise, item.Summary, Describe(item.Exercise, item.Summary, today), Practise))
            .ToList();
        Areas = AreaTitles
            .Select(area => new ResultArea(area.Title, rows.Where(row => row.Exercise.Area == area.Area).ToList()))
            .Where(area => area.Rows.Count > 0)
            .ToList();
        StarsText = PolishText.Count(_review.Stars, "gwiazdka", "gwiazdki", "gwiazdek");
        IsSaveFailing = _results.IsSaveFailing || _review.IsSaveFailing;
        Suggest(rows);
    }

    private string Describe(StudyExercise exercise, ResultSummary summary, DateOnly today)
    {
        if (summary.LastDay is not { } day)
        {
            return "jeszcze bez wyniku";
        }

        var parts = new List<string> { PolishText.Ago(day, today) };
        if (exercise.Area == StudyArea.Singing)
        {
            parts.Add("własna ocena");
        }

        if (summary.IsImproving)
        {
            parts.Add("coraz lepiej");
        }

        if (exercise.Review is { } kind && _review.CountMastered(kind) is > 0 and var mastered)
        {
            parts.Add($"na pamięć: {mastered}");
        }

        return string.Join(" · ", parts);
    }

    private void Suggest(IReadOnlyList<ResultRow> rows)
    {
        var practised = rows.Where(row => row.HasResult).ToList();
        if (practised.Count == 0)
        {
            Suggestion = null;
            Mood = MascotMood.Asking;
            Message = "Tu zobaczysz, co już umiesz. Wybierz ćwiczenie i zaczynamy!";
            return;
        }

        var weakest = practised
            .Where(row => row.Mark is ResultMark.Weak or ResultMark.Fair)
            .MinBy(row => row.Summary.Share);
        if (weakest is not null)
        {
            Suggestion = weakest;
            Mood = MascotMood.Asking;
            Message = $"Poćwicz jeszcze: {weakest.Title}.{(weakest.HasHint ? $" {weakest.Summary.Hint}" : string.Empty)}";
            return;
        }

        // Po kilku odpowiedziach nie ma jeszcze za co chwalić
        if (practised.All(row => row.Mark == ResultMark.Unknown))
        {
            Suggestion = practised.MaxBy(row => row.Summary.LastDay);
            Mood = MascotMood.Asking;
            Message = $"Dobry początek! Ćwicz dalej: {Suggestion!.Title}.";
            return;
        }

        // Najpierw to, co doszło w tej klasie, a nie materiał z pierwszej
        var untried = rows.Where(row => !row.HasResult).MaxBy(row => row.Exercise.FromClass);
        Suggestion = untried ?? practised.MinBy(row => row.Summary.LastDay);
        Mood = MascotMood.Happy;
        Message = $"Świetnie Ci idzie! {(untried is null ? "Do powtórki" : "Spróbuj czegoś nowego")}: {Suggestion!.Title}.";
    }

    // ---- Plik z wynikami ----

    [RelayCommand]
    private void SaveFile()
    {
        CancelReplacing();
        var name = $"Moje KS wyniki {_results.Today():yyyy-MM-dd}.json";
        FileMessage = FileExchange.Save?.Invoke(name, ResultsFile.Create(_results, _review.Progress)) == true
            ? $"Plik „{name}” jest w pobranych. Na drugim urządzeniu otwórz ten ekran i kliknij „Wczytaj z pliku”."
            : "Nie udało się zapisać pliku.";
    }

    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task OpenFile()
    {
        CancelReplacing();
        FileMessage = string.Empty;
        string? text;
        try
        {
            text = FileExchange.Open is { } open ? await open(".json") : null;
        }
        catch (Exception)
        {
            FileMessage = "Nie udało się otworzyć pliku.";
            return;
        }

        if (text is null)
        {
            return;
        }

        _loaded = ResultsFile.Parse(text);
        IsReplacing = _loaded is not null;
        FileMessage = _loaded is null
            ? "To nie jest plik z wynikami z tego programu."
            : $"W pliku z {PolishText.Date(_loaded.Saved, _results.Today())}: {DescribeContent(_loaded.Review.Stars, _loaded.Results.Count)}. "
                + $"Zastąpi to, co jest na tym urządzeniu: {DescribeContent(_review.Stars, _results.Count)}.";
    }

    private static string DescribeContent(int stars, int answers) =>
        $"{PolishText.Count(stars, "gwiazdka", "gwiazdki", "gwiazdek")} i {PolishText.Count(answers, "wynik", "wyniki", "wyników")}";

    [RelayCommand]
    private void Replace()
    {
        if (_loaded is { } file)
        {
            _results.Replace(file.Results);
            _review.Replace(file.Review);
            CancelReplacing();
            Refresh();
            FileMessage = "Wczytano wyniki z pliku.";
        }
    }

    [RelayCommand]
    private void CancelReplacing()
    {
        _loaded = null;
        if (IsReplacing)
        {
            IsReplacing = false;
            FileMessage = string.Empty;
        }
    }
}
