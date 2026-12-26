using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Co uczeń robi z melodią w „Zaśpiewaj z nut”.</summary>
internal enum SingingStep
{
    /// <summary>Uczy się melodii na pamięć, z nut.</summary>
    Learning,

    /// <summary>Śpiewa.</summary>
    Singing,

    /// <summary>Słucha wzoru i porównuje.</summary>
    Comparing
}

/// <summary>„Zaśpiewaj z nut”: program podaje tonację i odlicza, uczeń śpiewa, a potem słucha wzoru i sam mówi, jak poszło.</summary>
public partial class DictationViewModel
{
    private SingingTask? _singing;
    private SingingStep _singingStep;

    // Po odsłuchaniu wzoru nazwy nut już zostają
    private bool _hasNames;
    private bool _isRated;

    internal SingingTask? Singing => _singing;

    public bool IsSinging => Kind.Mode == DictationMode.Singing;

    /// <summary>Nuty znikają, gdy uczeń śpiewa z pamięci.</summary>
    public bool AreNotesShown => _tapTask is { } tap ? AreTapNotesShown(tap) : _singing is not { IsFromMemory: true } || _singingStep != SingingStep.Singing;

    public bool IsRatingVisible => _singing is not null && _singingStep == SingingStep.Comparing && !IsFinished;

    /// <summary>Następny krok; bez niego trzeba ocenić swój śpiew.</summary>
    public bool HasSingingStep => _singing is not null && !IsRatingVisible;

    public string SingingStepText => _singingStep switch
    {
        SingingStep.Learning => "Schowaj nuty",
        SingingStep.Singing => "Posłuchaj wzoru",
        _ => "Śpiewam jeszcze raz"
    };

    /// <summary>Po ocenie ważniejsze jest „Następne”.</summary>
    public bool IsSingingStepMain => !IsFinished;

    public bool CanLookAgain => _singing is not null && !AreNotesShown;

    private void StartSinging()
    {
        try
        {
            _singing = SingingTask.Create(
                _generator, new DictationRequest(
                    Kind.Kind, SelectedLevel, SelectedTonality?.Value, SelectedMetre?.Value, SelectedBarCount ?? SelectedLevel.DefaultBars, IsBass,
                    IsRhythmOnly: false, HasFeatures: true, Variant: IsVariantVisible ? SelectedVariant?.Value : null),
                SelectedSetting?.Code ?? SingingTask.FromNotes, _random);
        }
        catch (NoMaterialException)
        {
            ShowNoMaterial();
            return;
        }

        _dictation = _singing.Written;
        // Metrum i takty widać w nutach, a długi opis zwężałby dymek i zabierał miejsce nutom
        Details = $"{_dictation.Tonality}{(_dictation.Variant is { } variant ? $" {variant.Name}" : string.Empty)}";
        ShowSinging(_singing.IsFromMemory ? SingingStep.Learning : SingingStep.Singing);
    }

    /// <param name="check">To, co usłyszał mikrofon.</param>
    private void ShowSinging(SingingStep step, SungCheck? check = null)
    {
        var task = _singing!;
        _singingStep = step;
        _sungCheck = check;
        IsFinished = false;
        Mood = MascotMood.Asking;
        if (step == SingingStep.Comparing)
        {
            _hasNames = true;
            CreateFragments(task.Written);

            // Słowo „Takty” wystarczy przy pierwszym fragmencie, a przy każdym z czterech zabrałoby drugi rząd
            Fragments = Fragments
                .Select((fragment, index) => index == 0 ? fragment : new DictationFragment(fragment.Label.Split(' ')[^1], () => fragment.PlayCommand.Execute(null)))
                .Prepend(new DictationFragment("Odliczanie", () => _ = PlayCountIn()))
                .ToList();
            Message = "Posłuchaj wzoru i porównaj go ze swoim śpiewem. Jak poszło?";
            Comment = task.IsInOtherKey ? $"Na dole jest ta sama melodia w {task.Sung.Tonality}." : string.Empty;
        }
        else
        {
            Fragments = new[] { new DictationFragment("Pierwszy dźwięk", () => _ = Play(task.CreateFirstNote())) };
            Message = step == SingingStep.Learning ? "Naucz się tej melodii na pamięć. Śpiewaj ją z nut, ile razy chcesz."
                : task.IsFromMemory ? "Teraz zaśpiewaj tę melodię z pamięci."
                : task.IsInOtherKey ? $"Nuty są w {task.Written.Tonality}, a Ty zaśpiewaj w {task.Sung.Tonality}, {task.DescribeShift()}."
                : "Przejrzyj nuty, posłuchaj tonacji i włącz odliczanie.";
            Comment = task.Written.Bass
                ? "Zacznij po dwóch taktach stukania. Możesz śpiewać oktawę wyżej."
                : "Zacznij po dwóch taktach stukania. Śpiewaj nazwami nut albo na „la”.";
        }

        ShowSungNotes();
        NotifyState();
    }

