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

    /// <summary>Pauza o tej wartości zamiast nuty.</summary>
    public static readonly StyledProperty<bool> IsRestProperty =
        AvaloniaProperty.Register<RhythmIcon, bool>(nameof(IsRest));

    /// <summary>Nuta trioli, z cyfrą 3 nad laską.</summary>
    public static readonly StyledProperty<bool> IsTripletProperty =
        AvaloniaProperty.Register<RhythmIcon, bool>(nameof(IsTriplet));

    static RhythmIcon() => AffectsRender<RhythmIcon>(RhythmProperty, IsDottedProperty, IsRestProperty, IsTripletProperty);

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

    public bool IsRest
    {
        get => GetValue(IsRestProperty);
        set => SetValue(IsRestProperty, value);
    }

    public bool IsTriplet
    {
        get => GetValue(IsTripletProperty);
        set => SetValue(IsTripletProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (IsRest)
        {
            // Ta sama skala co nut; pauza stoi pośrodku
            var rest = StaffCanvas.GetRestSymbol(Rhythm);
            var (image, factor) = StaffCanvas.GetSymbolImage(rest);
            var height = Bounds.Height / StaffCanvas.GetSymbolImage("szescdziesiecioczworka_w_gore").Factor * factor;
            var restWidth = image.Size.Width * height / image.Size.Height;
            context.DrawImage(image, new Rect((Bounds.Width - restWidth) / 2, (Bounds.Height - height) / 2, restWidth, height));
            return;
        }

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

        if (IsTriplet)
        {
            StaffCanvas.DrawTriplet(context, Brushes.Black, Bounds.Width / 2, 0, spacing);
        }
    }
}
