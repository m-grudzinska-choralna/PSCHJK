using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;

namespace KsztalcenieSluchu.Controls;

/// <summary>
/// Układa elementy w rzędach i daje wszystkim wymiary największego, dzięki czemu karty odpowiedzi są równe. Rzędów jest jak najmniej,
/// a karty dzielą się między nie po równo: cztery stoją dwie nad dwiema, a nie trzy i jedna.
/// </summary>
public sealed class EqualWrapPanel : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (var child in Children)
        {
            child.Measure(availableSize);
        }

        var cell = GetCellSize();
        var columns = GetColumnCount(availableSize.Width, cell.Width);
        return new Size(Math.Min(columns, Children.Count) * cell.Width, GetRowCount(columns) * cell.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var cell = GetCellSize();
        var columns = GetColumnCount(finalSize.Width, cell.Width);
        for (var index = 0; index < Children.Count; index++)
        {
            Children[index].Arrange(new Rect(index % columns * cell.Width, index / columns * cell.Height, cell.Width, cell.Height));
        }

        return finalSize;
    }

    private Size GetCellSize() => new(
        Children.Select(child => child.DesiredSize.Width).DefaultIfEmpty(0).Max(),
        Children.Select(child => child.DesiredSize.Height).DefaultIfEmpty(0).Max());

    private int GetRowCount(int columns) => (Children.Count + columns - 1) / columns;

    private int GetColumnCount(double width, double cellWidth)
    {
        // Zaokrąglenia układu nie mogą zabrać ostatniej kolumny
        const double tolerance = 0.01;
        if (cellWidth <= 0 || double.IsInfinity(width))
        {
            return Math.Max(1, Children.Count);
        }

        var rows = GetRowCount(Math.Max(1, (int)((width + tolerance) / cellWidth)));
        return Math.Max(1, (Children.Count + rows - 1) / Math.Max(1, rows));
    }
}
