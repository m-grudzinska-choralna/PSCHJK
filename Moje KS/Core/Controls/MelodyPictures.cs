using System;
using System.Collections.Generic;
using System.Linq;
using static System.FormattableString;
using static KsztalcenieSluchu.Controls.VectorPart;

namespace KsztalcenieSluchu.Controls;

/// <summary>Rysunki cech melodii na polu 100 × 100.</summary>
internal static class MelodyPictures
{
    private const string Dark = "#2B2733";
    private const string Red = "#E53935";
    private const string Orange = "#F57C22";
    private const string Blue = "#1E6FD0";
    private const string Green = "#2E9E4F";
    private const string Violet = "#8E4EC6";
    private const string Pink = "#C2377E";

    // Stopnie gamy na schodach
    private static readonly (double X, double Y)[] Steps = { (10, 82), (23.5, 72), (37, 62), (50.5, 52), (64, 42), (77.5, 32), (91, 22) };

    public static IReadOnlyDictionary<string, Func<IEnumerable<VectorPart>>> All { get; } = new Dictionary<string, Func<IEnumerable<VectorPart>>>
    {
        ["kierunek-gora"] = () => Contour(
            "M 12,86 L 78,28", "M 94,12 L 87,41 L 65,18 Z", Green, "#A9DDB8", (18, 81), (36, 65), (54, 49)),
        ["kierunek-dol"] = () => Contour(
            "M 12,14 L 78,72", "M 94,88 L 87,59 L 65,82 Z", Blue, "#A8CBF2", (18, 19), (36, 35), (54, 51)),
        ["kierunek-rowno"] = () => Contour(
            "M 10,50 H 76", "M 96,50 L 72,34 V 66 Z", Orange, "#FBCFA8", (15, 50), (34, 50), (53, 50)),
        ["kierunek-luk"] = () => Contour(
            "M 10,84 C 26,2 70,2 83,64", "M 87,90 L 69,66 L 97,58 Z", Violet, "#DCC3F1", (14, 70), (28, 36), (50, 21), (70, 32)),
        ["kierunek-dolina"] = () => Contour(
            "M 10,16 C 26,98 70,98 83,36", "M 87,10 L 69,34 L 97,42 Z", Pink, "#F2B8D6", (14, 30), (28, 64), (50, 79), (70, 68)),

        ["takie-same"] = () => [.. TwoQuavers(8), .. TwoQuavers(60), Line("M 43,46 H 55 M 43,56 H 55", Dark, 4.4)],
        ["rozne"] = () =>
        [
            .. TwoQuavers(8), Line("M 65,27 V 62", Red, 3.4), Filled("M 65,20 C 72,30 86,32 80,50 C 80,40 72,38 65,38 Z", Red),
            Ellipse(59.5, 63, 7.6, 6, Red), Line("M 86,46 V 76", Red, 3.4), Ellipse(80.5, 77, 7.6, 6, Red),
            Line("M 41,46 H 53 M 41,56 H 53 M 52,38 L 42,64", Dark, 4)
        ],

        // Mocna część taktu to duża czerwona kula, a słabe są małe i żółte
        ["metrum-2"] = () => [.. StrongBeat(32, 50, 25), .. WeakBeat(75, 57, 15)],
        ["metrum-3"] = () => [.. StrongBeat(25, 50, 21), .. WeakBeat(61, 57, 12.5), .. WeakBeat(87, 57, 12)],
        ["metrum-6"] = () =>
        [
            .. StrongBeat(23, 28, 19), .. WeakBeat(56, 33, 11.5), .. WeakBeat(83, 33, 11.5),
            .. Ball(23, 74, 15, Orange, "#FFD9B8"), .. WeakBeat(56, 76, 11.5), .. WeakBeat(83, 76, 11.5)
        ],

        ["dur"] = () =>
        [
            Star(50, 50, 12, 46, 31, "#F79A1E"), Circle(50, 50, 28, "#FFD23E"), Circle(41, 46, 3, "#33291F"), Circle(59, 46, 3, "#33291F"),
            Line("M 39,55 Q 50,67 61,55", "#33291F", 2.8), Circle(33, 55, 3.6, "#FFAE8A"), Circle(67, 55, 3.6, "#FFAE8A")
        ],
        ["moll"] = () =>
        [
            Line("M 30,74 L 25,88 M 48,76 L 43,92 M 66,74 L 61,88 M 80,70 L 76,82", "#4A90D9", 4.4),
            Filled("M 26,68 C 8,68 6,46 22,42 C 22,20 52,14 60,30 C 74,22 88,34 82,46 C 98,50 94,68 80,68 Z", "#7F9CC9"),
            Filled("M 28,44 C 30,30 44,24 54,32 C 44,30 34,34 33,46 Z", "#B9CBE8"),
            Circle(42, 50, 3, "#1F2D4A"), Circle(60, 50, 3, "#1F2D4A"), Line("M 43,62 Q 51,54.5 59,62", "#1F2D4A", 2.8)
        ],

        ["sama-gama"] = () => [Stairs, .. Steps.Select(CreateStep)],
        ["obcy-dzwiek"] = () => [Stairs, .. Steps.Where((_, index) => index != 3).Select(CreateStep), Star(46, 36, 8, 17, 9, Orange), Ellipse(46, 36, 6.8, 5.6, Red)],

        ["progresja-gora"] = () => ThreeMotifs(80, -23),
        ["progresja-dol"] = () => ThreeMotifs(35, 23),
        ["powtorzenie"] = () => ThreeMotifs(56, 0)
    };

