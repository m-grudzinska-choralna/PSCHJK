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
/// Arkusz z tekstem, pięcioliniami i taktami według KS2 (RysunekArkusza, RysunekWierszaNutowego).
/// Położenia są liczone w odstępach między liniami pięciolinii, a wysokość arkusza wynika z jego wierszy.
/// </summary>
public sealed class SheetCanvas : Control
{
    // KS2 Parametry.GrafikaNut, UkladArkusza i Panel
    private const double GapBeforeFirst = 1;
    private const double GapAfterClef = 0.3;
    private const double GapAfterKeySigns = 2;
    private const double GapAfterAccidental = 0.3;
    private const double GapAfterNote = 2.5;
    private const double GapAfterBarLine = 2.5;
    private const double GapAboveStaff = 6;
    private const double StaffHeight = 4;
    private const double SideMargin = 10;
    private const double LineThickness = 0.09;

    private const double PointsToPixels = 96d / 72d;
    private const double TextSizeFactor = 21.3 / 33 * PointsToPixels;
    private const double SignatureSize = 1.1 * PointsToPixels;

    // Jak w KS2 skala wynika z najdłuższej gamy (ais-moll melodyczna), więc nie zmienia się między tonacjami
    private static readonly Lazy<(double Width, double Height)> ScaleReference = new(() =>
        MeasureReference(tonality => tonality.CreateScale(ScaleVariant.Melodic, octave: 3)));

    // W edytorze KS2 mierzy 13 najniższych nut
    private static readonly Lazy<(double Width, double Height)> EditorReference = new(() =>
        MeasureReference(_ => Enumerable.Repeat(new MusicNote(0), 13).ToList()));

    public static readonly StyledProperty<IReadOnlyList<SheetRow>?> RowsProperty =
        AvaloniaProperty.Register<SheetCanvas, IReadOnlyList<SheetRow>?>(nameof(Rows));

    public static readonly StyledProperty<bool> ShowNamesProperty =
        AvaloniaProperty.Register<SheetCanvas, bool>(nameof(ShowNames));

    /// <summary>Przy wyłączonych nutach zostaje na nie miejsce, a podpisy są nadal widoczne.</summary>
    public static readonly StyledProperty<bool> ShowNotesProperty =
        AvaloniaProperty.Register<SheetCanvas, bool>(nameof(ShowNotes), true);

    /// <summary>Wysokość widocznej części arkusza; w niskim oknie ogranicza skalę.</summary>
    public static readonly StyledProperty<double> ViewportHeightProperty =
        AvaloniaProperty.Register<SheetCanvas, double>(nameof(ViewportHeight));

    /// <summary>Skala edytora KS2; arkusz jest mniejszy, żeby pod nim zmieściła się klawiatura.</summary>
    public static readonly StyledProperty<bool> UseEditorScaleProperty =
        AvaloniaProperty.Register<SheetCanvas, bool>(nameof(UseEditorScale));

