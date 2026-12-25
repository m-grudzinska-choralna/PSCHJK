using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

public enum ExamStage
{
    /// <summary>Zasady i przycisk „Zaczynam”.</summary>
    Intro,

    /// <summary>Czas biegnie, a dobrych odpowiedzi nie widać.</summary>
    Running,

    /// <summary>Punkty za całość. Można też oglądać przykłady z rozwiązaniami.</summary>
    Finished
}

/// <summary>Kropka jednego przykładu w arkuszu.</summary>
/// <param name="Mark">Kolor po teście; przed końcem null.</param>
public sealed record ExamDot(bool IsAnswered, bool IsCurrent, ResultMark? Mark)
{
    public bool IsRight => Mark == ResultMark.Good;
    public bool IsPartial => Mark == ResultMark.Fair;
    public bool IsWrong => Mark == ResultMark.Weak;
}

/// <summary>Zadanie w arkuszu odpowiedzi i na liście wyników.</summary>
public partial class ExamRow : ObservableObject
{
    private readonly Action<int> _open;
    private readonly Action<DictationKindInfo> _practise;

    public ExamRow(int index, ExamTask task, Action<int> open, Action<DictationKindInfo> practise)
    {
        Index = index;
        Task = task;
        _open = open;
        _practise = practise;
    }

    public int Index { get; }
    public ExamTask Task { get; }
    public string Title => $"{Index + 1}. {WorksheetTask.GetTitle(Task.Info)}";

    [ObservableProperty]
    private IReadOnlyList<ExamDot> _dots = Array.Empty<ExamDot>();

    [ObservableProperty]
    private bool _isCurrent;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenCommand))]
    private bool _canOpen;

    /// <summary>Zdobyte punkty; przed końcem testu null.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Score), nameof(Share), nameof(Mark))]
    private int? _points;

    public string Score => Points is { } points ? $"{points} z {Task.MaxPoints}" : string.Empty;
    public double Share => (double)(Points ?? 0) / Task.MaxPoints;

    public ResultMark Mark => Share >= ResultSummary.Good ? ResultMark.Good : Share >= ResultSummary.Weak ? ResultMark.Fair : ResultMark.Weak;

    [RelayCommand(CanExecute = nameof(CanOpen))]
    private void Open() => _open(Index);

    [RelayCommand]
    private void Practise() => _practise(Task.Info);
}

/// <summary>
/// Przebieg próbnego testu CEA albo zestawu od nauczyciela: zasady, zegar, arkusz odpowiedzi i wynik. Same przykłady pokazuje ekran ćwiczeń.
/// </summary>
public partial class ExamViewModel : ViewModelBase
{
    /// <summary>Test jest dla klasy 6 i bierze materiał z całej klasy, nawet gdy nauczyciel ustawił własny zakres.</summary>
    public const int ClassNumber = 6;

    private static readonly TimeSpan ShortTime = TimeSpan.FromMinutes(5);

    private readonly StudyResults _results;
    private readonly ReviewViewModel _review;
    private readonly DispatcherTimer _timer;
    private DateTime _end;

    public ExamViewModel(StudyResults results, ReviewViewModel review, WorksheetBook? book = null)
    {
        _results = results;
        _review = review;
        _book = book ?? new WorksheetBook();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => Tick();
    }

    internal static StudyLevel TestLevel => StudyLevel.Classes[ClassNumber - 1];

    /// <summary>Zegar; test podstawia własny.</summary>
    internal Func<DateTime> Now { get; set; } = () => DateTime.UtcNow;

    /// <summary>Numer następnego zestawu; null oznacza losowy.</summary>
    internal int? NextNumber { get; set; }

    /// <summary>Trzeba pokazać inny przykład albo wynik.</summary>
    public event Action? Changed;

    /// <summary>Uczeń chce poćwiczyć to, co poszło najsłabiej.</summary>
    public event Action<DictationKindInfo>? Practising;