    /// <summary>Nuty na strzałce pokazującej kierunek.</summary>
    private static VectorPart[] Contour(string path, string tip, string color, string light, params (double X, double Y)[] notes) =>
        [Line(path, light, 9), Filled(tip, color), .. notes.Select(note => Ellipse(note.X, note.Y, 7.4, 6, color))];

    private static VectorPart[] TwoQuavers(double x) =>
    [
        Filled(Invariant($"M {x + 5},30 L {x + 29},24 V 34 L {x + 5},40 Z"), Blue), Line(Invariant($"M {x + 6.4},32 V 68 M {x + 27.6},27 V 63"), Blue, 3.2),
        Ellipse(x + 1, 69, 7, 5.6, Blue), Ellipse(x + 22.4, 64, 7, 5.6, Blue)
    ];

    private static VectorPart[] StrongBeat(double x, double y, double radius) => Ball(x, y, radius, "#D7263D", "#FFB3BB");

    private static VectorPart[] WeakBeat(double x, double y, double radius) => Ball(x, y, radius, "#FFC928", "#FFF3C4");

    private static VectorPart[] Ball(double x, double y, double radius, string color, string light) =>
        [Circle(x, y, radius, color), Circle(x - radius * 0.32, y - radius * 0.34, radius * 0.26, light)];

    private static VectorPart Stairs =>
        Filled("M 3,96 " + string.Concat(Steps.Select(step => Invariant($"V {step.Y + 7} H {step.X + 6.7} "))) + "V 96 Z", "#CFE2FF");

    private static VectorPart CreateStep((double X, double Y) step) => Ellipse(step.X, step.Y, 6.6, 5.4, Blue);

    /// <summary>Ten sam motyw trzy razy, za każdym razem o <paramref name="shift"/> niżej.</summary>
    private static IEnumerable<VectorPart> ThreeMotifs(double top, double shift) =>
        new[] { Blue, Orange, Violet }.SelectMany((color, index) => Motif(9 + index * 32, top + index * shift, color));

    private static VectorPart[] Motif(double x, double y, string color) =>
    [
        Line(Invariant($"M {x},{y} L {x + 9},{y - 9} L {x + 18},{y - 3}"), color, 2.6),
        Circle(x, y, 5, color), Circle(x + 9, y - 9, 5, color), Circle(x + 18, y - 3, 5, color)
    ];
}
