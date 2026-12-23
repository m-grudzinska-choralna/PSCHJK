using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

public sealed record BarLengthOption(int Value)
{
    public override string ToString() => $"{Value}/1";
}

public sealed record KeyLabelsOption(KeyLabels Value, string Name)
{
    public override string ToString() => Name;
}

/// <summary>Edytor nut i edytor interwałów: opcje i domyślne wartości jak w KS2 Parametry.Edytor.</summary>
public partial class NoteEditorViewModel : ViewModelBase
{
    private NoteEditor? _editor;
    private bool _isLoading;

    public IReadOnlyList<Tonality> Tonalities => Tonality.All;

    public IReadOnlyList<BarLengthOption> BarLengths { get; } =
        Enumerable.Range(1, 5).Select(value => new BarLengthOption(value)).ToList();

    public IReadOnlyList<KeyLabelsOption> KeyLabelOptions { get; } = new KeyLabelsOption[]
    {
        new(KeyLabels.None, "brak"),
        new(KeyLabels.Sharps, "krzyżykowe"),
        new(KeyLabels.Flats, "bemolowe"),
        new(KeyLabels.SharpsAndFlats, "krzyżykowe i bemolowe")
    };

    public NoteEditorViewModel()
    {
        _selectedBarLength = BarLengths[0];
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
    private BarLengthOption _selectedBarLength;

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
        IsIntervalMode = intervals;
        _editor = new NoteEditor(new NoteEditorSettings { BarLength = intervals ? 2 : 1 }.WithRange(range));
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

    partial void OnSelectedTonalityChanged(Tonality value) => SaveSettings();

    partial void OnSelectedBarLengthChanged(BarLengthOption value) => SaveSettings();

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
            BarLength = SelectedBarLength.Value,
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
            SelectedBarLength = BarLengths[settings.BarLength - 1];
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
    }
}
