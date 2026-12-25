using CommunityToolkit.Mvvm.ComponentModel;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>„Dokończ melodię”: poprzednik widać i słychać, a następnik uczeń układa sam. Na końcu porównuje go z przykładowym.</summary>
public partial class DictationViewModel
{
    /// <summary>Poprzednik i następnik mają tyle samo taktów, więc lista podaje długość całej melodii.</summary>
    public bool IsConsequent => Kind.Kind == DictationKind.FinishMelody;

    /// <summary>Podaje pierwszy takt następnika, taki sam jak w poprzedniku.</summary>
    [ObservableProperty]
    private bool _giveStart;

    partial void OnGiveStartChanged(bool value) => StartNew();

    /// <summary>Dobrych następników jest wiele, więc to tylko przykład.</summary>
    public string SolutionTitle => IsConsequent ? "Przykładowe zakończenie" : "Rozwiązanie";

    public string SolutionButtonText => IsConsequent ? "Pokaż przykład" : "Pokaż rozwiązanie";

    // Zanim uczeń skończy, słychać tylko poprzednik, bo reszta zdradzałaby przykład
    private int GetPlayedBars(Dictation dictation) => IsConsequent && !IsFinished ? dictation.ConsequentStart : dictation.Bars.Count;

    private static string DescribeConsequent(Dictation dictation) =>
        $"Dopisz następnik: takty {dictation.ConsequentStart + 1}–{dictation.Bars.Count}. Skończ na tonice i użyj co najmniej 3 różnych dźwięków.";

    private void CheckConsequent()
    {
        var (dictation, answer) = (_dictation!, _answer!);
        answer.Select(null);
        answer.Check();
        RecordFirst(answer.CreateResult);
        _isMarked = true;
        if (answer.IsCorrect)
        {
            IsFinished = true;
            SolutionRows = CreateSolution(dictation);
            ShowAnswer();
            Praise($"Brawo, melodia jest gotowa! {ConsequentCheck.Advise(dictation, answer.Notes)}", _checks == 1 ? StarsForFirstTry : 1);
            return;
        }

        ShowAnswer();
        Comfort(answer.CheckConsequent()!.Explain(dictation));
    }
}
