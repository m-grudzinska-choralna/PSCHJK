using System;
using CommunityToolkit.Mvvm.ComponentModel;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Przycisk wyboru interwału (KS2 interwaly_zaznaczanie_panel).</summary>
public partial class IntervalOption : ObservableObject
{
    private readonly Action<IntervalOption> _selectionChanged;

    public IntervalOption(MusicInterval interval, Action<IntervalOption> selectionChanged)
    {
        Interval = interval;
        _selectionChanged = selectionChanged;
    }

    public MusicInterval Interval { get; }
    public int Row => Interval.Degrees - 1;
    public int Column => Interval.Column - 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible), nameof(IsUnavailable))]
    private bool _isSelected;

    /// <summary>Interwał przewiduje klasa, więc jest zaznaczony od początku.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible), nameof(IsUnavailable))]
    private bool _isKnown;

    /// <summary>Liczba par nut dostępnych przy bieżących ustawieniach.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible), nameof(IsUnavailable))]
    private int _count;

    public bool IsVisible => Count > 0 || IsUnavailable;

    /// <summary>Użytkownik sam wybrał interwał, którego w tych nutach nie ma.</summary>
    public bool IsUnavailable => Count == 0 && IsSelected && !IsKnown;

    partial void OnIsSelectedChanged(bool value) => _selectionChanged(this);
}
