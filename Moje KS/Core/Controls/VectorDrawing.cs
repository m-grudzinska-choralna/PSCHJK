using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Media;

namespace KsztalcenieSluchu.Controls;

/// <summary>Kształt rysunku na polu 100 × 100. Bez wypełnienia rysowana jest sama linia.</summary>
internal sealed record VectorPart(Geometry Shape, IBrush? Fill, IPen? Stroke = null)
{
    public static VectorPart Filled(string data, string color) => new(Geometry.Parse(data), Brush(color));

    public static VectorPart Line(string data, string color, double thickness) =>
        new(Geometry.Parse(data), null, new Pen(Brush(color), thickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round).ToImmutable());

    public static VectorPart Ellipse(double x, double y, double radiusX, double radiusY, string color) =>
        Filled(EllipseData(x, y, radiusX, radiusY), color);

    public static VectorPart Circle(double x, double y, double radius, string color) => Ellipse(x, y, radius, radius, color);

    /// <summary>Gwiazda o podanej liczbie ramion.</summary>
    public static VectorPart Star(double x, double y, int points, double outer, double inner, string color)
    {
        var corners = new List<string>();
        for (var index = 0; index < points * 2; index++)
        {
            var angle = Math.PI * index / points - Math.PI / 2;
            var radius = index % 2 == 0 ? outer : inner;
            corners.Add(FormattableString.Invariant($"{x + radius * Math.Cos(angle):F2},{y + radius * Math.Sin(angle):F2}"));
        }

        return Filled("M " + string.Join(" L ", corners) + " Z", color);
    }

    /// <summary>Części obrócone wokół środka pola, zgodnie z ruchem wskazówek zegara.</summary>
    public static IEnumerable<VectorPart> Turn(double degrees, params VectorPart[] parts)
    {
        foreach (var part in parts)
        {
            part.Shape.Transform = new RotateTransform(degrees, 50, 50);
            yield return part;
        }
    }

    /// <summary>Dwoje oczu i uśmiech.</summary>
    public static VectorPart[] Face(double x, double y, double size) => new[]
    {
        Circle(x - size, y, size * 0.28, "#33291F"),
        Circle(x + size, y, size * 0.28, "#33291F"),
        Line(FormattableString.Invariant($"M {x - size * 0.7},{y + size * 0.7} Q {x},{y + size * 1.6} {x + size * 0.7},{y + size * 0.7}"), "#33291F", size * 0.25)
    };

    private static IBrush Brush(string color) => new SolidColorBrush(Color.Parse(color)).ToImmutable();

    private static string EllipseData(double x, double y, double radiusX, double radiusY) => string.Create(
        CultureInfo.InvariantCulture,
        $"M {x - radiusX},{y} A {radiusX},{radiusY} 0 1 0 {x + radiusX},{y} A {radiusX},{radiusY} 0 1 0 {x - radiusX},{y} Z");
}

internal static class VectorDrawing
{
    /// <summary>Przeskalowuje pole 100 × 100 do środka kontrolki.</summary>
    public static IDisposable PushScale(DrawingContext context, Size size)
    {
        var scale = Math.Min(size.Width, size.Height) / 100;
        return context.PushTransform(
            Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation((size.Width - 100 * scale) / 2, (size.Height - 100 * scale) / 2));
    }

    public static void Draw(DrawingContext context, IEnumerable<VectorPart> parts)
    {
        foreach (var part in parts)
        {
            context.DrawGeometry(part.Fill, part.Stroke, part.Shape);
        }
    }
}
