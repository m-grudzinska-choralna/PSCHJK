using System;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>
/// Próbny test CEA na tym samym ekranie co ćwiczenia. W czasie testu nie widać, co jest dobrze, a słuchać można tylko kilka razy.
/// Po teście te same przykłady wracają już z rozwiązaniami.
/// </summary>
public partial class DictationViewModel
{
    // Test jest na ekranie. Zaczęty może też czekać, gdy uczeń zajrzy gdzie indziej
    private bool _isExamOpen;
    private ExamExample? _example;

    public ExamViewModel Exam { get; }

    /// <summary>Widać przykład testu: do rozwiązania albo już z rozwiązaniem.</summary>
    public bool IsExam => _example is not null;

    /// <summary>Trwa test, więc ekran nie może podpowiadać.</summary>
    public bool IsExamRunning => IsExam && Exam.IsRunning;

    public bool IsExamReview => IsExam && !Exam.IsRunning;

    /// <summary>Zasady testu albo jego wynik zajmują cały ekran.</summary>
    public bool IsExamPage => _isExamOpen && !IsExam;

    /// <summary>Test jest dla klasy 6, a zaczęty zawsze można dokończyć.</summary>
    public bool IsExamOffered => SelectedLevel.Number == ExamViewModel.ClassNumber || Exam.IsRunning || Exam.IsSheet;

    /// <summary>Materiał, z którego jest to, co widać: w teście zawsze cała klasa 6, a w zestawie jego klasa.</summary>
    private StudyLevel Level => IsExam ? Exam.Level : SelectedLevel;

    /// <summary>W teście niczego się nie sprawdza, tylko idzie dalej.</summary>
    private string CheckName => IsExam ? "Dalej" : "Sprawdź";

    /// <summary>„Dalej” jest następnym krokiem, więc ma być wyraźne.</summary>
    public bool IsNextReady => IsFinished || (IsExamRunning && _example!.IsComplete);

    private void ConnectExam()
    {
        Exam.Changed += ShowExam;
        Exam.Closed += ShowGallery;
        Exam.Practising += info => Practise(info, isRhythmOnly: false);
    }

    [RelayCommand]
    private void OpenExam()
    {
        _isExamOpen = true;
        Exam.Open();
    }

    /// <summary>Zestaw z linku ucznia albo jego rozwiązania dla nauczyciela.</summary>
    public void OpenSheet(Worksheet sheet, int pupil, bool isKey)
    {
        _isExamOpen = true;
        if (isKey)
        {
            Exam.OpenKey(sheet, pupil);
        }
        else
        {
            Exam.OpenSheet(sheet, pupil);
        }
    }

    private void ShowExam()
    {
        if (!_isExamOpen)
        {
            // Czas minął, gdy uczeń był w innym ćwiczeniu
            NotifyExam();
            return;
        }

        StopPlayback();
        var session = Exam.Session;
        if (session is null || !(Exam.IsRunning || Exam.IsReviewing))
        {
            CloseExample();
            IsGallery = false;
            NotifyExam();
            return;
        }

        ShowExample(session.Current);
        Exam.RefreshRows();
        NotifyExam();
    }

    private void CloseExample()
    {
        _example = null;
        ResetExercise();
    }

    private void HideExam()
    {
        _isExamOpen = false;
        if (IsExam)
        {
            CloseExample();
        }

        Exam.ForgetKey();
        NotifyExam();
    }

    private void NotifyExam()
    {
        foreach (var name in new[]
        {
            nameof(IsExam), nameof(IsExamRunning), nameof(IsExamReview), nameof(IsExamPage), nameof(IsExamOffered), nameof(IsExercise),
            nameof(HasCheckButton), nameof(HasClearButton), nameof(IsPlayVisible), nameof(PlayButtonText), nameof(IsTonicVisible)
        })
        {
            OnPropertyChanged(name);
        }

        NotifyState();
    }

    // ---- Przykład ----

    private void ShowExample(ExamExample example)
    {
        var isReview = !Exam.IsRunning;
        _isLoading = true;
        ResetExercise();
        _example = example;
        _exercise = null;
        Topics = Array.Empty<TopicToggle>();
        Kind = example.Task.Info;
        switch (example)
        {
            case CardExample card:
                ShowCards(card, isReview);
                break;
            case BuildExample build:
                ShowBuild(build, isReview);
                break;
            case BarExample bars:
                ShowBarExample(bars, isReview);
                break;
            case WritingExample writing:
                ShowWriting(writing, isReview);
                break;
        }

        Details = Exam.Progress;
        _isLoading = false;
        IsGallery = false;
    }

    // Początek zdania pod przykładem po teście
    private string Judge(ExamExample example) =>
        Exam.IsKey ? string.Empty
        : example.IsRight ? "Dobrze! "
        : !example.IsAnswered ? "Bez odpowiedzi. "
        : example.Points > 0 ? $"Częściowo dobrze: {example.Points} z {example.Task.Points}. "
        : "Tu był błąd. ";

