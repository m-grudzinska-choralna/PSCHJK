using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Pytania „rozpoznawanie symboli” według KS2 (GeneratorElementow, rodzaj „symbol”).</summary>
public sealed class SymbolQuestionGenerator
{
    // Kolejność jak w KS2; decyduje o niej tryb „Pokaż kolejno”
    private static readonly (string Value, string Name)[] RhythmicValues =
    {
        ("cala_nuta", "cała nuta"),
        ("polnuta", "półnuta"),
        ("cwiercnuta", "ćwierćnuta"),
        ("osemka", "ósemka"),
        ("szesnastka", "szesnastka")
    };

    private static readonly (string Value, MusicSymbol Symbol)[] Rests =
    {
        ("calonutowa", new("pauza_calonutowa_z_linia", "pauza całonutowa")),
        ("polnutowa", new("pauza_polnutowa_z_linia", "pauza półnutowa")),
        ("cwiercnutowa", new("pauza_cwiercnutowa", "pauza ćwierćnutowa")),
        ("osemkowa", new("pauza_osemkowa", "pauza ósemkowa")),
        ("szesnastkowa", new("pauza_szesnastkowa", "pauza szesnastkowa"))
    };

    private static readonly (string Value, MusicSymbol Symbol)[] ChromaticSigns =
    {
        ("sharp", new("krzyzyk", "krzyżyk")),
        ("flat", new("bemol", "bemol")),
        ("double-flat", new("podwojny_bemol", "podwójny bemol")),
        ("double-sharp", new("podwojny_krzyzyk", "podwójny krzyżyk"))
    };

    private Ks2ScreenNavigator<MusicSymbol>? _navigator;

    public MusicSymbol? Current => _navigator is { } navigator ? navigator.Current : null;

    public bool IsAnswerShown => _navigator?.IsAnswerShown ?? false;

    /// <summary>Zaczyna ćwiczenie od nowa. Gdy nie wybrano żadnego symbolu, nie ma też pytania.</summary>
    public void Reset(
        IReadOnlyCollection<string> rhythmicValues,
        IReadOnlyCollection<string> rests,
        IReadOnlyCollection<string> chromaticSigns,
        IReadOnlyCollection<SignGroup> signGroups,
        bool sequential)
    {
        var symbols = CreateSymbols(rhythmicValues, rests, chromaticSigns, signGroups);
        if (symbols.Count == 0)
        {
            _navigator = null;
            return;
        }

        var elements = symbols.Select((symbol, index) => new Ks2Element<MusicSymbol>("symbol", index, symbol, symbol)).ToList();
        var picker = new Ks2ElementPicker<MusicSymbol>(elements, (_, _) => 0);
        _navigator = new Ks2ScreenNavigator<MusicSymbol>(() => picker.PickNext().Element, sequential ? symbols : null);
    }

    public void Next(bool showAnswers) => _navigator?.Next(showAnswers);

    public void Previous(bool showAnswers) => _navigator?.Previous(showAnswers);

    /// <summary>Wszystkie symbole, o które można pytać.</summary>
    public static IReadOnlyList<MusicSymbol> AllSymbols { get; } = CreateSymbols(
        RhythmicValues.Select(item => item.Value).ToList(),
        Rests.Select(item => item.Value).ToList(),
        ChromaticSigns.Select(item => item.Value).ToList(),
        SignGroup.All);

    internal static List<MusicSymbol> CreateSymbols(
        IReadOnlyCollection<string> rhythmicValues,
        IReadOnlyCollection<string> rests,
        IReadOnlyCollection<string> chromaticSigns,
        IReadOnlyCollection<SignGroup> signGroups)
    {
        var symbols = new List<MusicSymbol>();
        foreach (var (value, name) in RhythmicValues.Where(item => rhythmicValues.Contains(item.Value)))
        {
            if (value == "cala_nuta")
            {
                symbols.Add(new MusicSymbol(value, name));
            }
            else
            {
                symbols.Add(new MusicSymbol(value + "_w_gore", name));
                symbols.Add(new MusicSymbol(value + "_w_dol", name));
            }
        }

        symbols.AddRange(Rests.Where(item => rests.Contains(item.Value)).Select(item => item.Symbol));
        symbols.AddRange(ChromaticSigns.Where(item => chromaticSigns.Contains(item.Value)).Select(item => item.Symbol));
        symbols.AddRange(MusicSign.All
            .Where(sign => signGroups.Contains(sign.Group) && ChromaticSigns.All(item => item.Symbol.Name != sign.Name))
            .Select(sign => new MusicSymbol($"znak-{sign.Code}", sign.Name) { Sign = sign }));
        return symbols;
    }
}
