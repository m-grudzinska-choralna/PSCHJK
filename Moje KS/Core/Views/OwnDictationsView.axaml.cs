using KsztalcenieSluchu.ViewModels;

namespace KsztalcenieSluchu.Views;

/// <summary>Ekran nauczyciela „Własne dyktanda”.</summary>
public partial class OwnDictationsView : DialogView
{
    public OwnDictationsView()
    {
        InitializeComponent();
        Attach(Overlay, Card, Scroll);
    }

    protected override void Close() => (DataContext as OwnDictationsViewModel)?.Close();
}
