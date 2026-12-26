using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Controls;

/// <summary>
/// Pięciolinia z miejscami o stałej szerokości (<see cref="SheetSlotsRow"/>). Położenia są liczone w odstępach między liniami
/// pięciolinii, od lewego górnego rogu wiersza.
/// </summary>
internal sealed class SlotStaff
{
    private const int StaffTopLine = 5;
    private const int MiddleLine = 3;
    private const double GapBeforeClef = 0.6;
    private const double GapAfterClef = 0.3;
    private const double GapAfterKeySigns = 0.8;
    private const double GapBeforeMetre = 0.4;
    private const double GapAtEnd = 0.8;
    private const double HeadReach = 0.6;
    private const double GapBeforeCaption = 0.2;
    private const double CaptionSize = 1.5;
    private const double CaptionHeight = 2;

    // Tło sąsiednich miejsc rozdziela wąski pasek
    private const double SlotMargin = 0.15;

    private readonly SheetSlotsRow _row;
    private readonly List<(string Code, double Line, double X, bool IsKeySign)> _symbols = new();
    private readonly List<(SheetSlot Slot, double Start, NoteStack Stack)> _slots = new();
    private readonly double _start;
    private readonly double _topLine;
    private readonly double _bottomLine;

    public SlotStaff(SheetSlotsRow row)
    {
        _row = row;
        var clef = row.Bass ? "klucz_f" : "klucz_g";
        var clefWidth = StaffCanvas.GetSymbolWidth(clef);
        if (row.Staff != SheetGrandStaff.None)
        {
            // Obie pięciolinie mają nuty jedna pod drugą
            _start = GrandStaff.BraceWidth;
            clefWidth = Math.Max(clefWidth, StaffCanvas.GetSymbolWidth(row.Bass ? "klucz_g" : "klucz_f"));
        }

        var (above, below) = StaffCanvas.GetSymbolReach(clef);
        _topLine = Math.Max(above, StaffCanvas.LineNumber(row.Range.To, row.Bass) + HeadReach);
        _bottomLine = Math.Min(-below, StaffCanvas.LineNumber(row.Range.From, row.Bass) - HeadReach);

        var position = _start + GapBeforeClef;
        _symbols.Add((clef, 0, position, false));
        position += clefWidth + GapAfterClef;
        var keySigns = position;
        var sign = row.Tonality.KeySign;
        foreach (var letter in row.Tonality.KeySignLetters)
        {
            _symbols.Add((sign, SheetCanvas.KeySignLine(letter, sign, row.Bass), position, true));
            position += StaffCanvas.GetSymbolWidth(sign);
        }

        position = Math.Max(
            position, keySigns + row.KeySignSpace * Math.Max(StaffCanvas.GetSymbolWidth("krzyzyk"), StaffCanvas.GetSymbolWidth("bemol")));
        if (row.Metre is { } metre)
        {
            var (beats, unit) = ($"metrum_{metre.Beats}", $"metrum_{metre.Unit}");
            var (beatsWidth, unitWidth) = (StaffCanvas.GetSymbolWidth(beats), StaffCanvas.GetSymbolWidth(unit));
            var width = Math.Max(beatsWidth, unitWidth);
            position += GapBeforeMetre;
            _symbols.Add((beats, StaffTopLine, position + (width - beatsWidth) / 2, false));
            _symbols.Add((unit, MiddleLine, position + (width - unitWidth) / 2, false));
            position += width;
        }

        position += GapAfterKeySigns;
        var accidentals = new Ks2AccidentalState(row.Tonality.KeySignFor);
        foreach (var slot in row.Slots)
        {
            var notes = slot.Notes.Select(item => (item, accidentals.Resolve(item.Note.Number, item.Note.Ks2ChromaticSign))).ToList();
            _slots.Add((slot, position, new NoteStack(notes, row.Bass, slot.Duration)));
            position += slot.Width;
            if (slot.EndLine != SheetBarLine.None)
            {
                accidentals.Reset();
            }
        }

        Width = position + (row.Slots.LastOrDefault()?.EndLine == SheetBarLine.None ? GapAtEnd : 0);
    }

    /// <summary>Szerokość bez marginesów arkusza.</summary>
    public double Width { get; }

    /// <summary>Zależy tylko od zakresu nut, więc wpisywanie i następne pytania nie zmieniają położenia pięciolinii.</summary>
    public double Height => _topLine - _bottomLine + (_row.Staff == SheetGrandStaff.Upper || !_row.HasCaptions ? 0 : GapBeforeCaption + CaptionHeight);

