using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Controls;

/// <summary>
/// Koło kwintowe: na zewnątrz tonacje durowe, w środku molowe, a przy brzegu liczba znaków przykluczowych. Po podłączeniu polecenia
/// tonację można kliknąć.
/// </summary>
public sealed class CircleCanvas : Control
{
    // Promienie jako część promienia całego koła
    private const double Outside = 0.87;
    private const double Middle = 0.6;
    private const double Inside = 0.33;
    private const double SignRadius = 0.935;

    private static readonly IBrush MajorBrush = CreateBrush("#DCEAFB");
    private static readonly IBrush MinorBrush = CreateBrush("#FFF6DC");
    private static readonly IBrush CenterBrush = CreateBrush("#FFFFFF");
    private static readonly IBrush TextBrush = CreateBrush("#102A50");
    private static readonly IBrush SignBrush = CreateBrush("#1257A8");
    private static readonly IPen LinePen = new Pen(CreateBrush("#8FB4DD"), 1.2).ToImmutable();
    private static readonly IPen HoverPen = new Pen(CreateBrush("#1257A8"), 2.4).ToImmutable();

    public static readonly StyledProperty<CircleDiagram?> DiagramProperty = AvaloniaProperty.Register<CircleCanvas, CircleDiagram?>(nameof(Diagram));

    /// <summary>Dostaje kliknięte miejsce (<see cref="CirclePlace"/>), w którym stoi jakaś tonacja.</summary>
    public static readonly StyledProperty<ICommand?> SelectCommandProperty = AvaloniaProperty.Register<CircleCanvas, ICommand?>(nameof(SelectCommand));

    private CirclePlace? _hovered;

    static CircleCanvas() => AffectsRender<CircleCanvas>(DiagramProperty, SelectCommandProperty);

    public CircleCanvas() => Tapped += (_, e) => Select(e.GetPosition(this));

    public CircleDiagram? Diagram
    {
        get => GetValue(DiagramProperty);
        set => SetValue(DiagramProperty, value);
    }

    public ICommand? SelectCommand
    {
        get => GetValue(SelectCommandProperty);
        set => SetValue(SelectCommandProperty, value);
    }

    private double Radius => Math.Min(Bounds.Width, Bounds.Height) / 2;
    private Point Center => new(Bounds.Width / 2, Bounds.Height / 2);

    private void Select(Point position)
    {
        if (FindSelectable(position) is { } place)
        {
            SelectCommand!.Execute(place);
        }
    }

    private CirclePlace? FindSelectable(Point position) =>
        GetPlace(position) is { } place && CanSelect(place) ? place : null;

    private bool CanSelect(CirclePlace place) => SelectCommand?.CanExecute(null) == true && Diagram?.GetKeys(place).Count > 0;

    /// <summary>Miejsce koła w podanym punkcie; null na środku i poza kołem.</summary>
    internal CirclePlace? GetPlace(Point position)
    {
        var (x, y) = (position.X - Center.X, position.Y - Center.Y);
        var distance = Radius == 0 ? 0 : Math.Sqrt(x * x + y * y) / Radius;
        if (distance is < Inside or > Outside)
        {
            return null;
        }

        var hour = (int)Math.Round(Math.Atan2(x, -y) / Math.Tau * CirclePlace.Count);
        return new CirclePlace((hour + CirclePlace.Count) % CirclePlace.Count, distance > Middle);
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        SetHovered(FindSelectable(e.GetPosition(this)));
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        SetHovered(null);
    }

    private void SetHovered(CirclePlace? place)
    {
        if (_hovered == place)
        {
            return;
        }

        _hovered = place;
        Cursor = place is null ? Cursor.Default : new Cursor(StandardCursorType.Hand);
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Diagram is not { } diagram || Radius == 0)
        {
            return;
        }

        // Całe koło łapie kliknięcia, także w pustych miejscach
        context.DrawEllipse(Brushes.Transparent, null, Center, Radius, Radius);
        foreach (var isMajor in new[] { true, false })
        {
            for (var hour = 0; hour < CirclePlace.Count; hour++)
            {
                DrawPlace(context, diagram, new CirclePlace(hour, isMajor));
            }
        }

        context.DrawEllipse(CenterBrush, LinePen, Center, Inside * Radius, Inside * Radius);
        DrawText(context, "moll", 0.17, TextBrush, Center + new Point(0, -0.12 * Radius));
        DrawText(context, "dur", 0.17, SignBrush, Center + new Point(0, 0.1 * Radius));
        if (_hovered is { } hovered && CanSelect(hovered))
        {
            context.DrawGeometry(null, HoverPen, CreateShape(hovered));
        }

