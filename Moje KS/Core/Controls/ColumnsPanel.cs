using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;

namespace KsztalcenieSluchu.Controls;

/// <summary>Układa elementy w kolumnach, każdy następny w najkrótszej, więc karty o różnej wysokości nie zostawiają dziur.</summary>
public sealed class ColumnsPanel : Panel
{
    public static readonly StyledProperty<double> MinColumnWidthProperty = AvaloniaProperty.Register<ColumnsPanel, double>(nameof(MinColumnWidth), 400);
    public static readonly StyledProperty<double> SpacingProperty = AvaloniaProperty.Register<ColumnsPanel, double>(nameof(Spacing), 12);

    static ColumnsPanel() => AffectsMeasure<ColumnsPanel>(MinColumnWidthProperty, SpacingProperty);

    public double MinColumnWidth
    {
        get => GetValue(MinColumnWidthProperty);
        set => SetValue(MinColumnWidthProperty, value);
    }

    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsInfinity(availableSize.Width) ? 2 * MinColumnWidth + Spacing : availableSize.Width;
        var columnWidth = GetColumnWidth(width);
        foreach (var child in Children)
        {
            child.Measure(new Size(columnWidth, double.PositiveInfinity));
        }

        return new Size(width, Place(width).Select(item => item.Place.Bottom).DefaultIfEmpty(0).Max());
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        foreach (var (child, place) in Place(finalSize.Width))
        {
            child.Arrange(place);
        }

        return finalSize;
    }

    private int GetColumnCount(double width) => Math.Max(1, (int)((width + Spacing) / (MinColumnWidth + Spacing)));

    private double GetColumnWidth(double width)
    {
        var count = GetColumnCount(width);
        return Math.Max(0, (width - (count - 1) * Spacing) / count);
    }

    private IEnumerable<(Control Child, Rect Place)> Place(double width)
    {
        var bottoms = new double[GetColumnCount(width)];
        var columnWidth = GetColumnWidth(width);
        foreach (var child in Children)
        {
            var column = Array.IndexOf(bottoms, bottoms.Min());
            var place = new Rect(column * (columnWidth + Spacing), bottoms[column], columnWidth, child.DesiredSize.Height);
            bottoms[column] = place.Bottom + Spacing;
            yield return (child, place);
        }
    }
}
