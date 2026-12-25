using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Odmiana liczb i dat. Przeglądarka nie ma polskich nazw miesięcy, więc są tutaj.</summary>
internal static class PolishText
{
    private static readonly string[] Months =
    {
        "stycznia", "lutego", "marca", "kwietnia", "maja", "czerwca", "lipca", "sierpnia", "września", "października", "listopada", "grudnia"
    };

    /// <summary>Np. „1 gwiazdka”, „3 gwiazdki”, „12 gwiazdek”, „22 gwiazdki”.</summary>
    public static string Count(int number, string one, string few, string many)
    {
        var isFew = number % 10 is >= 2 and <= 4 && number % 100 is < 12 or > 14;
        return $"{number} {(number == 1 ? one : isFew ? few : many)}";
    }

    /// <summary>Np. „3 i 4” albo „5, 6 i 7”.</summary>
    public static string List(IReadOnlyList<string> items) =>
        items.Count < 2 ? string.Concat(items) : $"{string.Join(", ", items.SkipLast(1))} i {items[^1]}";

    /// <summary>Np. „24 grudnia”, a w innym roku niż dzisiejszy także rok.</summary>
    public static string Date(DateOnly day, DateOnly today) =>
        $"{day.Day} {Months[day.Month - 1]}" + (day.Year == today.Year ? string.Empty : $" {day.Year}");

    /// <summary>Np. „dzisiaj”, „wczoraj”, „4 dni temu”, a dawniej niż przed tygodniem data.</summary>
    public static string Ago(DateOnly day, DateOnly today) => (today.DayNumber - day.DayNumber) switch
    {
        <= 0 => "dzisiaj",
        1 => "wczoraj",
        <= 6 and var days => $"{days} dni temu",
        _ => Date(day, today)
    };
}
