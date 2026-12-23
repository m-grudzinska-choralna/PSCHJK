using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

public abstract record SheetRow;

/// <summary>Wiersz tekstu; wysokość jest podana w odstępach między liniami pięciolinii. Pusty tekst to odstęp.</summary>
public sealed record SheetTextRow(string Text, double Size) : SheetRow;

/// <summary>Pięciolinia z kluczami (każdy ze znakami przykluczowymi) i nutami.</summary>
/// <param name="Semitones">Indeksy nut, od których do następnej nuty prowadzi dziubek półtonowy.</param>
/// <param name="Brackets">Indeksy pierwszej i ostatniej nuty pod klamrą tetrachordu.</param>
public sealed record SheetStaffRow(
    Tonality Tonality,
    IReadOnlyList<bool> BassClefs,
    IReadOnlyList<MusicNote> Notes,
    IReadOnlyList<int> Semitones,
    IReadOnlyList<(int First, int Last)> Brackets) : SheetRow;

public sealed record TonalitySheetOptions(
    bool Treble,
    bool Bass,
    bool ShowTitles,
    bool ShowTetrachords,
    bool ShowSemitones,
    bool ShowKeySigns,
    IReadOnlyCollection<ScaleVariant> Variants);

/// <summary>Odpowiednik KS2 Arkusz.GetArkusz_materialy_tonacje.</summary>
public static class TonalitySheet
{
    private static readonly (ScaleVariant Variant, string Title)[] MajorVariants =
    {
        (ScaleVariant.Natural, "Odmiana naturalna"),
        (ScaleVariant.Harmonic, "Odmiana harmoniczna")
    };

    private static readonly (ScaleVariant Variant, string Title)[] MinorVariants =
    {
        (ScaleVariant.Natural, "Odmiana naturalna"),
        (ScaleVariant.Harmonic, "Odmiana harmoniczna"),
        (ScaleVariant.Dorian, "Odmiana dorycka"),
        (ScaleVariant.Melodic, "Odmiana melodyczna")
    };

    public static IReadOnlyList<SheetRow> Create(Tonality tonality, TonalitySheetOptions options)
    {
        var rows = new List<SheetRow>();
        var clefs = new List<bool>();
        if (options.Treble)
        {
            clefs.Add(false);
        }

        if (options.Bass)
        {
            clefs.Add(true);
        }

        if (options.ShowTitles)
        {
            rows.Add(Space(4));
            rows.Add(new SheetTextRow($"Tonacja {tonality.Name}", 3));
            rows.Add(Space(2));
        }

        if (options.ShowKeySigns)
        {
            rows.Add(new SheetStaffRow(tonality, clefs, new List<MusicNote>(), new List<int>(), new List<(int, int)>()));
        }

        foreach (var (variant, title) in tonality.IsMajor ? MajorVariants : MinorVariants)
        {
            if (!options.Variants.Contains(variant))
            {
                continue;
            }

            if (options.ShowTitles)
            {
                rows.Add(new SheetTextRow(title, 2));
                rows.Add(Space(4));
            }

            foreach (var bass in clefs)
            {
                rows.Add(CreateScaleRow(tonality, variant, bass, options));

                // KS2 w tonacjach durowych nie zostawia odstępu po gamie w kluczu basowym
                if (!bass || !tonality.IsMajor)
                {
                    rows.Add(Space(5));
                }
            }
        }

        return rows;
    }

    private static SheetTextRow Space(double size) => new(string.Empty, size);

    private static SheetStaffRow CreateScaleRow(Tonality tonality, ScaleVariant variant, bool bass, TonalitySheetOptions options)
    {
        var notes = tonality.CreateScale(variant, bass);

        // Jak w KS2 dziubki oznaczają tylko półtony w górę
        var semitones = options.ShowSemitones
            ? Enumerable.Range(0, notes.Count - 1).Where(index => notes[index + 1].MidiKey - notes[index].MidiKey == 1).ToList()
            : new List<int>();

        var brackets = new List<(int, int)>();
        if (options.ShowTetrachords)
        {
            brackets.Add((0, 3));
            brackets.Add((4, 7));
            if (variant == ScaleVariant.Melodic)
            {
                brackets.Add((7, 10));
                brackets.Add((11, 14));
            }
        }

        return new SheetStaffRow(tonality, new[] { bass }, notes, semitones, brackets);
    }
}
