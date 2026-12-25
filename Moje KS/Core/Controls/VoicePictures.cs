using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using static System.FormattableString;
using static KsztalcenieSluchu.Controls.VectorPart;

namespace KsztalcenieSluchu.Controls;

/// <summary>Rysunki głosów i zespołów na polu 100 × 100. Nuta obok śpiewaka pokazuje, czy głos jest wysoki, średni czy niski.</summary>
internal static class VoicePictures
{
    private const string Dark = "#33291F";
    private const string Skin = "#FFD9B3";
    private const string Mouth = "#A3282F";

    public static IReadOnlyDictionary<string, Func<IEnumerable<VectorPart>>> All { get; } = new Dictionary<string, Func<IEnumerable<VectorPart>>>
    {
        ["sopran"] = () => [.. Woman(32, "#E9A02B", "#E2508F"), .. Note(24, "#E2508F")],
        ["mezzosopran"] = () => [.. Woman(32, "#A3501F", "#8E5BD0"), .. Note(48, "#8E5BD0")],
        ["alt"] = () => [.. Woman(32, "#4A2C1A", "#C23B3B"), .. Note(72, "#C23B3B")],
        ["tenor"] = () => [.. Man(32, "#C98A35", "#1E88D0", hasBeard: false), .. Note(24, "#1E88D0")],
        ["baryton"] = () => [.. Man(32, "#7A4522", "#23906B", hasBeard: false), .. Note(48, "#23906B")],
        ["bas"] = () => [.. Man(32, "#3A2A20", "#3F4C9A", hasBeard: true), .. Note(72, "#3F4C9A")],
        ["kwartet"] = () => [.. Shrink("skrzypce", 0, 0, 0.5), .. Shrink("skrzypce", 50, 0, 0.5), .. Shrink("skrzypce", -4, 44, 0.56), .. Shrink("wiolonczela", 42, 40, 0.6)],
        ["kwintet"] = () =>
            [.. Shrink("flet", 0, 0, 0.5), .. Shrink("waltornia", 50, 2, 0.48), .. Shrink("oboj", -8, 46, 0.52), .. Shrink("klarnet", 24, 46, 0.52), .. Shrink("fagot", 56, 46, 0.52)],
        ["trio"] = () => [.. Shrink("fortepian", 18, 0, 0.62), .. Shrink("skrzypce", -2, 50, 0.5), .. Shrink("wiolonczela", 50, 48, 0.52)],
        ["orkiestra"] = () =>
        [
            .. Shrink("kotly", 32, 0, 0.36), .. Shrink("trabka", -2, 2, 0.38), .. Shrink("waltornia", 66, 2, 0.36),
            .. Shrink("flet", 0, 33, 0.36), .. Shrink("klarnet", 32, 33, 0.36), .. Shrink("fagot", 64, 33, 0.36),
            .. Shrink("skrzypce", 0, 66, 0.36), .. Shrink("skrzypce", 32, 66, 0.36), .. Shrink("wiolonczela", 64, 64, 0.38)
        ],
        ["chor"] = () =>
        [
            .. Place(Man(50, "#7A4522", "#23906B", hasBeard: false), -8, 0, 0.5), .. Place(Man(50, "#3A2A20", "#3F4C9A", hasBeard: true), 25, -4, 0.5),
            .. Place(Man(50, "#C98A35", "#1E88D0", hasBeard: false), 58, 0, 0.5), .. Place(Woman(50, "#4A2C1A", "#C23B3B"), 6, 38, 0.56), .. Place(Woman(50, "#E9A02B", "#E2508F"), 38, 38, 0.56)
        ]
    };

    // ---- Śpiewacy ----

    private static VectorPart[] Woman(double x, string hair, string dress) =>
    [
        Filled(Invariant($"M {x - 25},34 C {x - 27},4 {x + 27},4 {x + 25},34 C {x + 25},48 {x + 30},56 {x + 24},64 H {x - 24} C {x - 30},56 {x - 25},48 {x - 25},34 Z"), hair),
        .. Body(x, dress),
        Filled(Invariant($"M {x - 19},30 C {x - 12},28 {x - 2},22 {x + 2},14 C {x + 6},24 {x + 14},28 {x + 19},30 C {x + 19},8 {x - 19},8 {x - 19},30 Z"), hair)
    ];

    private static VectorPart[] Man(double x, string hair, string jacket, bool hasBeard)
    {
        var beard = Filled(Invariant($"M {x - 19},36 C {x - 20},66 {x + 20},66 {x + 19},36 C {x + 12},44 {x - 12},44 {x - 19},36 Z"), hair);
        return
        [
            .. Body(x, jacket), Filled(Invariant($"M {x - 7},63 L {x},69 L {x + 7},63 V 72 L {x},69 L {x - 7},72 Z"), Dark),
            .. hasBeard ? new[] { beard, Ellipse(x, 47, 5, 6.5, Mouth) } : Array.Empty<VectorPart>(),
            Filled(Invariant($"M {x - 20},30 C {x - 22},6 {x + 22},6 {x + 20},30 C {x + 14},20 {x + 2},22 {x - 6},18 C {x - 10},22 {x - 16},24 {x - 20},30 Z"), hair)
        ];
    }

    // Tułów, szyja i głowa z otwartymi ustami
    private static VectorPart[] Body(double x, string clothes) =>
    [
        Filled(Invariant($"M {x - 28},98 C {x - 28},74 {x - 16},66 {x},66 C {x + 16},66 {x + 28},74 {x + 28},98 Z"), clothes),
        Filled(Invariant($"M {x - 6},52 H {x + 6} V 66 Q {x},73 {x - 6},66 Z"), "#F2C195"),
        Ellipse(x, 35, 19, 22, Skin),
        Circle(x - 7.5, 32, 2.4, Dark), Circle(x + 7.5, 32, 2.4, Dark), Ellipse(x, 47, 5, 6.5, Mouth)
    ];

    /// <summary>Pięciolinia z jedną nutą na podanej wysokości.</summary>
    private static VectorPart[] Note(double y, string color) =>
    [
        Line("M 66,24 H 98 M 66,36 H 98 M 66,48 H 98 M 66,60 H 98 M 66,72 H 98", "#8494AD", 1.6),
        Line(y < 48 ? Invariant($"M 75.5,{y + 1} V {y + 36}") : Invariant($"M 88.5,{y - 1} V {y - 36}"), color, 2.8),
        Ellipse(82, y, 7.5, 5.8, color)
    ];

    // ---- Zespoły ----

    private static IEnumerable<VectorPart> Shrink(string instrument, double x, double y, double scale) => Place(InstrumentPictures.All[instrument](), x, y, scale);

    /// <summary>Zmniejszony rysunek, którego lewy górny róg stoi w podanym miejscu.</summary>
    private static IEnumerable<VectorPart> Place(IEnumerable<VectorPart> parts, double x, double y, double scale)
    {
        foreach (var part in parts)
        {
            part.Shape.Transform = new MatrixTransform((part.Shape.Transform?.Value ?? Matrix.Identity) * Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(x, y));
            yield return part.Stroke is { } pen
                ? part with { Stroke = new Pen(pen.Brush, pen.Thickness * scale, lineCap: pen.LineCap, lineJoin: pen.LineJoin).ToImmutable() }
                : part;
        }
    }
}
