using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>„Wystukaj rytm”: program odlicza i gra puls, uczeń stuka, a potem widzi w nutach, co było za wcześnie, a co za późno.</summary>
public partial class DictationViewModel
{
    // Opóźnienie dźwięku zależy od sprzętu, a nie od zakresu, więc jest jedno dla całego programu
    private const string DelayOption = "TapDelay";

    private TapTask? _tapTask;
    private TapCheck? _tapCheck;

    // Uderzenia każdej ręki bez stałego przesunięcia i tempo, w którym powstały
    private IReadOnlyList<IReadOnlyList<double>> _taps = Array.Empty<IReadOnlyList<double>>();
    private double _tapTempo;

    internal TapTask? Tapping => _tapTask;

    public bool IsTapping => Kind.Mode == DictationMode.Tapping;

    /// <summary>Ćwiczenie, w którym uczeń sam śpiewa albo stuka: nuty muszą być widoczne w całości.</summary>
    public bool IsPerforming => IsSinging || IsTapping;

    /// <summary>Trwa odliczanie albo stukanie, więc każdy klawisz i każde kliknięcie to uderzenie.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AreNotesShown), nameof(TapText), nameof(IsTapMain), nameof(IsIdle))]
    private bool _isRecording;

    /// <summary>Teraz słucha program, a nie uczeń.</summary>
    public bool IsIdle => !IsRecording && !IsHearing;

    /// <summary>Pole prawej ręki, a przy jednej ręce całe, jest właśnie naciśnięte.</summary>
    [ObservableProperty]
    private bool _isRightDown;

    [ObservableProperty]
    private bool _isLeftDown;

    /// <summary>Granica między polami lewej i prawej ręki w oknie. Zna ją tylko widok.</summary>
    public Func<double>? GetPadMiddle { get; set; }

    public bool HasTwoHands => _tapTask?.HasTwoHands == true;

    public string RightPadText => HasTwoHands ? "Prawa ręka (klawisz J)" : "Stukaj tutaj albo spacją";

    public string TapText => IsRecording ? "Przerwij" : IsFinished ? "Stukam jeszcze raz" : "Stukam";

    /// <summary>Po ocenie ważniejsze jest „Następne”.</summary>
    public bool IsTapMain => !IsFinished && !IsRecording;

    public bool CanTap => _tapTask is not null;

    private bool AreTapNotesShown(TapTask task) => task.IsByEar ? IsFinished : !task.IsFromMemory || !IsRecording;

    private void StartTapping()
    {
        try
        {
            _tapTask = TapTask.Create(
                _generator, new DictationRequest(
                    Kind.Kind, SelectedLevel, Tonality: null, SelectedMetre?.Value, SelectedBarCount ?? SelectedLevel.DefaultBars, Bass: false,
                    IsRhythmOnly: true, HasFeatures: true),
                SelectedSetting?.Code ?? TapTask.FromNotes);
        }
        catch (NoMaterialException)
        {
            ShowNoMaterial();
            return;
        }

        _dictation = _tapTask.Rhythm;
        Details = $"{_dictation.Metre}";
        ShowTapping();
    }

    /// <summary>Rytm przed stukaniem.</summary>
    private void ShowTapping()
    {
        var task = _tapTask!;
        IsFinished = false;
        Mood = MascotMood.Asking;
        _tapCheck = null;
        Fragments = Array.Empty<DictationFragment>();
        Rows = task.CreateRows(check: null);
        Message = task.IsByEar ? "Posłuchaj rytmu i go powtórz. Nuty zobaczysz na końcu."
            : task.IsFromMemory ? "Naucz się rytmu na pamięć. Gdy zaczniesz stukać, nuty znikną."
            : task.HasTwoHands ? "Górny rytm stuka prawa ręka, a dolny lewa."
            : "Przejrzyj rytm i kliknij „Stukam”.";
        Comment = task.HasTwoHands ? "Zacznij po dwóch taktach. Lewa ręka: klawisz F, prawa: J. Możesz też stukać w pola."
            : "Zacznij po dwóch taktach. Stukaj spacją albo w duże pole.";
        NotifyState();
    }

    /// <summary>Zaczyna stukanie albo je przerywa.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task Tap()
    {
        if (_tapTask is not { } task)
        {
            return;
        }

        if (IsRecording)
        {
            StopPlayback();
            ShowTapping();
            return;
        }

        // Po ostatniej nucie zostaje chwila na spóźnione uderzenie
        const double tail = 0.4;
        var tempo = Tempo;
        ShowTapping();
        Message = "Dwa takty odliczania, a potem Ty!";
        if (await RecordTaps(DictationPlayback.CreatePulse(task.Rhythm, tempo), DictationPlayback.GetSeconds(task.Rhythm, tempo) + tail) is { } taps)
        {
            Judge(task, taps, tempo);
        }
    }

