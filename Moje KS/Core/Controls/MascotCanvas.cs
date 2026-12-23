using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace KsztalcenieSluchu.Controls;

public enum MascotMood
{
    Asking,
    Happy,
    Comforting
}

/// <summary>Rysuje sowę, która pomaga w nauce.</summary>
public sealed class MascotCanvas : Control
{
    public static readonly StyledProperty<MascotMood> MoodProperty =
        AvaloniaProperty.Register<MascotCanvas, MascotMood>(nameof(Mood));

    private static readonly VectorPart[] Body =
    {
        VectorPart.Filled("M 24,34 L 22,8 L 44,20 Z M 76,34 L 78,8 L 56,20 Z", "#8A5A34"),
        VectorPart.Ellipse(50, 56, 31, 38, "#A56E42"),
        VectorPart.Ellipse(50, 67, 20, 25, "#F6DFBC"),
        VectorPart.Line("M 41,62 Q 45,67 49,62 M 51,62 Q 55,67 59,62 M 46,72 Q 50,77 54,72", "#D9AE78", 2.5),
        VectorPart.Line("M 40,94 V 97 M 45,94 V 97 M 55,94 V 97 M 60,94 V 97", "#F39A1F", 3.5)
    };

    private static readonly VectorPart[] Eyes =
    {
        VectorPart.Circle(37, 38, 14, "#FFFFFF"),
        VectorPart.Circle(63, 38, 14, "#FFFFFF")
    };

    private static readonly VectorPart Beak = VectorPart.Filled("M 44,46 L 56,46 L 50,57 Z", "#F39A1F");

    private static readonly Dictionary<MascotMood, VectorPart[]> Drawings = new()
    {
        [MascotMood.Asking] = Create(
            WingsDown,
            VectorPart.Circle(39, 38, 7, "#33291F"), VectorPart.Circle(61, 38, 7, "#33291F"),
            VectorPart.Circle(41.5, 35.5, 2.4, "#FFFFFF"), VectorPart.Circle(63.5, 35.5, 2.4, "#FFFFFF")),
        [MascotMood.Happy] = Create(
            "M 23,60 C 10,54 3,40 6,26 C 16,32 26,42 28,52 Z M 77,60 C 90,54 97,40 94,26 C 84,32 74,42 72,52 Z",
            VectorPart.Line("M 29,41 Q 37,29 45,41 M 55,41 Q 63,29 71,41", "#33291F", 4),
            VectorPart.Ellipse(26, 51, 5, 3, "#F5A3A3"), VectorPart.Ellipse(74, 51, 5, 3, "#F5A3A3")),
        [MascotMood.Comforting] = Create(
            WingsDown,
            VectorPart.Circle(38, 41, 6.5, "#33291F"), VectorPart.Circle(62, 41, 6.5, "#33291F"),
            VectorPart.Circle(40, 39, 2.2, "#FFFFFF"), VectorPart.Circle(64, 39, 2.2, "#FFFFFF"),
            VectorPart.Filled("M 50,80 C 34,70 38,59 45,60 C 48,60 50,63 50,65 C 50,63 52,60 55,60 C 62,59 66,70 50,80 Z", "#E8556A"))
    };

    static MascotCanvas()
    {
        AffectsRender<MascotCanvas>(MoodProperty);
    }

    public MascotMood Mood
    {
        get => GetValue(MoodProperty);
        set => SetValue(MoodProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        using (VectorDrawing.PushScale(context, Bounds.Size))
        {
            VectorDrawing.Draw(context, Drawings[Mood]);
        }
    }

    private const string WingsDown = "M 21,46 C 10,58 12,78 25,86 C 30,74 29,58 21,46 Z M 79,46 C 90,58 88,78 75,86 C 70,74 71,58 79,46 Z";

    private static VectorPart[] Create(string wings, params VectorPart[] face) =>
        Body.Append(VectorPart.Filled(wings, "#8A5A34")).Concat(Eyes).Append(Beak).Concat(face).ToArray();
}
