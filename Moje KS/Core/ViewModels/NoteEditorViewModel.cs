using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

public sealed record KeyLabelsOption(KeyLabels Value, string Name)
{
    public override string ToString() => Name;
}

/// <summary>Edytor nut i edytor interwałów: opcje i domyślne wartości jak w KS2 Parametry.Edytor.</summary>
public partial class NoteEditorViewModel : ViewModelBase
{
    private static readonly string[] RhythmicValueNames =
        { "Cała nuta", "Półnuta", "Ćwierćnuta", "Ósemka", "Szesnastka", "Trzydziestodwójka", "Sześćdziesięcioczwórka" };

    private NoteEditor? _editor;
    private bool _isLoading;
    private CancellationTokenSource? _playback;

    public IReadOnlyList<Tonality> Tonalities => Tonality.All;

    public IReadOnlyList<Metre> Metres => Metre.All;

    public IReadOnlyList<RhythmicValueOption> RhythmicValues { get; }

    public IReadOnlyList<KeyLabelsOption> KeyLabelOptions { get; } = new KeyLabelsOption[]
    {
        new(KeyLabels.None, "brak"),
        new(KeyLabels.Sharps, "krzyżykowe"),
        new(KeyLabels.Flats, "bemolowe"),
        new(KeyLabels.SharpsAndFlats, "krzyżykowe i bemolowe")
    };

    public NoteEditorViewModel()
    {
        // Klawisze jak w MuseScore: 1 to sześćdziesięcioczwórka, 7 to cała nuta
        RhythmicValues = RhythmicValue.All
            .Zip(RhythmicValueNames, (value, name) => (Value: value, Name: name))
            .Select((item, index) => new RhythmicValueOption(item.Value, item.Name, RhythmicValueNames.Length - index, SelectRhythmicValue))
            .ToList();
        _selectedRhythmicValue = RhythmicValues[0];
        _selectedRhythmicValue.IsSelected = true;
        _selectedKeyLabels = KeyLabelOptions[0];
    }

    /// <summary>Podpisy z interwałami między nutami pary zamiast nazw nut.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNoteMode))]
    private bool _isIntervalMode;

    public bool IsNoteMode => !IsIntervalMode;

    [ObservableProperty]
    private Tonality _selectedTonality = Tonality.CMajor;

    [ObservableProperty]
    private Metre _selectedMetre = Metre.Default;

    /// <summary>Wartość następnych nut.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ToggleNextDotCommand))]
    private RhythmicValueOption _selectedRhythmicValue;

    [ObservableProperty]
    private bool _isDotted;

    /// <summary>Nuty połączone belkami w grupy rytmiczne według metrum.</summary>
    [ObservableProperty]
    private bool _groupNotes = true;

