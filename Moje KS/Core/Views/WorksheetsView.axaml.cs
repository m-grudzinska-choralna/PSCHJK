using KsztalcenieSluchu.ViewModels;

namespace KsztalcenieSluchu.Views;

/// <summary>Ekran nauczyciela „Zestawy dla uczniów”.</summary>
public partial class WorksheetsView : DialogView
{
    public WorksheetsView()
    {
        InitializeComponent();
        Attach(Overlay, Card, Scroll);

        // Otwarty zestaw i lista mają być widoczne od początku, a nie od miejsca, do którego ktoś przewinął poprzedni widok
        Opened.PropertyChanged += (_, change) =>
        {
            if (change.Property == IsVisibleProperty)
            {
                Scroll.Offset = default;
            }
        };
    }

    protected override void Close() => (DataContext as WorksheetsViewModel)?.Close();
}
