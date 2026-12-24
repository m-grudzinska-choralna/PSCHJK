using System;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Przycisk koloru nut w edytorze.</summary>
public partial class NoteColorOption : ObservableObject
{
    private readonly Action<NoteColorOption> _select;

    /// <param name="color">Null to kolor domyślny, czarny.</param>
    public NoteColorOption(string? color, string name, Action<NoteColorOption> select)
    {
        Color = color;
        Name = name;
        Brush = color is null ? Brushes.Black : new SolidColorBrush(Avalonia.Media.Color.Parse(color));
        _select = select;
    }

    public string? Color { get; }

    public string Name { get; }

    public IBrush Brush { get; }

    [ObservableProperty]
    private bool _isSelected;

    [RelayCommand]
    private void Select() => _select(this);
}
