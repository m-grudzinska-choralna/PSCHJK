using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Gama durowa albo odmiana molowej: nazwy, wyjaśnienia i melodie wspólne dla ćwiczeń słuchu i czytania nut.</summary>
internal sealed record ScaleKind(EarAnswer Answer, string ShortTitle, ScaleVariant Variant, bool IsMajor = false)
{
    public const int Octave = 8;

    // Pierwsze trzy poznaje się w klasie 3
    public static IReadOnlyList<ScaleKind> All { get; } = new ScaleKind[]
    {
        new(new("dur", "dur", "gama durowa"), "dur", ScaleVariant.Natural, IsMajor: true),
        new(new("moll-n", "moll naturalna", "eolska, bez podwyższeń"), "naturalna", ScaleVariant.Natural),
        new(new("moll-h", "moll harmoniczna", "podwyższony VII stopień"), "harmoniczna", ScaleVariant.Harmonic),
        new(new("moll-d", "moll dorycka", "podwyższone VI i VII"), "dorycka", ScaleVariant.Dorian),
        new(new("moll-m", "moll melodyczna", "w górę inna niż w dół"), "melodyczna", ScaleVariant.Melodic)
    };

    public static ScaleKind Get(string code) => All.First(kind => kind.Answer.Code == code);

    /// <param name="hasMelodic">W samej gamie w górę odmiana melodyczna wygląda i brzmi tak samo jak dorycka.</param>
    public static IReadOnlyList<EarTopic> GetTopics(StudyLevel level, bool hasMelodic) => All
        .Where(kind => hasMelodic || kind.Variant != ScaleVariant.Melodic)
        .Select((kind, index) => kind.CreateTopic(isSelected: level.Number >= 4 || index < 3))
        .ToList();

    public EarTopic CreateTopic(bool isSelected) => new(
        Answer.Code, ShortTitle, IsMajor ? Answer.Description : $"{Answer.Title}: {Answer.Description}", isSelected);

    /// <summary>Dźwięk inny, niż wynika ze znaków przykluczowych.</summary>
    public static bool IsRaised(Tonality tonality, MusicNote note) => !EarKeys.Contains(tonality, note);

    /// <summary>Nazwy podwyższonych dźwięków gamy w górę.</summary>
    public IReadOnlyList<string> GetRaised(Tonality tonality) => tonality.CreateScale(Variant, bass: false).Take(Octave)
        .Where(note => IsRaised(tonality, note)).Select(note => note.LetterName).ToList();

    /// <summary>Np. „To a-moll harmoniczna: podwyższony jest VII stopień (gis).”</summary>
    public string Explain(Tonality tonality)
    {
        if (IsMajor)
        {
            return $"To gama {tonality}.";
        }

        var raised = GetRaised(tonality);
        return Variant switch
        {
            ScaleVariant.Natural => $"To {tonality} naturalna (eolska): bez podwyższonych stopni.",
            ScaleVariant.Harmonic => $"To {tonality} harmoniczna: podwyższony jest VII stopień ({raised[0]}).",
            ScaleVariant.Dorian => $"To {tonality} dorycka: podwyższone są VI i VII stopień ({raised[0]}, {raised[1]}).",
            _ => $"To {tonality} melodyczna: w górę ma {raised[0]} i {raised[1]}, a w dół wraca do naturalnej."
        };
    }

    // Stopnie gamy z długościami. Początek zawiera tercję, a zakończenie VI i VII stopień, więc znać tryb i odmianę
    private static readonly (string Metre, string[] Openings, string[] Endings)[] Phrases =
    {
        ("2/4",
            new[]
            {
                "1:16 3:16 5:32", "5:16 4:8 3:8 5:32", "1:8 2:8 3:8 4:8 5:32", "3:16 1:16 5:32", "1:16 2:8 3:8 4:16 5:16", "3:8 2:8 3:8 4:8 5:32"
            },
            new[]
            {
                "5:8 6:8 7:16 8:32", "6:16 7:16 8:32", "8:8 7:8 6:8 5:8 1:32", "5:8 6:8 7:8 5:8 8:32", "6:8 5:8 6:8 7:8 8:32", "8:8 7:8 6:8 7:8 8:32"
            }),
        ("3/4",
            new[] { "1:16 2:16 3:16 5:48", "5:32 3:16 5:48", "3:16 4:16 5:16 5:48", "1:32 2:16 3:16 4:16 5:16", "1:16 3:16 5:16 3:16 4:16 5:16" },
            new[] { "5:16 6:16 7:16 8:48", "8:16 7:16 6:16 5:16 1:32", "6:32 7:16 8:48", "6:16 5:16 7:16 8:48", "8:32 7:8 6:8 5:16 1:32" }),
        ("4/4",
            new[] { "1:16 2:16 3:16 4:16 5:32 3:32", "1:16 3:16 5:16 3:16 4:32 5:32", "3:16 4:16 5:16 3:16 5:64", "5:32 3:16 4:16 5:64" },
            new[] { "5:16 6:16 7:16 5:16 8:64", "8:16 7:16 6:16 5:16 8:64", "6:16 5:16 6:16 7:16 8:64", "8:32 7:16 6:16 5:32 1:32" })
    };

    /// <summary>Krótka melodia, w której słychać i widać budowę gamy.</summary>
    public (IReadOnlyList<IReadOnlyList<DictationNote>> Bars, Metre Metre) CreateMelody(Tonality tonality, bool bass, Random random)
    {
        T Pick<T>(IReadOnlyList<T> items) => items[random.Next(items.Count)];
        var (name, openings, endings) = Pick(Phrases);
        var metre = Metre.All.First(item => item.ToString() == name);
        var scale = tonality.CreateScale(Variant, bass);
        var bars = new List<List<DictationNote>> { new() };
        foreach (var item in $"{Pick(openings)} {Pick(endings)}".Split(' '))
        {
            var parts = item.Split(':');
            var note = scale[int.Parse(parts[0]) - 1];
            if (bars[^1].Sum(previous => previous.Duration) == metre.Length)
            {
                bars.Add(new List<DictationNote>());
            }

            bars[^1].Add(DictationNote.Create(note.Number, note.ChromaticSign, int.Parse(parts[1])));
        }

        return (bars, metre);
    }

    /// <summary>Zapis melodii z zaznaczonymi dźwiękami podwyższonymi.</summary>
    public static SheetBarsRow CreateMelodyRow(Tonality tonality, Metre metre, bool bass, IReadOnlyList<IReadOnlyList<DictationNote>> bars) =>
        EarSheet.CreateRow(tonality, metre, bass, bars, (note, _) => IsRaised(tonality, note.Note) ? note with { Color = EarSheet.Accent } : note);
}
