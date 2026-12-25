using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Ćwiczenie do dodania na liście rozwijanej.</summary>
public sealed record WorksheetKind(DictationKindInfo Info)
{
    public override string ToString() => WorksheetTask.GetTitle(Info);
}

/// <summary>Ćwiczenie w układanym zestawie.</summary>
public partial class WorksheetTaskRow : ObservableObject
{
    private readonly Action<WorksheetTaskRow> _remove;

    public WorksheetTaskRow(DictationKindInfo info, WorksheetTask task, string details, Action<WorksheetTaskRow> remove)
    {
        Info = info;
        Task = task;
        Details = details;
        _remove = remove;
    }

    public DictationKindInfo Info { get; }
    public WorksheetTask Task { get; }
    public string Title => WorksheetTask.GetTitle(Info);

    /// <summary>O co pyta to ćwiczenie.</summary>
    public string Details { get; }

    public int Count => Task.Count;

    [RelayCommand(CanExecute = nameof(CanTakeAway))]
    private void Less() => SetCount(Count - 1);

    [RelayCommand(CanExecute = nameof(CanAdd))]
    private void More() => SetCount(Count + 1);

    [RelayCommand]
    private void Remove() => _remove(this);

    private bool CanTakeAway => Count > 1;
    private bool CanAdd => Count < Worksheet.MaxCount;

    private void SetCount(int count)
    {
        Task.Count = count;
        OnPropertyChanged(nameof(Count));
        LessCommand.NotifyCanExecuteChanged();
        MoreCommand.NotifyCanExecuteChanged();
    }
}

/// <summary>Zapisany zestaw na liście.</summary>
public partial class WorksheetRow : ObservableObject
{
    private readonly Action<Worksheet> _open;
    private readonly Action<Worksheet> _delete;

    public WorksheetRow(Worksheet sheet, DateOnly today, Action<Worksheet> open, Action<Worksheet> delete)
    {
        Sheet = sheet;
        Title = $"{GetLevelName(sheet)}, {PolishText.Date(sheet.Day, today)}";
        Details = $"{WorksheetPage.Describe(sheet)}. {PolishText.Count(sheet.Pupils, "uczeń", "uczniów", "uczniów")}, wyniki: {sheet.Results.Count}";
        _open = open;
        _delete = delete;
    }

    public Worksheet Sheet { get; }
    public string Title { get; }
    public string Details { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DeleteText))]
    private bool _isDeleting;

    public string DeleteText => IsDeleting ? "Na pewno?" : "Usuń";

    internal static string GetLevelName(Worksheet sheet) => sheet.Own is null ? $"Klasa {sheet.Class}" : sheet.Own.Name;

    [RelayCommand]
    private void Open() => _open(Sheet);

    /// <summary>Razem z zestawem znikają wyniki, więc trzeba kliknąć dwa razy.</summary>
    [RelayCommand]
    private void Delete()
    {
        if (IsDeleting)
        {
            _delete(Sheet);
        }

        IsDeleting = true;
    }
}

/// <summary>Uczeń w otwartym zestawie.</summary>
public partial class WorksheetPupil : ObservableObject
{
    private readonly Worksheet _sheet;
    private readonly Action<int> _showKey;

    public WorksheetPupil(Worksheet sheet, int number, Action<int> showKey)
    {
        _sheet = sheet;
        Number = number;
        _showKey = showKey;
        Refresh();
    }

    public int Number { get; }
    public string Title => $"Nr {Number}";

    [ObservableProperty]
    private bool _hasResult;

    [ObservableProperty]
    private string _score = string.Empty;

    /// <summary>Punkty za kolejne zadania.</summary>
    [ObservableProperty]
    private string _details = string.Empty;

    [ObservableProperty]
    private string _copyText = "Kopiuj link";

    public double Share { get; private set; }

    public ResultMark Mark => Share >= ResultSummary.Good ? ResultMark.Good : Share >= ResultSummary.Weak ? ResultMark.Fair : ResultMark.Weak;

    public void Refresh()
    {
        HasResult = _sheet.Results.TryGetValue(Number, out var points);
        if (HasResult)
        {
            var plan = _sheet.CreatePlan();
            Share = (double)points!.Sum() / plan.MaxPoints;
            Score = $"{points!.Sum()} z {plan.MaxPoints} ({(int)(100 * Share)}%)";
            Details = "Zadania: " + string.Join(", ", points!.Zip(plan.Tasks, (scored, task) => $"{scored}/{task.MaxPoints}"));
        }

        OnPropertyChanged(nameof(Share));
        OnPropertyChanged(nameof(Mark));
    }

