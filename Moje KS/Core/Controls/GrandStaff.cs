using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Controls;

/// <summary>
/// Akordy w całych nutach na dwóch pięcioliniach spiętych klamrą, z oznaczeniami funkcji pod spodem.
/// Położenia są liczone w odstępach między liniami pięciolinii, od lewego górnego rogu systemu.
/// </summary>
internal sealed class GrandStaff
{
    private const double StaffHeight = 4;

    // Klucz wiolinowy wystaje ponad pięciolinię
    private const double GapAbove = 2.6;
    private const double GapBetweenStaves = 5.2;

    // Najniższy bas to C wielkie na drugiej linii dodanej
    private const double GapBeforeCaption = 2.7;
    private const double CaptionSize = 1.5;
    private const double CaptionHeight = 2.2;

    internal const double BraceWidth = 1.1;
    private const double GapBeforeClef = 0.6;
    private const double GapAfterClef = 0.3;
    private const double GapAfterKeySigns = 1.8;
    private const double GapAfterSign = 0.3;
    private const double GapAfterChord = 3;

    // Rysunek całej nuty ma po bokach puste marginesy
    private const double WholeNoteMargin = 0.25;

    private const string WholeNote = "cala_nuta";

    private const double TrebleTop = GapAbove;
    private const double BassTop = TrebleTop + StaffHeight + GapBetweenStaves;

    /// <summary>Stała, żeby kolejne przykłady nie zmieniały położenia pięciolinii.</summary>
    public const double Height = BassTop + StaffHeight + GapBeforeCaption + CaptionHeight;

    private sealed record Symbol(string Code, double X, double Line, bool Bass);

    private readonly List<Symbol> _symbols = new();
    private readonly List<Symbol> _heads = new();
    private readonly List<(string Text, double Center)> _captions = new();
    private readonly double _end;

    public GrandStaff(SheetChordsRow row)
    {
        var position = BraceWidth + GapBeforeClef;
        _symbols.Add(new Symbol("klucz_g", position, 0, Bass: false));
        _symbols.Add(new Symbol("klucz_f", position, 0, Bass: true));
        position += Math.Max(StaffCanvas.GetSymbolWidth("klucz_g"), StaffCanvas.GetSymbolWidth("klucz_f")) + GapAfterClef;
        var sign = row.Tonality.KeySign;
        foreach (var letter in row.Tonality.KeySignLetters)
        {
            _symbols.Add(new Symbol(sign, position, SheetCanvas.KeySignLine(letter, sign, bass: false), Bass: false));
            _symbols.Add(new Symbol(sign, position, SheetCanvas.KeySignLine(letter, sign, bass: true), Bass: true));
            position += StaffCanvas.GetSymbolWidth(sign);
        }

        position += GapAfterKeySigns;
        foreach (var chord in row.Chords)
        {
            position = AddChord(row.Tonality, chord, position) + GapAfterChord;
        }

        _end = position - GapAfterChord / 2;
    }

    /// <summary>Szerokość bez marginesów arkusza.</summary>
    public double Width => _end;

    // Każdy akord stoi jak w osobnym takcie, więc znak chromatyczny jest przy nim powtarzany
    private double AddChord(Tonality tonality, SheetChord chord, double start)
    {
        var accidentals = new Ks2AccidentalState(tonality.KeySignFor);
        var signs = chord.Upper.Select(note => (Note: note, Bass: false)).Append((Note: chord.Bass, Bass: true))
            .Select(item => (item.Note, item.Bass, Sign: accidentals.Resolve(item.Note.Number, item.Note.Ks2ChromaticSign)))
            .Where(item => item.Sign != "brak")
            .ToList();

        // W triadzie i D7 najwyżej jedna nuta, podwyższony VII stopień, ma znak, więc znaki nie zachodzą na siebie
        var signWidth = signs.Select(item => StaffCanvas.GetSymbolWidth(item.Sign) + GapAfterSign).DefaultIfEmpty(0).Max();
        foreach (var (note, bass, sign) in signs)
        {
            _symbols.Add(new Symbol(
                sign, start + signWidth - GapAfterSign - StaffCanvas.GetSymbolWidth(sign), StaffCanvas.LineNumber(note.Number, bass), bass));
        }

        var width = StaffCanvas.GetSymbolWidth(WholeNote);
        var left = start + signWidth;
        var end = left + width;
        _heads.Add(new Symbol(WholeNote, left, StaffCanvas.LineNumber(chord.Bass.Number, bass: true), Bass: true));
        var isPreviousMoved = false;
        double? previous = null;
        foreach (var note in chord.Upper)
        {
            // W sekundzie wyższa główka stoi obok niższej
            var line = StaffCanvas.LineNumber(note.Number, bass: false);
            var isMoved = previous is { } lower && line - lower < 1 && !isPreviousMoved;
            var x = left + (isMoved ? width - 2 * WholeNoteMargin : 0);
            _heads.Add(new Symbol(WholeNote, x, line, Bass: false));
            end = Math.Max(end, x + width);
            (previous, isPreviousMoved) = (line, isMoved);
        }

        _captions.Add((chord.Caption, left + width / 2));
        return end;
    }

