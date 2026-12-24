using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace KsztalcenieSluchu.Controls;

/// <summary>Ikona wartości rytmicznej. Wszystkie nuty mają tę samą skalę, więc ich główki są jednakowej wielkości.</summary>
public sealed class RhythmIcon : Control
{
    private const double GapBeforeDot = 0.3;

    public static readonly StyledProperty<string> RhythmProperty =
        AvaloniaProperty.Register<RhythmIcon, string>(nameof(Rhythm), "cala_nuta");

    public static readonly StyledProperty<bool> IsDottedProperty =
        AvaloniaProperty.Register<RhythmIcon, bool>(nameof(IsDotted));

    static RhythmIcon() => AffectsRender<RhythmIcon>(RhythmProperty, IsDottedProperty);

    public RhythmIcon() => RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.HighQuality);

    public string Rhythm
    {
        get => GetValue(RhythmProperty);
        set => SetValue(RhythmProperty, value);
    }

    public bool IsDotted
    {
        get => GetValue(IsDottedProperty);
        set => SetValue(IsDottedProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        // Najwyższa jest sześćdziesięcioczwórka
        var spacing = Bounds.Height / StaffCanvas.GetSymbolImage("szescdziesiecioczworka_w_gore").Factor;
        var symbol = StaffCanvas.GetNoteSymbol(Rhythm, stemUp: true);
        var noteWidth = StaffCanvas.GetSymbolWidth(symbol);
        var width = noteWidth + (IsDotted ? GapBeforeDot + StaffCanvas.DotSize : 0);
        var x = (Bounds.Width - width * spacing) / 2;

        // Główka leży przy dolnej krawędzi
        double LineY(double line) => Bounds.Height - (line + 0.5) * spacing;
        StaffCanvas.DrawSymbol(context, symbol, x, 0, spacing, LineY);
        if (IsDotted)
        {
            StaffCanvas.DrawDot(context, Brushes.Black, x + (noteWidth + GapBeforeDot) * spacing, LineY(0), spacing);
        }
    }
}
