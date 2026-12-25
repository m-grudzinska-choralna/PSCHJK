using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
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

        if (symbol.Sign is { } sign)
        {
            // Ten sam przykład co w ćwiczeniu „Znaki w nutach”, na środku
            var staff = new SignStaff(new SheetSignRow(sign.Code));
            var unit = Math.Min(Bounds.Height / SignStaff.Height, Bounds.Width / (SignStaff.Width + 2));
            staff.Draw(
                context, (Bounds.Width - SignStaff.Width * unit) / 2, (Bounds.Height - SignStaff.Height * unit) / 2, unit, TextElement.GetFontFamily(this));
            return;
        }

        var (image, factor) = StaffCanvas.GetSymbolImage(symbol.Code);
        var spacing = Math.Min(Bounds.Height / 6, Bounds.Width / 4);
        var height = spacing * factor;
        var width = image.Size.Width * height / image.Size.Height;

        // Obrazek całej nuty ma nad główką puste miejsce, więc zaczyna się wyżej
        var top = symbol.Code == "cala_nuta" ? Bounds.Height / 40 : Bounds.Height / 3;
        StaffCanvas.DrawTintedSymbol(context, symbol.Code, Brushes.Green, new Point((Bounds.Width - width) / 2, top), height);
    }
}
