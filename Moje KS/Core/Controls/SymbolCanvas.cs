using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Controls;

/// <summary>Rysuje jeden duży symbol muzyczny w kolorze zielonym (KS2 OknoGlowne.panel1_Paint, tryb „symbole”).</summary>
public sealed class SymbolCanvas : Control
{
    public static readonly StyledProperty<MusicSymbol?> SymbolProperty =
        AvaloniaProperty.Register<SymbolCanvas, MusicSymbol?>(nameof(Symbol));

    static SymbolCanvas()
    {
        AffectsRender<SymbolCanvas>(SymbolProperty);
    }

    public SymbolCanvas()
    {
        ClipToBounds = true;
        MinHeight = 260;
    }

    public MusicSymbol? Symbol
    {
        get => GetValue(SymbolProperty);
        set => SetValue(SymbolProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        if (Symbol is not { } symbol)
        {
            return;
        }

        var (image, factor) = StaffCanvas.GetSymbolImage(symbol.Code);
        var spacing = Math.Min(Bounds.Height / 6, Bounds.Width / 4);
        var height = spacing * factor;
        var width = image.Size.Width * height / image.Size.Height;

        // Obrazek całej nuty ma nad główką puste miejsce, więc zaczyna się wyżej
        var top = symbol.Code == "cala_nuta" ? Bounds.Height / 40 : Bounds.Height / 3;
        var target = new Rect((Bounds.Width - width) / 2, top, width, height);
        using (context.PushOpacityMask(new ImageBrush(image) { Stretch = Stretch.Fill }, target))
        {
            context.FillRectangle(Brushes.Green, target);
        }
    }
}
