using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Controls;

/// <summary>
/// Arkusz materiałów „Tonacje” według KS2 (RysunekArkusza, RysunekWierszaNutowego).
/// Położenia są liczone w odstępach między liniami pięciolinii, a wysokość arkusza wynika z jego wierszy.
/// </summary>
public sealed class TonalityCanvas : Control
{
    // KS2 Parametry.GrafikaNut, UkladArkusza i Panel
    private const double GapBeforeFirst = 1;
    private const double GapAfterClef = 0.3;
    private const double GapAfterKeySigns = 2;
    private const double GapAfterAccidental = 0.3;
    private const double GapAfterNote = 2.5;
    private const double GapAboveStaff = 6;
    private const double StaffHeight = 4;
    private const double SideMargin = 10;

    private const double PointsToPixels = 96d / 72d;
    private const double TextSizeFactor = 21.3 / 33 * PointsToPixels;
    private const double SignatureSize = 1.1 * PointsToPixels;

    // Jak w KS2 skala wynika z najdłuższej gamy (ais-moll melodyczna), więc nie zmienia się między tonacjami
    private static readonly Lazy<(double Width, double Height)> Reference = new(() =>
    {
        var tonality = Tonality.All.First(item => item.Name == "ais-moll");
        var row = new SheetStaffRow(tonality, new[] { true }, tonality.CreateScale(ScaleVariant.Melodic, octave: 3), new List<int>(), new List<(int, int)>());
        return (LayOut(row).End, GapAboveStaff + StaffHeight + GapBelowStaff(LowestLine(new[] { row })));
    });

    public static readonly StyledProperty<IReadOnlyList<SheetRow>?> RowsProperty =
        AvaloniaProperty.Register<TonalityCanvas, IReadOnlyList<SheetRow>?>(nameof(Rows));

    public static readonly StyledProperty<bool> ShowNamesProperty =
        AvaloniaProperty.Register<TonalityCanvas, bool>(nameof(ShowNames));

    /// <summary>Wysokość widocznej części arkusza; w niskim oknie ogranicza skalę.</summary>
    public static readonly StyledProperty<double> ViewportHeightProperty =
        AvaloniaProperty.Register<TonalityCanvas, double>(nameof(ViewportHeight));

    static TonalityCanvas()
    {
        AffectsMeasure<TonalityCanvas>(RowsProperty, ViewportHeightProperty);
        AffectsRender<TonalityCanvas>(RowsProperty, ShowNamesProperty, ViewportHeightProperty);
    }

    public IReadOnlyList<SheetRow>? Rows
    {
        get => GetValue(RowsProperty);
        set => SetValue(RowsProperty, value);
    }

    public bool ShowNames
    {
        get => GetValue(ShowNamesProperty);
        set => SetValue(ShowNamesProperty, value);
    }

    public double ViewportHeight
    {
        get => GetValue(ViewportHeightProperty);
        set => SetValue(ViewportHeightProperty, value);
    }

