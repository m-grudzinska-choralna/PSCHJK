using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Liczba losowanych interwałów jednego rodzaju (KS2 interwaly_okreslanie_liczebnosci_panel).</summary>
public partial class IntervalCountOption : ObservableObject
{
    // Domyślna górna granica pola liczbowego w KS2
    private const int MaxCount = 100;

    private readonly Action<IntervalCountOption> _countChanged;

    public IntervalCountOption(MusicInterval interval, Action<IntervalCountOption> countChanged)
    {
        Interval = interval;
        _countChanged = countChanged;
    }

    public MusicInterval Interval { get; }
    public int Row => Interval.Degrees - 1;
    public int Column => Interval.Column - 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSelected), nameof(IsUnavailable))]
    [NotifyCanExecuteChangedFor(nameof(IncreaseCommand), nameof(DecreaseCommand))]
    private int _count;

    /// <summary>Liczba różnych par nut dostępnych przy bieżących ustawieniach.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsUnavailable))]
    private int _available;

    public bool IsSelected => Count > 0;

    /// <summary>Wybrano więcej interwałów, niż jest różnych par nut.</summary>
    public bool IsUnavailable => Count > Available;

    [RelayCommand(CanExecute = nameof(CanIncrease))]
    private void Increase() => Count++;

    [RelayCommand(CanExecute = nameof(IsSelected))]
    private void Decrease() => Count--;

    private bool CanIncrease() => Count < MaxCount;

    partial void OnCountChanged(int value) => _countChanged(this);
}