    static SheetCanvas()
    {
        AffectsMeasure<SheetCanvas>(RowsProperty, ViewportHeightProperty, UseEditorScaleProperty);
        AffectsRender<SheetCanvas>(RowsProperty, ShowNamesProperty, ShowNotesProperty, ViewportHeightProperty, UseEditorScaleProperty);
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

    public bool ShowNotes
    {
        get => GetValue(ShowNotesProperty);
        set => SetValue(ShowNotesProperty, value);
    }

    public double ViewportHeight
    {
        get => GetValue(ViewportHeightProperty);
        set => SetValue(ViewportHeightProperty, value);
    }

    public bool UseEditorScale
    {
        get => GetValue(UseEditorScaleProperty);
        set => SetValue(UseEditorScaleProperty, value);
    }

    private sealed record PlacedNote(SheetNote Item, bool Bass, string Sign, double X, double Width);

    private sealed record StaffLayout(
        IReadOnlyList<(string Code, double Line, double X)> Symbols,
        IReadOnlyList<PlacedNote> Notes,
        IReadOnlyList<(double X, SheetBarLine Kind)> BarLines,
        double End);

    /// <summary>KS2 Arkusz.UstawWysokosciPodpisuIOdlegloscMiedzyWierszami: odstępy i wysokość podpisów wspólne dla całego arkusza.</summary>
    private sealed class VerticalExtent
    {
        public VerticalExtent(IEnumerable<SheetRow> rows)
        {
            var lowest = 0d;
            var highest = 4.5;
            foreach (var (note, bass) in rows.SelectMany(GetNotes))
            {
                var line = StaffCanvas.EffectiveLineNumber(note.Number, bass, out var transfer);
                line = transfer switch { 1 => 9.5, -1 => -4.5, _ => line };
                lowest = Math.Min(lowest, line);
                highest = Math.Max(highest, line);
            }

            SignatureLine = lowest - 1;
            GapBelow = 7 - lowest;
            GapAboveNext = highest - 3;
            GapAboveFirst = Math.Max(GapAboveStaff, highest - StaffHeight);
        }

        public double SignatureLine { get; }
        public double GapBelow { get; }

        /// <summary>Odstęp nad pierwszą linią; większy niż w KS2 tylko wtedy, gdy ucięłoby to zbyt wysokie nuty.</summary>
        public double GapAboveFirst { get; }

        /// <summary>Odstęp nad drugą i kolejnymi liniami podzielonego systemu.</summary>
        public double GapAboveNext { get; }

        private static IEnumerable<(MusicNote, bool)> GetNotes(SheetRow row) => row switch
        {
            SheetStaffRow staff => staff.Notes.Select(note => (note, staff.BassClefs[^1])),
            SheetBarsRow bars => bars.Bars.SelectMany(bar => bar.Notes.Select(item => (item.Note, bar.Bass))),
            _ => Array.Empty<(MusicNote, bool)>()
        };
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var width = double.IsFinite(availableSize.Width) ? availableSize.Width : 0;
        var spacing = GetSpacing(width);
        return new Size(width, ProcessRows(null, width, spacing) * spacing);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        ProcessRows(context, Bounds.Width, GetSpacing(Bounds.Width));
    }

    // Jak w KS2 to samo przejście liczy wysokość (bez kontekstu) i rysuje; zwraca wysokość w odstępach między liniami
    private double ProcessRows(DrawingContext? context, double width, double spacing)
    {
        var rows = Rows ?? Array.Empty<SheetRow>();
        var extent = new VerticalExtent(rows);
        var top = 0d;
        foreach (var row in rows)
        {
            switch (row)
            {
                case SheetTextRow text:
                    if (context is not null && text.Text.Length > 0)
                    {
                        var formatted = CreateText(text.Text, text.Size * TextSizeFactor * spacing, FontWeight.Normal);
                        context.DrawText(formatted, new Point((width - formatted.Width) / 2, top * spacing));
                    }

                    top += text.Size;
                    break;

                case SheetStaffRow staff:
                    top += GapAboveStaff;
                    if (context is not null)
                    {
                        var layout = LayOut(staff);
                        DrawStaff(context, layout, top * spacing, extent.SignatureLine, spacing);
                        DrawMarks(context, staff, layout, top * spacing, spacing);
                    }

                    top += StaffHeight + extent.GapBelow;
                    break;

                case SheetBarsRow bars:
                    var gapAbove = extent.GapAboveFirst;
                    foreach (var line in BreakIntoLines(bars, (width - SideMargin) / spacing - 1))
                    {
                        top += gapAbove;
                        if (context is not null)
                        {
                            DrawStaff(context, LayOut(bars.Tonality, line), top * spacing, extent.SignatureLine, spacing);
                        }

                        top += StaffHeight + extent.GapBelow;
                        gapAbove = extent.GapAboveNext;
                    }

                    break;
            }
        }

        return top;
    }

    private static (double Width, double Height) MeasureReference(Func<Tonality, IReadOnlyList<MusicNote>> createNotes)
    {
        var tonality = Tonality.All.First(item => item.Name == "ais-moll");
        var row = new SheetStaffRow(tonality, new[] { true }, createNotes(tonality), new List<int>(), new List<(int, int)>());
        return (LayOut(row).End, GapAboveStaff + StaffHeight + new VerticalExtent(new[] { row }).GapBelow);
    }

    private double GetSpacing(double width)
    {
        var (referenceWidth, referenceHeight) = (UseEditorScale ? EditorReference : ScaleReference).Value;
        var spacing = (width - 2 * SideMargin) / referenceWidth;
        if (ViewportHeight > 0)
        {
            spacing = Math.Min(spacing, ViewportHeight / referenceHeight);
        }

        return Math.Max(6, spacing);
    }

    // KS2 RysunekWierszaNutowego.Rysuj: linia kończy się na ostatniej kresce taktowej, która się mieści
    private static IEnumerable<IReadOnlyList<SheetBar>> BreakIntoLines(SheetBarsRow row, double availableWidth)
    {
        var line = new List<SheetBar>();
        foreach (var bar in row.Bars)
        {
            line.Add(bar);
            if (line.Count > 1 && LayOut(row.Tonality, line).BarLines[^1].X > availableWidth)
            {
                line.RemoveAt(line.Count - 1);
                yield return line;
                line = new List<SheetBar> { bar };
            }
        }

        if (line.Count > 0)
        {
            yield return line;
        }
    }

    private static StaffLayout LayOut(SheetStaffRow row)
    {
        var builder = new StaffLayoutBuilder(row.Tonality);
        foreach (var bass in row.BassClefs)
        {
            builder.AddClef(bass);
        }

        foreach (var note in row.Notes)
        {
            builder.AddNote(new SheetNote(note));
        }

        return builder.Build();
    }

    private static StaffLayout LayOut(Tonality tonality, IReadOnlyList<SheetBar> bars)
    {
        var builder = new StaffLayoutBuilder(tonality);
        for (var index = 0; index < bars.Count; index++)
        {
            if (index == 0 || bars[index].StartsClef)
            {
                builder.AddClef(bars[index].Bass);
            }

            foreach (var note in bars[index].Notes)
            {
                builder.AddNote(note);
            }

            builder.AddBarLine(bars[index].EndLine);
        }

        return builder.Build();
    }

    /// <summary>Ustawia kolejne obiekty na pięciolinii z odstępami KS2.</summary>
    private sealed class StaffLayoutBuilder
    {
        private readonly Tonality _tonality;
        private readonly List<(string, double, double)> _symbols = new();
        private readonly List<PlacedNote> _notes = new();
        private readonly List<(double, SheetBarLine)> _barLines = new();
        private Ks2AccidentalState _accidentals;
        private double _position = GapBeforeFirst;
        private double _pendingGap;
        private bool _bass;

        public StaffLayoutBuilder(Tonality tonality)
        {
            _tonality = tonality;
            _accidentals = new Ks2AccidentalState(tonality.KeySignFor);
        }

        public void AddClef(bool bass)
        {
            AddPendingGap();
            _bass = bass;
            ResetAccidentals();
            var clef = bass ? "klucz_f" : "klucz_g";
            _symbols.Add((clef, 0, _position));
            _position += StaffCanvas.GetSymbolWidth(clef) + GapAfterClef;
            foreach (var letter in _tonality.KeySignLetters)
            {
                _symbols.Add((_tonality.KeySign, KeySignLine(letter, _tonality.KeySign, bass), _position));
                _position += StaffCanvas.GetSymbolWidth(_tonality.KeySign);
            }

            _position += GapAfterKeySigns;
        }

        public void AddNote(SheetNote item)
        {
            var note = item.Note;
            AddPendingGap();
            var sign = _accidentals.Resolve(note.Number, note.Ks2ChromaticSign);
            var line = StaffCanvas.EffectiveLineNumber(note.Number, _bass, out _);
            var width = StaffCanvas.GetSymbolWidth(StaffCanvas.GetNoteSymbol(note.RhythmicValue.Name, line))
                + (sign == "brak" ? 0 : StaffCanvas.GetSymbolWidth(sign) + GapAfterAccidental);
            _notes.Add(new PlacedNote(item, _bass, sign, _position, width));
            _position += width;
            _pendingGap = GapAfterNote;
        }

        public void AddBarLine(SheetBarLine kind)
        {
            if (kind == SheetBarLine.None)
            {
                return;
            }

            AddPendingGap();
            _barLines.Add((_position, kind));
            _position += (kind == SheetBarLine.Final ? 10 : 2) * LineThickness;
            _pendingGap = GapAfterBarLine;
            ResetAccidentals();
        }

        public StaffLayout Build() => new(_symbols, _notes, _barLines, _position);

        private void ResetAccidentals() => _accidentals = new Ks2AccidentalState(_tonality.KeySignFor);

        private void AddPendingGap()
        {
            _position += _pendingGap;
            _pendingGap = 0;
        }
    }

    // KS2 RysujZnakiPrzykluczowe: oktawa dwukreślna lub mała, a zbyt wysokie znaki o oktawę niżej
    private static double KeySignLine(string letter, string sign, bool bass)
    {
        var number = Array.IndexOf(new[] { "c", "d", "e", "f", "g", "a", "h" }, letter) + (bass ? 16 : 30);
        var line = StaffCanvas.LineNumber(number, bass);
        var highest = (bass ? 4 : 5) + (sign == "krzyzyk" ? 0.5 : 0);
        return line > highest ? line - 3.5 : line;
    }

    // KS2 WysokoscLinii_system_a; top to wysokość górnej (piątej) linii
    private static double LineY(double top, double line, double spacing) => top + (5 - line) * spacing;

    private static double GetThickness(double spacing) => Math.Max(1, spacing * LineThickness);

    private void DrawStaff(DrawingContext context, StaffLayout layout, double top, double signatureLine, double spacing)
    {
        var thickness = GetThickness(spacing);
        var linePen = new Pen(Brushes.Black, thickness);

        double X(double position) => SideMargin + position * spacing;
        double Y(double line) => LineY(top, line, spacing);

        for (var line = 1; line <= 5; line++)
        {
            context.DrawLine(linePen, new Point(X(0), Y(line)), new Point(X(layout.End), Y(line)));
        }

        foreach (var (code, line, x) in layout.Symbols)
        {
            StaffCanvas.DrawSymbol(context, code, X(x), line, spacing, Y);
        }

        foreach (var (item, bass, sign, x, width) in layout.Notes)
        {
            var note = item.Note;
            if (ShowNotes && item.IsVisible)
            {
                StaffCanvas.DrawNote(
                    context, note.Number, sign, note.RhythmicValue.Name, bass, X(x), spacing, Y, linePen,
                    item.IsHighlighted ? Brushes.Red : null);
            }

            if (ShowNames && item.Caption is { } caption)
            {
                var text = CreateText(caption, SignatureSize * spacing, FontWeight.Bold);
                context.DrawText(text, new Point(X(x + width / 2) - text.Width / 2, Y(signatureLine)));
            }
            else if (ShowNames)
            {
                StaffCanvas.DrawSignature(
                    context, note, NoteNameMode.Letter, TextElement.GetFontFamily(this), Brushes.Black,
                    X(x + width / 2), Y(signatureLine), SignatureSize * spacing, spacing);
            }
        }

        // KS2 RysujKreskeTaktowa
        foreach (var (x, kind) in layout.BarLines)
        {
            void DrawBar(double offset, double barWidth) => context.FillRectangle(
                Brushes.Black,
                new Rect(X(x) + offset * thickness, Y(5) - thickness / 2, barWidth * thickness, StaffHeight * spacing + thickness));

            DrawBar(0, 2);
            if (kind == SheetBarLine.Final)
            {
                DrawBar(4, 6);
            }
        }
    }

    private static void DrawMarks(DrawingContext context, SheetStaffRow row, StaffLayout layout, double top, double spacing)
    {
        var thickPen = new Pen(Brushes.Black, GetThickness(spacing) * 2);

        double X(double position) => SideMargin + position * spacing;
        double Y(double line) => LineY(top, line, spacing);

        // KS2 RysujDziubekPoltonowy
        foreach (var index in row.Semitones)
        {
            var note = layout.Notes[index];
            var start = note.X + note.Width - 1 / 3d;
            var end = layout.Notes[index + 1].X + 1 / 3d;
            var line = Math.Max(
                StaffCanvas.LineNumber(note.Item.Note.Number, note.Bass),
                StaffCanvas.LineNumber(layout.Notes[index + 1].Item.Note.Number, note.Bass)) - 1.4;
            var tip = new Point(X((start + end) / 2), Y(line - 1));
            DrawPolyline(context, thickPen, new Point(X(start), Y(line)), tip, new Point(X(end), Y(line)));
        }

        // KS2 RysujKlamreKwadratowa: oba końce przesunięte o pół szerokości ostatniej nuty
        foreach (var (first, last) in row.Brackets)
        {
            var half = layout.Notes[last].Width / 2;
            var start = X(layout.Notes[first].X + half);
            var end = X(layout.Notes[last].X + half);
            DrawPolyline(
                context, thickPen,
                new Point(start, Y(8.25)), new Point(start, Y(9)), new Point(end, Y(9)), new Point(end, Y(8.25)));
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
