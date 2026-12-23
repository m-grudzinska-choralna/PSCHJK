using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using static KsztalcenieSluchu.Controls.VectorPart;

namespace KsztalcenieSluchu.Controls;

/// <summary>Naklejka do albumu.</summary>
public sealed class Sticker
{
    private Sticker(string code, string name, params VectorPart[] parts)
    {
        Code = code;
        Name = name;
        Parts = parts;
    }

    public string Code { get; }
    public string Name { get; }
    internal IReadOnlyList<VectorPart> Parts { get; }

    public static IReadOnlyList<Sticker> All { get; } = new[]
    {
        new Sticker("gwiazdka", "Gwiazdka", Face(50, 50, 9).Prepend(Star(50, 53, 5, 44, 22, "#FFC928")).ToArray()),
        new Sticker("serce", "Serce", Face(50, 42, 9)
            .Prepend(Filled("M 50,88 C 8,60 6,34 18,22 C 30,11 45,17 50,30 C 55,17 70,11 82,22 C 94,34 92,60 50,88 Z", "#F0566E")).ToArray()),
        new Sticker("slonce", "Słońce", Face(50, 47, 9)
            .Prepend(Circle(50, 50, 27, "#FFD23E")).Prepend(Star(50, 50, 12, 46, 30, "#F79A1E")).ToArray()),
        new Sticker("tecza", "Tęcza",
            Arch(44, "#EF5350"), Arch(37, "#FFA726"), Arch(30, "#FFEE58"), Arch(23, "#66BB6A"), Arch(16, "#42A5F5"),
            Circle(14, 74, 10, "#DCEBFA"), Circle(26, 76, 8, "#DCEBFA"), Circle(86, 74, 10, "#DCEBFA"), Circle(74, 76, 8, "#DCEBFA")),
        new Sticker("nutka", "Nutka",
            Filled("M 33,20 L 82,10 V 24 L 33,34 Z", "#5B4BC4"), Filled("M 33,20 H 40 V 76 H 33 Z M 75,12 H 82 V 66 H 75 Z", "#5B4BC4"),
            Ellipse(28, 77, 13, 10, "#7B6BE0"), Ellipse(70, 67, 13, 10, "#7B6BE0")),
        new Sticker("balonik", "Balonik",
            Line("M 50,72 Q 40,82 52,94", "#7A8797", 2.5), Filled("M 44,75 L 56,75 L 50,66 Z", "#C2377E"),
            Ellipse(50, 39, 27, 32, "#EC5BA0"), Ellipse(40, 28, 6, 9, "#F9B4D5")),
        new Sticker("rybka", "Rybka",
            Filled("M 66,50 L 94,28 Q 86,50 94,72 Z", "#F57C22"), Filled("M 38,28 Q 52,10 64,32 Z", "#F57C22"),
            Ellipse(42, 50, 34, 24, "#FF9F43"), Line("M 40,30 Q 50,50 40,70 M 54,32 Q 63,50 54,68", "#FFFFFF", 5),
            Circle(24, 45, 6, "#FFFFFF"), Circle(23, 45, 3, "#33291F"), Line("M 14,58 Q 20,63 26,59", "#33291F", 2.5)),
        new Sticker("motylek", "Motylek",
            Ellipse(28, 35, 21, 20, "#42A5F5"), Ellipse(72, 35, 21, 20, "#42A5F5"),
            Ellipse(32, 66, 16, 16, "#AB47BC"), Ellipse(68, 66, 16, 16, "#AB47BC"),
            Circle(26, 34, 8, "#FFEE58"), Circle(74, 34, 8, "#FFEE58"), Circle(32, 67, 6, "#F8BBD0"), Circle(68, 67, 6, "#F8BBD0"),
            Line("M 48,26 Q 44,12 36,10 M 52,26 Q 56,12 64,10", "#4E342E", 2.5), Ellipse(50, 51, 5, 28, "#4E342E")),
        new Sticker("kwiatek", "Kwiatek",
            Line("M 50,60 V 95", "#43A047", 5), Ellipse(62, 84, 12, 6, "#66BB6A"),
            Circle(50, 18, 13, "#EF6FA8"), Circle(69, 31, 13, "#EF6FA8"), Circle(62, 53, 13, "#EF6FA8"),
            Circle(38, 53, 13, "#EF6FA8"), Circle(31, 31, 13, "#EF6FA8"), Circle(50, 37, 13, "#FFD54F")),
        new Sticker("biedronka", "Biedronka",
            Line("M 42,18 Q 38,8 30,7 M 58,18 Q 62,8 70,7", "#33291F", 2.5), Circle(50, 26, 15, "#33291F"),
            Ellipse(50, 58, 33, 34, "#E53935"), Line("M 50,25 V 91", "#33291F", 3),
            Circle(35, 45, 6, "#33291F"), Circle(65, 45, 6, "#33291F"), Circle(31, 65, 6, "#33291F"), Circle(69, 65, 6, "#33291F"),
            Circle(41, 80, 5, "#33291F"), Circle(59, 80, 5, "#33291F"), Circle(44, 18, 3, "#FFFFFF"), Circle(56, 18, 3, "#FFFFFF")),
        new Sticker("bebenek", "Bębenek",
            Filled("M 14,40 V 76 A 36,13 0 0 0 86,76 V 40 Z", "#E53935"),
            Line("M 16,48 L 28,84 L 40,53 L 52,88 L 63,53 L 74,84 L 85,48", "#FFD54F", 3),
            Ellipse(50, 40, 36, 13, "#FFF3E0"), Line("M 20,10 L 46,37 M 82,10 L 56,37", "#8D5A34", 5),
            Circle(47, 38, 5, "#8D5A34"), Circle(55, 38, 5, "#8D5A34")),
        new Sticker("dzwonek", "Dzwonek",
            Circle(50, 82, 9, "#C98A10"), Circle(50, 14, 6, "#C98A10"),
            Filled("M 50,16 C 28,16 27,40 25,56 C 24,66 16,70 14,78 H 86 C 84,70 76,66 75,56 C 73,40 72,16 50,16 Z", "#FFC928"),
            Line("M 38,32 Q 34,42 34,54", "#FFF3C4", 5)),
        new Sticker("rakieta", "Rakieta",
            Filled("M 40,76 H 60 L 50,98 Z", "#FF9F1C"), Filled("M 34,52 L 16,78 L 36,74 Z M 66,52 L 84,78 L 64,74 Z", "#E53935"),
            Filled("M 50,4 C 70,22 70,56 62,78 H 38 C 30,56 30,22 50,4 Z", "#CFDDEE"),
            Filled("M 50,4 C 58,11 63,20 65,28 H 35 C 37,20 42,11 50,4 Z", "#E53935"),
            Circle(50, 44, 10, "#1E88E5"), Circle(47, 41, 3.5, "#BBDEFB")),
        new Sticker("slimak", "Ślimak",
            Line("M 80,48 L 76,26 M 86,48 L 92,28", "#C6A15B", 3), Circle(76, 25, 3.5, "#33291F"), Circle(92, 27, 3.5, "#33291F"),
            Filled("M 8,84 C 20,70 60,76 70,66 V 52 C 70,42 94,42 94,56 C 94,78 80,84 70,84 Z", "#E6C27A"),
            Circle(42, 50, 28, "#8E6AD8"), Circle(42, 50, 19, "#B79AEF"), Circle(42, 50, 10, "#8E6AD8"),
            Line("M 82,65 Q 86,68 90,64", "#33291F", 2.5)),
        new Sticker("korona", "Korona",
            Filled("M 12,28 L 32,48 L 50,16 L 68,48 L 88,28 L 80,78 H 20 Z", "#FFC928"), Filled("M 20,70 H 80 L 78,82 H 22 Z", "#F39A1F"),
            Circle(12, 26, 6, "#E53935"), Circle(50, 14, 6, "#1E88E5"), Circle(88, 26, 6, "#43A047"), Circle(50, 58, 7, "#EC5BA0")),
        new Sticker("jablko", "Jabłko",
            Line("M 50,30 Q 50,16 58,8", "#7A4A24", 4), Filled("M 56,20 Q 68,6 84,14 Q 74,28 56,20 Z", "#66BB6A"),
            Filled("M 50,30 C 38,18 12,24 14,54 C 16,78 36,96 50,88 C 64,96 84,78 86,54 C 88,24 62,18 50,30 Z", "#E5393F"),
            Ellipse(30, 45, 6, 10, "#F59A9D"))
    };