    /// <summary>Uczeń wraca do wyboru ćwiczeń.</summary>
    public event Action? Closed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIntro), nameof(IsRunning), nameof(IsFinished), nameof(IsClockVisible), nameof(BannerText))]
    private ExamStage _stage;

    public bool IsIntro => Stage == ExamStage.Intro;
    public bool IsRunning => Stage == ExamStage.Running;
    public bool IsFinished => Stage == ExamStage.Finished;
    public bool IsClockVisible => IsRunning && IsTimed;

    /// <summary>Po teście uczeń ogląda przykład z rozwiązaniem, a nie listę wyników.</summary>
    [ObservableProperty]
    private bool _isReviewing;

    public ExamSession? Session { get; private set; }

    [ObservableProperty]
    private IReadOnlyList<ExamRow> _rows = Array.Empty<ExamRow>();

    // ---- Początek ----

    /// <summary>Napis na przycisku nad ćwiczeniami.</summary>
    public string BannerText => IsSheet
        ? IsRunning ? "Wróć do zestawu" : IsFinished ? "Wynik zestawu" : "Zestaw od nauczyciela"
        : IsRunning ? "Wróć do testu" : IsFinished ? "Wyniki testu CEA" : "Próbny test CEA";

    /// <summary>Zasady, każda w osobnym punkcie.</summary>
    public IReadOnlyList<string> Rules => Sheet is { } sheet ? CreateSheetRules(sheet) : TestRules;

    private static readonly string[] TestRules =
    {
        $"Test ma 14 zadań i trwa {ExamPlan.DefaultMinutes} minut. Możesz zdobyć 50 punktów.",
        "Najpierw jest 9 zadań ze słuchu. Każdy przykład zabrzmi tylko kilka razy, a do poprzednich nie można wrócić.",
        "Potem jest 5 zadań z teorii. Do nich możesz wracać i je poprawiać.",
        "Wynik i rozwiązania zobaczysz na końcu. Nie zamykaj wcześniej tej strony.",
        "Przygotuj słuchawki albo włącz głośnik."
    };

    /// <summary>Wynik poprzedniego testu.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPrevious))]
    private string _previousText = string.Empty;

    public bool HasPrevious => PreviousText.Length > 0;

    /// <summary>Brzmienia instrumentów jeszcze się wczytują. Bez nich dyktanda brzmiałyby gorzej, a o instrumenty nie dałoby się zapytać.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartCommand))]
    private bool _isLoading;

    /// <summary>Pokazuje zasady, a po zaczęciu testu wraca do niego albo do jego wyników.</summary>
    public void Open()
    {
        IsReviewing = false;
        if (IsIntro)
        {
            ShowIntro();
        }

        Changed?.Invoke();
    }

    /// <summary>Najpierw znowu zasady, żeby czas nie ruszył bez uprzedzenia.</summary>
    [RelayCommand]
    private void Restart()
    {
        ShowIntro();
        Changed?.Invoke();
    }

    private void ShowIntro()
    {
        Stage = ExamStage.Intro;
        IsLoading = !SampledInstruments.IsLoaded && !SampledInstruments.HasFailed;
        PreviousText = IsSheet
            ? HasCode ? "Ten zestaw masz już rozwiązany. Liczy się pierwszy raz, więc kod się nie zmieni." : string.Empty
            : _results.Exams.LastOrDefault() is { } last
            ? $"Ostatni wynik: {last.Points} z {last.MaxPoints} punktów ({PolishText.Ago(last.Day, _results.Today())})."
            : string.Empty;
    }

    public void OnRecordingsLoaded() => IsLoading = false;

    private bool CanStart => !IsLoading && (!IsSheet || Pupil > 0);

    [RelayCommand(CanExecute = nameof(CanStart))]
    private void Start()
    {
        var number = NextNumber ?? Random.Shared.Next();
        CreateSession(Sheet?.CreateSession(Pupil)
            ?? new ExamSession(ExamPlan.Create(new Random(number), hasInstruments: SampledInstruments.IsLoaded), number, Level));
        IsReviewing = false;
        Stage = ExamStage.Running;
        if (IsTimed)
        {
            _end = Now() + TimeSpan.FromMinutes(Session!.Plan.Minutes);
            _timer.Start();
            Tick();
        }

        Changed?.Invoke();
    }

    private void CreateSession(ExamSession session)
    {
        Session = session;
        Rows = session.Plan.Tasks.Select((task, index) => new ExamRow(index, task, GoTo, info => Practising?.Invoke(info))).ToList();
    }

    [RelayCommand]
    private void Close() => Closed?.Invoke();

    // ---- Zegar ----

    /// <summary>Zostało do końca, np. „42:10”.</summary>
    [ObservableProperty]
    private string _timeText = string.Empty;

    [ObservableProperty]
    private bool _isTimeShort;

    internal void Tick()
    {
        if (!IsRunning || !IsTimed)
        {
            _timer.Stop();
            return;
        }

        var left = _end - Now();
        if (left <= TimeSpan.Zero)
        {
            Finish(isTimeOver: true);
            return;
        }

        // W górę, żeby pierwsza sekunda pokazywała pełny czas, a ostatnia nie była zerem
        var seconds = (int)Math.Ceiling(left.TotalSeconds);
        TimeText = $"{seconds / 60}:{seconds % 60:00}";
        IsTimeShort = left <= ShortTime;
    }

    // ---- Przechodzenie między przykładami ----

    /// <summary>„Zadanie 3 z 14 · przykład 2 z 5”.</summary>
    public string Progress => Session is not { } session ? string.Empty
        : $"Zadanie {session.TaskIndex + 1} z {session.Plan.Tasks.Count}"
            + (session.Task.Count > 1 ? $" · przykład {session.ExampleIndex + 1} z {session.Task.Count}" : string.Empty);

    /// <summary>Trwa część, w której można wracać do zadań.</summary>
    public bool CanRevisit => IsRunning && Session is { } session && (session.Plan.IsFree || !session.Task.IsListening);

    public bool IsLastExample => Session?.IsLast == true;

    /// <summary>Uczeń dostał już ostrzeżenie i jeszcze raz kliknął to samo.</summary>
    private bool _isWarned;

    /// <summary>Następny przykład, a po ostatnim koniec testu albo lista wyników.</summary>
    /// <returns>Ostrzeżenie, gdy uczeń coś pomija. Drugie kliknięcie działa już bez niego.</returns>
    public string? MoveNext()
    {
        if (Session is not { } session)
        {
            return null;
        }

        if (IsRunning && !_isWarned && FindWarning(session) is { } warning)
        {
            _isWarned = true;
            return warning;
        }

        _isWarned = false;
        if (!session.IsLast)
        {
            session.MoveNext();
            Changed?.Invoke();
        }
        else if (IsRunning)
        {
            Finish(isTimeOver: false);
        }
        else
        {
            ShowResult();
        }

        return null;
    }

    private string? FindWarning(ExamSession session)
    {
        var isFree = session.Plan.IsFree;
        if (session.Task.IsListening && !isFree)
        {
            // Do słuchania nie można wrócić, więc niedokończona odpowiedź by przepadła
            return session.Current.IsComplete ? null
                : session.Current.IsAnswered ? "Czegoś jeszcze brakuje. Żeby mimo to iść dalej, kliknij „Dalej” jeszcze raz."
                : "Nie ma jeszcze odpowiedzi. Żeby pominąć ten przykład, kliknij „Dalej” jeszcze raz.";
        }

        if (!session.IsLast)
        {
            return null;
        }

        var empty = Enumerable.Range(0, session.Plan.Tasks.Count)
            .Where(task => isFree || !session.Plan.Tasks[task].IsListening)
            .Where(task => Enumerable.Range(0, session.Plan.Tasks[task].Count).Any(example => session.Find(task, example) is not { IsAnswered: true }))
            .Select(task => task + 1)
            .ToList();
        return empty.Count == 0 ? $"To był ostatni przykład. Żeby skończyć, kliknij „{FinishText}” jeszcze raz."
            : $"Bez odpowiedzi {(empty.Count == 1 ? "jest zadanie" : "są zadania")}: {string.Join(", ", empty)}. Wróć do nich albo kliknij „{FinishText}” jeszcze raz.";
    }

    /// <summary>Uczeń zmienił odpowiedź, więc ostrzeżenie przestaje obowiązywać.</summary>
    public void OnAnswered()
    {
        _isWarned = false;
        IsStopping = false;
        RefreshRows();
    }

    private void GoTo(int task)
    {
        if (Session is not { } session || !(IsFinished || session.CanGoTo(task)))
        {
            return;
        }

        _isWarned = false;
        // Kliknięcie zadania, które już widać, pokazuje jego następny przykład
        var isSame = session.TaskIndex == task && (IsRunning || IsReviewing);
        if (session.Plan.IsFree || !session.Task.IsListening || IsFinished)
        {
            session.GoTo(task, isSame ? (session.ExampleIndex + 1) % session.Task.Count : 0);
        }

        IsReviewing = IsFinished;
        Changed?.Invoke();
    }

    /// <summary>Wraca z przykładu do listy wyników.</summary>
    [RelayCommand]
    public void ShowResult()
    {
        if (IsKey)
        {
            CloseKey();
            return;
        }

        IsReviewing = false;
        Changed?.Invoke();
    }

    /// <summary>Kropki i dostępne zadania w arkuszu.</summary>
    public void RefreshRows()
    {
        if (Session is not { } session)
        {
            return;
        }

        foreach (var row in Rows)
        {
            row.IsCurrent = row.Index == session.TaskIndex && (IsRunning || IsReviewing);
            row.CanOpen = IsFinished || ((session.Plan.IsFree || !session.Task.IsListening) && session.CanGoTo(row.Index));
            row.Points = IsFinished && !IsKey ? session.GetPoints(row.Index) : null;
            row.Dots = Enumerable.Range(0, row.Task.Count).Select(index => CreateDot(session, row, index)).ToList();
        }

        OnPropertyChanged(nameof(Progress));
        OnPropertyChanged(nameof(IsLastExample));
        OnPropertyChanged(nameof(CanRevisit));
    }

    private ExamDot CreateDot(ExamSession session, ExamRow row, int index)
    {
        var example = session.Find(row.Index, index);
        return new ExamDot(
            example?.IsAnswered == true, row.IsCurrent && index == session.ExampleIndex,
            !IsFinished || IsKey ? null : example?.IsRight == true ? ResultMark.Good : example?.Points > 0 ? ResultMark.Fair : ResultMark.Weak);
    }

    // ---- Koniec ----

    /// <summary>Przerwanie trzeba potwierdzić drugim kliknięciem.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StopText))]
    private bool _isStopping;

    public string StopText => IsStopping ? "Na pewno przerwać?" : IsSheet ? "Przerwij zestaw" : "Przerwij test";

    [RelayCommand]
    private void Stop()
    {
        if (!IsStopping)
        {
            IsStopping = true;
            return;
        }

        IsStopping = false;
        Session = null;
        Rows = Array.Empty<ExamRow>();
        _timer.Stop();
        Stage = ExamStage.Intro;
        Closed?.Invoke();
    }

    [ObservableProperty]
    private string _resultText = string.Empty;

    [ObservableProperty]
    private string _adviceText = string.Empty;

    [ObservableProperty]
    private MascotMood _mood;

    /// <summary>Zadanie, które poszło najsłabiej; null, gdy wszystko jest dobrze.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWeakest))]
    private ExamRow? _weakest;

    public bool HasWeakest => Weakest is not null;

    private void Finish(bool isTimeOver)
    {
        var session = Session!;
        _timer.Stop();
        Stage = ExamStage.Finished;
        IsReviewing = false;
        IsStopping = false;

        // Przykłady, do których uczeń nie doszedł, też można potem obejrzeć, ale układają się dopiero wtedy
        RefreshRows();
        var (points, max) = (session.Points, session.Plan.MaxPoints);
        var previous = _results.Exams.LastOrDefault();
        foreach (var (task, answers) in session.GetResults())
        {
            _results.Add(StudyExercise.Get(task.Kind, isRhythmOnly: false), answers.ToArray());
        }

        if (Sheet is { } sheet)
        {
            SaveCode(sheet, session);
            previous = null;
        }
        else
        {
            _results.AddExam(points, max);
        }

        // Tyle samo co w innych ćwiczeniach: jedna gwiazdka za każde 30% serii, a w teście jest pięć serii zadań
        var series = IsSheet ? Math.Clamp(session.Plan.Tasks.Sum(task => task.Count) / 10, 1, 5) : 5;
        var stars = points * 3 * series / max;
        var hasSticker = stars > 0 && _review.AddOutsideStars(stars);
        ResultText = (isTimeOver ? "Czas minął. " : string.Empty) + $"Twój wynik: {points} z {max} punktów, czyli {100 * points / max}%."
            + (previous is null ? string.Empty : points > previous.Points ? $" To więcej niż poprzednio ({previous.Points})!" : $" Poprzednio: {previous.Points}.")
            + (stars > 0 ? $" Gwiazdki: +{stars}." : string.Empty) + (hasSticker ? " Masz nową naklejkę w albumie sowy!" : string.Empty);
        Weakest = Rows.Where(row => row.Points < row.Task.MaxPoints).MinBy(row => row.Share);
        AdviceText = Weakest is null
            ? "Wszystkie zadania są zrobione bezbłędnie. Brawo!"
            : $"Najwięcej do poćwiczenia jest tu: {Weakest.Task.Info.Title}. Rozwiązania są pod przyciskiem „Zobacz”.";
        Mood = 2 * points >= max ? MascotMood.Happy : MascotMood.Comforting;
        Changed?.Invoke();
    }

    [RelayCommand]
    private void PractiseWeakest() => Weakest?.PractiseCommand.Execute(null);
}
