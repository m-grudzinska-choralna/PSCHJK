using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Controls;

/// <summary>
/// Rysuje klawiaturę obejmującą zakres nut, z kółkiem na klawiszu szukanej nuty albo wszystkich podanych nut
/// (KS2 WierszKlawiaturowy, RysunekWierszaKlawiaturowego).
/// </summary>
public sealed class KeyboardCanvas : Control
{
    // KS2 Parametry.Klawiatura
    private const double WhiteWidthToHeight = 1 / 4.5;
    private const double BlackToWhiteWidth = 6 / 7d;
    private const double BlackToWhiteHeight = 2 / 3d;
    private const double MarkToBlackWidth = 2 / 3d;

    private const double LabelToBlackWidth = 96d / 72d / 3.7;

    private const double LineThickness = 3;

    // Na szerokiej klawiaturze klawisze są wąskie, więc są smuklejsze, mają cieńsze linie i większe kółko
    private const int WideKeyboardCount = 28;
    private const double WideWhiteHeightToWidth = 7;
    private const double LineToWhiteWidth = 1 / 12d;
    private const double WideMarkToBlackWidth = 0.9;

    public static readonly StyledProperty<double> HeaderHeightProperty =
        AvaloniaProperty.Register<KeyboardCanvas, double>(nameof(HeaderHeight), 96);

    public static readonly StyledProperty<int> FromNumberProperty =
        AvaloniaProperty.Register<KeyboardCanvas, int>(nameof(FromNumber));

    public static readonly StyledProperty<int> ToNumberProperty =
        AvaloniaProperty.Register<KeyboardCanvas, int>(nameof(ToNumber));

    public static readonly StyledProperty<MusicNote?> NoteProperty =
        AvaloniaProperty.Register<KeyboardCanvas, MusicNote?>(nameof(Note));

    public static readonly StyledProperty<bool> ShowAnswersProperty =
        AvaloniaProperty.Register<KeyboardCanvas, bool>(nameof(ShowAnswers));

    /// <summary>Nuty zaznaczone na klawiaturze edytora. Zastępują <see cref="Note"/>, a klawiatura leży przy dolnej krawędzi.</summary>
    public static readonly StyledProperty<IReadOnlyList<MusicNote>?> NotesProperty =
        AvaloniaProperty.Register<KeyboardCanvas, IReadOnlyList<MusicNote>?>(nameof(Notes));

    public static readonly StyledProperty<KeyLabels> LabelsProperty =
        AvaloniaProperty.Register<KeyboardCanvas, KeyLabels>(nameof(Labels));

    static KeyboardCanvas()
    {
        AffectsRender<KeyboardCanvas>(
            FromNumberProperty, ToNumberProperty, NoteProperty, ShowAnswersProperty, NotesProperty, LabelsProperty, HeaderHeightProperty);
    }

    public KeyboardCanvas()
    {
        ClipToBounds = true;
        MinHeight = 260;
    }

    /// <summary>Miejsce nad klawiaturą na znak chromatyczny i odpowiedź.</summary>
    public double HeaderHeight
    {
        get => GetValue(HeaderHeightProperty);
        set => SetValue(HeaderHeightProperty, value);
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

    public IReadOnlyList<MusicNote>? Notes
    {
        get => GetValue(NotesProperty);
        set => SetValue(NotesProperty, value);
    }

    public KeyLabels Labels
    {
        get => GetValue(LabelsProperty);
        set => SetValue(LabelsProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var count = ToNumber - FromNumber + 1;
        var isEditor = Notes is not null;
        var headerHeight = isEditor ? LineThickness / 2 : HeaderHeight;
        var availableHeight = Bounds.Height - headerHeight - LineThickness / (isEditor ? 2 : 1);
        var notes = Notes ?? (Note is { } single ? new[] { single } : null);
        if (notes is null || count < 2 || availableHeight <= 0)
        {
            return;
        }

        var whiteWidth = Math.Min((Bounds.Width - LineThickness) / count, availableHeight * WhiteWidthToHeight);
        var whiteHeight = count > WideKeyboardCount
            ? Math.Min(availableHeight, whiteWidth * WideWhiteHeightToWidth)
            : whiteWidth / WhiteWidthToHeight;
        var blackWidth = whiteWidth * BlackToWhiteWidth;
        var blackHeight = whiteHeight * BlackToWhiteHeight;
        var left = (Bounds.Width - whiteWidth * count) / 2;
        var top = headerHeight + (availableHeight - whiteHeight) / (isEditor ? 1 : 2);
        var pen = new Pen(Brushes.Black, count > WideKeyboardCount ? Math.Min(LineThickness, whiteWidth * LineToWhiteWidth) : LineThickness);
        var markedKeys = notes.Select(note => note.MidiKey).ToHashSet();
        var labels = KeyLabel.Create(FromNumber, ToNumber, Labels).ToLookup(label => label.Note.MidiKey);

        for (var index = 0; index < count; index++)
        {
            var x = left + index * whiteWidth;
            context.DrawRectangle(Brushes.White, pen, new Rect(x, top, whiteWidth, whiteHeight));
            DrawKeyContent(new MusicNote(FromNumber + index).MidiKey, x + whiteWidth / 2, top + whiteHeight, Brushes.Black);
        }

        // Czarny klawisz leży na granicy białych; na brzegach klawiatury widać jego połowę
        for (var index = 0; index <= count; index++)
        {
            var number = FromNumber + index;
            var hasBlackKey = index == 0
                ? number > 0 && new MusicNote(number).DistanceToPrevious == 2
                : number < NoteRangeSettings.Notes.Count && new MusicNote(number - 1).DistanceToNext == 2;
            if (!hasBlackKey)
            {
                continue;
            }

            var center = left + index * whiteWidth;
            var start = index == 0 ? center : center - blackWidth / 2;
            var end = index == count ? center : center + blackWidth / 2;
            context.FillRectangle(Brushes.Black, new Rect(start, top, end - start, blackHeight));
            var key = index > 0 ? new MusicNote(number - 1).MidiKey + 1 : new MusicNote(number).MidiKey - 1;
            DrawKeyContent(key, center, top + blackHeight, Brushes.White);
        }

        // Znak mówi, której z nut o wspólnym klawiszu dotyczy pytanie (np. cis czy des)
        if (!isEditor && !ShowAnswers && notes[0].Ks2ChromaticSign != "brak")
        {
            StaffCanvas.DrawTintedSymbol(
                context, notes[0].Ks2ChromaticSign, Brushes.Blue, new Point(Bounds.Width * 7 / 8, 0), HeaderHeight - 16);
        }

        void DrawKeyContent(int key, double centerX, double bottom, IBrush labelBrush)
        {
            if (markedKeys.Contains(key))
            {
                var radius = blackWidth * (count > WideKeyboardCount ? WideMarkToBlackWidth : MarkToBlackWidth) / 2;
                context.DrawEllipse(Brushes.Red, null, new Point(centerX, bottom - 1.2 * radius), radius, radius);
            }

            // Podpisy stoją nad miejscem na kółko
            foreach (var label in labels[key])
            {
                var fontSize = blackWidth * LabelToBlackWidth;
                var y = bottom - 0.85 * blackWidth - fontSize * (1.2 + 1.15 * label.Level);
                StaffCanvas.DrawSignature(
                    context, label.Note, NoteNameMode.Letter, TextElement.GetFontFamily(this), labelBrush, centerX, y, fontSize, fontSize / 2);
            }
        }
    }
}
