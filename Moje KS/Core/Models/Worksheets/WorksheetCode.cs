using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Kod z wynikiem, np. „7K3M-9QPA”: numer ucznia, punkty za każde zadanie i suma kontrolna. Uczeń przepisuje go albo kopiuje, a program
/// nauczyciela odczytuje. Kod nie jest tajny, ale ze zgadywania ani z pomyłki nie wyjdzie inny dobry.
/// </summary>
public static class WorksheetCode
{
    // Bez I, L, O i U, bo łatwo je pomylić z cyframi i z V
    private const string Letters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    private const int BitsInLetter = 5;
    private const int CheckBits = 20;
    private const int GroupLength = 4;

    public static string Create(Worksheet sheet, int pupil, IReadOnlyList<int> points)
    {
        UInt128 value = (uint)(pupil - 1);
        foreach (var (max, scored) in GetMaxPoints(sheet).Zip(points))
        {
            value = (value * (uint)(max + 1)) + (uint)scored;
        }

        value = (value << CheckBits) | GetCheck(sheet, value);
        var letters = new char[GetLength(sheet)];
        for (var index = letters.Length - 1; index >= 0; index--)
        {
            letters[index] = Letters[(int)(value & 31)];
            value >>= BitsInLetter;
        }

        return string.Join('-', letters.Chunk(GroupLength).Select(group => new string(group)));
    }

    /// <summary>Null, gdy to nie jest kod z tego zestawu.</summary>
    public static (int Pupil, IReadOnlyList<int> Points)? Read(Worksheet sheet, string code)
    {
        var letters = Normalize(code);
        if (letters.Length != GetLength(sheet) || letters.Any(letter => !Letters.Contains(letter)))
        {
            return null;
        }

        var value = letters.Aggregate(UInt128.Zero, (sum, letter) => (sum << BitsInLetter) | (uint)Letters.IndexOf(letter));
        var check = (uint)(value & ((1u << CheckBits) - 1));
        value >>= CheckBits;
        if (check != GetCheck(sheet, value))
        {
            return null;
        }

        var points = new List<int>();
        foreach (var max in GetMaxPoints(sheet).Reverse())
        {
            points.Insert(0, (int)(value % (uint)(max + 1)));
            value /= (uint)(max + 1);
        }

        return value < Worksheet.MaxPupils ? ((int)value + 1, points) : null;
    }

    private static string Normalize(string code) => new(code.ToUpperInvariant()
        .Where(char.IsLetterOrDigit)
        .Select(letter => letter switch { 'O' => '0', 'I' or 'L' => '1', _ => letter })
        .ToArray());

    /// <summary>Wyrazy, które mogą być kodami, z wklejonych wiadomości.</summary>
    public static IReadOnlyList<string> Split(string text) => text
        .Split(new[] { ' ', '\n', '\r', '\t', ',', ';', ':', '"', '„', '”', '(', ')' }, StringSplitOptions.RemoveEmptyEntries)
        .Select(word => word.Trim('.', '-', '–', '!', '?'))
        .Where(word => word.Length > 0)
        .ToList();

    private static IReadOnlyList<int> GetMaxPoints(Worksheet sheet) => sheet.CreatePlan().Tasks.Select(task => task.MaxPoints).ToList();

    /// <summary>Tyle liter, żeby zmieścił się największy wynik.</summary>
    private static int GetLength(Worksheet sheet)
    {
        var largest = GetMaxPoints(sheet).Aggregate((UInt128)Worksheet.MaxPupils, (value, max) => value * (uint)(max + 1));
        return (128 - (int)UInt128.LeadingZeroCount(largest - 1) + CheckBits + BitsInLetter - 1) / BitsInLetter;
    }

    private static uint GetCheck(Worksheet sheet, UInt128 value) =>
        WorksheetLink.Hash(Encoding.ASCII.GetBytes($"{WorksheetLink.GetFingerprint(sheet)}|{value}")) >> (32 - CheckBits);
}
