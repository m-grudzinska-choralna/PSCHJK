using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Znaki przykluczowe jednej tonacji.</summary>
public sealed record KeySignature(string Name, IReadOnlyList<SheetRow> Rows);

/// <summary>Koło kwintowe obok kart. Po odpowiedzi każdą tonację można kliknąć: widać jej znaki i pokrewieństwo i słychać gamę.</summary>
public partial class DictationViewModel
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCircleShown), nameof(Signatures), nameof(IsSolutionBelow))]
    private CircleDiagram? _circle;

    // Kliknięta tonacja; null, gdy widać rozwiązanie pytania
    private Tonality? _clickedKey;

    public bool IsCircleShown => Circle is not null;

    /// <summary>Znaki tonacji z rozwiązania albo klikniętej, w obu kluczach.</summary>
    public IReadOnlyList<KeySignature> Signatures => IsCircleShown && SolutionRows is { } rows
        ? rows.OfType<SheetStaffRow>().Select(row => new KeySignature(row.Tonality.Name, new SheetRow[] { row })).ToList()
        : Array.Empty<KeySignature>();

    public bool IsCircleHintShown => CanSelectKey;

    partial void OnCircleChanged(CircleDiagram? value) => NotifyCircle();

    partial void OnIsFinishedChanged(bool value)
    {
        _clickedKey = null;
        NotifyCircle();
    }

    private void NotifyCircle()
    {
        SelectKeyCommand.NotifyCanExecuteChanged();
        OnPropertyChanged(nameof(IsCircleHintShown));
    }

    // Przed odpowiedzią koło nie może podpowiadać
    private bool CanSelectKey => IsFinished && !IsExamRunning && _question?.SolvedCircle is not null;

    [RelayCommand(CanExecute = nameof(CanSelectKey))]
    private void SelectKey(CirclePlace? place)
    {
        if (!CanSelectKey || place is null || _question?.SolvedCircle is not { } solved || solved.GetKeys(place) is not { Count: > 0 } keys)
        {
            return;
        }

        // Na dole koła są po dwie tonacje w jednym miejscu, więc następne kliknięcie pokazuje drugą
        var next = _clickedKey is { } clicked && keys.Contains(clicked) ? (keys.ToList().IndexOf(clicked) + 1) % keys.Count : 0;
        var key = _clickedKey = keys[next];
        Circle = solved with { Marks = solved.Marks.Append(new CircleMark(place, CircleDiagram.AskedColor)).ToList() };
        SolutionRows = CircleExercise.CreateSignature(key);
        Comment = CircleExercise.Describe(key);
        if (IsSoundEnabled)
        {
            _ = PlayForRecognition(CircleExercise.CreateScale(key));
        }
    }
}
