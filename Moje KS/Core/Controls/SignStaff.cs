using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Controls;

/// <summary>
/// Znak w krótkim przykładzie nutowym (<see cref="SheetSignRow"/>). Nuty są czarne, a sam znak kolorowy. Położenia są liczone w odstępach
/// między liniami pięciolinii, od lewego górnego rogu wiersza.
/// </summary>
internal sealed class SignStaff
{
    private const double TopLine = 9;
    private const double BottomLine = -2.6;
    private const double CaptionHeight = 2;

    private const double Margin = 1.2;
    private const double NoteStep = 3;
    private const double SignGap = 0.3;
    private const double DotGap = 0.35;
    private const double BarGap = 1;
    private const double ClefGap = 0.9;

    /// <summary>Taka sama dla wszystkich znaków, tak jak <see cref="Height"/>.</summary>
    public const double Width = 14.5;

    private const string Sharp = "krzyzyk";

    private static readonly IBrush SignBrush = new SolidColorBrush(Color.Parse("#1257D6")).ToImmutable();

    private readonly SheetSignRow _row;
    private readonly List<(SignItem Item, double X)> _items = new();

    public SignStaff(SheetSignRow row)
    {
        _row = row;
        var items = SignExample.GetItems(row.Code);

        // Za kreską końcową nie ma już nic, a wolne miejsce dzieli się po równo między nuty
        var end = items[^1].Kind is SignItemKind.FinalBarLine or SignItemKind.RepeatBarLine ? 0 : Margin / 2;
        var space = (Width - Margin - end - items.Sum(GetAdvance)) / items.Count(item => item.Kind == SignItemKind.Note);
        var position = Margin;
        foreach (var item in items)
        {
            _items.Add((item, position));
            position += GetAdvance(item) + (item.Kind == SignItemKind.Note ? space : 0);
        }
    }

    /// <summary>Taka sama dla wszystkich znaków, żeby pięciolinia nie skakała między pytaniami.</summary>
    public static double Height => TopLine - BottomLine + CaptionHeight;

    private static double GetAdvance(SignItem item) => item.Kind switch
    {
        SignItemKind.Note => GetSignWidth(item) + NoteStep + item.Dots * (DotGap + StaffCanvas.DotSize) / 2,
        SignItemKind.TrebleClef => StaffCanvas.GetSymbolWidth("klucz_g") + ClefGap,
        SignItemKind.BassClef => StaffCanvas.GetSymbolWidth("klucz_f") + ClefGap,
        SignItemKind.BarLine => BarGap,
        SignItemKind.RepeatBarLine => 1.6,
        SignItemKind.FinalBarLine => 0.8,
        _ => MusicGlyphs.GetWidth("bar-repeat") + 2 * BarGap
    };

    private static double GetSignWidth(SignItem item) => item.Sign is null ? 0 : StaffCanvas.GetSymbolWidth(GetSymbol(item.Sign)) + SignGap;

    private static string GetSymbol(string sign) => sign switch
    {
        "sharp" => Sharp,
        "flat" => "bemol",
        "double-sharp" => "podwojny_krzyzyk",
        "double-flat" => "podwojny_bemol",
        _ => "kasownik"
    };

    public void Draw(DrawingContext context, double left, double top, double spacing, FontFamily fontFamily)
    {
        var thickness = Math.Max(1, spacing * 0.09);
        var linePen = new Pen(Brushes.Black, thickness);
        double X(double position) => left + position * spacing;
        double Y(double line) => top + (TopLine - line) * spacing;

        for (var line = 1; line <= 5; line++)
        {
            context.DrawLine(linePen, new Point(X(0), Y(line)), new Point(X(Width), Y(line)));
        }

        var notes = new List<PlacedNote>();
        foreach (var (item, x) in _items)
        {
            switch (item.Kind)
            {
                case SignItemKind.Note:
                    notes.Add(DrawNote(context, item, x, X, Y, spacing, isLast: item == _items.Last(other => other.Item.Kind == SignItemKind.Note).Item));
                    break;
                case SignItemKind.TrebleClef or SignItemKind.BassClef:
                    StaffCanvas.DrawSymbol(context, item.Kind == SignItemKind.TrebleClef ? "klucz_g" : "klucz_f", X(x), 0, spacing, Y, SignBrush);
                    break;
                case SignItemKind.BarRepeat:
                    MusicGlyphs.Draw(context, "bar-repeat", SignBrush, X(x + BarGap / 2), Y(3), spacing);
                    break;
                default:
                    DrawBarLine(context, item.Kind, X(x), Y, spacing, thickness);
                    break;
            }
        }

        DrawSign(context, notes, X, Y, spacing, fontFamily);
        if (_row.Caption.Length > 0)
        {
            // Podpis stoi pod nutami, także wtedy, gdy długa nazwa nie mieści się w szerokości przykładu
            GrandStaff.DrawCaption(
                context, _row.Caption, X(Width / 2), Y(BottomLine), 1.6 * spacing, fontFamily, maxWidth: Width * spacing);
        }
    }

