using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace KsztalcenieSluchu.Views;

/// <summary>Ekran na wierzchu całego programu.</summary>
public abstract class DialogView : UserControl
{
    /// <summary>Podłącza fokus: bez tego klawisze trafiałyby do ćwiczenia pod spodem.</summary>
    protected void Attach(Visual overlay, InputElement card, ScrollViewer scroll) => overlay.PropertyChanged += (_, change) =>
    {
        if (change.Property != IsVisibleProperty)
        {
            return;
        }

        if (overlay.IsVisible)
        {
            scroll.Offset = default;
            card.Focus();
        }
        else
        {
            this.FindAncestorOfType<MainView>()?.Focus();
        }
    };

    protected abstract void Close();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }
}
