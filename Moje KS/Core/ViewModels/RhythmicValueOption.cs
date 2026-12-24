using System;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Przycisk wartości rytmicznej, którą dostaną następne nuty w edytorze.</summary>
public partial class RhythmicValueOption : ObservableObject
{
    private readonly string _name;
    private readonly Action<RhythmicValueOption> _select;

    public RhythmicValueOption(RhythmicValue value, string name, int key, Action<RhythmicValueOption> select)
    {
        Value = value;
        Key = key;
        _name = name;
        _select = select;
    }

    public RhythmicValue Value { get; }

    /// <summary>Cyfra, która wybiera tę wartość na klawiaturze.</summary>
    public int Key { get; }

    public string Label => Value.ReciprocalLength > 1 ? $"1/{Value.ReciprocalLength}" : "1";

    public string Tip => $"{_name} (klawisz {Key}; Shift+{Key} zmienia ostatnią nutę; zaznaczoną zmienia sam klawisz)";

    [ObservableProperty]
    private bool _isSelected;

    [RelayCommand]
    private void Select() => _select(this);
}