    /// <summary>Odległość od górnego brzegu wiersza do górnej linii pięciolinii.</summary>
    public double StaffTop => _topLine - StaffTopLine;

    /// <summary>Miejsca, w których można stawiać nuty.</summary>
    /// <param name="left">Lewy brzeg wiersza w pikselach.</param>
    /// <param name="top">Górny brzeg wiersza w pikselach.</param>
    /// <returns>Numer, obszar, środek i wysokość górnej linii pięciolinii.</returns>
    public IEnumerable<(int Index, Rect Area, double Center, double StaffTop)> GetPlaces(double left, double top, double spacing) => _slots
        .Where(item => item.Slot.Index is not null)
        .Select(item => (
            item.Slot.Index!.Value, GetArea(item.Slot, item.Start, left, top, spacing), left + (item.Start + item.Slot.Width / 2) * spacing,
            top + StaffTop * spacing));

    private Rect GetArea(SheetSlot slot, double start, double left, double top, double spacing) => new(
        left + (start + SlotMargin) * spacing, top, (slot.Width - 2 * SlotMargin) * spacing, (_topLine - _bottomLine) * spacing);

    /// <param name="getBrush">Kolor nuty; null to czarny.</param>
    /// <param name="upperStaff">Wysokość górnej linii pierwszej pięciolinii systemu, gdy ta jest druga.</param>
    public void Draw(
        DrawingContext context, double left, double top, double spacing, FontFamily fontFamily, Func<SheetNote, IBrush?> getBrush,
        IBrush activeBrush, IPen activePen, double? upperStaff = null)
    {
        var thickness = Math.Max(1, spacing * 0.09);
        var linePen = new Pen(Brushes.Black, thickness);
        double X(double position) => left + position * spacing;
        double Y(double line) => top + (_topLine - line) * spacing;

        foreach (var (slot, start, _) in _slots)
        {
            if (slot.Background is { } background)
            {
                context.DrawRectangle(new SolidColorBrush(Color.Parse(background)), null, GetArea(slot, start, left, top, spacing), 8, 8);
            }
        }

        for (var line = 1; line <= StaffTopLine; line++)
        {
            context.DrawLine(linePen, new Point(X(_start), Y(line)), new Point(X(Width), Y(line)));
        }

        // Kreski i klamra obejmują obie pięciolinie
        var barTop = upperStaff ?? Y(StaffTopLine);
        if (upperStaff is not null)
        {
            context.FillRectangle(Brushes.Black, new Rect(new Point(X(_start), barTop - thickness / 2), new Point(X(_start) + thickness, Y(1) + thickness / 2)));
            GrandStaff.DrawBrace(context, new Rect(new Point(X(0), barTop), new Point(X(_start - 0.25), Y(1))));
        }

        var keySignBrush = _row.KeySignColor is { } color ? new SolidColorBrush(Color.Parse(color)) : null;
        foreach (var (code, line, x, isKeySign) in _symbols)
        {
            StaffCanvas.DrawSymbol(context, code, X(x), line, spacing, Y, isKeySign ? keySignBrush : null);
        }

        foreach (var (slot, start, stack) in _slots)
        {
            var center = start + slot.Width / 2;
            stack.Draw(context, X(center), spacing, Y, linePen, getBrush, activeBrush, activePen);
            DrawBarLine(slot.EndLine, X(start + slot.Width));
            if (slot.Caption.Length > 0)
            {
                var width = slot.CaptionWidth ?? slot.Width;
                GrandStaff.DrawCaption(
                    context, slot.Caption, X(start + width / 2), Y(_bottomLine - GapBeforeCaption), CaptionSize * spacing, fontFamily,
                    maxWidth: (width - 4 * SlotMargin) * spacing, brush: slot.CaptionColor is { } captionColor ? new SolidColorBrush(Color.Parse(captionColor)) : null);
            }
        }

        void DrawBarLine(SheetBarLine kind, double x)
        {
            void Draw(double offset, double width) => context.FillRectangle(
                Brushes.Black, new Rect(new Point(x - (offset + width) * thickness, barTop - thickness / 2), new Point(x - offset * thickness, Y(1) + thickness / 2)));

            switch (kind)
            {
                case SheetBarLine.Single:
                    Draw(-1, 2);
                    break;
                case SheetBarLine.Final:
                    Draw(0, 6);
                    Draw(8, 2);
                    break;
            }
        }
    }
}
