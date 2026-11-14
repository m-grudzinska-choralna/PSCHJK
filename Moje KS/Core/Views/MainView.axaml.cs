using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using KsztalcenieSluchu.ViewModels;

namespace KsztalcenieSluchu.Views;

/// <summary>
/// Wspólny widok aplikacji (desktop + przeglądarka). Nie zawiera niczego zależnego od okna systemowego.
/// </summary>
public partial class MainView : UserControl
{
    private bool _noticeShown;

    public MainView()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, OnKeyUp, RoutingStrategies.Tunnel);
        Loaded += OnLoaded;
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        Focus();

        if (_noticeShown)
        {
            return;
        }

        _noticeShown = true;
        ShowNotice();
    }

    private void ShowNotice()
    {
        var okButton = new Button
        {
            Content = "OK",
            HorizontalAlignment = HorizontalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            MinWidth = 110,
            Padding = new Thickness(16, 8),
            CornerRadius = new CornerRadius(20),
            Background = new SolidColorBrush(Color.Parse("#C62828")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.SemiBold
        };

        var header = new Border
        {
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#B71C1C"), 0),
                    new GradientStop(Color.Parse("#E53935"), 1)
                }
            },
            Padding = new Thickness(24, 4),
            Child = new TextBlock
            {
                Text = "⚠  Uwaga!",
                TextAlignment = TextAlignment.Center,
                HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = Brushes.White,
                FontFamily = new FontFamily("Arial"),
                FontSize = 16,
                FontWeight = FontWeight.Bold
            }
        };

        var body = new StackPanel
        {
            Margin = new Thickness(28, 22, 28, 24),
            Spacing = 14,
            Children =
            {
                new TextBlock
                {
                    Text = "Niniejszy program powstał na WYŁĄCZNY użytek\nMarty Grudzińskiej i osób przez nią upoważnionych.",
                    TextAlignment = TextAlignment.Center,
                    Foreground = new SolidColorBrush(Color.Parse("#8E1B1B")),
                    FontFamily = new FontFamily("Arial"),
                    FontSize = 18,
                    FontWeight = FontWeight.SemiBold,
                    TextWrapping = TextWrapping.Wrap
                },
                new TextBlock
                {
                    Text = "Poznańska Szkoła Chóralna Jerzego Kurczewskiego, 2026",
                    TextAlignment = TextAlignment.Center,
                    Foreground = new SolidColorBrush(Color.Parse("#D84343")),
                    FontFamily = new FontFamily("Arial"),
                    FontSize = 15,
                    FontStyle = FontStyle.Italic,
                    TextWrapping = TextWrapping.Wrap
                },
                okButton
            }
        };

        var card = new Border
        {
            Width = 560,
            MaxWidth = 560,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(12),
            ClipToBounds = true,
            Background = new SolidColorBrush(Color.Parse("#FFEBEE")),
            Child = new StackPanel { Children = { header, body } }
        };

        var overlay = new Grid
        {
            Background = new SolidColorBrush(Color.Parse("#80000000")),
            Children = { card }
        };

        okButton.Click += (_, _) =>
        {
            RootPanel.Children.Remove(overlay);
            Focus();
        };

        RootPanel.Children.Add(overlay);
        okButton.Focus();
    }

    private void OnKeyUp(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space)
        {
            e.Handled = true;
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Left:
                viewModel.GoPreviousCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Right:
                viewModel.GoNextCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Space:
                viewModel.HandleSpaceCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Escape:
                // W przeglądarce nie ma okna do zamknięcia.
                if (TopLevel.GetTopLevel(this) is Window window)
                {
                    window.Close();
                    e.Handled = true;
                }

                break;
        }
    }
}
