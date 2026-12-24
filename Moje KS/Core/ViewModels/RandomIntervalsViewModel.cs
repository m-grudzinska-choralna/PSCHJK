using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>„Losowe interwały”: opcje i domyślne wartości jak w KS2 Parametry.LosoweInterwaly.</summary>
public partial class RandomIntervalsViewModel : ViewModelBase
{
    private readonly RandomIntervalsGenerator _generator = new();
    private NoteRangeSettings? _settings;

    public RandomIntervalsViewModel()
    {
        Intervals = MusicInterval.All.Select(interval => new IntervalCountOption(interval, OnCountChanged)).ToList();
    }

    public IReadOnlyList<IntervalCountOption> Intervals { get; }

    public IReadOnlyList<Tonality> Tonalities => Tonality.All;

    [ObservableProperty]
    private Tonality _selectedTonality = Tonality.CMajor;

    /// <summary>Obie nuty interwału jedna nad drugą zamiast jednej za drugą.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowFirstNotesText), nameof(ShowSecondNotesText))]
    private bool _isHarmonic;

    public string ShowFirstNotesText => IsHarmonic ? "Pokaż dolną nutę" : "Pokaż I nutę";

    public string ShowSecondNotesText => IsHarmonic ? "Pokaż górną nutę" : "Pokaż II nutę";

    [ObservableProperty]
    private bool _showFirstNotes = true;

    [ObservableProperty]
    private bool _showSecondNotes = true;

    [ObservableProperty]
    private bool _showCaptions = true;

    [ObservableProperty]
    private bool _skipIdenticalSigns;

    [ObservableProperty]
    private IReadOnlyList<SheetRow>? _rows;

    public void Reset(NoteRangeSettings settings)
    {
        _settings = settings;
        _generator.Reset(settings, SelectedTonality, SkipIdenticalSigns);
        foreach (var option in Intervals)
        {
            option.Available = _generator.CountAvailable(option.Interval);
        }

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

    // Jak w KS2 zmiana tonacji i pomijania znaków zaczyna od nowa, a zmiana liczby interwałów dodaje ekran
    partial void OnSelectedTonalityChanged(Tonality value) => Restart();

    partial void OnSkipIdenticalSignsChanged(bool value) => Restart();

    // Ten sam ekran w drugim zapisie, bez losowania od nowa
    partial void OnIsHarmonicChanged(bool value) => ShowCurrent();

    partial void OnShowFirstNotesChanged(bool value) => ShowCurrent();

    partial void OnShowSecondNotesChanged(bool value) => ShowCurrent();

    private void OnCountChanged(IntervalCountOption option)
    {
        _generator.Counts[option.Interval] = option.Count;
        _generator.AddNew();
        ShowCurrent();
    }

    private void Restart()
    {
        if (_settings is not null)
        {
            Reset(_settings);
        }
    }

    private void ShowCurrent() => Rows = _generator.Current is { } screen
        ? new[]
        {
            new SheetBarsRow(
                screen.Tonality,
                SheetBuilder.CreateBars(
                    screen.Bass,
                    IsHarmonic
                        ? SheetBuilder.CreateHarmonicIntervals(screen.Notes, ShowFirstNotes, ShowSecondNotes)
                        : SheetBuilder.CreateIntervals(screen.Notes, ShowFirstNotes, ShowSecondNotes),
                    barLength: 2))
        }
        : null;
}