    [RelayCommand]
    private async Task CopyLink() => CopyText = await TextCopier.Copy(WorksheetLink.Create(_sheet, Number)) ? "Skopiowany!" : "Nie da się";

    [RelayCommand]
    private void ShowKey() => _showKey(Number);
}

/// <summary>Ekran nauczyciela „Zestawy dla uczniów”: układanie zestawu, linki, klucz i wyniki z kodów.</summary>
public partial class WorksheetsViewModel : ViewModelBase
{
    private const int MaxDetails = 4;

    private readonly StudyViewModel _study;
    private readonly WorksheetBook _book;
    private readonly Func<DateOnly> _today;
    private StudyLevel? _draftLevel;

    public WorksheetsViewModel(StudyViewModel study, WorksheetBook book, Func<DateOnly> today)
    {
        _study = study;
        _book = book;
        _today = today;
    }

    /// <summary>Numer losowania następnego zestawu; null oznacza losowy.</summary>
    internal int? NextNumber { get; set; }

    /// <summary>Nauczyciel chce zobaczyć przykłady ucznia z rozwiązaniami. False, gdy teraz się nie da.</summary>
    public Func<Worksheet, int, bool>? KeyRequested { get; set; }

    [ObservableProperty]
    private bool _isOpen;

    /// <summary>Wynik ostatniej czynności albo to, czego brakuje.</summary>
    [ObservableProperty]
    private string _message = string.Empty;

    [ObservableProperty]
    private bool _isSaveFailing;

    /// <summary>Układanie przykładów do sprawdzenia albo do klucza trwa kilka sekund.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CreateSheetCommand), nameof(SaveKeyCommand))]
    private bool _isBusy;

    [RelayCommand]
    private void Open()
    {
        Message = string.Empty;
        if (_draftLevel != _study.SelectedLevel)
        {
            // Zaznaczone pozycje należą do poprzedniej klasy
            _draftLevel = _study.SelectedLevel;
            Tasks.Clear();
            Kinds = WorksheetTask.Kinds.Where(info => info.FromClass <= _draftLevel.Number).Select(info => new WorksheetKind(info)).ToList();
            OnPropertyChanged(nameof(LevelText));
            OnPropertyChanged(nameof(IsForYoung));
            CreateSheetCommand.NotifyCanExecuteChanged();
        }

        RefreshSheets();
        IsOpen = true;
    }

    /// <summary>Wraca do otwartego zestawu po obejrzeniu rozwiązań.</summary>
    public void Reopen() => IsOpen = true;

    [RelayCommand]
    public void Close() => IsOpen = false;

    // ---- Nowy zestaw ----

    public string LevelText => $"Materiał: {(_study.SelectedLevel.IsOwn ? $"zakres „{_study.SelectedLevel.Name}”" : $"klasa {_study.SelectedLevel.Number}")}. Zmienisz go w opcjach programu.";

    /// <summary>Do domu zestawy są dopiero od klasy 4.</summary>
    public bool IsForYoung => _study.SelectedLevel.Number < 4;

    [ObservableProperty]
    private IReadOnlyList<WorksheetKind> _kinds = Array.Empty<WorksheetKind>();

    /// <summary>Wybór z listy od razu dodaje ćwiczenie, więc lista wraca potem do pustego wyboru.</summary>
    [ObservableProperty]
    private WorksheetKind? _selectedKind;

    public ObservableCollection<WorksheetTaskRow> Tasks { get; } = new();

    [ObservableProperty]
    private int _pupils = 25;

    [ObservableProperty]
    private bool _isLimited;

    partial void OnSelectedKindChanged(WorksheetKind? value)
    {
        if (value is not null)
        {
            AddTask(value.Info);
            Avalonia.Threading.Dispatcher.UIThread.Post(() => SelectedKind = null);
        }
    }