    private void Judge(TapTask task, IReadOnlyList<Tap> taps, double tempo)
    {
        var delay = GetTapDelay();
        var middle = GetPadMiddle?.Invoke() ?? 0;
        var hands = (task.HasTwoHands ? new[] { TapHand.Right, TapHand.Left } : new[] { TapHand.Right })
            .Select(hand => (IReadOnlyList<double>)taps
                .Where(tap => !task.HasTwoHands || tap.GetHand(middle) == hand)
                .Select(tap => tap.Time - delay)
                .ToList())
            .ToList();
        var onsets = task.GetOnsets(tempo);
        var check = TapCheck.Create(onsets, hands);
        if (check.Marks.All(hand => hand.All(mark => mark == TapMark.Missed)))
        {
            Mood = MascotMood.Comforting;
            Message = "Nie było uderzeń. Zacznij stukać po dwóch taktach odliczania.";
            NotifyState();
            return;
        }

        _checks++;
        _tapCheck = check;
        _tapTempo = tempo;
        _taps = hands.Select(hand => (IReadOnlyList<double>)hand.Select(time => time - check.Shift).ToList()).ToList();
        IsFinished = true;
        Rows = task.CreateRows(check);
        Fragments = new[] { new DictationFragment("Moje uderzenia", () => _ = Play(task.CreateOwn(_taps, _tapTempo))) };
        RecordFirst(() => task.CreateResult(check));
        Comment = Describe(check);
        const double almost = 0.8;
        if (check.IsPerfect)
        {
            Praise("Brawo! Wszystkie uderzenia są w swoim miejscu.", _checks == 1 ? StarsForFirstTry : 1);
        }
        else if (check.Good >= almost * check.Total)
        {
            Praise($"Bardzo dobrze! Trafione nuty: {check.Good} z {check.Notes}.", 1);
        }
        else
        {
            Comfort($"Trafione nuty: {check.Good} z {check.Notes}. Posłuchaj wzoru i spróbuj jeszcze raz.");
        }

        NotifyState();
    }

    /// <summary>Najwyżej dwie rady: co robić inaczej i co znaczą znaki pod nutami.</summary>
    private static string Describe(TapCheck check)
    {
        var advice = check.IsHurrying ? "Przyspieszasz. Słuchaj pulsu."
            : check.IsSlowing ? "Zwalniasz. Słuchaj pulsu."
            : check.IsAllLate ? "Cały czas trochę za późno. Kliknij „Dopasuj dźwięk”."
            : check.IsAllEarly ? "Cały czas trochę za wcześnie."
            : check.Extra > 0 ? $"Zbędne uderzenia: {check.Extra}."
            : string.Empty;
        var marks = check.Marks.SelectMany(hand => hand).ToHashSet();
        var legend = new[] { (TapMark.Early, "←\u00A0za\u00A0wcześnie"), (TapMark.Late, "→\u00A0za\u00A0późno"), (TapMark.Missed, "×\u00A0brak\u00A0uderzenia") }
            .Where(item => marks.Contains(item.Item1)).Select(item => item.Item2).ToList();
        return string.Join(" ", new[] { advice, legend.Count > 0 ? $"{string.Join(", ", legend)}." : string.Empty }.Where(text => text.Length > 0));
    }

    /// <summary>Gra i zbiera uderzenia; null, gdy uczeń przerwał albo dźwięk nie działa.</summary>
    private async Task<IReadOnlyList<Tap>?> RecordTaps(IReadOnlyList<NoteSound.ScoreTone> score, double seconds)
    {
        StopPlayback();
        LastScore = score;
        var playback = new CancellationTokenSource();
        _playback = playback;
        IsRecording = true;
        try
        {
            return await TapRecorder.RecordAsync(score, seconds + GetTapDelay(), playback.Token);
        }
        catch (OperationCanceledException)
        {
            return null;
        }
        catch (TapRecorderException) when (_playback == playback)
        {
            Message = "Nie udało się włączyć dźwięku. Kliknij jeszcze raz.";
            return null;
        }
        catch (TapRecorderException)
        {
            return null;
        }
        finally
        {
            if (_playback == playback)
            {
                _playback = null;
                StopRecording();
            }

            playback.Dispose();
        }
    }

    private void StopRecording()
    {
        IsRecording = false;
        IsLeftDown = IsRightDown = false;
    }

    /// <summary>Podświetla pole, w które uczeń uderza.</summary>
    public void ShowTap(TapHand hand, bool isDown)
    {
        if (hand == TapHand.Left && HasTwoHands)
        {
            IsLeftDown = isDown && IsRecording;
        }
        else
        {
            IsRightDown = isDown && IsRecording;
        }
    }

    // ---- Opóźnienie dźwięku ----

    private double GetTapDelay() =>
        double.TryParse(_study.GetOption(DelayOption), NumberStyles.Float, CultureInfo.InvariantCulture, out var delay) ? delay : 0;

    /// <summary>Uczeń stuka razem z równymi uderzeniami, a program sprawdza, o ile później słychać dźwięk.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task MatchSound()
    {
        if (_tapTask is null || IsRecording)
        {
            return;
        }

        ShowTapping();
        Message = "Słuchaj i stukaj równo z każdym uderzeniem, aż ucichnie.";
        if (await RecordTaps(TapCalibration.CreateScore(), TapCalibration.Seconds) is not { } taps)
        {
            return;
        }

        if (TapCalibration.FindDelay(taps.Select(tap => tap.Time)) is { } delay)
        {
            _study.RememberOption(DelayOption, delay.ToString("0.000", CultureInfo.InvariantCulture));
            Mood = MascotMood.Happy;
            Message = "Gotowe! Dźwięk jest dopasowany. Możesz stukać rytm.";
        }
        else
        {
            Mood = MascotMood.Comforting;
            Message = "Uderzenia były nierówne albo było ich za mało. Kliknij „Dopasuj dźwięk” jeszcze raz.";
        }
    }
}
