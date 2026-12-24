using System;
using System.Collections.Generic;
using System.Linq;
using static System.FormattableString;
using static KsztalcenieSluchu.Controls.VectorPart;

namespace KsztalcenieSluchu.Controls;

/// <summary>Rysunki instrumentów na polu 100 × 100.</summary>
internal static class InstrumentPictures
{
    private const string Gold = "#F2B61F";
    private const string GoldLight = "#FFE28A";
    private const string GoldDark = "#C98A10";
    private const string BellInside = "#8A5A05";
    private const string Silver = "#AEBBCF";
    private const string SilverLight = "#EEF3FA";
    private const string SilverDark = "#7C8BA3";
    private const string WoodLight = "#E9A45C";
    private const string Black = "#2B2733";
    private const string White = "#FFFFFF";
    private const string Skin = "#FFF7EA";
    private const string Stick = "#E8C48E";
    private const string Reed = "#E8C27A";

    private static readonly string[] Rainbow = { "#E05A47", "#F28C38", "#F6C545", "#7DBB57", "#45A5C4", "#4B76C9", "#8E63C7", "#D661A3", "#E05A47" };

    public static IReadOnlyDictionary<string, Func<IEnumerable<VectorPart>>> All { get; } = new Dictionary<string, Func<IEnumerable<VectorPart>>>
    {
        ["fortepian"] = () => Piano,
        ["klawesyn"] = () => Harpsichord,
        ["organy"] = () => Organ,
        ["akordeon"] = () => Accordion,
        ["skrzypce"] = () => [.. Turn(38, Strings(ViolinBody, "#C9702B", "#7A3E14", WoodLight)), .. Bow(-38, 56, 3, 97)],
        ["wiolonczela"] = () => [.. Turn(8, [Endpin, .. Strings(ViolinBody, "#B4551E", "#5E2A0C", WoodLight)]), .. Bow(74, 58, 4, 96)],
        ["kontrabas"] = () => [Endpin, .. Strings(DoubleBassBody, "#8A3F16", "#43200B", "#D08A48"), .. Bow(-76, 60, 6, 94)],
        ["gitara"] = () => Guitar,
        ["harfa"] = () => Harp,
        ["flet"] = () => Flute,
        ["klarnet"] = () => Clarinet,
        ["oboj"] = () => Oboe,
        ["fagot"] = () => Bassoon,
        ["saksofon"] = () => Saxophone,
        ["trabka"] = () => Trumpet,
        ["waltornia"] = () => Horn,
        ["puzon"] = () => Trombone,
        ["tuba"] = () => Tuba,
        ["werbel"] = () => SnareDrum,
        ["kotly"] = () => Timpani,
        ["ksylofon"] = () => [Rails(47.5, 16.5, 10.5, "#6B4A2F"), .. Bars(47.5, 25, "#66FFFFFF", Rainbow), .. Mallets(0, "#5B3A8C")],
        ["marimba"] = () => [.. Resonators(Gold), Rails(34, 12, 8, "#6B4A2F"), .. Bars(34, 22, "#E39A6B", "#A44A21", "#B4552A"), .. Mallets(-12, "#C2377E")],
        ["wibrafon"] = () => [.. Resonators("#7FA6D8"), Rails(34, 12, 8, "#4C5D78"), .. Bars(34, 22, White, "#C9D6E8", "#B7C7DE"), .. Mallets(-12, "#1E6FD0")],
        ["dzwony"] = () => TubularBells
    };

    // ---- Klawiszowe ----

    private static VectorPart[] Piano =>
    [
        Filled("M 14,46 C 12,20 30,6 50,8 C 66,10 62,24 78,26 C 90,28 92,38 91,46 Z", "#453A5A"),
        Filled("M 20,46 C 19,27 32,14 48,15.5 C 60,17 57,30 74,32.5 C 83,34 85,40 85,46 Z", "#E9A93C"),
        Line("M 30,45 L 42,20 M 40,45 L 50,21 M 50,45 L 56,29 M 60,45 L 64,33 M 70,45 L 72,35", "#FFF1CC", 1.3), Line("M 80,46 L 70,20", Black, 2.6),
        Filled("M 8,46 H 93 V 62 H 8 Z", Black), Filled("M 8,49 H 93 V 51 H 8 Z", "#6A5F80"), .. Keys(8, 62, 60, 9, White, Black),
        Filled("M 6,71 H 70 V 74.5 H 6 Z", Black), Filled("M 14,74 H 21 L 19.5,95 H 15.5 Z M 80,62 H 87 L 85.5,95 H 81.5 Z", Black),
        Line("M 50,74 V 92 M 44,93 H 56", GoldDark, 3)
    ];

