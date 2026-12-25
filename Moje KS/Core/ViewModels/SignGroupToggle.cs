using System;
using CommunityToolkit.Mvvm.ComponentModel;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Rodzaj znaków do zaznaczenia w opcjach rozpoznawania symboli.</summary>
public partial class SignGroupToggle : ObservableObject
{
    private readonly Action _changed;

    public SignGroupToggle(SignGroup group, Action changed)
    {
        Group = group;
        _changed = changed;
    }

    public SignGroup Group { get; }

    [ObservableProperty]
    private bool _isSelected;

    partial void OnIsSelectedChanged(bool value) => _changed();
}
