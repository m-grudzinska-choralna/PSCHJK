using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Controls;

/// <param name="X">Lewa krawędź laski.</param>
/// <param name="Line">Linia, na której leży główka.</param>
internal sealed record BeamedNote(SheetNote Item, double X, double Line);

/// <summary>
/// Grupa rytmiczna: laski i belki nut, które mają już narysowane główki. Położenia są w odstępach między liniami pięciolinii.
/// </summary>
internal sealed class BeamGroup
{
    public const double StemWidth = 0.121;

    private const double MiddleLine = 3;
    private const double ShortestStem = 3.2;
    private const double BeamThickness = 0.5;
    private const double BeamDistance = 0.75;
    private const double HookLength = 1.1;
    private const double MaxRise = 1;
    private const double MaxSlope = 0.2;

    private readonly IReadOnlyList<BeamedNote> _notes;
    private readonly bool _stemUp;

    // Zewnętrzna krawędź skrajnej belki. Wysokości rosną w stronę belki, więc wzory są takie same dla lasek w górę i w dół.
    private readonly double _firstHeight;
    private readonly double _slope;

    public BeamGroup(IReadOnlyList<BeamedNote> notes, bool stemUp)
    {
        _notes = notes;
        _stemUp = stemUp;

        var heights = notes.Select(note => ToHeight(note.Line)).ToList();
        var width = notes[^1].X - notes[0].X;
        var maxRise = Math.Min(MaxRise, MaxSlope * width);

        // Belka biegnie za melodią, ale płasko, jeśli środkowa nuta jest bliżej niej niż obie skrajne
        var rise = heights.Max() > Math.Max(heights[0], heights[^1])
            ? 0
            : Math.Clamp((heights[^1] - heights[0]) / 2, -maxRise, maxRise);
        _slope = rise / width;

        // Trzecia i czwarta belka przedłużają laskę, a laski nut na liniach dodanych sięgają środkowej linii
        var stemLength = ShortestStem + BeamDistance * Math.Max(0, notes.Max(note => note.Item.Note.RhythmicValue.Flags) - 2);
        _firstHeight = notes.Zip(
            heights,
            (note, height) => Math.Max(height + stemLength, ToHeight(MiddleLine)) - _slope * (note.X - notes[0].X)).Max();
    }

    /// <summary>Linie, do których sięgają laski.</summary>
    public IEnumerable<double> StemEnds => _notes.Select(note => ToLine(GetHeight(note.X)));

    /// <summary>Miejsce nad środkiem belki albo pod nim.</summary>
    public (double X, double Line) Middle
    {
        get
        {
            var x = (_notes[0].X + _notes[^1].X + StemWidth) / 2;
            return (x, ToLine(GetHeight(x)));
        }
    }

    /// <summary>O kierunku lasek decyduje nuta najdalsza od środkowej linii, a przy równych odległościach większość.</summary>
    public static bool IsStemUp(IReadOnlyCollection<double> lines)
    {
        var below = MiddleLine - lines.Min();
        var above = lines.Max() - MiddleLine;
        return below != above ? below > above : lines.Count(line => line < MiddleLine) > lines.Count(line => line > MiddleLine);
    }

    public void Draw(DrawingContext context, Func<SheetNote, IBrush> getBrush, Func<double, double> toX, Func<double, double> toY)
    {
        for (var index = 0; index < _notes.Count; index++)
        {
            var note = _notes[index];
            var brush = getBrush(note.Item);
            var stemEnd = GetHeight(note.X + StemWidth / 2) - BeamThickness / 2;
            context.FillRectangle(brush, new Rect(
                new Point(toX(note.X), toY(note.Line)), new Point(toX(note.X + StemWidth), toY(ToLine(stemEnd)))).Normalize());

            var isLast = index == _notes.Count - 1;
            var fromPrevious = index == 0 ? 0 : _notes[index - 1].Item.BeamsToNext;
            var toNext = isLast ? 0 : note.Item.BeamsToNext;
            for (var level = 0; level < note.Item.Note.RhythmicValue.Flags; level++)
            {
                if (level < toNext)
                {
                    var next = _notes[index + 1];
                    var isSameColor = getBrush(next.Item) == brush;
                    DrawBeam(isSameColor ? brush : Brushes.Black, level, note.X, next.X + StemWidth);
                }
                else if (level >= fromPrevious)
                {
                    // Belka bez pary leży po stronie, z której nutę łączy więcej belek
                    var isLeft = isLast || (index > 0 && (fromPrevious == toNext ? note.Item.HookLeft : fromPrevious > toNext));
                    DrawBeam(
                        brush, level, isLeft ? note.X + StemWidth - HookLength : note.X, isLeft ? note.X + StemWidth : note.X + HookLength);
                }
            }
        }

        void DrawBeam(IBrush brush, int level, double start, double end)
        {
            Point ToPoint(double x, double depth) => new(toX(x), toY(ToLine(GetHeight(x) - level * BeamDistance - depth)));

            var geometry = new StreamGeometry();
            using (var stream = geometry.Open())
            {
                stream.BeginFigure(ToPoint(start, 0), isFilled: true);
                stream.LineTo(ToPoint(end, 0));
                stream.LineTo(ToPoint(end, BeamThickness));
                stream.LineTo(ToPoint(start, BeamThickness));
                stream.EndFigure(isClosed: true);
            }

            context.DrawGeometry(brush, null, geometry);
        }
    }

    private double GetHeight(double x) => _firstHeight + _slope * (x - _notes[0].X);

    private double ToHeight(double line) => _stemUp ? line : -line;

    private double ToLine(double height) => _stemUp ? height : -height;
}
