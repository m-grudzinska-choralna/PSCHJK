using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Markup.Xaml;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;

namespace KsztalcenieSluchu;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            if (Parametry.Ograniczenie.CzyProgramWygasl())
            {
                desktop.Shutdown();
                return;
            }

            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(),
            };
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleView)
        {
            // Wersja przeglądarkowa (Avalonia Browser).
            if (Parametry.Ograniczenie.CzyProgramWygasl())
            {
                singleView.MainView = new TextBlock
                {
                    Text = "Termin ważności programu upłynął.",
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                    FontSize = 20,
                };
            }
            else
            {
                singleView.MainView = new MainView
                {
                    DataContext = new MainViewModel(),
                };
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}