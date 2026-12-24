using Avalonia.Input;
using KsztalcenieSluchu.ViewModels;

namespace KsztalcenieSluchu.Views;

/// <summary>Układanie własnego zakresu materiału, na wierzchu całego programu.</summary>
public partial class StudyLevelView : DialogView
{
    public StudyLevelView()
    {
        InitializeComponent();

        // Pole z nazwą nie dostaje fokusu od razu, bo na tablecie otwarłoby klawiaturę ekranową
        Attach(Overlay, Card, Scroll);
    }

    protected override void Close() => (DataContext as StudyViewModel)?.CancelEditing();

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!e.Handled && e.Key == Key.Enter && NameBox.IsFocused && DataContext is StudyViewModel study)
        {
            study.SaveLevelCommand.Execute(null);
            e.Handled = true;
        }
    }
}
