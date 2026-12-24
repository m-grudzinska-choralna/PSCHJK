using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace KsztalcenieSluchu.Views;

/// <summary>Dyktanda słuchowe: wybór rodzaju oraz ekran słuchania i zapisu.</summary>
public partial class DictationView : UserControl
{
    public DictationView()
    {
        InitializeComponent();
        Exercise.PropertyChanged += OnExercisePropertyChanged;
    }

    // Avalonia nie przelicza rozmiaru kontrolki, która zmieniła się tuż przed ukryciem panelu
    private void OnExercisePropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == IsVisibleProperty && Exercise.IsVisible)
        {
            foreach (var control in Exercise.GetVisualDescendants().OfType<Layoutable>())
            {
                control.InvalidateMeasure();
            }
        }
    }
}
