using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Zadania z poleceniem, w których uczeń pisze na pięciolinii nuty, akordy i znaki.</summary>
public partial class DictationViewModel
{
    private BuildTask? _task;
    private BuildAnswer? _work;

    // Wskazówka zadania albo wyjaśnienie ostatniej pomyłki. Wraca po chwilowej podpowiedzi, np. że nuta jest podana
    private string _advice = string.Empty;

    /// <summary>Zadanie razem z rozwiązaniem. Ekran go nie pokazuje, ale testy muszą je znać.</summary>
    internal BuildTask? Assignment => _task;

    /// <summary>To, co uczeń ma na pięciolinii. Też tylko dla testów.</summary>
    internal BuildAnswer? Work => _work;

    /// <summary>Druga część wypowiedzi sowy: wskazówka albo wyjaśnienie. Polecenie zostaje nad nią przez cały czas.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasComment))]
    private string _comment = string.Empty;

    public bool HasComment => Comment.Length > 0;

    /// <summary>Przyciski znaków i przesuwania nut.</summary>
    public bool IsTaskPaletteVisible => IsConstruction && !IsFinished && _task is not null;

    public bool AreDoubleSignsVisible => _task?.HasDoubleSigns == true;

    /// <summary>Nad zapisem ucznia stoi melodia do przepisania, więc pięciolinie są mniejsze.</summary>
    public bool IsTransposition => Kind.Kind == DictationKind.Transposition;

    public bool IsWrittenSequence => Kind.Kind == DictationKind.WriteSequence;

    /// <summary>Uczeń podpisuje akordy funkcjami, a nie pisze nut.</summary>
    public bool HasSymbols => _task is { Symbols.Count: > 0 };

    /// <summary>Funkcje do wyboru.</summary>
    [ObservableProperty]
    private IReadOnlyList<SymbolKey> _symbolKeys = Array.Empty<SymbolKey>();

    /// <summary>Uczeń sam dopisuje znaki przy kluczu.</summary>
    public bool AreKeySignsVisible => _task?.Signs == BuildSigns.AtClef;

    /// <summary>Znak zaznaczonej nuty; pusty, gdy żadna nie jest zaznaczona.</summary>
    public string SelectedSign => _work?.SelectedNote?.ChromaticSign ?? string.Empty;

    private void CreateTask(IReadOnlyList<string> topics)
    {
        var task = ((BuildExercise)_exercise!).Create(CreateRequest(topics));
        ShowTask(task, new BuildAnswer(task));
        Fragments = CreateFragments(task.Parts);
    }

    private void ShowTask(BuildTask task, BuildAnswer work)
    {
        _task = task;
        _work = work;
        _checks = 0;
        _isEdited = false;
        SymbolKeys = task.Symbols.Select((symbol, index) => new SymbolKey(symbol, index + 1, EnterSymbol)).ToList();
        Message = _task.Text;
        Comment = _advice = _task.Hint;
        ShowWork();
    }

    private void ShowWork()
    {
        Rows = _work?.CreateRows(isEditable: !IsFinished);
        NotifyState();
    }

    /// <param name="edit">Zmienia zapis albo zwraca podpowiedź, dlaczego się nie da.</param>
    private void Edit(Func<BuildAnswer, string?> edit)
    {
        if (IsFinished || _work is not { } work)
        {
            return;
        }

        if (edit(work) is { } obstacle)
        {
            ShowHint(obstacle);
        }
        else
        {
            _isEdited = true;
            Mood = MascotMood.Asking;
            Comment = _advice;
            if (work.SelectedNote is { } note)
            {
                PlayWritten(note);
            }
        }

        ShowWork();
        OnExamAnswered();
    }

    private void Edit(Action<BuildAnswer> edit) => Edit(work =>
    {
        edit(work);
        return null;
    });

    private void EnterSymbol(BuildSymbol symbol) => Edit(work => work.SetSymbol(symbol.Text));