    // Dawne klawesyny często miały kolory klawiszy odwrócone
    private static VectorPart[] Harpsichord =>
    [
        Filled("M 12,48 C 10,30 22,12 44,6 C 60,2 64,10 80,16 L 92,20 V 48 Z", "#2F7D5B"),
        Filled("M 18,48 C 17,34 27,19 45,13 C 58,9 63,16 78,22 L 87,25 V 48 Z", "#F6E3B4"),
        Line("M 30,46 C 36,34 44,36 50,28 M 44,40 C 50,40 54,34 52,28 M 62,46 C 64,36 74,36 76,28", "#C2377E", 2),
        Circle(50, 26, 3.4, "#C2377E"), Circle(76, 27, 3.4, "#1E6FD0"), Circle(33, 40, 3, "#1E6FD0"),
        Filled("M 6,48 H 94 V 63 H 6 Z", "#2F7D5B"), Line("M 10,52 H 90 V 59 H 10 Z", Gold, 1.8), .. Keys(6, 63, 62, 9, "#3A3344", Skin),
        Filled("M 4,72 H 70 V 75.5 H 4 Z", "#24604A"), Line("M 14,76 L 17,84 L 13,95 M 58,76 L 55,84 L 59,95 M 86,63 L 83,78 L 87,95", GoldDark, 5)
    ];

    private static VectorPart[] Organ =>
    [
        Filled("M 6,96 V 40 L 14,30 L 50,2 L 86,30 L 94,40 V 96 Z", "#8A4A20"),
        .. new (double X, double Top)[] { (12, 34), (22.5, 24), (33, 15), (43.5, 7), (54, 7), (64.5, 15), (75, 24), (85.5, 34) }.SelectMany(pipe => Pipe(pipe.X, pipe.Top)),
        Filled("M 4,64 H 96 V 97 H 4 Z", "#A85F2B"), Filled("M 4,64 H 96 V 68 H 4 Z", Gold), .. Keys(22, 72, 56, 7, White, Black), .. Keys(22, 81, 56, 7, White, Black),
        Circle(12.5, 78, 2.4, GoldLight), Circle(12.5, 85, 2.4, GoldLight), Circle(87.5, 78, 2.4, GoldLight), Circle(87.5, 85, 2.4, GoldLight)
    ];

    private static VectorPart[] Pipe(double x, double top) =>
    [
        Filled(Invariant($"M {x - 1.6},{top + 4} Q {x - 1.6},{top} {x + 2.9},{top} Q {x + 7.4},{top} {x + 7.4},{top + 4} V 66 H {x - 1.6} Z"), Silver),
        Box(x, top + 4, 2, 56 - top, SilverLight), Filled(Invariant($"M {x + 0.4},54 L {x + 2.9},49 L {x + 5.4},54 Z"), "#5D6B84")
    ];

    private static VectorPart[] Accordion =>
    [
        Filled("M 30,20 L 36,14 L 42,20 L 48,14 L 54,20 L 60,14 L 66,20 V 80 L 60,86 L 54,80 L 48,86 L 42,80 L 36,86 L 30,80 Z", "#B3202F"),
        Line("M 36,15 V 85 M 48,15 V 85 M 60,15 V 85", "#F7B6BD", 2), Line("M 42,20 V 80 M 54,20 V 80", "#6F0F1B", 2),
        Filled("M 5,14 H 31 V 86 H 5 Z M 65,14 H 94 V 86 H 65 Z", "#E53946"),
        Filled("M 5,14 H 31 V 19 H 5 Z M 65,14 H 94 V 19 H 65 Z M 5,81 H 31 V 86 H 5 Z M 65,81 H 94 V 86 H 65 Z", Gold),
        Box(6, 23, 12, 54, White), Line("M 6,30.7 H 18 M 6,38.4 H 18 M 6,46.1 H 18 M 6,53.8 H 18 M 6,61.5 H 18 M 6,69.2 H 18", Black, 1),
        .. new[] { 28.6, 36.4, 51.8, 59.4, 67.2 }.Select(y => Box(11, y, 7, 4, Black)),
        .. from x in new[] { 72, 79.5, 87 } from y in new[] { 28, 36, 44, 52, 60, 68 } select Circle(x, y, 2.5, Skin),
        Line("M 23,28 V 72 M 27,28 V 72", "#8E1220", 1.6)
    ];

