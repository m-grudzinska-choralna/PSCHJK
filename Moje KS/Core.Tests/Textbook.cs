using System;
using System.Collections.Generic;
using System.Linq;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Tests;

/// <summary>Wiadomości z teorii muzyki zapisane niezależnie od programu, żeby testy nie powtarzały jego obliczeń.</summary>
internal static class Textbook
{
    // Tonacje sześciu klas i te do czterech znaków, które można dodać do własnego zakresu: odległość toniki od c w półtonach
    private static readonly Dictionary<string, int> Tonics = new()
    {
        ["C-dur"] = 0, ["G-dur"] = 7, ["D-dur"] = 2, ["A-dur"] = 9, ["E-dur"] = 4, ["F-dur"] = 5, ["B-dur"] = 10, ["Es-dur"] = 3,
        ["As-dur"] = 8,
        ["a-moll"] = 9, ["e-moll"] = 4, ["h-moll"] = 11, ["fis-moll"] = 6, ["cis-moll"] = 1, ["d-moll"] = 2, ["g-moll"] = 7,
        ["c-moll"] = 0, ["f-moll"] = 5
    };

    public static IReadOnlyList<Tonality> Keys { get; } = Tonality.All.Where(tonality => Tonics.ContainsKey(tonality.Name)).ToList();

    public static Tonality GetKey(string name) => Tonality.All.Single(tonality => tonality.Name == name);

    /// <summary>O ile półtonów dźwięk leży nad toniką, bez względu na oktawę.</summary>
    public static int AboveTonic(Tonality tonality, int midiKey) => (midiKey - Tonics[tonality.Name] + 120) % 12;

    /// <summary>Gama durowa albo molowa naturalna, czyli zgodna ze znakami przykluczowymi, jako odległości od toniki.</summary>
    public static int[] GetNaturalScale(Tonality tonality) => tonality.IsMajor ? new[] { 0, 2, 4, 5, 7, 9, 11 } : new[] { 0, 2, 3, 5, 7, 8, 10 };

    /// <summary>Gama durowa albo molowa harmoniczna jako odległości od toniki.</summary>
    public static int[] GetHarmonicScale(Tonality tonality) => tonality.IsMajor ? new[] { 0, 2, 4, 5, 7, 9, 11 } : new[] { 0, 2, 3, 5, 7, 8, 11 };

    /// <summary>Funkcja akordu rozpoznana po samych dźwiękach; null, gdy to żadna z poznawanych funkcji z podstawą w basie.</summary>
    /// <param name="chord">Dźwięki od najniższego.</param>
    public static string? RecognizeFunction(Tonality tonality, IReadOnlyList<int> chord)
    {
        var (third, sixth) = tonality.IsMajor ? (4, 9) : (3, 8);

        // Pierwszy z potrzebnych dźwięków to podstawa. Kwinty może nie być tylko w D7 i w tonice, która po nim następuje
        var functions = new (string Name, int[] Needed, int[] Optional)[]
        {
            ("T", new[] { 0, third }, new[] { 7 }),
            ("S", new[] { 5, sixth, 0 }, Array.Empty<int>()),
            ("D", new[] { 7, 11, 2 }, Array.Empty<int>()),
            ("D7", new[] { 7, 11, 5 }, new[] { 2 }),
            ("TVI", new[] { sixth, 0, third }, Array.Empty<int>())
        };
        var tones = chord.Select(key => AboveTonic(tonality, key)).ToList();
        return functions.FirstOrDefault(function => tones[0] == function.Needed[0]
            && function.Needed.All(tones.Contains)
            && tones.All(tone => function.Needed.Contains(tone) || function.Optional.Contains(tone))).Name;
    }
}
