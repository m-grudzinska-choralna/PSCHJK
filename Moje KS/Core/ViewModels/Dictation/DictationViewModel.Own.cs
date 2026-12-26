using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Dyktanda nauczyciela, wczytane z MuseScore, w tych samych ćwiczeniach co losowane.</summary>
public partial class DictationViewModel
{
    private const string OwnLink = "Kopiuj link dla uczniów";

    /// <summary>Losowanie i wczytane dyktanda, które pasują do ćwiczenia.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOwnListVisible))]
    private IReadOnlyList<DictationOption<OwnDictation>> _ownDictations = Array.Empty<DictationOption<OwnDictation>>();

    [ObservableProperty]
    private DictationOption<OwnDictation>? _selectedOwn;

    /// <summary>Wybrane dyktando nauczyciela; null, gdy program układa swoje.</summary>
    private OwnDictation? Own => IsExam ? null : SelectedOwn?.Value;

    public bool IsOwn => Own is not null;

    /// <summary>Uczniowie, którzy nie mają dyktand nauczyciela, nie widzą nawet listy.</summary>
    public bool IsOwnListVisible => OwnDictations.Count > 1;

    [ObservableProperty]
    private string _ownLinkText = OwnLink;

    /// <summary>Linki z tego komputera nie otworzą się na innym.</summary>
    [ObservableProperty]
    private bool _isOwnLinkLocal;

    /// <summary>Otwiera ćwiczenie z dyktandem nauczyciela.</summary>
    public void Practise(OwnDictationTask task)
    {
        ShowSection(ExerciseSection.Dictations);
        var info = DictationKindInfo.All.First(item => item.Kind == task.Kind);
        _isLoading = true;
        if (info.IsMelodyOrRhythm)
        {
            IsRhythmOnly = task.IsRhythmOnly;
        }

        _isLoading = false;
        Open(info, task.Dictation);
    }

    /// <summary>Lista zależy od ćwiczenia i od tego, czy zapisuje się sam rytm.</summary>
    /// <param name="chosen">Dyktando, które ma zostać wybrane, jeśli pasuje.</param>
    private void PrepareOwn(OwnDictation? chosen)
    {
        SelectedOwn = null;
        OwnDictations = (OwnDictationTask.IsFor(Kind.Kind) ? _own.Items : Array.Empty<OwnDictation>())
            .Where(dictation => OwnDictationTask.CanBe(dictation, Kind.Kind, IsCurrentRhythmOnly))
            .Select(dictation => new DictationOption<OwnDictation>(dictation.Title, dictation))
            .Prepend(new DictationOption<OwnDictation>("losowe", null))
            .ToList();
        SelectedOwn = OwnDictations.FirstOrDefault(option => option.Value is not null && option.Value == chosen) ?? OwnDictations[0];
    }

    partial void OnSelectedOwnChanged(DictationOption<OwnDictation>? value)
    {
        OwnLinkText = OwnLink;
        IsOwnLinkLocal = false;
        if (value?.Value?.Tempo is { } tempo)
        {
            Tempo = tempo;
        }

        NotifyVisibility();
        RestartIfChosen(value);
    }

    // Po zmianie na ekranie nauczyciela, np. gdy usunie dyktando
    private void OnOwnChanged()
    {
        var hadOwn = IsOwn;
        var loading = _isLoading;
        _isLoading = true;
        PrepareOwn(SelectedOwn?.Value);
        _isLoading = loading;
        if (hadOwn && !IsOwn)
        {
            StartNew();
        }
    }

    /// <summary>„Następne” przechodzi do kolejnego dyktanda nauczyciela, a po ostatnim wraca do pierwszego.</summary>
    /// <returns>False, gdy nie ma innego.</returns>
    private bool MoveToNextOwn()
    {
        var own = OwnDictations.Where(option => option.Value is not null).ToList();
        if (!IsOwn || own.Count < 2)
        {
            return false;
        }

        SelectedOwn = own[(own.IndexOf(SelectedOwn!) + 1) % own.Count];
        return true;
    }

    /// <summary>Uczeń otworzy z linku to samo ćwiczenie z tym samym dyktandem.</summary>
    [RelayCommand]
    private async Task CopyOwnLink()
    {
        if (Own is { } own)
        {
            OwnLinkText = await TextCopier.Copy(OwnDictationLink.Create(own, Kind.Kind, IsCurrentRhythmOnly)) ? "Skopiowany!" : "Nie da się skopiować";
            IsOwnLinkLocal = WorksheetLink.IsLocal;
        }
    }
}