    /// <param name="left">Lewy brzeg systemu w pikselach.</param>
    /// <param name="top">Górny brzeg systemu w pikselach.</param>
    public void Draw(DrawingContext context, double left, double top, double spacing, FontFamily fontFamily)
    {
        var thickness = Math.Max(1, spacing * 0.09);
        var linePen = new Pen(Brushes.Black, thickness);
        double X(double position) => left + position * spacing;
        double Y(double line, bool bass) => top + ((bass ? BassTop : TrebleTop) + 5 - line) * spacing;

        foreach (var bass in new[] { false, true })
        {
            for (var line = 1; line <= 5; line++)
            {
                context.DrawLine(linePen, new Point(X(BraceWidth), Y(line, bass)), new Point(X(_end), Y(line, bass)));
            }
        }

        foreach (var symbol in _symbols)
        {
            StaffCanvas.DrawSymbol(context, symbol.Code, X(symbol.X), symbol.Line, spacing, line => Y(line, symbol.Bass));
        }

        foreach (var head in _heads)
        {
            var right = head.X + StaffCanvas.GetSymbolWidth(head.Code);
            StaffCanvas.DrawLedgerLines(context, head.Line, X(head.X), X(right), spacing, line => Y(line, head.Bass), linePen);
            StaffCanvas.DrawSymbol(context, head.Code, X(head.X), head.Line, spacing, line => Y(line, head.Bass));
        }

        // Wspólne kreski na początku i na końcu obejmują obie pięciolinie
        void DrawBar(double x, double width) => context.FillRectangle(
            Brushes.Black, new Rect(new Point(x, Y(5, bass: false) - thickness / 2), new Point(x + width, Y(1, bass: true) + thickness / 2)));

        DrawBar(X(BraceWidth), thickness);
        DrawBar(X(_end) - 10 * thickness, 2 * thickness);
        DrawBar(X(_end) - 6 * thickness, 6 * thickness);
        DrawBrace(context, new Rect(new Point(X(0), Y(5, bass: false)), new Point(X(BraceWidth - 0.25), Y(1, bass: true))));
        foreach (var (text, center) in _captions)
        {
            DrawCaption(context, text, X(center), Y(1, bass: true) + GapBeforeCaption * spacing, CaptionSize * spacing, fontFamily);
        }
    }

    // Klamra jest najgrubsza w połowie każdego z dwóch łuków
    internal static void DrawBrace(DrawingContext context, Rect area)
    {
        Point At(double x, double y) => new(area.Left + x * area.Width, area.Top + y * area.Height);
        var geometry = new StreamGeometry();
        using (var stream = geometry.Open())
        {
            stream.BeginFigure(At(1, 0), isFilled: true);
            stream.CubicBezierTo(At(-0.5, 0.14), At(1.05, 0.38), At(0, 0.5));
            stream.CubicBezierTo(At(1.05, 0.62), At(-0.5, 0.86), At(1, 1));
            stream.CubicBezierTo(At(0.15, 0.86), At(1.6, 0.62), At(0, 0.5));
            stream.CubicBezierTo(At(1.6, 0.38), At(0.15, 0.14), At(1, 0));
            stream.EndFigure(isClosed: true);
        }

        context.DrawGeometry(Brushes.Black, null, geometry);
    }

    /// <summary>
    /// Oznaczenie funkcji albo zwykły podpis. Cyfry z „D7” i „D6/5” pisze się mniejsze: samą u góry, a dwie jedną nad drugą.
    /// Stopień z „TVI” stoi u dołu.
    /// </summary>
    /// <param name="maxWidth">Dłuższy podpis jest pisany mniejszą czcionką.</param>
    internal static void DrawCaption(
        DrawingContext context, string caption, double center, double top, double size, FontFamily fontFamily,
        double maxWidth = double.PositiveInfinity, IBrush? brush = null)
    {
        const double indexScale = 0.68;
        const double pairScale = 0.6;
        const int symbolLength = 1;

        // Stopień gamy, np. „VI”, i nazwa nuty, np. „des¹”, to nie funkcje
        var symbol = caption.StartsWith('°') ? symbolLength + 1 : symbolLength;
        var isFunction = caption.Length > symbol && caption[symbol - 1] is 'T' or 'S' or 'D' && caption[symbol] is 'V' or (>= '2' and <= '7');
        var main = Create(isFunction ? caption[..symbol] : caption, size);
        var digits = isFunction ? caption[symbol..].Split('/') : Array.Empty<string>();
        var indexes = digits.Select(text => Create(text, size * (digits.Length > 1 ? pairScale : indexScale))).ToList();
        var width = main.Width + indexes.Select(index => index.Width).DefaultIfEmpty(0).Max();
        if (width > maxWidth)
        {
            // Mniejszy podpis zostaje na wysokości pozostałych
            var smaller = size * maxWidth / width;
            DrawCaption(context, caption, center, top + (size - smaller) / 2, smaller, fontFamily, brush: brush);
            return;
        }

        var left = center - width / 2;
        context.DrawText(main, new Point(left, top));
        for (var number = 0; number < indexes.Count; number++)
        {
            var index = indexes[number];
            var bottom = top + main.Height - index.Height * 0.85;
            var isRaised = number == 0 && (digits.Length > 1 || digits[0] != "VI");
            context.DrawText(index, new Point(left + main.Width, isRaised ? top - 0.07 * size : digits.Length > 1 ? bottom - 0.05 * size : bottom));
        }

        FormattedText Create(string text, double fontSize) => new(
            text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(fontFamily, FontStyle.Normal, FontWeight.Bold), fontSize, brush ?? Brushes.Black);
    }
}