    private void ShowMood(ExamExample example, bool isReview) =>
        Mood = !isReview ? MascotMood.Asking : example.IsRight || Exam.IsKey ? MascotMood.Happy : MascotMood.Comforting;

    private void ShowCards(CardExample example, bool isReview)
    {
        ShowQuestion(example.Question);
        for (var index = 0; index < Choices.Count; index++)
        {
            Choices[index].Place = example.Places[index];
            Choices[index].IsChosen = !isReview && Choices[index].Answer == example.Chosen;
        }

        ShowMood(example, isReview);
        if (!isReview)
        {
            return;
        }

        IsFinished = true;
        var question = example.Question;
        if (question.Order is { } order)
        {
            foreach (var card in Choices)
            {
                var right = order.TakeWhile(answer => answer != card.Answer).Count() + 1;
                card.IsRight = Exam.IsKey || card.Place == right;
                card.IsMistake = !card.IsRight;
                card.Place = right;
            }

            Fragments = CreateFragments(question.Parts);
            ShowCaptions();
        }
        else
        {
            ShowRightCard(question, example.Chosen);
        }

        Message = Judge(example) + question.Explanation;
    }

    private void ShowBuild(BuildExample example, bool isReview)
    {
        ShowTask(example.Assignment, example.Work);
        ShowMood(example, isReview);
        if (isReview)
        {
            IsFinished = true;
            var check = example.Work.Check();
            if (!check.IsRight || example.Assignment.ShowsWhole)
            {
                SolutionRows = example.Assignment.CreateSolution();
            }

            Fragments = CreateFragments(example.Assignment.Parts.Concat(example.Assignment.Aids));
            Comment = Judge(example) + example.Assignment.Explanation;
            ShowWork();
        }
    }

    private void ShowWriting(WritingExample example, bool isReview)
    {
        _dictation = example.Dictation;
        StartWriting(example.Dictation, example.Answer);
        ShowMood(example, isReview);
        if (isReview)
        {
            IsFinished = true;
            example.Answer.Select(null);
            example.Answer.Check();
            _isMarked = !Exam.IsKey;
            if (!example.IsRight || IsConsequent)
            {
                SolutionRows = CreateSolution(example.Dictation);
            }

            Message = Judge(example) + (!IsConsequent ? "Posłuchaj i śledź zapis w nutach."
                : example.IsRight || !example.IsAnswered ? "Na dole jest przykładowe zakończenie, ale dobrych jest wiele."
                : example.Answer.CheckConsequent()!.Explain(example.Dictation));
            ShowAnswer();
        }
    }

    // ---- Odpowiadanie ----

    // Wybraną kartę można zmienić aż do przejścia dalej
    private void ChooseInExam(DictationCard card)
    {
        if (_example is not CardExample example || !IsExamRunning)
        {
            return;
        }

        if (example.Question.Order is not null)
        {
            PlaceCard(card);
            return;
        }

        example.Chosen = card.Answer;
        foreach (var other in Choices)
        {
            other.IsChosen = other == card;
        }

        OnExamAnswered();
    }

    // Numery kart są też w przykładzie, bo po teście trzeba je ocenić
    private void RememberPlaces()
    {
        if (_example is CardExample example && IsExamRunning)
        {
            for (var index = 0; index < Choices.Count; index++)
            {
                example.Places[index] = Choices[index].Place;
            }

            OnExamAnswered();
        }
    }

    private void OnExamAnswered()
    {
        if (!IsExamRunning)
        {
            return;
        }

        if (Mood != MascotMood.Asking && _example is CardExample { Question: var question })
        {
            Mood = MascotMood.Asking;
            Message = question.Text;
            Comment = string.Empty;
        }

        Exam.OnAnswered();
        OnPropertyChanged(nameof(IsNextReady));
    }

    private void MoveExam()
    {
        if (Exam.MoveNext() is { } warning)
        {
            ShowHint(warning);
        }
    }

    // ---- Słuchanie ----

    /// <summary>Słuchać można tylko kilka razy.</summary>
    private bool IsPlayLimited => IsExamRunning && _example!.Task.IsLimited;

    /// <summary>W zadaniach testu z teorii nie ma czego słuchać.</summary>
    public bool IsPlayVisible => !IsExamRunning || _example!.Task.IsListening;

    /// <summary>Gdy odtworzenia się liczą, nie można ich przerwać przez pomyłkę.</summary>
    private async Task PlayExample(ExamExample example)
    {
        example.Plays++;
        NotifyState();
        if (_dictation is { } dictation)
        {
            await Play(CreateScore(dictation, 0, GetPlayedBars(dictation)));
        }
        else if (_question is { } question)
        {
            await Play(question.Score);
        }
        else if (_task?.Heard is { } heard)
        {
            await Play(heard);
        }

        if (_hiddenMessage is not null)
        {
            // Nagranie się nie wczytało, więc uczeń nic nie usłyszał
            example.Plays--;
        }

        NotifyState();
    }
}
