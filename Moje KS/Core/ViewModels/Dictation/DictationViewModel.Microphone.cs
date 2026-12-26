using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>„Zaśpiewaj z nut” z mikrofonem: program słucha śpiewu i pokazuje przy nutach, co było za nisko, a co za wysoko.</summary>
public partial class DictationViewModel
{
    // Zostaje na ekranie razem ze wzorem, aż do następnego śpiewu
    private SungCheck? _sungCheck;

    /// <summary>Program odlicza i słucha śpiewu.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MicrophoneText), nameof(IsIdle), nameof(CanUseMicrophone))]
    private bool _isHearing;

    /// <summary>Mikrofon jest tylko pomocą, więc bez niego ćwiczenie działa tak samo.</summary>
    public bool CanUseMicrophone => IsHearing || (_singing is not null && _singingStep == SingingStep.Singing && VoiceRecorder.IsAvailable);

    public string MicrophoneText => IsHearing ? "Przerwij" : "Śpiewam do mikrofonu";

    /// <summary>Zaczyna słuchanie albo je przerywa.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task SingToMicrophone()
    {
        if (_singing is not { } task || !CanUseMicrophone)
        {
            return;
        }

        var isInterrupted = IsHearing;
        StopPlayback();
        if (isInterrupted)
        {
            ShowSinging(SingingStep.Singing);
            return;
        }

        // Po ostatniej nucie zostaje chwila na spóźniony śpiew
        const double tail = 0.7;
        var tempo = Tempo;
        ShowSinging(SingingStep.Singing);
        Message = "Pozwól na mikrofon, a po dwóch taktach stukania śpiewaj!";
        Comment = "Najlepiej w słuchawkach. Program słucha tylko teraz i niczego nie zapisuje.";
        var playback = new CancellationTokenSource();
        _playback = playback;
        IsHearing = true;
        var score = task.CreateCountIn(tempo);
        LastScore = score;
        try
        {
            var heard = await VoiceRecorder.RecordAsync(score, DictationPlayback.GetSeconds(task.Sung, tempo) + tail, playback.Token);
            IsHearing = false;
            ShowSungCheck(task, SungCheck.Create(task.CreateNotes(tempo), heard));
        }
        catch (OperationCanceledException)
        {
            // Uczeń przerwał albo wybrał co innego
        }
        catch (VoiceRecorderException exception) when (_playback == playback)
        {
            IsHearing = false;
            Message = exception.Failure switch
            {
                VoiceFailure.Refused => "Przeglądarka nie ma zgody na mikrofon. Kliknij ikonę obok adresu strony i na niego pozwól.",
                VoiceFailure.Missing => "Nie widać mikrofonu. Podłącz go albo śpiewaj z odliczaniem, bez mikrofonu.",
                _ => "Nie udało się włączyć mikrofonu. Kliknij jeszcze raz."
            };
            Comment = string.Empty;
        }
        catch (VoiceRecorderException)
        {
            // Uczeń już na to nie czeka
        }
        finally
        {
            if (_playback == playback)
            {
                _playback = null;
                IsHearing = false;
            }

            playback.Dispose();
        }
    }

    private void ShowSungCheck(SingingTask task, SungCheck check)
    {
        if (check.IsSilent)
        {
            Mood = MascotMood.Comforting;
            Message = "Nie słychać śpiewu. Zaśpiewaj głośniej albo bliżej mikrofonu.";
            Comment = string.Empty;
            return;
        }

        ShowSinging(SingingStep.Comparing, check);
        const double almost = 0.8;
        var count = $"Czyste dźwięki: {check.Good} z {check.Marks.Count}.";

        // Mikrofon tylko pomaga: może się pomylić, więc ocenia nadal uczeń
        (Mood, Message) = check.IsPerfect ? (MascotMood.Happy, "Brawo! Każdy dźwięk jest czysty. A jak Ty oceniasz swój śpiew?")
            : check.Shift != 0 ? (MascotMood.Asking, "Zaczyna się od innego dźwięku. Posłuchaj wzoru i porównaj. Jak poszło?")
            : check.Good >= almost * check.Marks.Count ? (MascotMood.Happy, $"Bardzo dobrze! {count} Posłuchaj wzoru. Jak poszło?")
            : (MascotMood.Asking, $"{count} Posłuchaj wzoru i porównaj. Jak poszło?");
        Comment = Describe(task, check);
    }

    /// <summary>Rada do całej melodii i to, co znaczą znaki pod nutami.</summary>
    private static string Describe(SingingTask task, SungCheck check)
    {
        var advice = check.Shift == 0 ? string.Empty
            : task.IsWrittenKey(check.Shift) ? $"To była tonacja z nut, a melodia ma być w {task.Sung.Tonality}."
            : $"Cała melodia jest za {(check.Shift < 0 ? "nisko" : "wysoko")}. Przed śpiewem kliknij „Pierwszy dźwięk”.";
        var legend = new[] { (SungMark.Low, "↑\u00A0śpiewaj\u00A0wyżej"), (SungMark.High, "↓\u00A0śpiewaj\u00A0niżej"), (SungMark.Missed, "×\u00A0nie\u00A0słychać") }
            .Where(item => check.Marks.Contains(item.Item1)).Select(item => item.Item2).ToList();
        return string.Join(" ", new[] { advice, legend.Count > 0 ? $"{string.Join(", ", legend)}." : string.Empty }.Where(text => text.Length > 0));
    }
}