    /// <summary>Tempo odtwarzania: liczba ćwierćnut na minutę.</summary>
    [ObservableProperty]
    private double _tempo = new NoteEditorSettings().Tempo;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlayButtonText))]
    [NotifyCanExecuteChangedFor(nameof(TogglePlaybackCommand))]
    private bool _isPlaying;

    public string PlayButtonText => IsPlaying ? "■  Zatrzymaj" : "▶  Odtwórz melodię";

    [ObservableProperty]
    private bool _showNotes = true;

    [ObservableProperty]
    private bool _showFirstNotes = true;

    [ObservableProperty]
    private bool _showSecondNotes = true;

    [ObservableProperty]
    private bool _showCaptions = true;

    [ObservableProperty]
    private bool _showStaff = true;

    [ObservableProperty]
    private bool _showKeyboard = true;

    [ObservableProperty]
    private KeyLabelsOption _selectedKeyLabels;

    [ObservableProperty]
    private IReadOnlyList<SheetRow>? _rows;

    [ObservableProperty]
    private IReadOnlyList<MusicNote>? _keyboardNotes;

    [ObservableProperty]
    private int _keyboardFrom;

    [ObservableProperty]
    private int _keyboardTo;

    public NoteEditorSettings? Settings => _editor?.Settings;

    /// <summary>Zaczyna od pustego arkusza z domyślnymi ustawieniami.</summary>
    public void Reset(NoteRangeSettings range, bool intervals)
    {
        StopPlayback();
        IsIntervalMode = intervals;
        _editor = new NoteEditor(new NoteEditorSettings().WithRange(range));
        LoadScreen();
    }

    public void SetRange(NoteRangeSettings range)
    {
        if (_editor is not null)
        {
            _editor.Settings = _editor.Settings.WithRange(range);
            ShowCurrent();
        }
    }

    public void Move(bool previous)
    {
        StopPlayback();
        if (previous)
        {
            _editor?.Previous();
        }
        else
        {
            _editor?.Next();
        }

        LoadScreen();
    }

    /// <summary>Odtwarza melodię z bieżącego ekranu od początku albo przerywa trwające odtwarzanie.</summary>
    [RelayCommand(CanExecute = nameof(CanTogglePlayback), AllowConcurrentExecutions = true)]
    private async Task TogglePlayback()
    {
        if (IsPlaying)
        {
            StopPlayback();
            return;
        }

        if (_editor is not { Notes.Count: > 0 })
        {
            return;
        }

        var playback = new CancellationTokenSource();
        _playback = playback;
        IsPlaying = true;
        try
        {
            await NoteSound.PlayMelodyAsync(_editor.Notes.ToList(), Tempo, playback.Token);
        }
        catch (OperationCanceledException)
        {
            // Przerwane przez StopPlayback
        }
        finally
        {
            // Po przerwaniu mogło się już zacząć następne odtwarzanie
            if (_playback == playback)
            {
                _playback = null;
                IsPlaying = false;
            }

            playback.Dispose();
        }
    }

    private bool CanTogglePlayback() => IsPlaying || _editor is { Notes.Count: > 0 };

    public void StopPlayback()
    {
        var playback = _playback;
        _playback = null;
        IsPlaying = false;
        playback?.Cancel();
    }

    public void AddNote(char letter)
    {
        _editor?.Add(letter);
        ShowCurrent();
    }

    public void MoveLastNote(int step, bool changeSign)
    {
        if (changeSign)
        {
            _editor?.MoveSign(step);
        }
        else
        {
            _editor?.MoveStep(step);
        }

        ShowCurrent();
    }

    public void RemoveLastNote()
    {
        _editor?.RemoveLast();
        ShowCurrent();
    }

    /// <summary>Wybiera wartość następnych nut albo zmienia wartość ostatniej, w obu przypadkach bez kropki.</summary>
    /// <param name="key">Cyfra na klawiaturze, od 1 do 7.</param>
    public void SetRhythmicValue(int key, bool changeLast)
    {
        var option = RhythmicValues.First(item => item.Key == key);
        if (changeLast)
        {
            _editor?.ChangeRhythm(option.Value.Name);
            ShowCurrent();
        }
        else
        {
            SelectRhythmicValue(option);
        }
    }

    /// <summary>Dodaje albo usuwa kropkę przy następnych nutach albo przy ostatniej.</summary>
    public void ToggleDot(bool changeLast)
    {
        if (changeLast)
        {
            _editor?.ToggleDot();
            ShowCurrent();
        }
        else if (CanToggleNextDot())
        {
            ToggleNextDot();
        }
    }

    [RelayCommand(CanExecute = nameof(CanToggleNextDot))]
    private void ToggleNextDot() => IsDotted = !IsDotted;

    private bool CanToggleNextDot() => SelectedRhythmicValue.Value.CanBeDotted;

    private void SelectRhythmicValue(RhythmicValueOption option)
    {
        IsDotted = false;
        SelectedRhythmicValue = option;
    }

    partial void OnSelectedTonalityChanged(Tonality value) => SaveSettings();

    partial void OnSelectedMetreChanged(Metre value) => SaveSettings();

    partial void OnSelectedRhythmicValueChanged(RhythmicValueOption value)
    {
        foreach (var option in RhythmicValues)
        {
            option.IsSelected = option == value;
        }

        SaveSettings();
    }

    partial void OnIsDottedChanged(bool value) => SaveSettings();

    partial void OnGroupNotesChanged(bool value) => SaveSettings();

    partial void OnTempoChanged(double value) => SaveSettings();

    partial void OnShowNotesChanged(bool value) => SaveSettings();

    partial void OnShowFirstNotesChanged(bool value) => SaveSettings();

    partial void OnShowSecondNotesChanged(bool value) => SaveSettings();

    partial void OnShowCaptionsChanged(bool value) => SaveSettings();

    partial void OnShowStaffChanged(bool value) => SaveSettings();

    partial void OnShowKeyboardChanged(bool value) => SaveSettings();

    partial void OnSelectedKeyLabelsChanged(KeyLabelsOption value) => SaveSettings();

    private void SaveSettings()
    {
        if (_isLoading || _editor is null)
        {
            return;
        }

        _editor.Settings = _editor.Settings with
        {
            Tonality = SelectedTonality,
            Metre = SelectedMetre,
            RhythmicValueName = SelectedRhythmicValue.Value.Name,
            IsDotted = IsDotted,
            GroupNotes = GroupNotes,
            Tempo = Tempo,
            ShowNotes = ShowNotes,
            ShowFirstNotes = ShowFirstNotes,
            ShowSecondNotes = ShowSecondNotes,
            ShowCaptions = ShowCaptions,
            ShowStaff = ShowStaff,
            ShowKeyboard = ShowKeyboard,
            KeyLabels = SelectedKeyLabels.Value
        };
        ShowCurrent();
    }

    // Każdy ekran ma własne ustawienia, więc po przejściu opcje pokazują jego wartości
    private void LoadScreen()
    {
        if (Settings is not { } settings)
        {
            return;
        }

        _isLoading = true;
        try
        {
            SelectedTonality = settings.Tonality;
            SelectedMetre = settings.Metre;
            SelectedRhythmicValue = RhythmicValues.First(option => option.Value.Name == settings.RhythmicValueName);
            IsDotted = settings.IsDotted;
            GroupNotes = settings.GroupNotes;
            Tempo = settings.Tempo;
            ShowNotes = settings.ShowNotes;
            ShowFirstNotes = settings.ShowFirstNotes;
            ShowSecondNotes = settings.ShowSecondNotes;
            ShowCaptions = settings.ShowCaptions;
            ShowStaff = settings.ShowStaff;
            ShowKeyboard = settings.ShowKeyboard;
            SelectedKeyLabels = KeyLabelOptions.First(option => option.Value == settings.KeyLabels);
        }
        finally
        {
            _isLoading = false;
        }

        ShowCurrent();
    }

    private void ShowCurrent()
    {
        if (_editor is null)
        {
            return;
        }

        KeyboardFrom = _editor.Settings.From;
        KeyboardTo = _editor.Settings.To;
        KeyboardNotes = _editor.Notes.ToList();
        Rows = new[] { _editor.CreateRow(IsIntervalMode) };
        TogglePlaybackCommand.NotifyCanExecuteChanged();
    }
}