        if (diagram.ShowsSigns)
        {
            DrawSigns(context, diagram);
        }
    }

    private void DrawPlace(DrawingContext context, CircleDiagram diagram, CirclePlace place)
    {
        var mark = diagram.Marks.LastOrDefault(item => item.Place == place);
        context.DrawGeometry(mark is null ? place.IsMajor ? MajorBrush : MinorBrush : CreateBrush(mark.Color), LinePen, CreateShape(place));
        var names = mark?.Text is { } text ? new[] { text } : diagram.GetKeys(place).Select(GetShortName).ToArray();
        if (names.Length == 0)
        {
            return;
        }

        var size = (place.IsMajor ? 0.15 : 0.125) * (names.Length > 1 ? 0.72 : 1);
        var center = GetPoint(place.Hour, (place.IsMajor ? Outside + Middle : Middle + Inside) / 2);
        for (var line = 0; line < names.Length; line++)
        {
            DrawText(context, names[line], size, TextBrush, center + new Point(0, (line - (names.Length - 1) / 2d) * size * Radius * 1.05));
        }
    }

    /// <summary>Jak na kole w podręczniku: wielka litera to dur, a mała moll.</summary>
    internal static string GetShortName(Tonality key) => key.Name.Split('-')[0];

    private void DrawSigns(DrawingContext context, CircleDiagram diagram)
    {
        for (var hour = 0; hour < CirclePlace.Count; hour++)
        {
            var signs = diagram.GetSigns(hour);

            // Dwie liczby są szersze, więc na skos od środka muszą stać trochę dalej
            var point = GetPoint(hour, SignRadius) + new Point(signs.Count < 2 ? 0 : 0.13 * Radius * Math.Sign(CirclePlace.Count / 2 - hour), 0);
            var height = 0.12 * Radius;
            var numbers = signs.Select(sign => CreateText(Math.Abs(sign).ToString(CultureInfo.InvariantCulture), 0.1, SignBrush)).ToList();
            var gap = height * 0.35;
            var left = point.X - (numbers.Sum(number => number.Width) + signs.Count(sign => sign != 0) * height * 0.4 + (signs.Count - 1) * gap) / 2;
            foreach (var (sign, number) in signs.Zip(numbers))
            {
                context.DrawText(number, new Point(left, point.Y - number.Height / 2));
                left += number.Width;
                if (sign != 0)
                {
                    StaffCanvas.DrawTintedSymbol(
                        context, sign > 0 ? "krzyzyk" : "bemol", SignBrush, new Point(left + 1, point.Y - height * (sign > 0 ? 0.5 : 0.62)), height);
                    left += height * 0.4 + gap;
                }
            }
        }
    }

    private void DrawText(DrawingContext context, string text, double size, IBrush brush, Point center)
    {
        var formatted = CreateText(text, size, brush);
        context.DrawText(formatted, new Point(center.X - formatted.Width / 2, center.Y - formatted.Height / 2));
    }

    private FormattedText CreateText(string text, double size, IBrush brush) => new(
        text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
        new Typeface(TextElement.GetFontFamily(this), FontStyle.Normal, FontWeight.Bold), size * Radius, brush);

    private Point GetPoint(double hour, double radius)
    {
        var angle = hour / CirclePlace.Count * Math.Tau;
        return new Point(Center.X + Math.Sin(angle) * radius * Radius, Center.Y - Math.Cos(angle) * radius * Radius);
    }

    private StreamGeometry CreateShape(CirclePlace place)
    {
        var (outer, inner) = place.IsMajor ? (Outside, Middle) : (Middle, Inside);
        var (from, to) = (place.Hour - 0.5, place.Hour + 0.5);
        var shape = new StreamGeometry();
        using var pen = shape.Open();
        pen.BeginFigure(GetPoint(from, outer), isFilled: true);
        pen.ArcTo(GetPoint(to, outer), new Size(outer * Radius, outer * Radius), 0, isLargeArc: false, SweepDirection.Clockwise);
        pen.LineTo(GetPoint(to, inner));
        pen.ArcTo(GetPoint(from, inner), new Size(inner * Radius, inner * Radius), 0, isLargeArc: false, SweepDirection.CounterClockwise);
        pen.EndFigure(isClosed: true);
        return shape;
    }

    private static IBrush CreateBrush(string color) => new SolidColorBrush(Color.Parse(color)).ToImmutable();
}