    internal void AddTask(DictationKindInfo info)
    {
        Message = string.Empty;
        if (Tasks.Count == Worksheet.MaxTasks)
        {
            Message = $"W zestawie może być najwyżej {Worksheet.MaxTasks} ćwiczeń.";
            return;
        }

        var task = new WorksheetTask { Kind = info.Kind.ToString(), Count = GetDefaultCount(info.Mode) };
        var details = info.IsDictation ? "Tonacje, metra i rytmy z klasy albo z zakresu" : ChooseTopics(info, task);
        if (details is null)
        {
            Message = $"„{info.Title}”: zaznaczono za mało pozycji. Otwórz to ćwiczenie i zaznacz więcej w opcjach.";
            return;
        }

        Tasks.Add(new WorksheetTaskRow(info, task, details, RemoveTask));
        CreateSheetCommand.NotifyCanExecuteChanged();
    }

    // Im dłużej trwa jeden przykład, tym mniej ich na początek
    private static int GetDefaultCount(DictationMode mode) => mode switch
    {
        DictationMode.Writing => 1,
        DictationMode.Order or DictationMode.ChordWriting => 2,
        DictationMode.Construction or DictationMode.Bars => 3,
        _ => 5
    };

    /// <summary>Bierze pozycje i ustawienie zaznaczone w opcjach ćwiczenia. Null, gdy nie ma o co pytać.</summary>
    private string? ChooseTopics(DictationKindInfo info, WorksheetTask task)
    {
        var level = _study.SelectedLevel;
        var exercise = TopicExercise.Create(info.Kind);
        var setting = exercise.GetSetting(level);
        var chosen = setting?.Items.FirstOrDefault(item => item.Code == _study.GetOption(task.Kind)) ?? setting?.Default;
        var topics = exercise.GetTopics(level, chosen?.Code);
        var selected = topics.Where(topic => _study.IsTopicSelected(task.Kind, topic.Code, topic.IsSelected)).ToList();
        if (selected.Count < exercise.MinTopics)
        {
            return null;
        }

        task.Setting = chosen == setting?.Default ? null : chosen!.Code;
        var isDefault = topics.All(topic => topic.IsSelected == selected.Contains(topic));
        task.Topics = isDefault ? null : selected.Select(topic => topic.Code).ToList();
        var text = isDefault ? "Wszystko, co przewiduje klasa"
            : string.Join(", ", selected.Take(MaxDetails).Select(topic => topic.Title)) + (selected.Count > MaxDetails ? $" i jeszcze {selected.Count - MaxDetails}" : string.Empty);
        return task.Setting is null ? text : $"{text} · {chosen!.Name}";
    }

    private void RemoveTask(WorksheetTaskRow row)
    {
        Tasks.Remove(row);
        Message = string.Empty;
        CreateSheetCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand]
    private void LessPupils() => Pupils = Math.Max(1, Pupils - 1);

    [RelayCommand]
    private void MorePupils() => Pupils = Math.Min(Worksheet.MaxPupils, Pupils + 1);

    private bool CanCreateSheet => Tasks.Count > 0 && !IsBusy;

    [RelayCommand(CanExecute = nameof(CanCreateSheet))]
    private async Task CreateSheet()
    {
        var level = _study.SelectedLevel;
        var sheet = new Worksheet
        {
            Number = NextNumber ?? Random.Shared.Next(10_000_000),
            Class = level.Number,
            Own = level.IsOwn ? level.ToOwn(level.Code, level.Name) : null,
            Tasks = Tasks.Select(row => new WorksheetTask { Kind = row.Task.Kind, Count = row.Count, Setting = row.Task.Setting, Topics = row.Task.Topics }).ToList(),
            IsLimited = IsLimited,
            Pupils = Pupils,
            Day = _today()
        };
        IsBusy = true;
        Message = "Sprawdzam zestaw…";
        try
        {
            if (await FindMissing(sheet) is { } missing)
            {
                Message = $"W tym zakresie jest za mało materiału do ćwiczenia „{missing}”. Usuń je albo zmień zakres.";
                return;
            }
        }
        finally
        {
            IsBusy = false;
        }

        IsSaveFailing = !_book.Add(sheet) && ReviewStorage.Write is not null;
        Tasks.Clear();
        CreateSheetCommand.NotifyCanExecuteChanged();
        OpenSheet(sheet);
        Message = "Zestaw jest gotowy.";
    }

