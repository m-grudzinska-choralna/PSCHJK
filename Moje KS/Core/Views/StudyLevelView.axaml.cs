using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using KsztalcenieSluchu.ViewModels;

namespace KsztalcenieSluchu.Views;

/// <summary>Układanie własnego zakresu materiału, na wierzchu całego programu.</summary>
public partial class StudyLevelView : UserControl
{
    public StudyLevelView()
    {
        InitializeComponent();
        Overlay.PropertyChanged += (_, change) =>
        {
            if (change.Property == IsVisibleProperty)
            {
                OnVisibilityChanged();
            }
        };
    }

    // Bez tego klawisze trafiałyby do ćwiczenia pod spodem. Pole z nazwą nie dostaje fokusu od razu, bo na tablecie otwarłoby klawiaturę ekranową
    private void OnVisibilityChanged()
    {
        if (Overlay.IsVisible)
        {
            Scroll.Offset = default;
            Card.Focus();
        }
        else
        {
            this.FindAncestorOfType<MainView>()?.Focus();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || DataContext is not StudyViewModel { IsEditing: true } study)
        {
            return;
        }

        if (e.Key == Key.Escape)
        {
            study.CancelEditing();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && NameBox.IsFocused)
        {
            study.SaveLevelCommand.Execute(null);
            e.Handled = true;
        }
    }
}
