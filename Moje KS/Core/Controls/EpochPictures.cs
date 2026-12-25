using System;
using System.Collections.Generic;
using static KsztalcenieSluchu.Controls.VectorPart;

namespace KsztalcenieSluchu.Controls;

/// <summary>Muzycy z kolejnych epok na polu 100 × 100. Strój i fryzura pomagają zapamiętać, która epoka jest która.</summary>
internal static class EpochPictures
{
    private const string Dark = "#33291F";
    private const string Skin = "#FFD9B3";
    private const string Shade = "#F2C195";
    private const string Mouth = "#A3282F";
    private const string Gold = "#F0B429";

    public static IReadOnlyDictionary<string, Func<IEnumerable<VectorPart>>> All { get; } = new Dictionary<string, Func<IEnumerable<VectorPart>>>
    {
        ["sredniowiecze"] = Monk,
        ["renesans"] = Courtier,
        ["barok"] = Baroque,
        ["klasycyzm"] = Classic,
        ["romantyzm"] = Romantic,
        ["wspolczesnosc"] = Modern
    };

    /// <summary>Szyja i głowa z uśmiechem.</summary>
    private static VectorPart[] Head() =>
    [
        Filled("M 43,56 H 57 V 72 Q 50,79 43,72 Z", Shade), Ellipse(50, 40, 19, 22, Skin),
        Circle(42.5, 38, 2.5, Dark), Circle(57.5, 38, 2.5, Dark), Line("M 43,49 Q 50,56 57,49", Mouth, 2.6)
    ];

    private static VectorPart Shoulders(string color) => Filled("M 14,100 C 14,78 30,69 50,69 C 70,69 86,78 86,100 Z", color);

    /// <summary>Mnich w kapturze z księgą, w której są nuty.</summary>
    private static IEnumerable<VectorPart> Monk() =>
    [
        Shoulders("#8A5A33"), Filled("M 50,1 C 66,8 86,20 82,50 C 82,68 72,78 50,80 C 28,78 18,68 18,50 C 14,20 34,8 50,1 Z", "#8A5A33"),
        Filled("M 50,12 C 66,14 75,26 74,44 C 74,60 66,70 50,72 C 34,70 26,60 26,44 C 25,26 34,14 50,12 Z", "#4A2C1A"), .. Head(),
        Filled("M 31,36 C 30,22 40,24 50,24 C 60,24 70,22 69,36 C 63,29 37,29 31,36 Z", "#B07A45"), Line("M 50,80 V 98", "#6B4426", 2),
        Filled("M 20,78 Q 36,74 50,80 Q 64,74 80,78 V 98 Q 64,94 50,99 Q 36,94 20,98 Z", "#FFF6DC"), Line("M 50,80 V 99", "#B08A4A", 1.6),
        Line("M 25,84 H 45 M 25,90 H 45 M 55,84 H 75 M 55,90 H 75", "#C23B3B", 1.2),
        Filled("M 28,82 h 4 v 4 h -4 Z M 36,86 h 4 v 4 h -4 Z M 59,86 h 4 v 4 h -4 Z M 67,82 h 4 v 4 h -4 Z", Dark)
    ];

    /// <summary>Dworzanin w kryzie i berecie z piórem.</summary>
    private static IEnumerable<VectorPart> Courtier() =>
    [
        Shoulders("#1F8A5B"), Line("M 36,76 L 32,100 M 64,76 L 68,100 M 50,80 V 100", Gold, 3), .. Head(),
        Filled("M 31,40 C 30,58 36,64 38,66 C 34,52 34,44 35,34 Z M 69,40 C 70,58 64,64 62,66 C 66,52 66,44 65,34 Z", "#7A4522"),
        Filled("M 24,70 Q 27,62 33,66 Q 37,60 42,65 Q 46,60 50,65 Q 54,60 58,65 Q 63,60 67,66 Q 73,62 76,70 Q 73,79 67,75 Q 63,81 58,76 Q 54,81 50,76 Q 46,81 42,76 Q 37,81 33,75 Q 27,79 24,70 Z", "#FFFFFF"),
        Line("M 33,66 V 75 M 42,65 V 76 M 50,65 V 76 M 58,65 V 76 M 67,66 V 75", "#9FB4CC", 1.4),
        Filled("M 24,28 C 20,8 46,2 58,6 C 78,8 82,22 76,28 C 62,22 40,22 24,28 Z", "#B3305E"), Filled("M 26,27 C 42,20 60,20 75,27 L 74,31 C 60,25 40,25 27,31 Z", "#8A1F45"),
        Filled("M 66,14 C 74,2 88,0 97,8 C 90,8 92,14 86,14 C 84,20 74,20 66,18 Z", Gold)
    ];

