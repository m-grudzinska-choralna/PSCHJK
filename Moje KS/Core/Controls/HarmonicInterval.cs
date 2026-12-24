using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Controls;

/// <summary>
/// Interwał w zapisie harmonicznym: dwie główki na wspólnej lasce. W prymie i sekundzie główki stoją po obu stronach laski,
/// niższa zawsze z lewej. Położenia są w odstępach między liniami pięciolinii, liczone od lewego brzegu interwału.
/// </summary>
internal sealed class HarmonicInterval
{
    private const double GapAfterSign = 0.3;
    private const double StemWidth = BeamGroup.StemWidth;
    private const double HeadReach = 0.52;

    // Rysunek całej nuty ma po bokach puste marginesy
    private const double WholeNoteMargin = 0.25;

    // O tyle dłuższa jest laska, gdy jej chorągiewka zachodziłaby na główkę stojącą po prawej stronie
    private const double ExtraStemForFlag = 1;

    private sealed record Head(string Symbol, double X, double Width, double Line, bool IsDisplaced);

    private readonly List<(string Sign, double X, double Line)> _signs = new();
    private readonly Head _lower;
    private readonly Head _upper;
    private readonly string _rhythm;
    private readonly int _transfer;
    private readonly bool _stemUp;
    private readonly double _stemX;

    // Linia, od której odmierzana jest laska z chorągiewką
    private readonly double _tailLine;

    /// <param name="lowerSign">Znak do narysowania przy niższej nucie, w nazwach KS2.</param>
    public HarmonicInterval(MusicNote lower, string lowerSign, MusicNote upper, string upperSign, bool bass)
    {
        // Przenośnik oktawowy obejmuje obie nuty, nawet jeśli potrzebuje go tylko jedna
        StaffCanvas.EffectiveLineNumber(lower.Number, bass, out var lowerTransfer);
        StaffCanvas.EffectiveLineNumber(upper.Number, bass, out var upperTransfer);
        _transfer = lowerTransfer != 0 ? lowerTransfer : upperTransfer;
        var lowerLine = StaffCanvas.LineNumber(lower.Number, bass) - 3.5 * _transfer;
        var upperLine = StaffCanvas.LineNumber(upper.Number, bass) - 3.5 * _transfer;

        // W prymie zwiększonej, np. c–cis, przy dwóch główkach na jednej wysokości potrzebne są oba znaki
        if (lower.Number == upper.Number && lower.ChromaticSign != upper.ChromaticSign && lowerSign == "brak")
        {
            lowerSign = lower.Ks2ChromaticSign == "brak" ? "kasownik" : lower.Ks2ChromaticSign;
        }

        HeadsStart = PlaceSigns(lowerSign, lowerLine, upperSign, upperLine);

        var value = lower.RhythmicValue;
        _rhythm = value.Name;
        _stemUp = BeamGroup.IsStemUp(new[] { lowerLine, upperLine });
        var isClose = upperLine - lowerLine < 1;
        if (!HasStem)
        {
            var width = StaffCanvas.GetSymbolWidth(_rhythm);
            _lower = new Head(_rhythm, HeadsStart, width, lowerLine, IsDisplaced: false);
            _upper = new Head(_rhythm, HeadsStart + (isClose ? width - 2 * WholeNoteMargin : 0), width, upperLine, isClose);
            Width = _upper.X + width;
            StemEnd = upperLine;
            return;
        }

        // Główka po lewej stronie laski pochodzi z nuty z laską w górę, a po prawej z nuty z laską w dół
        var rhythm = value.Flags > 0 ? StaffCanvas.NoteHead : _rhythm;
        var leftSymbol = StaffCanvas.GetNoteSymbol(rhythm, stemUp: true);
        var rightSymbol = StaffCanvas.GetNoteSymbol(rhythm, stemUp: false);
        var leftWidth = StaffCanvas.GetSymbolWidth(leftSymbol);
        var rightWidth = StaffCanvas.GetSymbolWidth(rightSymbol);
        var isLowerLeft = isClose || _stemUp;
        var isUpperLeft = !isClose && _stemUp;
        _stemX = HeadsStart + (isLowerLeft ? leftWidth - StemWidth : 0);
        _lower = CreateHead(isLowerLeft, lowerLine);
        _upper = CreateHead(isUpperLeft, upperLine);

        _tailLine = _stemUp ? upperLine + (isClose && value.Flags > 0 ? ExtraStemForFlag : 0) : lowerLine;
        StemEnd = StaffCanvas.GetStemEnd(_rhythm, _tailLine, _stemUp);
        Width = new[] { _lower.X + _lower.Width, _upper.X + _upper.Width, TailX + StaffCanvas.GetSymbolWidth(TailSymbol) }.Max();

        Head CreateHead(bool isLeft, double line) => isLeft
            ? new Head(leftSymbol, _stemX + StemWidth - leftWidth, leftWidth, line, IsDisplaced: !_stemUp)
            : new Head(rightSymbol, _stemX, rightWidth, line, IsDisplaced: _stemUp);
    }