    private static VectorPart[] Keys(double x, double y, double width, double height, string white, string black)
    {
        // Dwie oktawy: między trzecim i czwartym oraz siódmym i ósmym klawiszem nie ma czarnego
        const int count = 14;
        var step = width / count;
        var borders = Enumerable.Range(1, count - 1).ToList();
        return
        [
            Box(x, y, width, height, white),
            Line(string.Join(" ", borders.Select(index => Invariant($"M {x + step * index:F2},{y} V {y + height}"))), white == White ? Black : "#8A8494", 0.9),
            .. borders.Where(index => index % 7 is not (3 or 0)).Select(index => Box(x + step * (index - 0.28), y, step * 0.56, height * 0.58, black))
        ];
    }

    // ---- Strunowe ----

    private const string ViolinBody =
        "M 50,39 C 63,37 71,43 69,51 C 68,56 62.5,57 62.5,62 C 62.5,67 74,68 74,79 C 74,90 61,93 50,93 C 39,93 26,90 26,79 C 26,68 37.5,67 37.5,62 C 37.5,57 32,56 31,51 C 29,43 37,37 50,39 Z";

    // Kontrabas ma opadające ramiona
    private const string DoubleBassBody =
        "M 50,33 C 54,39 68,41 69,50 C 69.5,56 63,57 63,62 C 63,67 76,68 76,79 C 76,90 62,93 50,93 C 38,93 24,90 24,79 C 24,68 37,67 37,62 C 37,57 30.5,56 31,50 C 32,41 46,39 50,33 Z";

    private static VectorPart Endpin => Line("M 50,90 V 99", SilverDark, 2.4);

    private static VectorPart[] Strings(string body, string color, string dark, string light) =>
    [
        Filled(body, color), Filled("M 46.6,15 H 53.4 L 54.4,60 H 45.6 Z", Black), Line("M 43,14 H 57 M 43,19.5 H 57", dark, 3.2),
        Circle(50, 9, 5, dark), Circle(50, 9, 2, light), Line("M 40.5,59 C 43.5,63 38,68 41.5,72.5 M 59.5,59 C 56.5,63 62,68 58.5,72.5", dark, 2),
        Filled("M 46,75 H 54 L 52.6,89 H 47.4 Z", Black), Box(43, 69, 14, 2.8, light), Line("M 48.6,16 V 76 M 51.4,16 V 76", "#F7EBD8", 0.9)
    ];

    private static IEnumerable<VectorPart> Bow(double degrees, double x, double top, double bottom) => Turn(
        degrees,
        Line(Invariant($"M {x},{top} V {bottom}"), "#7A3E14", 2.6), Line(Invariant($"M {x - 3},{top + 5} V {bottom - 5}"), "#F4EFE6", 1.6),
        Box(x - 4, bottom - 11, 5, 9, Black));

    private static IEnumerable<VectorPart> Guitar => Turn(
        38,
        Filled("M 50,40 C 66,38 72,46 70,54 C 69,60 64.5,61 66.5,66 C 70,71 79,74 78,84 C 76,96 61,97 50,97 C 39,97 24,96 22,84 C 21,74 30,71 33.5,66 C 35.5,61 31,60 30,54 C 28,46 34,38 50,40 Z", "#F0A13A"),
        Line("M 50,41.5 C 64,40 69.5,47 68,53.5 C 67,59 62.5,61 64.5,66.6 C 68.5,72.5 76.5,75 75.5,83.6 C 74,94 61,95 50,95 C 39,95 26,94 24.5,83.6 C 23.5,75 31.5,72.5 35.5,66.6 C 37.5,61 33,59 32,53.5 C 30.5,47 36,40 50,41.5 Z", "#A9571A", 1.6),
        Circle(50, 64, 9.5, "#A9571A"), Circle(50, 64, 7.5, "#3A2113"), Box(46.4, 12, 7.2, 45, "#5E3416"),
        Line("M 46.4,20 H 53.6 M 46.4,28 H 53.6 M 46.4,35 H 53.6 M 46.4,41.5 H 53.6 M 46.4,47 H 53.6", "#E3D3BC", 1),
        Filled("M 44.5,-3 H 55.5 L 54.4,13 H 45.6 Z", "#3A2113"), Circle(42.5, 0.5, 2.1, Silver), Circle(42.8, 5.4, 2.1, Silver),
        Circle(57.5, 0.5, 2.1, Silver), Circle(57.2, 5.4, 2.1, Silver), Box(39, 82, 22, 4, "#5E3416"), Line("M 48,4 V 83 M 50,4 V 83 M 52,4 V 83", "#FFF6E4", 0.7));

