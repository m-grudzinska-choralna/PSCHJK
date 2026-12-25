using System.Collections.Generic;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Dzieli długi podpis na równe wiersze. Każdy wiersz jest osobnym napisem, bo Avalonia źle środkuje tekst, który łamie sama.
/// </summary>
public static class TextLines
{
    /// <summary>Najwęższe wiersze, w których mieści się cały tekst.</summary>
    /// <param name="count">Najwyżej tyle wierszy.</param>
    public static IReadOnlyList<string> Wrap(string text, int count)
    {
        for (var width = text.Length / count; ; width++)
        {
            var lines = new List<string>();
            foreach (var word in text.Split(' '))
            {
                if (lines.Count > 0 && lines[^1].Length + 1 + word.Length <= width)
                {
                    lines[^1] += $" {word}";
                }
                else
                {
                    lines.Add(word);
                }
            }

            if (lines.Count <= count)
            {
                return lines;
            }
        }
    }
}