    /// <summary>Lewy brzeg główek, za znakami chromatycznymi.</summary>
    public double HeadsStart { get; }

    public double Width { get; }

    /// <summary>Linia, na której kończy się laska.</summary>
    public double StemEnd { get; }

    /// <summary>Linia, do której w dół sięgają znaki chromatyczne.</summary>
    public double SignsBottom =>
        _signs.Select(item => item.Line - StaffCanvas.GetSymbolReach(item.Sign).Below).DefaultIfEmpty(_lower.Line).Min();

    private bool HasStem => _rhythm != "cala_nuta";

    private string TailSymbol => StaffCanvas.GetNoteSymbol(_rhythm, _stemUp);

    // Laska jest prawym brzegiem główki nuty z laską w górę, a lewym brzegiem nuty z laską w dół
    private double TailX => _stemUp ? _lower.X : _stemX;

    public void Draw(DrawingContext context, double left, double spacing, Func<double, double> toY, IPen linePen)
    {
        double X(double position) => left + position * spacing;

        foreach (var (sign, x, line) in _signs)
        {
            StaffCanvas.DrawSymbol(context, sign, X(x), line, spacing, toY);
        }

        foreach (var head in new[] { _lower, _upper })
        {
            StaffCanvas.DrawLedgerLines(context, head.Line, X(head.X), X(head.X + head.Width), spacing, toY, linePen);
            DrawHead(head);
        }

        if (HasStem)
        {
            DrawStem();
        }

        if (_transfer != 0)
        {
            StaffCanvas.DrawOctaveMark(
                context, _transfer, left - StaffCanvas.OctaveMarkBefore * spacing, X(HeadsStart + StaffCanvas.OctaveMarkAfter), spacing, toY, linePen);
        }

        void DrawHead(Head head)
        {
            if (!HasStem)
            {
                StaffCanvas.DrawSymbol(context, head.Symbol, X(head.X), head.Line, spacing, toY);
                return;
            }

            // Z rysunku nuty zostaje sama główka; po drugiej stronie laski także bez początku własnej laski
            var start = head.X + (head.IsDisplaced && _stemUp ? StemWidth : 0);
            var end = head.X + head.Width - (head.IsDisplaced && !_stemUp ? StemWidth : 0);
            DrawClipped(head.Symbol, head.X, head.Line, start, end, head.Line + HeadReach, head.Line - HeadReach);
        }

        void DrawStem()
        {
            var baseLine = _stemUp ? _lower.Line : _upper.Line;
            var joint = _tailLine + (_stemUp ? 1 : -1);
            context.FillRectangle(
                Brushes.Black, new Rect(new Point(X(_stemX), toY(baseLine)), new Point(X(_stemX + StemWidth), toY(joint))).Normalize());

            // Koniec laski z chorągiewką, bez główki
            var right = TailX + StaffCanvas.GetSymbolWidth(TailSymbol);
            if (_stemUp)
            {
                DrawClipped(TailSymbol, TailX, _tailLine, _stemX, right, StemEnd, _tailLine);
            }
            else
            {
                DrawClipped(TailSymbol, TailX, _tailLine, _stemX, right, _tailLine - HeadReach, StemEnd);
            }
        }

        void DrawClipped(string symbol, double x, double line, double start, double end, double top, double bottom)
        {
            using (context.PushClip(new Rect(new Point(X(start), toY(top)), new Point(X(end), toY(bottom)))))
            {
                StaffCanvas.DrawSymbol(context, symbol, X(x), line, spacing, toY);
            }
        }
    }

    // Znaki, które zachodziłyby na siebie, stoją obok siebie: znak wyższej nuty bliżej główek
    private double PlaceSigns(string lowerSign, double lowerLine, string upperSign, double upperLine)
    {
        var lowerWidth = GetSignWidth(lowerSign);
        var upperWidth = GetSignWidth(upperSign);
        var isSideBySide = lowerWidth > 0 && upperWidth > 0
            && upperLine - StaffCanvas.GetSymbolReach(upperSign).Below < lowerLine + StaffCanvas.GetSymbolReach(lowerSign).Above;
        var width = isSideBySide ? lowerWidth + upperWidth : Math.Max(lowerWidth, upperWidth);
        if (lowerWidth > 0)
        {
            _signs.Add((lowerSign, isSideBySide ? 0 : width - lowerWidth, lowerLine));
        }

        if (upperWidth > 0)
        {
            _signs.Add((upperSign, width - upperWidth, upperLine));
        }

        return width;
    }

    private static double GetSignWidth(string sign) => sign == "brak" ? 0 : StaffCanvas.GetSymbolWidth(sign) + GapAfterSign;
}