    private static VectorPart[] Harp =>
    [
        Filled("M 12,88 H 50 L 54,96 H 8 Z", GoldDark),
        Line("M 32,24 V 80 M 38,25 V 74 M 44,28 V 67 M 50,30 V 60 M 56,30 V 53 M 62,28 V 45 M 68,24 V 38", "#7FA6D8", 1.3),
        Line("M 86,16 L 32,87", "#E19A17", 9), Line("M 84,14 L 30,85", GoldLight, 2), Line("M 20,14 V 88", Gold, 7.5), Line("M 18.5,16 V 86", GoldLight, 1.8),
        Line("M 20,13 C 32,2 40,26 56,25 C 70,24 74,8 87,14", Gold, 7), Circle(20, 12, 6.5, GoldDark), Circle(20, 12, 3, GoldLight), Circle(87, 14, 5, GoldDark)
    ];

    // ---- Dęte drewniane ----

    private static IEnumerable<VectorPart> Flute => Turn(
        58,
        [
            Box(45.5, 1, 9, 98, Silver), Box(47, 2, 2, 96, SilverLight), Box(44.6, 1, 10.8, 3, SilverDark), Box(44.6, 28, 10.8, 3.5, SilverDark),
            Box(44.6, 78, 10.8, 3, SilverDark), Ellipse(52.5, 17, 6, 8, SilverDark), Ellipse(53.4, 17, 2, 3, "#33405A"),
            .. Holes(4.4, (52, 38), (52, 45.5), (52, 53), (52, 60.5), (52, 68), (52, 74.5), (52, 86)), Line("M 57.5,42 V 66", SilverDark, 2.2)
        ]);

    private static IEnumerable<VectorPart> Clarinet => Turn(
        28,
        [
            Filled("M 46.8,0 H 51 L 54,14 H 46 Z", "#17151C"), Line("M 47.4,2 L 46.8,11", "#E9D9A8", 2),
            Filled("M 45.3,14 H 54.7 V 80 C 55,87 60,92 66,96 H 34 C 40,92 45,87 45.3,80 Z", Black), Box(47, 16, 1.6, 66, "#6A6379"),
            Box(44.6, 14, 10.8, 2.6, Silver), Box(44.6, 21.5, 10.8, 2.5, Silver), Box(44.6, 48, 10.8, 3, Silver), Box(44.6, 77, 10.8, 3, Silver),
            Box(34, 94, 32, 3, Silver), .. Holes(3.9, (50.6, 29.5), (50.6, 36), (50.6, 42.5), (50.6, 57), (50.6, 63.5), (50.6, 70)),
            Line("M 57,27 V 44 M 43,55 V 73", Silver, 2.2)
        ]);

    private static IEnumerable<VectorPart> Oboe => Turn(
        28,
        [
            Filled("M 49.2,-6 H 50.8 L 51.6,8 H 48.4 Z", Reed), Box(48.6, 6, 2.8, 5, "#A9571A"),
            Filled("M 47.4,11 H 52.6 L 54.4,82 C 56,86 58,90 57,96 H 43 C 42,90 44,86 45.6,82 Z", "#4A2618"), Filled("M 48.4,13 H 49.6 L 49,82 H 47.6 Z", "#9A6450"),
            Box(46.3, 11, 7.4, 2, Gold), Box(45.6, 46, 8.8, 2.6, Gold), Box(45, 80, 10, 2.4, Gold), Box(43, 94, 14, 3, Gold),
            .. Holes(3.2, new[] { 20d, 26, 32, 38, 54, 60, 66, 72 }.Select(y => (50.8, y)).ToArray()), Line("M 56,18 V 40 M 44,52 V 74 M 56.5,56 V 70", Silver, 1.9)
        ]);

