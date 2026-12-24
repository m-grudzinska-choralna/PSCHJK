using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Controls;

/// <summary>
/// Całe nuty stojące jedna nad drugą, ze znakami chromatycznymi. W sekundzie wyższa główka stoi z prawej strony, a znaki, które
/// zachodziłyby na siebie, w osobnych kolumnach. Położenia są w odstępach między liniami, liczone od środka głównej kolumny główek.
/// </summary>
internal sealed class NoteStack
{
    private const string WholeNote = "cala_nuta";
    private const double GapAfterSigns = 0.3;
    private const double GapBetweenSigns = 0.12;

    // Rysunek całej nuty ma po bokach puste marginesy
    private const double WholeNoteMargin = 0.25;

    private sealed record Head(SheetNote Item, double Line, double Left);
    private sealed record PlacedSign(SheetNote Item, string Sign, double Line, double Left);

    private readonly List<Head> _heads = new();
    private readonly List<PlacedSign> _signs = new();
    private readonly double _headWidth = StaffCanvas.GetSymbolWidth(WholeNote);

    /// <param name="notes">Nuty od najniższej, każda ze znakiem do narysowania w nazwach KS2.</param>
    public NoteStack(IReadOnlyList<(SheetNote Item, string Sign)> notes, bool bass)
    {
        double GetLine(SheetNote item) => StaffCanvas.LineNumber(item.Note.Number, bass);

        var isPreviousMoved = false;
        double? previous = null;
        foreach (var (item, _) in notes)
        {
            var line = GetLine(item);
            var isMoved = previous is { } lower && line - lower < 1 && !isPreviousMoved;
            _heads.Add(new Head(item, line, -_headWidth / 2 + (isMoved ? _headWidth - 2 * WholeNoteMargin : 0)));
            (previous, isPreviousMoved) = (line, isMoved);
        }

        // Znaki rozmieszcza się na przemian od góry i od dołu, każdy jak najbliżej główek
        var columns = new List<List<(string Sign, double Line, SheetNote Item)>>();
        foreach (var (item, sign) in Alternate(notes.Where(note => note.Sign != "brak").ToList()))
        {
            var line = GetLine(item);
            var (above, below) = StaffCanvas.GetSymbolReach(sign);
            var column = columns.Find(signs => signs.All(other =>
            {
                var reach = StaffCanvas.GetSymbolReach(other.Sign);
                return line - below >= other.Line + reach.Above || line + above <= other.Line - reach.Below;
            }));
            if (column is null)
            {
                columns.Add(column = new List<(string, double, SheetNote)>());
            }

            column.Add((sign, line, item));
        }

        var right = -_headWidth / 2 + WholeNoteMargin - GapAfterSigns;
        foreach (var column in columns)
        {
            foreach (var (sign, line, item) in column)
            {
                _signs.Add(new PlacedSign(item, sign, line, right - StaffCanvas.GetSymbolWidth(sign)));
            }

            right -= column.Max(item => StaffCanvas.GetSymbolWidth(item.Sign)) + GapBetweenSigns;
        }
    }

    /// <summary>Lewy brzeg znaków i główek.</summary>
    public double Left => _signs.Select(sign => sign.Left).Append(-_headWidth / 2).Min();

    /// <summary>Prawy brzeg główek.</summary>
    public double Right => _heads.Select(head => head.Left + _headWidth).DefaultIfEmpty(_headWidth / 2).Max();

    /// <param name="getBrush">Kolor nuty; null to czarny.</param>
    public void Draw(
        DrawingContext context, double center, double spacing, Func<double, double> toY, IPen linePen, Func<SheetNote, IBrush?> getBrush,
        IBrush activeBrush, IPen activePen)
    {
        const double margin = 0.15;
        double X(double position) => center + position * spacing;

        // Obwódka pod nutą, żeby jej nie zasłaniała
        foreach (var head in _heads.Where(head => head.Item.IsActive))
        {
            var left = _signs.Where(sign => sign.Item == head.Item).Select(sign => sign.Left).Append(head.Left).Min();
            var area = new Rect(
                new Point(X(left - margin), toY(head.Line + 0.5 + margin)), new Point(X(head.Left + _headWidth + margin), toY(head.Line - 0.5 - margin)));
            context.DrawRectangle(activeBrush, activePen, area, 6, 6);
        }

        foreach (var head in _heads)
        {
            StaffCanvas.DrawLedgerLines(
                context, head.Line, X(-_headWidth / 2), X(head.Left + _headWidth), spacing, toY, linePen);
        }

        foreach (var sign in _signs)
        {
            StaffCanvas.DrawSymbol(context, sign.Sign, X(sign.Left), sign.Line, spacing, toY, getBrush(sign.Item));
        }

        foreach (var head in _heads)
        {
            StaffCanvas.DrawSymbol(context, WholeNote, X(head.Left), head.Line, spacing, toY, getBrush(head.Item));
        }
    }

    private static IEnumerable<T> Alternate<T>(IReadOnlyList<T> items)
    {
        for (int bottom = 0, top = items.Count - 1; bottom <= top; bottom++, top--)
        {
            yield return items[top];
            if (bottom < top)
            {
                yield return items[bottom];
            }
        }
    }
}
