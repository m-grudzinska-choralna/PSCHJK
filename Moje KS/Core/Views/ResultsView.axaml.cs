using KsztalcenieSluchu.ViewModels;

namespace KsztalcenieSluchu.Views;

/// <summary>Ekran „Co już umiem”.</summary>
public partial class ResultsView : DialogView
{
    public ResultsView()
    {
        InitializeComponent();
        Attach(Overlay, Card, Scroll);
    }

    protected override void Close() => (DataContext as ResultsViewModel)?.Close();
}
