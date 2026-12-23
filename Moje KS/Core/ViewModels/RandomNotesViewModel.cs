using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>„Losowe nuty”: opcje i domyślne wartości jak w KS2 Parametry.LosoweNuty.</summary>
public partial class RandomNotesViewModel : ViewModelBase
{
    private readonly RandomNotesGenerator _generator = new();

    public IReadOnlyList<Tonality> Tonalities => Tonality.All;

    public IReadOnlyList<int> NoteCounts { get; } = Enumerable.Range(0, RandomNotesGenerator.MaxNoteCount + 1).ToList();

    [ObservableProperty]
    private Tonality _selectedTonality = Tonality.CMajor;

    [ObservableProperty]
    private int _trebleCount = 3;

    [ObservableProperty]
    private int _bassCount = 3;

    [ObservableProperty]
    private bool _showNotes = true;

    [ObservableProperty]
    private bool _showNames = true;

    [ObservableProperty]
    private IReadOnlyList<SheetRow>? _rows;

    public void Reset(NoteRangeSettings settings)
    {
        _generator.Reset(settings);
        ShowCurrent();
    }

    public void Move(bool previous)
    {
        if (previous)
        {
            _generator.Previous();
        }
        else
        {
            _generator.Next();
        }

        ShowCurrent();
    }

    partial void OnSelectedTonalityChanged(Tonality value)
    {
        _generator.Tonality = value;
        AddNew();
    }

    partial void OnTrebleCountChanged(int value)
    {
        _generator.TrebleCount = value;
        AddNew();
    }

    partial void OnBassCountChanged(int value)
    {
        _generator.BassCount = value;
        AddNew();
    }

    private void AddNew()
    {
        _generator.AddNew();
        ShowCurrent();
    }

    private void ShowCurrent() => Rows = _generator.Current is { } row ? new[] { row } : null;
}