    private static IEnumerable<VectorPart> Bassoon => Turn(
        12,
        [
            Line("M 43.5,27 V 16 C 43.5,8 36,6 29,11 L 18,18", SilverDark, 2.8), Filled("M 19,15.5 L 8,20 L 9.5,24 L 20.5,19.6 Z", Reed),
            Box(39, 26, 9, 46, "#9B3A1D"), Box(50, 1, 10, 71, "#9B3A1D"), Filled("M 38,68 H 61 V 92 Q 49.5,101 38,92 Z", "#7D2A12"),
            Box(40.5, 28, 1.5, 40, "#D98A64"), Box(51.6, 8, 1.6, 60, "#D98A64"), Box(49, 0, 12, 5.5, "#EAD9B8"), Box(38.4, 25, 10.2, 3, Silver),
            Box(49, 30, 12, 3, Silver), Box(37, 67, 25, 3.5, Silver),
            .. Holes(3.4, (44.5, 36), (44.5, 44), (44.5, 52), (56, 42), (56, 50), (56, 58), (55, 78), (55, 86), (44, 82)), Line("M 64,40 V 62", Silver, 2.2)
        ]);

    private static VectorPart[] Saxophone =>
    [
        Filled("M 6,15 L 21,10 L 23,16 L 9,20.5 Z", "#17151C"), Line("M 21,13.6 C 30,8 38,9 40,18", GoldDark, 5), Line("M 21,13 C 30,7.4 38,8.4 40,18", Gold, 3.4),
        Filled("M 36.5,17 H 43.5 L 53,68 C 55,79 65,80 66.5,70 L 69,50 C 70,41 74,35 81,31 L 95,45 C 89,49 87,54 86,61 L 83.5,78 C 80,99 45,99 41,76 Z", Gold),
        Filled("M 38.4,20 H 40.4 L 48,72 C 50,84 58,89 66,88 C 54,92 46,86 44,75 Z", GoldLight),
        .. Turn(45, Ellipse(68.4, 14.6, 12, 4.4, GoldDark), Ellipse(68.4, 13.8, 9.4, 2.6, BellInside)), Box(35.4, 16, 9.2, 3, GoldDark),
        .. new[] { (44, 30), (45.4, 38), (47, 46), (49.4, 58), (51, 66), (62, 84), (75, 64), (74, 74) }.SelectMany(key => Button(key.Item1, key.Item2, 4, GoldDark, "#FFF7DC")),
        Line("M 37,30 L 41.4,60", GoldDark, 2)
    ];

    // ---- Dęte blaszane ----

    private static VectorPart[] Trumpet =>
    [
        .. BrassTube("M 66,44 H 32 A 11.5,11.5 0 0 0 32,67 H 68 A 11.5,11.5 0 0 0 68,44", 6.4), .. BrassTube("M 12,44 H 70", 6.4),
        Filled("M 62,41 C 78,40 88,31 94,17 V 71 C 88,57 78,48 62,47 Z", Gold), Filled("M 66,42 C 80,40.5 88,33 93,22 L 93,30 C 88,38 80,42.4 66,43.4 Z", GoldLight),
        Ellipse(94, 44, 3.4, 27.5, GoldDark), Ellipse(94.4, 44, 1.7, 24, BellInside), Filled("M 2,38 L 12,41.4 V 46.6 L 2,50 Z", SilverDark),
        .. new[] { 38, 47, 56 }.SelectMany(x => Valve(x, 34, 40))
    ];

    private static VectorPart[] Horn =>
    [
        Line("M 20,24 L 8,12", SilverDark, 3), Filled("M 3,9 L 9,4 L 12,14 Z", SilverDark), Line("M 14,18 C 30,26 24,32 20,42", GoldDark, 5),
        .. BrassTube("M 46,17 A 28,28 0 1 1 45.9,17 Z", 8.6), Line("M 46,30 A 15,15 0 1 1 45.9,30 Z", GoldDark, 6), Line("M 46,30 A 15,15 0 1 1 45.9,30 Z", GoldLight, 3.6),
        Filled("M 48,70 C 62,72 70,80 66,99 L 99,62 C 82,68 74,60 72,46 Z", Gold), Filled("M 50,71 C 63,72 70,78 69,92 L 76,85 C 74,76 66,70 52,69 Z", GoldLight),
        .. Turn(-48, Ellipse(49.1, 94.8, 25, 4.8, GoldDark), Ellipse(49.1, 95.6, 21, 2.8, BellInside)), .. Holes(4.6, (38, 40), (46, 45), (54, 50))
    ];