    /// <summary>Wielka kręcona peruka i żabot.</summary>
    private static IEnumerable<VectorPart> Baroque() =>
    [
        Filled("M 50,3 C 26,1 18,18 19,34 C 8,42 10,56 16,62 C 8,72 14,86 26,86 H 74 C 86,86 92,72 84,62 C 90,56 92,42 81,34 C 82,18 74,1 50,3 Z", "#8A5A33"),
        Shoulders("#A3282F"), Line("M 28,80 V 100 M 72,80 V 100", Gold, 3.4), .. Head(),
        Filled("M 30,40 C 28,18 42,14 50,20 C 58,14 72,18 70,40 C 67,28 58,25 50,26 C 42,25 33,28 30,40 Z", "#8A5A33"),
        Line("M 24,38 Q 16,46 24,52 Q 14,60 23,67 Q 16,75 27,79 M 76,38 Q 84,46 76,52 Q 86,60 77,67 Q 84,75 73,79 M 36,12 Q 28,18 30,26 M 64,12 Q 72,18 70,26 M 50,8 V 18", "#5E3A1C", 2.6),
        Filled("M 42,70 Q 50,75 58,70 L 63,86 Q 56,83 55,92 Q 50,86 45,92 Q 44,83 37,86 Z", "#FFFFFF"), Line("M 47,76 L 45,86 M 53,76 L 55,86", "#9FB4CC", 1.4)
    ];

    /// <summary>Biała peruka z loczkami nad uszami i kokardą.</summary>
    private static IEnumerable<VectorPart> Classic() =>
    [
        Filled("M 70,54 L 86,60 L 84,70 L 74,66 L 80,76 L 70,78 L 66,62 Z", "#2B2F45"), Shoulders("#1E88D0"), Line("M 32,77 L 42,100 M 68,77 L 58,100", Gold, 3), .. Head(),
        Filled("M 28,40 C 20,8 38,4 50,5 C 62,4 80,8 72,40 C 70,28 62,21 50,21 C 38,21 30,28 28,40 Z", "#D9E2F0"),
        Ellipse(27, 38, 8, 4.6, "#D9E2F0"), Ellipse(27, 47, 8, 4.6, "#D9E2F0"), Ellipse(73, 38, 8, 4.6, "#D9E2F0"), Ellipse(73, 47, 8, 4.6, "#D9E2F0"),
        Line("M 28,40 C 20,8 38,4 50,5 C 62,4 80,8 72,40 M 20,42.6 H 34 M 20,51.6 H 34 M 66,42.6 H 80 M 66,51.6 H 80 M 38,12 Q 50,8 62,12 M 35,18 Q 50,13 65,18", "#7F92B0", 2),
        Filled("M 41,71 Q 50,76 59,71 L 62,84 L 50,80 L 38,84 Z", "#FFFFFF"), Line("M 50,75 V 82", "#9FB4CC", 1.4)
    ];

    /// <summary>Romantyk w ciemnym surducie, z rozwianymi włosami i czerwonym halsztukiem, a nad nim księżyc.</summary>
    private static IEnumerable<VectorPart> Romantic() =>
    [
        Filled("M 90,6 A 11,11 0 1 0 97,23 A 9,9 0 1 1 90,6 Z", Gold), Shoulders("#2F3560"), .. Head(),
        Filled("M 30,46 C 18,38 22,10 44,8 C 62,0 84,14 78,30 C 82,38 76,48 70,48 C 72,38 70,30 64,24 C 54,32 38,26 32,34 C 31,38 31,42 30,46 Z", "#7A4522"),
        Filled("M 38,68 L 50,75 L 62,68 L 65,78 L 50,82 L 35,78 Z", "#FFFFFF"), Filled("M 50,76 L 37,71 V 84 Z M 50,76 L 63,71 V 84 Z M 47,77 H 53 L 58,95 L 50,91 L 42,95 Z", "#D32F2F"),
        Filled("M 32,74 L 44,100 H 24 C 24,90 26,80 32,74 Z M 68,74 L 56,100 H 76 C 76,90 74,80 68,74 Z", "#454D85")
    ];

    /// <summary>Słuchawki, okulary i koszulka z piorunem.</summary>
    private static IEnumerable<VectorPart> Modern() =>
    [
        Shoulders("#8E5BD0"), Filled("M 54,78 L 42,91 H 49 L 45,100 H 51 L 60,87 H 53 L 58,78 Z", Gold), .. Head(),
        Filled("M 31,34 L 28,20 L 37,22 L 38,10 L 47,17 L 54,6 L 59,17 L 69,11 L 67,22 L 74,24 L 69,34 C 62,24 38,24 31,34 Z", "#E2508F"),
        Line("M 28,40 C 24,-2 76,-2 72,40", "#2B2F45", 4.4), Ellipse(27, 42, 6, 10, "#1E88D0"), Ellipse(73, 42, 6, 10, "#1E88D0"),
        Line("M 34,38 A 7,6.4 0 1 0 48,38 A 7,6.4 0 1 0 34,38 M 52,38 A 7,6.4 0 1 0 66,38 A 7,6.4 0 1 0 52,38 M 48,37 Q 50,35 52,37", "#2B2F45", 2.4)
    ];
}