    /// <summary>Dodaje znak do zaznaczonej nuty albo go usuwa.</summary>
    [RelayCommand]
    private void SetSign(string sign) => Edit(work => work.SetSign(sign));

    [RelayCommand]
    private void AddKeySharp() => Edit(work => work.ChangeKey(1));

    [RelayCommand]
    private void AddKeyFlat() => Edit(work => work.ChangeKey(-1));

    [RelayCommand]
    private void MoveNoteUp() => MoveNote(1, changeSign: false);

    [RelayCommand]
    private void MoveNoteDown() => MoveNote(-1, changeSign: false);

    private void MoveTaskNote(int step, bool changeSign) => Edit(work => changeSign ? work.ChangeSign(step) : work.Move(step));

    private void EnterTaskLetter(char letter) => Edit(work => _task!.HasLetterKeys
        ? work.Enter(letter)
        : "Tu litery nie pomogą. Kliknij miejsce nuty na pięciolinii.");

    /// <summary>Pierwsze sprawdzenie liczy się do wyniku, a potem można poprawiać aż do skutku.</summary>
    private void CheckTask()
    {
        var (task, work) = (_task!, _work!);
        if (work.MissingCount is > 0 and var missing)
        {
            ShowHint(HasSymbols
                ? $"Podpisz jeszcze {PolishText.Count(missing, "akord", "akordy", "akordów")}."
                : $"Brakuje jeszcze {PolishText.Count(missing, "nuty", "nut", "nut")}.");
            return;
        }

        StopPlayback();
        _checks++;
        var check = work.Check();
        if (_checks == 1)
        {
            Record(task.CreateResults(check).ToArray());
        }

        Fragments = CreateFragments(task.Parts.Concat(task.Aids));
        if (check.IsRight)
        {
            var isFirst = _checks == 1;
            var (end, stars) = CloseQuestion(isFirst);
            SolutionRows = task.ShowsWhole ? task.CreateSolution() : null;
            ShowWork();
            Mood = MascotMood.Happy;
            Comment = $"{(isFirst ? "Brawo!" : "Teraz jest dobrze!")} {task.Explanation}{end}{AddStars(stars)}";
            PlayResult(NoteSound.CreateFeedback(isCorrect: true), task.CreateScore());
            return;
        }

        _advice = task.Explain(check);
        ShowWork();
        Comfort(_advice);
    }

    private void ShowTaskSolution()
    {
        var (task, work) = (_task!, _work!);
        var check = work.Check();

        // Kto od razu ogląda rozwiązanie, ten jeszcze nie odpowiadał
        if (_checks == 0 && _isEdited && work.IsStarted)
        {
            Record(task.CreateResults(check).ToArray());
        }

        var (end, stars) = CloseQuestion(isCorrect: false);
        SolutionRows = task.CreateSolution();
        Fragments = CreateFragments(task.Parts.Concat(task.Aids));
        ShowWork();
        Mood = MascotMood.Comforting;
        Comment = $"{task.Explanation}{end}{AddStars(stars)}";
        PlayResult(task.CreateScore());
    }

    private void PlayResult(params IReadOnlyList<NoteSound.ScoreTone>[] parts)
    {
        if (IsSoundEnabled)
        {
            // Nie każdy znak da się usłyszeć
            _ = Play(EarScore.Join(pause: 0.3, parts.Where(part => part.Count > 0).ToArray()));
        }
    }

    /// <summary>Dopóki zadanie trwa, słychać zapis ucznia, a potem rozwiązanie.</summary>
    private IReadOnlyList<NoteSound.ScoreTone>? CreateTaskScore(bool isOwn) => _task is not { } task || _work is not { } work ? null
        : !isOwn ? task.CreateScore()
        : task.CreateOwnScore is { } create ? work.IsStarted ? create(work) : null
        : work.Notes.Any(notes => notes.Count > 0) ? task.CreateScore(work.Notes)
        : null;
}