    /// <summary>
    /// Własny zakres może nie dać przykładu dopiero któremuś z uczniów, dlatego sprawdza się wszystkich. Klasy mają materiał zawsze,
    /// więc wystarcza pierwszy.
    /// </summary>
    private static async Task<string?> FindMissing(Worksheet sheet)
    {
        for (var pupil = 1; pupil <= (sheet.Own is null ? 1 : sheet.Pupils); pupil++)
        {
            await Task.Yield();
            var session = sheet.CreateSession(pupil);
            for (var index = 0; index < session.Plan.Tasks.Count; index++)
            {
                try
                {
                    session.Get(index, session.Plan.Tasks[index].Count - 1);
                }
                catch (NoMaterialException)
                {
                    return WorksheetTask.GetTitle(session.Plan.Tasks[index].Info);
                }
            }
        }

        return null;
    }

    // ---- Zapisane zestawy ----

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSheets))]
    private IReadOnlyList<WorksheetRow> _sheets = Array.Empty<WorksheetRow>();

    public bool HasSheets => Sheets.Count > 0;

    private void RefreshSheets() => Sheets = _book.Sheets.Select(sheet => new WorksheetRow(sheet, _today(), OpenSheet, DeleteSheet)).ToList();

    private void DeleteSheet(Worksheet sheet)
    {
        _book.Remove(sheet);
        RefreshSheets();
    }

    /// <summary>Link wklejony na innym urządzeniu nauczyciela.</summary>
    [ObservableProperty]
    private string _linkText = string.Empty;

    [RelayCommand]
    private void AddLink()
    {
        var (state, sheet, _) = WorksheetLink.Read(LinkText);
        if (sheet is null)
        {
            Message = state == WorksheetLinkState.Outdated
                ? "Ten link jest ze starszej albo nowszej wersji programu i już nie pasuje."
                : "To nie jest cały link do zestawu.";
            return;
        }

        LinkText = string.Empty;
        var known = _book.Sheets.FirstOrDefault(item => WorksheetLink.GetFingerprint(item) == WorksheetLink.GetFingerprint(sheet));
        if (known is null)
        {
            sheet.Day = _today();
            IsSaveFailing = !_book.Add(sheet) && ReviewStorage.Write is not null;
        }

        OpenSheet(known ?? sheet);
    }

    // ---- Otwarty zestaw ----

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSheetOpen), nameof(SheetTitle), nameof(SheetDetails))]
    private Worksheet? _sheet;

    public bool IsSheetOpen => Sheet is not null;

    public string SheetTitle => Sheet is { } sheet ? $"Zestaw: {WorksheetRow.GetLevelName(sheet)}, {PolishText.Date(sheet.Day, _today())}" : string.Empty;

    public string SheetDetails => Sheet is { } sheet
        ? WorksheetPage.Describe(sheet) + (sheet.IsLimited ? ". Słuchać można kilka razy." : ". Słuchać można dowolnie wiele razy.")
        : string.Empty;

    /// <summary>Program działa tylko na tym komputerze, więc linki nie otworzą się nigdzie indziej.</summary>
    public bool IsLocal => WorksheetLink.IsLocal;

    [ObservableProperty]
    private IReadOnlyList<WorksheetPupil> _pupilRows = Array.Empty<WorksheetPupil>();

    [ObservableProperty]
    private string _summary = string.Empty;

    [ObservableProperty]
    private string _classLinkText = "Kopiuj link dla klasy";

    private void OpenSheet(Worksheet sheet)
    {
        Message = string.Empty;
        CodesText = string.Empty;
        ClassLinkText = "Kopiuj link dla klasy";
        Sheet = sheet;
        PupilRows = Enumerable.Range(1, sheet.Pupils).Select(pupil => new WorksheetPupil(sheet, pupil, ShowKey)).ToList();
        ShowSummary(sheet);
    }

    [RelayCommand]
    private void CloseSheet()
    {
        Sheet = null;
        Message = string.Empty;
        RefreshSheets();
    }

    [RelayCommand]
    private async Task CopyClassLink() =>
        ClassLinkText = await TextCopier.Copy(WorksheetLink.Create(Sheet!, pupil: 0)) ? "Skopiowany!" : "Nie da się skopiować";

    private void ShowKey(int pupil)
    {
        if (KeyRequested?.Invoke(Sheet!, pupil) == true)
        {
            IsOpen = false;
        }
        else
        {
            Message = "Najpierw skończ albo przerwij zaczęty test.";
        }
    }

    [RelayCommand]
    private void SaveLinks() => SaveFile(Sheet!, "linki", WorksheetPage.CreateLinks(Sheet!));

    private bool CanSaveKey => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanSaveKey))]
    private async Task SaveKey()
    {
        var sheet = Sheet!;
        var pupils = new List<string>();
        IsBusy = true;
        try
        {
            for (var pupil = 1; pupil <= sheet.Pupils; pupil++)
            {
                Message = $"Układam klucz: uczeń {pupil} z {sheet.Pupils}…";

                // Bez przerwy przeglądarka nie zdążyłaby tego pokazać
                await Task.Delay(1);
                pupils.Add(WorksheetPage.CreatePupilKey(sheet, pupil));
            }
        }
        finally
        {
            IsBusy = false;
        }

        SaveFile(sheet, "klucz", WorksheetPage.CreateKey(sheet, pupils));
    }

    private void SaveFile(Worksheet sheet, string content, string page)
    {
        var name = $"Moje KS zestaw {sheet.Day:yyyy-MM-dd} {content}.html";
        Message = FileExchange.Save?.Invoke(name, page) == true
            ? $"Plik „{name}” jest w pobranych. Otworzy się w przeglądarce i można go wydrukować."
            : "Nie udało się zapisać pliku.";
    }

    // ---- Kody od uczniów ----

    /// <summary>Kody wpisane albo wklejone z wiadomości, dowolnie wiele naraz.</summary>
    [ObservableProperty]
    private string _codesText = string.Empty;

    [RelayCommand]
    private void AddCodes()
    {
        var sheet = Sheet!;
        var added = new SortedSet<int>();
        var changed = new SortedSet<int>();
        var unknown = new List<string>();
        foreach (var line in CodesText.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            // Kod przepisany z odstępem zamiast kreski ma sens tylko w całym wierszu
            var codes = WorksheetCode.Read(sheet, line) is not null ? new[] { line } : WorksheetCode.Split(line);
            foreach (var code in codes)
            {
                if (WorksheetCode.Read(sheet, code) is var (pupil, points))
                {
                    if (sheet.Results.TryGetValue(pupil, out var old) && !old.SequenceEqual(points))
                    {
                        changed.Add(pupil);
                    }

                    sheet.Results[pupil] = points.ToList();
                    added.Add(pupil);
                }
                else if (code.Contains('-'))
                {
                    unknown.Add(code);
                }
            }
        }

        if (added.Count > 0)
        {
            IsSaveFailing = !_book.Save() && ReviewStorage.Write is not null;
            foreach (var row in PupilRows)
            {
                row.Refresh();
            }

            ShowSummary(sheet);
        }

        // Nierozpoznane zostają w polu do poprawienia
        CodesText = string.Join("\n", unknown);
        Message = (added.Count > 0 ? $"Odczytane kody: {added.Count} (nr {string.Join(", ", added)})." : "Nie ma tu żadnego kodu z tego zestawu.")
            + (changed.Count > 0 ? $" Był już inny wynik: nr {string.Join(", ", changed)}." : string.Empty)
            + (unknown.Count > 0 ? " Kody, które nie pasują, zostały w polu. Sprawdź, czy są dobrze przepisane." : string.Empty);
    }

    private void ShowSummary(Worksheet sheet)
    {
        if (sheet.Results.Count == 0)
        {
            Summary = "Nie ma jeszcze wyników.";
            return;
        }

        var tasks = sheet.CreatePlan().Tasks;
        var shares = tasks.Select((task, index) => sheet.Results.Values.Average(points => (double)points[index] / task.MaxPoints)).ToList();
        var average = sheet.Results.Values.Average(points => (double)points.Sum()) / tasks.Sum(task => task.MaxPoints);
        var weakest = shares.IndexOf(shares.Min());
        Summary = $"Wyniki: {sheet.Results.Count} z {sheet.Pupils}. Średnio {(int)(100 * average)}%."
            + (tasks.Count > 1 && shares[weakest] < ResultSummary.Good
                ? $" Najsłabiej: {WorksheetTask.GetTitle(tasks[weakest].Info)} ({(int)(100 * shares[weakest])}%)."
                : string.Empty);
    }
}
