using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Zestaw od nauczyciela: to samo co próbny test, tylko bez zegara, z zadaniami z linku i z kodem na końcu.</summary>
public partial class ExamViewModel
{
    private const string CopyLabel = "Kopiuj kod";

    private readonly WorksheetBook _book;
    private StudyLevel? _sheetLevel;

    /// <summary>Zestaw z linku; null podczas próbnego testu.</summary>
    public Worksheet? Sheet { get; private set; }

    /// <summary>Numer ucznia; zero, gdy uczeń ma go dopiero wybrać.</summary>
    public int Pupil { get; private set; }

    /// <summary>Link jest dla całej klasy, więc uczeń sam wybiera swój numer.</summary>
    public bool AsksNumber { get; private set; }

    public IReadOnlyList<int> Numbers { get; private set; } = Array.Empty<int>();

    /// <summary>Numer wybrany z listy; null, dopóki uczeń go nie wybrał.</summary>
    public int? SelectedNumber
    {
        get => Pupil == 0 ? null : Pupil;
        set
        {
            if (Sheet is { } sheet && AsksNumber && IsIntro && value is { } number && number != Pupil)
            {
                Pupil = number;
                Code = _book.FindCode(sheet, number) ?? string.Empty;
                CopyText = CopyLabel;
                ShowIntro();
                OnPropertyChanged();
                OnPropertyChanged(nameof(Subtitle));
                StartCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>Nauczyciel ogląda rozwiązania. Nic się wtedy nie liczy.</summary>
    public bool IsKey { get; private set; }

    public bool IsSheet => Sheet is not null;

    /// <summary>Uczeń rozwiązuje zestaw, a nie nauczyciel go ogląda.</summary>
    public bool IsPupilSheet => IsSheet && !IsKey;

    public bool IsTimed => !IsSheet;

    /// <summary>Materiał, z którego są przykłady.</summary>
    public StudyLevel Level => _sheetLevel ?? TestLevel;

    /// <summary>Nauczyciel skończył oglądać rozwiązania.</summary>
    public event Action? KeyClosed;

    public string Title => IsSheet ? "Zestaw zadań od nauczyciela" : "Próbny test CEA";
    public string Subtitle => IsSheet ? Pupil == 0 ? "Każdy numer ma inne przykłady." : $"Uczeń nr {Pupil}" : "Kształcenie słuchu i wiedza o muzyce, klasa 6";
    public string BannerTip => IsSheet ? "Zadania z linku od nauczyciela" : "14 zadań na czas, tak jak na prawdziwym teście w klasie 6";
    public string FinishText => IsSheet ? "Zakończ zestaw" : "Zakończ test";
    public string BackText => IsKey ? "Zamknij rozwiązania" : IsSheet ? "Wynik zestawu" : "Wyniki testu";

    // ---- Kod z wynikiem ----

    /// <summary>Kod dla nauczyciela. Zostaje po pierwszym rozwiązaniu, także po ponownym otwarciu linku.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCode), nameof(StartText), nameof(Rules))]
    private string _code = string.Empty;

    public bool HasCode => Code.Length > 0;

    public string StartText => IsSheet && HasCode ? "Rozwiąż jeszcze raz" : "Zaczynam";

    [ObservableProperty]
    private string _copyText = CopyLabel;

    [RelayCommand]
    private async Task CopyCode() => CopyText = await TextCopier.Copy(Code) ? "Skopiowane!" : "Przepisz kod";

    // ---- Otwieranie i zamykanie ----

    /// <summary>Uczeń otworzył link.</summary>
    public void OpenSheet(Worksheet sheet, int pupil)
    {
        // Napisy zmienione, zanim widać zasady, rysowałyby się ucięte
        Stage = ExamStage.Intro;
        SetSheet(sheet, pupil, isKey: false);
        ShowIntro();
        Changed?.Invoke();
    }

    /// <summary>Pokazuje nauczycielowi przykłady ucznia od razu z rozwiązaniami.</summary>
    public void OpenKey(Worksheet sheet, int pupil)
    {
        SetSheet(sheet, pupil, isKey: true);
        CreateSession(sheet.CreateSession(pupil));
        Stage = ExamStage.Finished;
        IsReviewing = true;
        Changed?.Invoke();
    }

    /// <summary>Po zestawie wraca próbny test i zwykłe ćwiczenia.</summary>
    [RelayCommand]
    private void CloseSheet()
    {
        ForgetSheet();
        Closed?.Invoke();
    }

    /// <summary>Zamyka rozwiązania bez wracania do listy zestawów, gdy nauczyciel sam wybrał coś innego.</summary>
    public void ForgetKey()
    {
        if (IsKey)
        {
            ForgetSheet();
        }
    }

    private void CloseKey()
    {
        ForgetSheet();
        Closed?.Invoke();
        KeyClosed?.Invoke();
    }

    private void ForgetSheet()
    {
        Session = null;
        Rows = Array.Empty<ExamRow>();
        IsReviewing = false;
        Stage = ExamStage.Intro;
        SetSheet(null, 0, isKey: false);
    }

    private void SetSheet(Worksheet? sheet, int pupil, bool isKey)
    {
        Sheet = sheet;
        Pupil = pupil;
        IsKey = isKey;
        _sheetLevel = sheet?.CreateLevel();
        Code = sheet is null || isKey ? string.Empty : _book.FindCode(sheet, pupil) ?? string.Empty;
        CopyText = CopyLabel;
        AsksNumber = IsPupilSheet && pupil == 0;
        Numbers = AsksNumber ? Enumerable.Range(1, sheet!.Pupils).ToList() : Array.Empty<int>();
        foreach (var name in new[]
        {
            nameof(IsSheet), nameof(IsPupilSheet), nameof(IsTimed), nameof(Title), nameof(Subtitle), nameof(BannerText), nameof(BannerTip), nameof(BackText),
            nameof(Rules), nameof(StartText), nameof(StopText), nameof(AsksNumber), nameof(Numbers), nameof(SelectedNumber)
        })
        {
            OnPropertyChanged(name);
        }

        StartCommand.NotifyCanExecuteChanged();
    }

    private string[] CreateSheetRules(Worksheet sheet)
    {
        var plan = sheet.CreatePlan();
        var tasks = $"Zadania i liczba przykładów: {WorksheetPage.Describe(sheet)}.";
        return HasCode ? new[] { tasks } : new[]
        {
            tasks,
            sheet.IsLimited && plan.Tasks.Any(task => task.IsListening)
                ? "Każdego przykładu ze słuchu możesz posłuchać tylko kilka razy. Do wszystkich zadań możesz wracać."
                : "Nie ma zegara. Do wszystkich zadań możesz wracać.",
            "Nie zamykaj tej strony, dopóki nie skończysz.",
            "Na końcu dostaniesz krótki kod. Przepisz go albo wyślij nauczycielowi."
        };
    }

    /// <summary>Kod z pierwszego rozwiązania, bo potem uczeń zna już odpowiedzi.</summary>
    private void SaveCode(Worksheet sheet, ExamSession session)
    {
        var points = Enumerable.Range(0, session.Plan.Tasks.Count).Select(session.GetPoints).ToList();
        _book.AddSolved(sheet, Pupil, WorksheetCode.Create(sheet, Pupil, points));
        Code = _book.FindCode(sheet, Pupil)!;
    }
}
