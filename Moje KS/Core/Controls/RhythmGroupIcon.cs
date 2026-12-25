using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Controls;

/// <summary>Grupa rytmiczna narysowana nutami, bez pięciolinii. Wszystkie mają tę samą skalę.</summary>
public sealed class RhythmGroupIcon : Control
{
    public static readonly StyledProperty<RhythmCell?> RhythmProperty = AvaloniaProperty.Register<RhythmGroupIcon, RhythmCell?>(nameof(Rhythm));

    /// <summary>Dziedziczony, więc na zaznaczonym przycisku nuty są takie jak jego napis.</summary>
    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<RhythmGroupIcon>();

    // Wymiary w odstępach między liniami pięciolinii. Główki leżą na pierwszej linii, a laski idą w górę
    private const double Spacing = 6.5;
    private const double HeadLine = 1;
    private const double TopLine = 4.7;
    private const double BottomLine = 0.4;
    private const double GapBeforeDot = 0.25;
    private const double MinGapAfterFlag = 0.3;
    private const double GapBeforeTriplet = 0.2;

    private sealed record PlacedNote(SheetNote Item, double X, double Width);

    static RhythmGroupIcon()
    {
        AffectsMeasure<RhythmGroupIcon>(RhythmProperty);
        AffectsRender<RhythmGroupIcon>(RhythmProperty, ForegroundProperty);
    }

    public RhythmGroupIcon() => RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);

    public RhythmCell? Rhythm
    {
        get => GetValue(RhythmProperty);
        set => SetValue(RhythmProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var notes = LayOut();
        return notes.Count == 0 ? default : new Size(notes.Max(note => note.X + note.Width) * Spacing, (Top - BottomLine) * Spacing);
    }

    private double Top => TopLine + (Rhythm?.IsTriplet == true ? StaffCanvas.TripletHeight : 0);

    private IReadOnlyList<PlacedNote> LayOut()
    {
        if (Rhythm is not { } rhythm)
        {
            return Array.Empty<PlacedNote>();
        }

        // Belki zależą tylko od miar, więc wystarczy najdłuższy takt danego rodzaju
        var metre = Metre.All.First(item => item.ToString() == (rhythm.IsCompound ? "6/8" : "4/4"));
        var items = RhythmicGrouping.CreateBar(
            rhythm.Durations.Select(duration => DictationNote.Create(DictationNote.MiddleTreble, "none", Math.Abs(duration), duration < 0))
                .Select(note => new SheetNote(note.Note, string.Empty, IsRest: note.IsRest)).ToList(),
            metre);
        var placed = new List<PlacedNote>();
        var position = 0d;
        for (var index = 0; index < items.Count; index++)
        {
            var width = GetWidth(items, index);
            placed.Add(new PlacedNote(items[index], position, width));
            position += width + GetGapAfter(items[index].Note.RhythmicValue);
        }

        return placed;
    }

    private static bool IsBeamed(IReadOnlyList<SheetNote> items, int index) =>
        items[index].BeamsToNext > 0 || (index > 0 && items[index - 1].BeamsToNext > 0);

    private static string GetSymbol(IReadOnlyList<SheetNote> items, int index) => items[index].IsRest
        ? StaffCanvas.GetRestSymbol(items[index].Note.RhythmicValue.Name)
        : StaffCanvas.GetNoteSymbol(IsBeamed(items, index) ? StaffCanvas.NoteHead : items[index].Note.RhythmicValue.Name, stemUp: true);

    private static double GetWidth(IReadOnlyList<SheetNote> items, int index)
    {
        var width = StaffCanvas.GetSymbolWidth(GetSymbol(items, index));
        var hasFlag = !items[index].IsRest && !IsBeamed(items, index) && items[index].Note.RhythmicValue.Flags > 0;
        return width + (items[index].Note.IsDotted ? GapBeforeDot + StaffCanvas.DotSize : hasFlag ? MinGapAfterFlag : 0);
    }

    private static double GetGapAfter(RhythmicValue value) => value.Flags switch { 0 => 1.4, 1 => 1.1, _ => 0.75 };

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var notes = LayOut();
        var items = notes.Select(note => note.Item).ToList();
        var brush = Foreground ?? Brushes.Black;
        double X(double position) => position * Spacing;
        double Y(double line) => (Top - line) * Spacing;

        for (var index = 0; index < notes.Count; index++)
        {
            var symbol = GetSymbol(items, index);
            StaffCanvas.DrawSymbol(context, symbol, X(notes[index].X), items[index].IsRest ? 0 : HeadLine, Spacing, Y, brush);
            if (items[index].Note.IsDotted)
            {
                StaffCanvas.DrawDot(context, brush, X(notes[index].X + StaffCanvas.GetSymbolWidth(symbol) + GapBeforeDot), Y(HeadLine), Spacing);
            }
        }

        for (var start = 0; start < notes.Count;)
        {
            var length = 1 + items.Skip(start).TakeWhile(item => item.BeamsToNext > 0).Count();
            if (length > 1)
            {
                var head = StaffCanvas.GetSymbolWidth(StaffCanvas.GetNoteSymbol(StaffCanvas.NoteHead, stemUp: true));
                var group = new BeamGroup(
                    notes.Skip(start).Take(length).Select(note => new BeamedNote(note.Item, note.X + head - BeamGroup.StemWidth, HeadLine)).ToList(),
                    stemUp: true);
                group.Draw(context, _ => brush, X, Y);
                if (items[start].Note.IsTriplet)
                {
                    var (x, line) = group.Middle;
                    StaffCanvas.DrawTriplet(context, brush, X(x), Y(line + GapBeforeTriplet + StaffCanvas.TripletHeight), Spacing);
                }
            }

            start += length;
        }
    }
}
