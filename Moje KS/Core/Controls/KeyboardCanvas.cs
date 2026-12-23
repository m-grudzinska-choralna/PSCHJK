using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Controls;

/// <summary>
/// Rysuje klawiaturę obejmującą zakres nut, z kółkiem na klawiszu szukanej nuty
/// (KS2 WierszKlawiaturowy, RysunekWierszaKlawiaturowego).
/// </summary>
public sealed class KeyboardCanvas : Control
{
    // KS2 Parametry.Klawiatura
    private const double WhiteWidthToHeight = 1 / 4.5;
    private const double BlackToWhiteWidth = 6 / 7d;
    private const double BlackToWhiteHeight = 2 / 3d;
    private const double MarkToBlackWidth = 2 / 3d;

    private const double LineThickness = 3;

    /// <summary>Miejsce nad klawiaturą na znak chromatyczny i odpowiedź.</summary>
    private const double HeaderHeight = 96;

    public static readonly StyledProperty<int> FromNumberProperty =
        AvaloniaProperty.Register<KeyboardCanvas, int>(nameof(FromNumber));

    public static readonly StyledProperty<int> ToNumberProperty =
        AvaloniaProperty.Register<KeyboardCanvas, int>(nameof(ToNumber));

    public static readonly StyledProperty<MusicNote?> NoteProperty =
        AvaloniaProperty.Register<KeyboardCanvas, MusicNote?>(nameof(Note));

    public static readonly StyledProperty<bool> ShowAnswersProperty =
        AvaloniaProperty.Register<KeyboardCanvas, bool>(nameof(ShowAnswers));

    static KeyboardCanvas()
    {
        AffectsRender<KeyboardCanvas>(FromNumberProperty, ToNumberProperty, NoteProperty, ShowAnswersProperty);
    }

    public KeyboardCanvas()
    {
        ClipToBounds = true;
        MinHeight = 260;
    }

    /// <summary>Numer nuty pierwszego białego klawisza.</summary>
    public int FromNumber
    {
        get => GetValue(FromNumberProperty);
        set => SetValue(FromNumberProperty, value);
    }

    /// <summary>Numer nuty ostatniego białego klawisza.</summary>
    public int ToNumber
    {
        get => GetValue(ToNumberProperty);
        set => SetValue(ToNumberProperty, value);
    }

    public MusicNote? Note
    {
        get => GetValue(NoteProperty);
        set => SetValue(NoteProperty, value);
    }

    public bool ShowAnswers
    {
        get => GetValue(ShowAnswersProperty);
        set => SetValue(ShowAnswersProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var count = ToNumber - FromNumber + 1;
        var availableHeight = Bounds.Height - HeaderHeight - LineThickness;
        if (Note is not { } note || count < 2 || availableHeight <= 0)
        {
            return;
        }

        var whiteWidth = Math.Min((Bounds.Width - LineThickness) / count, availableHeight * WhiteWidthToHeight);
        var whiteHeight = whiteWidth / WhiteWidthToHeight;
        var blackWidth = whiteWidth * BlackToWhiteWidth;
        var blackHeight = whiteHeight * BlackToWhiteHeight;
        var left = (Bounds.Width - whiteWidth * count) / 2;
        var top = HeaderHeight + (availableHeight - whiteHeight) / 2;
        var pen = new Pen(Brushes.Black, LineThickness);
        Point? mark = null;

        for (var index = 0; index < count; index++)
        {
            var x = left + index * whiteWidth;
            context.DrawRectangle(Brushes.White, pen, new Rect(x, top, whiteWidth, whiteHeight));
            if (new MusicNote(FromNumber + index).MidiKey == note.MidiKey)
            {
                mark = new Point(x + whiteWidth / 2, top + whiteHeight);
            }
        }

        // Czarny klawisz leży na granicy białych; na brzegach klawiatury widać jego połowę
        for (var index = 0; index <= count; index++)
        {
            var number = FromNumber + index;
            var hasBlackKey = index == 0
                ? number > 0 && new MusicNote(number).DistanceToPrevious == 2
                : new MusicNote(number - 1).DistanceToNext == 2;
            if (!hasBlackKey)
            {
                continue;
            }

            var center = left + index * whiteWidth;
            var start = index == 0 ? center : center - blackWidth / 2;
            var end = index == count ? center : center + blackWidth / 2;
            context.FillRectangle(Brushes.Black, new Rect(start, top, end - start, blackHeight));
            if (index > 0 && new MusicNote(number - 1).MidiKey + 1 == note.MidiKey)
            {
                mark = new Point(center, top + blackHeight);
            }
        }

        if (mark is { } position)
        {
            var radius = blackWidth * MarkToBlackWidth / 2;
            context.DrawEllipse(Brushes.Red, null, new Point(position.X, position.Y - 1.2 * radius), radius, radius);
        }

        // Znak mówi, której z nut o wspólnym klawiszu dotyczy pytanie (np. cis czy des)
        if (!ShowAnswers && note.Ks2ChromaticSign != "brak")
        {
            StaffCanvas.DrawTintedSymbol(
                context, note.Ks2ChromaticSign, Brushes.Blue, new Point(Bounds.Width * 7 / 8, 0), HeaderHeight - 16);
        }
    }
}
