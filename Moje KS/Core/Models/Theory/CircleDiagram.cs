using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Miejsce na kole kwintowym.</summary>
/// <param name="Hour">Od 0 do 11, zgodnie z ruchem wskazówek zegara; na górze, czyli na 0, stoją C-dur i a-moll.</param>
/// <param name="IsMajor">Zewnętrzny pierścień ma tonacje durowe, a wewnętrzny molowe.</param>
public sealed record CirclePlace(int Hour, bool IsMajor)
{
    public const int Count = 12;

    public static CirclePlace Of(Tonality key) => new((CircleOfFifths.GetSignNumber(key) + Count) % Count, key.IsMajor);
}

/// <summary>Zaznaczone miejsce koła.</summary>
/// <param name="Color">Kolor tła, np. „#FFE08A”.</param>
/// <param name="Text">Napis zamiast nazwy tonacji, np. „?”; null zostawia nazwę.</param>
public sealed record CircleMark(CirclePlace Place, string Color, string? Text = null);

/// <summary>Koło kwintowe do narysowania.</summary>
/// <param name="Keys">Tonacje, których nazwy widać. Pozostałe miejsca są puste.</param>
public sealed record CircleDiagram(IReadOnlyList<Tonality> Keys, IReadOnlyList<CircleMark> Marks)
{
    public const string AskedColor = "#FFE08A";
    public const string RightColor = "#A9DDB5";
    public const string OtherColor = "#BBD7F5";

    /// <summary>Przy tonacjach widać liczbę znaków przykluczowych.</summary>
    public bool ShowsSigns { get; init; }

    /// <summary>Tonacje w jednym miejscu; na dole koła są po dwie, które brzmią tak samo, np. H-dur i Ces-dur. Pierwsza ma mniej znaków.</summary>
    public IReadOnlyList<Tonality> GetKeys(CirclePlace place) =>
        Keys.Where(key => CirclePlace.Of(key) == place).OrderBy(key => key.KeySignLetters.Count).ThenByDescending(CircleOfFifths.GetSignNumber).ToList();

    /// <summary>Liczby znaków tonacji z obu pierścieni; krzyżyki dodatnie, a bemole ujemne.</summary>
    public IReadOnlyList<int> GetSigns(int hour) => new[] { true, false }
        .SelectMany(isMajor => GetKeys(new CirclePlace(hour, isMajor))).Select(CircleOfFifths.GetSignNumber).Distinct()
        .OrderBy(Math.Abs).ThenByDescending(number => number).ToList();
}

/// <summary>Pokrewieństwa tonacji. Podstawa programowa, s. 213: równoległość, równoimienność i pokrewieństwo kwintowe.</summary>
public static class CircleOfFifths
{
    /// <summary>Krzyżyki dodatnie, a bemole ujemne.</summary>
    public static int GetSignNumber(Tonality key) => key.KeySign == "krzyzyk" ? key.KeySignLetters.Count : -key.KeySignLetters.Count;

    private static Tonality? Find(bool isMajor, int signNumber) =>
        Tonality.All.FirstOrDefault(key => key.IsMajor == isMajor && GetSignNumber(key) == signNumber);

    /// <summary>Tonacja o tej samej tonice i innym trybie; null, gdy miałaby więcej niż siedem znaków.</summary>
    public static Tonality? GetParallel(Tonality key) => Find(!key.IsMajor, GetSignNumber(key) + (key.IsMajor ? -3 : 3));

    /// <summary>Tonacja o kwintę wyżej (<paramref name="step"/> równe 1) albo niżej (-1), w tym samym trybie.</summary>
    public static Tonality? GetNeighbour(Tonality key, int step) => Find(key.IsMajor, GetSignNumber(key) + step);

    /// <summary>Te same dźwięki pod innymi nazwami, np. Fis-dur i Ges-dur.</summary>
    public static bool AreEnharmonic(Tonality first, Tonality second) => first != second && CirclePlace.Of(first) == CirclePlace.Of(second);
}
