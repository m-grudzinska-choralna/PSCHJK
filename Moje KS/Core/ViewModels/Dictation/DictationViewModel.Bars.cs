using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Porządek w takcie: uczeń stawia kreski, łączy nuty belkami i dopisuje brakujące wartości.</summary>
public partial class DictationViewModel
{
    private BarTask? _barTask;
    private BarAnswer? _barWork;

    /// <summary>Zadanie razem z rozwiązaniem. Ekran go nie pokazuje, ale testy muszą je znać.</summary>
    internal BarTask? BarAssignment => _barTask;

    /// <summary>Zapis ucznia. Też tylko dla testów.</summary>
    internal BarAnswer? BarWork => _barWork;

    public bool IsBars => Kind.Mode == DictationMode.Bars;

    /// <summary>Nuty albo pauzy do wstawienia w puste miejsce.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AreBarValuesVisible))]
    private IReadOnlyList<DictationValueOption> _barValues = Array.Empty<DictationValueOption>();

    public bool AreBarValuesVisible => IsBars && !IsFinished && BarValues.Count > 0;

    private void CreateBarTask(IReadOnlyList<string> topics)
    {
        var task = ((BarExercise)_exercise!).Create(CreateRequest(topics));
        ShowBarTask(task, new BarAnswer(task));
    }

    private void ShowBarTask(BarTask task, BarAnswer work)
    {
        _barTask = task;
        _barWork = work;
        _checks = 0;
        _isEdited = false;
        BarValues = task.Values.Select((value, index) => new DictationValueOption(value, index + 1, option => EnterBarValue(option))).ToList();
        Message = task.Text;
        Comment = _advice = task.Hint;
        ShowBars(isMarked: false);
    }

    /// <param name="isMarked">Widać, co jest dobrze, a co źle.</param>
    private void ShowBars(bool isMarked)
    {
        Rows = _barWork?.CreateRows(isEditable: !IsFinished, isMarked);
        NotifyState();
    }

    private void EditBars(Action<BarAnswer> edit)
    {
        if (IsFinished || _barWork is not { } work)
        {
            return;
        }

        edit(work);
        _isEdited = true;
        Mood = MascotMood.Asking;
        Comment = _advice;
        ShowBars(isMarked: false);
        OnExamAnswered();
    }

    /// <summary>Kliknięcie między nutami: stawia albo usuwa kreskę lub belkę.</summary>
    [RelayCommand]
    private void ToggleGap(int? gap)
    {
        if (gap is { } index)
        {
            EditBars(work => work.Toggle(index));
        }
    }

    private void EnterBarValue(DictationValueOption option) => EditBars(work => work.SetValue(option.IsRest ? -option.Duration : option.Duration));

    private void SelectBlank(Action<BarAnswer> select)
    {
        if (!IsFinished && _barWork is { } work)
        {
            select(work);
            ShowBars(isMarked: false);
        }
    }

    /// <summary>Pierwsze sprawdzenie liczy się do wyniku, a potem można poprawiać aż do skutku.</summary>
    private void CheckBars()
    {
        var (task, work) = (_barTask!, _barWork!);
        if (work.MissingCount is > 0 and var missing)
        {
            ShowHint($"Wypełnij jeszcze {PolishText.Count(missing, "puste miejsce", "puste miejsca", "pustych miejsc")}.");
            return;
        }

        StopPlayback();
        _checks++;
        var check = work.Check();
        RecordFirst(() => task.CreateResult(check));
        if (check.IsRight)
        {
            var isFirst = _checks == 1;
            var (end, stars) = CloseQuestion(isFirst);
            ShowBars(isMarked: true);
            Mood = MascotMood.Happy;
            Comment = $"{(isFirst ? "Brawo!" : "Teraz jest dobrze!")} {task.Explanation}{end}{AddStars(stars)}";
            PlayResult(NoteSound.CreateFeedback(isCorrect: true), task.CreateScore());
            return;
        }

        _advice = check.Advice;
        ShowBars(isMarked: true);
        Comfort(_advice);
    }

    private void ShowBarSolution()
    {
        var (task, work) = (_barTask!, _barWork!);

        // Kto od razu ogląda rozwiązanie, ten jeszcze nie odpowiadał
        if (_checks == 0 && _isEdited && work.IsStarted)
        {
            Record(task.CreateResult(work.Check()));
        }

        var (end, stars) = CloseQuestion(isCorrect: false);
        SolutionRows = task.CreateSolution();
        ShowBars(isMarked: true);
        Mood = MascotMood.Comforting;
        Comment = $"{task.Explanation}{end}{AddStars(stars)}";
        PlayResult(task.CreateScore());
    }

    private void ShowBarExample(BarExample example, bool isReview)
    {
        ShowBarTask(example.Assignment, example.Work);
        ShowMood(example, isReview);
        if (isReview)
        {
            IsFinished = true;
            if (!example.IsRight)
            {
                SolutionRows = example.Assignment.CreateSolution();
            }

            Comment = Judge(example) + example.Assignment.Explanation;
            ShowBars(isMarked: !Exam.IsKey);
        }
    }
}