    /// <param name="Center">Środek główki.</param>
    /// <param name="IsUp">Laska idzie w górę.</param>
    private sealed record PlacedNote(double Line, double Left, double Center, double Right, bool IsUp);

    private PlacedNote DrawNote(
        DrawingContext context, SignItem item, double x, Func<double, double> toX, Func<double, double> toY, double spacing, bool isLast)
    {
        var isUp = item.Line < 3;
        if (item.Sign is { } sign)
        {
            // W przykładzie z kasownikiem pierwszy krzyżyk tylko pokazuje, co kasownik odwołuje
            var isAsked = _row.Code != "natural" || isLast;
            StaffCanvas.DrawSymbol(context, GetSymbol(sign), toX(x), item.Line, spacing, toY, isAsked ? SignBrush : Brushes.Black);
            x += GetSignWidth(item);
        }

        StaffCanvas.DrawSymbol(context, StaffCanvas.GetNoteSymbol(item.Rhythm, isUp), toX(x), item.Line, spacing, toY, Brushes.Black);
        var head = StaffCanvas.GetSymbolWidth(item.Rhythm == "cala_nuta" ? item.Rhythm : isUp ? "glowka_w_gore" : "glowka_w_dol");
        for (var dot = 0; dot < item.Dots; dot++)
        {
            // Kropka nuty na linii stoi w polu nad nią
            StaffCanvas.DrawDot(
                context, SignBrush, toX(x + head + DotGap + dot * (StaffCanvas.DotSize + DotGap / 2)), toY(item.Line % 1 == 0 ? item.Line + 0.5 : item.Line), spacing);
        }

        return new PlacedNote(item.Line, x, x + head / 2, x + head, isUp);
    }

    private void DrawBarLine(DrawingContext context, SignItemKind kind, double x, Func<double, double> toY, double spacing, double thickness)
    {
        var isAsked = (_row.Code, kind) is ("repeat" or "volta", SignItemKind.RepeatBarLine) or ("final", SignItemKind.FinalBarLine);
        var brush = isAsked ? SignBrush : Brushes.Black;
        void Fill(double offset, double width) => context.FillRectangle(
            brush, new Rect(new Point(x + offset * spacing, toY(5) - thickness / 2), new Point(x + (offset + width) * spacing, toY(1) + thickness / 2)));

        switch (kind)
        {
            case SignItemKind.BarLine:
                Fill(0, 0.16);
                break;
            default:
                Fill(0, 0.16);
                Fill(0.4, 0.5);
                break;
        }

        if (kind == SignItemKind.RepeatBarLine)
        {
            StaffCanvas.DrawDot(context, brush, x - 0.75 * spacing, toY(3.5), spacing);
            StaffCanvas.DrawDot(context, brush, x - 0.75 * spacing, toY(2.5), spacing);
        }
    }