    private sealed record StaffLayout(
        IReadOnlyList<(string Code, double Line, double X)> Symbols,
        IReadOnlyList<(string Sign, double X, double Width)> Notes,
        double End);

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
        var rows = Rows ?? Array.Empty<SheetRow>();
        var below = GapBelowStaff(LowestLine(rows));
        return new Size(width, rows.Sum(row => RowHeight(row, below)) * GetSpacing(width));
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Rows is not { } rows)
        {
            return;
        }

        var spacing = GetSpacing(Bounds.Width);
        var lowestLine = LowestLine(rows);
        var below = GapBelowStaff(lowestLine);
        var top = 0d;
        foreach (var row in rows)
        {
            if (row is SheetStaffRow staff)
            {
                DrawStaff(context, staff, top * spacing, lowestLine - 1, spacing);
            }
            else if (row is SheetTextRow { Text.Length: > 0 } text)
            {
                var formatted = CreateText(text.Text, text.Size * TextSizeFactor * spacing, FontWeight.Normal);
                context.DrawText(formatted, new Point((Bounds.Width - formatted.Width) / 2, top * spacing));
            }

            top += RowHeight(row, below);
        }
    }

    private double GetSpacing(double width)
    {
        var (referenceWidth, referenceHeight) = Reference.Value;
        var spacing = (width - 2 * SideMargin) / referenceWidth;
        if (ViewportHeight > 0)
        {
            spacing = Math.Min(spacing, ViewportHeight / referenceHeight);
        }

        return Math.Max(6, spacing);
    }

    private static double RowHeight(SheetRow row, double gapBelowStaff) =>
        row is SheetTextRow text ? text.Size : GapAboveStaff + StaffHeight + gapBelowStaff;

    // KS2 Arkusz.UstawWysokosciPodpisuIOdlegloscMiedzyWierszami: wspólne dla całego arkusza
    private static double LowestLine(IEnumerable<SheetRow> rows) =>
        Math.Min(0, rows.OfType<SheetStaffRow>()
            .SelectMany(row => row.Notes.Select(note => StaffCanvas.LineNumber(note.Number, row.BassClefs[^1])))
            .DefaultIfEmpty(0)
            .Min());

    private static double GapBelowStaff(double lowestLine) => 7 - lowestLine;

    private static StaffLayout LayOut(SheetStaffRow row)
    {
        var symbols = new List<(string, double, double)>();
        var position = GapBeforeFirst;
        foreach (var bass in row.BassClefs)
        {
            var clef = bass ? "klucz_f" : "klucz_g";
            symbols.Add((clef, 0, position));
            position += StaffCanvas.GetSymbolWidth(clef) + GapAfterClef;
            foreach (var letter in row.Tonality.KeySignLetters)
            {
                symbols.Add((row.Tonality.KeySign, KeySignLine(letter, row.Tonality.KeySign, bass), position));
                position += StaffCanvas.GetSymbolWidth(row.Tonality.KeySign);
            }

            position += GapAfterKeySigns;
        }

        var notes = new List<(string, double, double)>();
        var accidentals = new Ks2AccidentalState(row.Tonality.KeySignFor);
        for (var index = 0; index < row.Notes.Count; index++)
        {
            if (index > 0)
            {
                position += GapAfterNote;
            }

            var note = row.Notes[index];
            var sign = accidentals.Resolve(note.Number, note.Ks2ChromaticSign);
            var width = StaffCanvas.GetSymbolWidth(note.RhythmicValue.Name)
                + (sign == "brak" ? 0 : StaffCanvas.GetSymbolWidth(sign) + GapAfterAccidental);
            notes.Add((sign, position, width));
            position += width;
        }

        return new StaffLayout(symbols, notes, position);
    }

    // KS2 RysujZnakiPrzykluczowe: oktawa dwukreślna lub mała, a zbyt wysokie znaki o oktawę niżej
    private static double KeySignLine(string letter, string sign, bool bass)
    {
        var number = Array.IndexOf(new[] { "c", "d", "e", "f", "g", "a", "h" }, letter) + (bass ? 16 : 30);
        var line = StaffCanvas.LineNumber(number, bass);
        var highest = (bass ? 4 : 5) + (sign == "krzyzyk" ? 0.5 : 0);
        return line > highest ? line - 3.5 : line;
    }

    private void DrawStaff(DrawingContext context, SheetStaffRow row, double top, double signatureLine, double spacing)
    {
        var layout = LayOut(row);
        var thickness = Math.Max(1, spacing * 0.09);
        var linePen = new Pen(Brushes.Black, thickness);
        var thickPen = new Pen(Brushes.Black, thickness * 2);

        double X(double position) => SideMargin + position * spacing;
        double LineY(double line) => top + (GapAboveStaff + 5 - line) * spacing;

        for (var line = 1; line <= 5; line++)
        {
            context.DrawLine(linePen, new Point(X(0), LineY(line)), new Point(X(layout.End), LineY(line)));
        }

        foreach (var (code, line, x) in layout.Symbols)
        {
            StaffCanvas.DrawSymbol(context, code, X(x), line, spacing, LineY);
        }

        var bass = row.BassClefs[^1];
        for (var index = 0; index < row.Notes.Count; index++)
        {
            var note = row.Notes[index];
            var (sign, x, width) = layout.Notes[index];
            StaffCanvas.DrawNote(context, note.Number, sign, note.RhythmicValue.Name, bass, X(x), spacing, LineY, linePen);
            if (ShowNames)
            {
                StaffCanvas.DrawSignature(
                    context, note, NoteNameMode.Letter, TextElement.GetFontFamily(this), Brushes.Black,
                    X(x + width / 2), LineY(signatureLine), SignatureSize * spacing, spacing);
            }
        }

        // KS2 RysujDziubekPoltonowy
        foreach (var index in row.Semitones)
        {
            var (_, x, width) = layout.Notes[index];
            var start = x + width - 1 / 3d;
            var end = layout.Notes[index + 1].X + 1 / 3d;
            var line = Math.Max(
                StaffCanvas.LineNumber(row.Notes[index].Number, bass),
                StaffCanvas.LineNumber(row.Notes[index + 1].Number, bass)) - 1.4;
            var tip = new Point(X((start + end) / 2), LineY(line - 1));
            DrawPolyline(context, thickPen, new Point(X(start), LineY(line)), tip, new Point(X(end), LineY(line)));
        }

        // KS2 RysujKlamreKwadratowa: oba końce przesunięte o pół szerokości ostatniej nuty
        foreach (var (first, last) in row.Brackets)
        {
            var half = layout.Notes[last].Width / 2;
            var start = X(layout.Notes[first].X + half);
            var end = X(layout.Notes[last].X + half);
            DrawPolyline(
                context, thickPen,
                new Point(start, LineY(8.25)), new Point(start, LineY(9)), new Point(end, LineY(9)), new Point(end, LineY(8.25)));
        }
    }

    private static void DrawPolyline(DrawingContext context, IPen pen, params Point[] points)
    {
        var geometry = new StreamGeometry();
        using (var stream = geometry.Open())
        {
            stream.BeginFigure(points[0], isFilled: false);
            foreach (var point in points.Skip(1))
            {
                stream.LineTo(point);
            }

            stream.EndFigure(isClosed: false);
        }

        context.DrawGeometry(null, pen, geometry);
    }

    private FormattedText CreateText(string text, double fontSize, FontWeight weight) => new(
        text,
        CultureInfo.CurrentCulture,
        FlowDirection.LeftToRight,
        new Typeface(TextElement.GetFontFamily(this), FontStyle.Normal, weight),
        fontSize,
        Brushes.Black);
}