    private void ShowSungNotes()
    {
        if (_singing is not { } task)
        {
            return;
        }

        // Schowane nuty nie mogą zostawić po sobie nazw
        System.Func<MusicNote, string>? getName = _hasNames && AreNotesShown ? GetSungName : null;
        var written = SingingTask.CreateRow(task.Written, getName, _sungCheck);
        Rows = task.IsInOtherKey && _singingStep == SingingStep.Comparing
            ? new SheetRow[] { written, SingingTask.CreateRow(task.Sung, getName, _sungCheck) }
            : new SheetRow[] { written };
    }

    private string GetSungName(MusicNote note) => new DictationPitchOption(note, UseSolmization, _ => { }).Name;

    /// <summary>Schowanie nut, wzór albo ta sama melodia od początku.</summary>
    [RelayCommand]
    private void MoveSinging()
    {
        if (!HasSingingStep)
        {
            return;
        }

        StopPlayback();
        switch (_singingStep)
        {
            case SingingStep.Learning:
                ShowSinging(SingingStep.Singing);
                break;
            case SingingStep.Singing:
                ShowSinging(SingingStep.Comparing);
                _ = PlaySinging();
                break;
            default:
                ShowSinging(_singing!.IsFromMemory ? SingingStep.Learning : SingingStep.Singing);
                break;
        }
    }

    /// <summary>Uczeń zapomniał melodii i wraca do nut.</summary>
    [RelayCommand]
    private void LookAgain()
    {
        if (CanLookAgain)
        {
            StopPlayback();
            ShowSinging(SingingStep.Learning);
        }
    }

    // ---- Samoocena ----

    /// <summary>Odpowiedzi na „Jak poszło?”.</summary>
    public IReadOnlyList<SingingRating> Ratings { get; }

    private IReadOnlyList<SingingRating> CreateRatings() => new SingingRating[]
    {
        new("Wszystko się zgadzało", () => Rate(isRight: true, "Brawo! Spróbuj teraz następnej melodii.")),
        new("Było kilka pomyłek", () => Rate(isRight: false, "Prawie! Posłuchaj tych taktów, w których coś się nie zgadzało, i zaśpiewaj jeszcze raz.")),
        new("Jeszcze ćwiczę", () => Rate(isRight: false, "Dobrze, że ćwiczysz! Śpiewaj razem ze wzorem, po jednym fragmencie."))
    };

    private void Rate(bool isRight, string text)
    {
        if (!IsRatingVisible)
        {
            return;
        }

        IsFinished = true;
        Mood = MascotMood.Happy;
        Comment = string.Empty;

        // Liczy się pierwszy śpiew. Gwiazdka jest za ćwiczenie, a nie za dobrą ocenę, bo inaczej nie opłacałoby się oceniać szczerze
        Message = text;
        if (!_isRated)
        {
            _isRated = true;
            Record(_singing!.CreateAnswer(isRight));
            Message += AddStars(1);
        }

        NotifyState();
    }

    // ---- Dźwięk ----

    private Task PlaySinging() => _singingStep == SingingStep.Comparing ? PlayBars(0, _singing!.Sung.Bars.Count) : PlayCountIn();

    private Task PlayCountIn() => Play(_singing!.CreateCountIn(Tempo));
}

/// <summary>Jedna z odpowiedzi na „Jak poszło?”.</summary>
public partial class SingingRating : ObservableObject
{
    private readonly System.Action _select;

    public SingingRating(string text, System.Action select)
    {
        Text = text;
        _select = select;
    }

    public string Text { get; }

    [RelayCommand]
    private void Select() => _select();
}
