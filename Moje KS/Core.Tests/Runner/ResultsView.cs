using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Layout;
using Avalonia.Media;

namespace KsztalcenieSluchu.Tests.Runner;

/// <summary>Strona z wynikami i podglądem ekranu, który właśnie jest sprawdzany.</summary>
public sealed class ResultsView : UserControl
{
    private static readonly IBrush Good = Brush.Parse("#1F7A3D");
    private static readonly IBrush Bad = Brush.Parse("#C62828");

    private readonly TextBlock _title = new() { FontSize = 26, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap };
    private readonly ProgressBar _progress = new() { Height = 10, Margin = new Thickness(0, 10) };
    private readonly StackPanel _failures = new() { Spacing = 8 };
    private readonly StackPanel _groups = new() { Spacing = 2 };
    private readonly Dictionary<string, (TextBlock Text, int Passed, int Failed)> _counts = new();

    public ResultsView()
    {
        Background = Brushes.White;
        var preview = new Viewbox { Child = Stage, StretchDirection = StretchDirection.DownOnly, VerticalAlignment = VerticalAlignment.Top };
        Content = new DockPanel
        {
            Margin = new Thickness(24),
            Children =
            {
                Dock(_title, Avalonia.Controls.Dock.Top),
                Dock(_progress, Avalonia.Controls.Dock.Top),
                new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("*,24,*"),
                    Children =
                    {
                        new ScrollViewer { Content = new StackPanel { Spacing = 12, Children = { _groups, _failures } } },
                        SetColumn(preview, 2)
                    }
                }
            }
        };
        ShowStatus("Wczytuję nagrania instrumentów…");
    }

    /// <summary>Miejsce na sprawdzany ekran. Ma on swoje prawdziwe wymiary, a zmniejsza się tylko podgląd.</summary>
    public Border Stage { get; } = new();

    public void ShowStatus(string text) => _title.Text = text;

    public void ShowProgress(int done, int count)
    {
        ShowStatus($"Sprawdzam: {done} z {count}");
        _progress.Maximum = count;
        _progress.Value = done;
    }

    /// <param name="error">Null, gdy test się udał.</param>
    public void Add(TestCase test, Exception? error)
    {
        if (!_counts.TryGetValue(test.Title, out var count))
        {
            count.Text = new TextBlock { FontSize = 15 };
            _groups.Children.Add(count.Text);
        }

        count = error is null ? count with { Passed = count.Passed + 1 } : count with { Failed = count.Failed + 1 };
        _counts[test.Title] = count;
        count.Text.Foreground = count.Failed == 0 ? Good : Bad;
        count.Text.Text = count.Failed == 0 ? $"✓  {test.Title}: {count.Passed}" : $"✗  {test.Title}: źle {count.Failed} z {count.Passed + count.Failed}";
        if (error is not null)
        {
            // Reguła sprawdzana na setkach przykładów wypisuje je wszystkie; całość jest w konsoli przeglądarki
            _failures.Children.Add(new SelectableTextBlock
            {
                Foreground = Bad,
                TextWrapping = TextWrapping.Wrap,
                MaxLines = 12,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Inlines = new InlineCollection
                {
                    new Run($"{test.Group}.{test.Name}\n") { FontWeight = FontWeight.Bold },
                    new Run(error.Message)
                }
            });
        }
    }

    public void ShowEnd(int count, int failed, TimeSpan time)
    {
        ShowStatus(failed == 0 ? $"Wszystko działa. Testów: {count}, czas: {time.TotalSeconds:F0} s" : $"Nie działa {failed} z {count}. Czas: {time.TotalSeconds:F0} s");
        _title.Foreground = failed == 0 ? Good : Bad;
        _progress.Foreground = failed == 0 ? Good : Bad;
        _progress.Value = _progress.Maximum;
    }

    private static Control Dock(Control control, Dock dock)
    {
        DockPanel.SetDock(control, dock);
        return control;
    }

    private static Control SetColumn(Control control, int column)
    {
        Grid.SetColumn(control, column);
        return control;
    }
}