    private static VectorPart[] Trombone =>
    [
        .. BrassTube("M 60,30 H 22 A 13,13 0 0 0 22,56 H 34", 7), Filled("M 52,27 C 74,27 86,20 94,6 V 54 C 86,40 74,33 52,33 Z", Gold),
        Filled("M 56,28 C 76,27.4 86,21 93,11 V 18 C 86,26 76,29.4 56,29.6 Z", GoldLight), Ellipse(94, 30, 3.2, 24.4, GoldDark), Ellipse(94.4, 30, 1.6, 21, BellInside),
        Line("M 30,60 H 88 A 7,7 0 0 1 88,76 H 20", SilverDark, 5.6), Line("M 30,60 H 88 A 7,7 0 0 1 88,76 H 20", SilverLight, 3),
        Line("M 36,54 V 78 M 54,60 V 76", GoldDark, 3.4), Filled("M 8,70 L 20,73.4 V 78.6 L 8,82 Z", SilverDark)
    ];

    private static VectorPart[] Tuba =>
    [
        .. BrassTube("M 62,42 V 74 A 19,17 0 0 1 24,74 V 52 A 13,13 0 0 1 48,50", 14), Filled("M 32,8 H 94 C 80,18 71,28 69,48 H 55 C 54,28 46,18 32,8 Z", Gold),
        Filled("M 38,10 H 48 C 55,20 58,30 58.6,47 H 55.6 C 54.6,29 48,19 38,10 Z", GoldLight), Ellipse(63, 7.6, 31, 5.4, GoldDark), Ellipse(63, 7.2, 27, 3.4, BellInside),
        .. new[] { 33, 41, 49 }.SelectMany(x => Valve(x, 50, 30)), Line("M 24,52 C 20,38 14,36 10,34", GoldDark, 4), Filled("M 3,29 L 12,31 L 10,38 L 2,37 Z", SilverDark)
    ];

    /// <summary>Rurka z ciemniejszym brzegiem.</summary>
    private static VectorPart[] BrassTube(string path, double thickness) => [Line(path, GoldDark, thickness), Line(path, Gold, thickness * 0.72)];

    private static VectorPart[] Valve(double x, double top, double height) =>
    [
        Box(x, top, 6.4, height, GoldDark), Box(x + 1, top + 1, 2, height - 2, GoldLight), Line(Invariant($"M {x + 3.2},{top} V {top - 7}"), SilverDark, 2),
        Ellipse(x + 3.2, top - 8, 4, 2.5, SilverDark), Ellipse(x + 3.2, top - 8.5, 3, 1.5, SilverLight)
    ];

    // ---- Perkusyjne ----

    private static VectorPart[] SnareDrum =>
    [
        Filled("M 12,48 V 76 A 38,14 0 0 0 88,76 V 48 Z", "#D7263D"), Filled("M 12,70 V 78 A 38,14 0 0 0 88,78 V 70 A 38,14 0 0 1 12,70 Z", Silver),
        Filled("M 12,46 V 54 A 38,14 0 0 0 88,54 V 46 Z", Silver), Line("M 20,57 V 82 M 35,63 V 88 M 50,65 V 90 M 65,63 V 88 M 80,57 V 82", White, 3),
        Ellipse(50, 46, 38, 14, SilverDark), Ellipse(50, 45, 35, 12, Skin), Line("M 10,8 L 48,42 M 90,8 L 54,41", "#B9793A", 5),
        Ellipse(49, 43, 4.6, 3.8, "#8A4A20"), Ellipse(53, 42, 4.6, 3.8, "#8A4A20")
    ];