    private static VectorPart Arch(double radius, string color) =>
        Filled($"M {50 - radius},74 A {radius},{radius} 0 0 1 {50 + radius},74 H {50 + radius - 7} A {radius - 7},{radius - 7} 0 0 0 {50 - radius + 7},74 Z", color);
}

/// <summary>Rysuje naklejkę z białą obwódką, a niezdobytą jako szary kształt.</summary>
public sealed class StickerCanvas : Control
{
    public static readonly StyledProperty<string?> CodeProperty =
        AvaloniaProperty.Register<StickerCanvas, string?>(nameof(Code));

    public static readonly StyledProperty<bool> IsCollectedProperty =
        AvaloniaProperty.Register<StickerCanvas, bool>(nameof(IsCollected), true);

    private static readonly IBrush ShadowBrush = new ImmutableSolidColorBrush(Color.Parse("#B9C6D8"));
    private static readonly IBrush MissingBrush = new ImmutableSolidColorBrush(Color.Parse("#DCE4EF"));

    static StickerCanvas()
    {
        AffectsRender<StickerCanvas>(CodeProperty, IsCollectedProperty);
    }

    public string? Code
    {
        get => GetValue(CodeProperty);
        set => SetValue(CodeProperty, value);
    }

    public bool IsCollected
    {
        get => GetValue(IsCollectedProperty);
        set => SetValue(IsCollectedProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Sticker.All.FirstOrDefault(item => item.Code == Code) is not { } sticker)
        {
            return;
        }

        using (VectorDrawing.PushScale(context, Bounds.Size))
        using (context.PushTransform(Matrix.CreateScale(0.88, 0.88) * Matrix.CreateTranslation(6, 6)))
        {
            if (!IsCollected)
            {
                DrawOutline(MissingBrush, 0);
                return;
            }

            DrawOutline(ShadowBrush, 11);
            DrawOutline(Brushes.White, 8);
            VectorDrawing.Draw(context, sticker.Parts);
        }

        void DrawOutline(IBrush brush, double margin)
        {
            foreach (var part in sticker.Parts)
            {
                var pen = new Pen(brush, (part.Stroke?.Thickness ?? 0) + margin, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
                context.DrawGeometry(part.Fill is null ? null : brush, pen, part.Shape);
            }
        }
    }
}
