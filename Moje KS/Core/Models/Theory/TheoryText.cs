using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Słownictwo teorii muzyki w poleceniach i wyjaśnieniach.</summary>
internal static class TheoryText
{
    private static readonly string[] OnLine = { "pierwszej", "drugiej", "trzeciej", "czwartej", "piątej" };
    private static readonly string[] InSpace = { "pierwszym", "drugim", "trzecim", "czwartym" };
    private static readonly string[] BesideLine = { "pierwszą", "drugą", "trzecią", "czwartą", "piątą" };
    private static readonly string[] Numerals = { "I", "II", "III", "IV", "V", "VI", "VII" };
    private static readonly string[] Numbers = { "zero", "jeden", "dwa", "trzy", "cztery", "pięć", "sześć", "siedem" };

    /// <summary>Nazwa z oznaczeniem oktawy, np. „fis¹”, „g” albo „Fis”.</summary>
    public static string GetMarkedName(MusicNote note) =>
        note.OctaveNumber > 2 ? note.LetterName + GetOctaveMark(note) : Capitalize(note.LetterName) + GetOctaveMark(note);

    /// <summary>Oznaczenie oktawy przy literze; oktawy mała i wielka różnią się tylko wielkością litery.</summary>
    public static string GetOctaveMark(MusicNote note) => note.OctaveNumber switch
    {
        0 => "₂",
        1 => "₁",
        2 or 3 => string.Empty,
        4 => "¹",
        5 => "²",
        6 => "³",
        7 => "⁴",
        _ => "⁵"
    };

    public static string Capitalize(string text) => char.ToUpper(text[0], CultureInfo.InvariantCulture) + text[1..];

    /// <summary>Miejsce nuty na pięciolinii, np. „na drugiej linii” albo „pod pierwszą linią dodaną dolną”.</summary>
    public static string DescribePlace(int number, bool bass)
    {
        // Linia 1 to dolna linia pięciolinii, a połówki to pola
        var line = (number - 23) / 2d + (bass ? 6 : 0);
        var isOnLine = line == Math.Floor(line);
        return line switch
        {
            0.5 => $"pod {BesideLine[0]} linią",
            5.5 => $"nad {BesideLine[4]} linią",
            >= 1 and <= 5 => isOnLine ? $"na {OnLine[(int)line - 1]} linii" : $"w {InSpace[(int)line - 1]} polu",
            < 1 => isOnLine ? $"na {OnLine[(int)-line]} linii dodanej dolnej" : $"pod {BesideLine[(int)(-line - 0.5)]} linią dodaną dolną",
            _ => isOnLine ? $"na {OnLine[(int)line - 6]} linii dodanej górnej" : $"nad {BesideLine[(int)(line - 0.5) - 6]} linią dodaną górną"
        };
    }

    /// <param name="degree">Stopień liczony od 0.</param>
    public static string GetNumeral(int degree) => Numerals[degree % Numerals.Length];

    /// <summary>Biernik, np. „sekstę małą”.</summary>
    public static string GetAccusative(MusicInterval interval) => $"{interval.Name[..^1]}ę {interval.Quality[..^1]}ą";

    /// <summary>Np. „dwa krzyżyki: fis i cis” albo „nie ma znaków”.</summary>
    public static string DescribeKeySigns(Tonality tonality)
    {
        var count = tonality.KeySignLetters.Count;
        if (count == 0)
        {
            return "nie ma znaków";
        }

        var isFew = count is >= 2 and <= 4;
        var noun = tonality.KeySign == "krzyzyk"
            ? count == 1 ? "krzyżyk" : isFew ? "krzyżyki" : "krzyżyków"
            : count == 1 ? "bemol" : isFew ? "bemole" : "bemoli";
        return $"{Numbers[count]} {noun}: {Join(GetKeySignNames(tonality))}";
    }

    /// <summary>Nazwy dźwięków ze znakami przykluczowymi, w kolejności zapisu.</summary>
    public static IReadOnlyList<string> GetKeySignNames(Tonality tonality) => tonality.KeySignLetters
        .Select(letter => new MusicNote(23 + "cdefgah".IndexOf(letter[0], StringComparison.Ordinal), tonality.KeySign).LetterName)
        .ToList();

    /// <summary>Np. „f, a i c”.</summary>
    public static string Join(IReadOnlyList<string> items) =>
        items.Count < 2 ? string.Concat(items) : $"{string.Join(", ", items.Take(items.Count - 1))} i {items[^1]}";

    /// <summary>Litery kolejnych stopni od jednego dźwięku do drugiego, np. „e, f, g”.</summary>
    public static string CountSteps(MusicNote from, MusicNote to)
    {
        var direction = Math.Sign(to.Number - from.Number);
        return string.Join(", ", Enumerable.Range(0, Math.Abs(to.Number - from.Number) + 1)
            .Select(step => new MusicNote(from.Number + step * direction).BaseLetterName));
    }
}