    private static VectorPart[] Timpani =>
    [
        Line("M 16,62 L 10,94 M 40,62 L 46,94 M 28,70 V 94 M 60,62 L 54,94 M 86,62 L 92,94 M 73,72 V 94", SilverDark, 3),
        Filled("M 46,36 H 98 C 98,62 88,76 72,76 C 56,76 46,62 46,36 Z", "#C8692E"), Filled("M 52,42 C 53,58 59,68 67,72 C 57,72 50,62 49,42 Z", "#F0A878"),
        Ellipse(72, 36, 27, 8, SilverDark), Ellipse(72, 35, 24.6, 6.4, Skin),
        Filled("M 3,42 H 49 C 49,64 40,75 26,75 C 12,75 3,64 3,42 Z", "#D9773A"), Filled("M 8,48 C 9,60 14,68 21,72 C 12,71 6,62 5.4,48 Z", "#F7BC94"),
        Ellipse(26, 42, 24, 7.4, SilverDark), Ellipse(26, 41, 21.6, 5.8, Skin), Line("M 38,6 L 28,36 M 60,6 L 68,30", Stick, 3),
        .. Button(27.6, 37, 6, "#B7A58C", White), .. Button(68.6, 31, 6, "#B7A58C", White)
    ];

    private static VectorPart[] TubularBells =>
    [
        Line("M 8,10 H 92", "#5D4A3A", 6), Line("M 11,10 V 94 M 89,10 V 94 M 4,95 H 18 M 82,95 H 96", "#5D4A3A", 5),
        .. Enumerable.Range(0, 7).SelectMany(index => TubularBell(19 + index * 9.5, 90 - index * 6)),
        Line("M 96,60 L 74,34", Stick, 3), Filled("M 66,33 L 74,25 L 80,31 L 72,39 Z", "#8A4A20")
    ];

    private static VectorPart[] TubularBell(double x, double bottom) =>
    [
        Line(Invariant($"M {x + 3.2},12 V 20"), "#5D4A3A", 1.4), Box(x, 18, 6.4, bottom - 18, Gold), Box(x + 1.2, 19, 1.6, bottom - 20, GoldLight),
        Box(x - 0.6, 17, 7.6, 4, GoldDark)
    ];

    private const int BarCount = 9;

    private static double GetBarLeft(int index) => 6 + index * 9.9;

    /// <summary>Sztabki coraz krótsze ku wyższym dźwiękom.</summary>
    private static IEnumerable<VectorPart> Bars(double center, double half, string light, params string[] colors) =>
        Enumerable.Range(0, BarCount).SelectMany(index =>
        {
            var x = GetBarLeft(index);
            var reach = half - index * 1.6;
            return new[] { Box(x, center - reach, 8.4, 2 * reach, colors[index % colors.Length]), Box(x + 1.2, center - reach + 1.5, 1.8, 2 * reach - 3, light) };
        });

    /// <summary>Belki, na których leżą sztabki; schodzą się ku krótszym.</summary>
    /// <param name="start">Odległość belek od środka po stronie najdłuższej sztabki.</param>
    private static VectorPart Rails(double center, double start, double end, string color) =>
        Line(Invariant($"M 4,{center - start} L 96,{center - end} M 4,{center + start} L 96,{center + end}"), color, 4);

    /// <summary>Rezonatory pod sztabkami marimby i wibrafonu.</summary>
    private static IEnumerable<VectorPart> Resonators(string color) => Enumerable.Range(0, BarCount).Select(index =>
    {
        var x = GetBarLeft(index);
        var bottom = 96 - index * 4.2;
        return Filled(Invariant($"M {x + 1.6},50 H {x + 7} V {bottom} Q {x + 4.3},{bottom + 3} {x + 1.6},{bottom} Z"), color);
    });

    private static VectorPart[] Mallets(double shift, string color) =>
    [
        Line(Invariant($"M 30,{96 + shift} L 52,{60 + shift} M 78,{97 + shift} L 66,{58 + shift}"), Stick, 2.6),
        Circle(53, 58 + shift, 5.4, color), Circle(65.4, 55 + shift, 5.4, color)
    ];

    // ---- Wspólne ----

    private static VectorPart Box(double x, double y, double width, double height, string color) =>
        Filled(Invariant($"M {x:F2},{y:F2} h {width:F2} v {height:F2} h {-width:F2} Z"), color);

    private static IEnumerable<VectorPart> Holes(double radius, params (double X, double Y)[] places) =>
        places.SelectMany(place => Button(place.X, place.Y, radius, SilverDark, SilverLight));

    private static VectorPart[] Button(double x, double y, double radius, string border, string color) => [Circle(x, y, radius, border), Circle(x, y, radius * 0.66, color)];
}