    private void DrawSign(
        DrawingContext context, IReadOnlyList<PlacedNote> notes, Func<double, double> toX, Func<double, double> toY, double spacing, FontFamily fontFamily)
    {
        const double above = 6.3;
        var pen = new Pen(SignBrush, 0.22 * spacing, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
        switch (_row.Code)
        {
            case "volta":
                DrawVolta(notes[2].Left - 0.8, GetBarLine(1) + 0.9, "1.", isClosed: true);
                DrawVolta(GetBarLine(1) + 1.3, Width, "2.", isClosed: false);
                break;

            case "da-capo":
                Write("Fine", GetBarLine(0) + 0.2, above);
                Write("D.C. al Fine", Width, BottomLine);
                break;

            case "segno" or "coda":
                MusicGlyphs.Draw(context, _row.Code, SignBrush, toX(notes[0].Left - 0.4), toY(_row.Code == "coda" ? above - 0.3 : above), 0.8 * spacing);
                break;

            case "tie":
                DrawArc(notes[0].Center + 0.5, notes[1].Center - 0.5, 3.9, 1.1);
                break;

            case "legato":
                DrawArc(notes[0].Center, notes[^1].Center, 5.6, 1.8);
                break;

            case "fermata":
                MusicGlyphs.Draw(context, "fermata", SignBrush, toX(notes[^1].Center - MusicGlyphs.GetWidth("fermata") / 2), toY(above), spacing);
                break;

            case "staccato":
                foreach (var note in notes)
                {
                    StaffCanvas.DrawDot(context, SignBrush, toX(note.Center - StaffCanvas.DotSize / 2), toY(GetHeadSide(note)), spacing);
                }

                break;

            case "tenuto":
                foreach (var note in notes)
                {
                    context.DrawLine(pen, new Point(toX(note.Center - 0.6), toY(GetHeadSide(note))), new Point(toX(note.Center + 0.6), toY(GetHeadSide(note))));
                }

                break;

            case "accent":
                var accented = notes[SignExample.AccentedNote];
                MusicGlyphs.Draw(context, "accent", SignBrush, toX(accented.Center - MusicGlyphs.GetWidth("accent") / 2), toY(5.7), spacing);
                break;

            case "crescendo" or "diminuendo":
                DrawHairpin(notes[0].Left, notes[^1].Right, isOpening: _row.Code == "crescendo");
                break;

            case "octave-up" or "octave-down":
                DrawOctaveMark(isUp: _row.Code == "octave-up");
                break;

            case "tremolo":
                foreach (var note in notes)
                {
                    // Kreska przez środek laski
                    var x = note.IsUp ? note.Right - 0.05 : note.Left + 0.05;
                    var y = note.Line + (note.IsUp ? 1.9 : -1.9);
                    context.DrawLine(new Pen(SignBrush, 0.5 * spacing), new Point(toX(x - 0.8), toY(y - 0.25)), new Point(toX(x + 0.8), toY(y + 0.25)));
                }

                break;

            case var code when MusicGlyphs.Has(code) && code != "bar-repeat":
                MusicGlyphs.Draw(context, code, SignBrush, toX(notes[0].Left), toY(-1.4), 1.25 * spacing);
                break;
        }

        // Kropka albo kreska artykulacji stoi przy główce, po stronie bez laski
        static double GetHeadSide(PlacedNote note) => note.IsUp ? Math.Min(note.Line - 1, 0.5) : Math.Max(note.Line + 1, 5.5);

        double GetBarLine(int index) => _items.Where(item => item.Item.Kind is not SignItemKind.Note).ElementAt(index).X;

        void DrawVolta(double start, double end, string number, bool isClosed)
        {
            const double high = 7.9;
            const double low = 6.2;
            var points = new List<Point> { new(toX(start), toY(low)), new(toX(start), toY(high)), new(toX(end), toY(high)) };
            if (isClosed)
            {
                points.Add(new(toX(end), toY(low)));
            }

            for (var index = 1; index < points.Count; index++)
            {
                context.DrawLine(pen, points[index - 1], points[index]);
            }

            var text = CreateText(number, 1.5, FontStyle.Normal);
            context.DrawText(text, new Point(toX(start + 0.45), toY(high) + 0.1 * spacing));
        }

        void Write(string words, double end, double line)
        {
            var text = CreateText(words, 1.7, FontStyle.Italic);
            context.DrawText(text, new Point(toX(end) - text.Width, toY(line) - text.Height));
        }

        FormattedText CreateText(string words, double size, FontStyle style) => new(
            words, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(fontFamily, style, FontWeight.Bold), size * spacing, SignBrush);

        // Najgrubszy pośrodku, tak jak łuki w dyktandach
        void DrawArc(double start, double end, double line, double height)
        {
            const double thickness = 0.28;
            Point ToPoint(double part, double rise) => new(toX(start + part * (end - start)), toY(line + rise));
            var (outer, inner) = (height * 4 / 3, (height - thickness) * 4 / 3);
            var geometry = new StreamGeometry();
            using (var stream = geometry.Open())
            {
                stream.BeginFigure(ToPoint(0, 0), isFilled: true);
                stream.CubicBezierTo(ToPoint(0.2, outer), ToPoint(0.8, outer), ToPoint(1, 0));
                stream.CubicBezierTo(ToPoint(0.78, inner), ToPoint(0.22, inner), ToPoint(0, 0));
                stream.EndFigure(isClosed: true);
            }

            context.DrawGeometry(SignBrush, null, geometry);
        }

        void DrawHairpin(double start, double end, bool isOpening)
        {
            const double center = -0.9;
            const double half = 0.8;
            var (narrow, wide) = isOpening ? (start, end) : (end, start);
            context.DrawLine(pen, new Point(toX(narrow), toY(center)), new Point(toX(wide), toY(center + half)));
            context.DrawLine(pen, new Point(toX(narrow), toY(center)), new Point(toX(wide), toY(center - half)));
        }

        void DrawOctaveMark(bool isUp)
        {
            // Napis stoi po tej stronie pięciolinii, w którą przenosi, a kreska kończy się ząbkiem skierowanym do nut
            var baseline = isUp ? 6.3 : -1.9;
            var line = isUp ? 7.6 : -1.7;
            var start = notes[0].Left - 0.3;
            var end = notes[^1].Right + 0.5;
            MusicGlyphs.Draw(context, "8va", SignBrush, toX(start), toY(baseline), spacing);
            var dashed = new Pen(SignBrush, 0.18 * spacing, new DashStyle(new double[] { 4, 3 }, 0));
            context.DrawLine(dashed, new Point(toX(start + MusicGlyphs.GetWidth("8va") + 0.4), toY(line)), new Point(toX(end), toY(line)));
            context.DrawLine(pen, new Point(toX(end), toY(line)), new Point(toX(end), toY(line + (isUp ? -1 : 1))));
        }
    }
}
