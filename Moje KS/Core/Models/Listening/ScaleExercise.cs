using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Rozpoznawanie gam. Podstawa programowa wymaga gamy durowej oraz molowej naturalnej, harmonicznej i doryckiej;
/// odmianę melodyczną dodają programy szkół.
/// </summary>
public sealed class ScaleExercise : EarExercise
{
    private const string UpAndDown = "up-down";
    private const string OnlyUp = "up";
    private const string Melody = "melody";

    private static readonly EarSettingItem[] Playbacks =
    {
        new(UpAndDown, "gama w górę i w dół"),
        new(OnlyUp, "gama tylko w górę"),
        new(Melody, "melodia w tej gamie")
    };

    private sealed record ScaleKind(EarAnswer Answer, string ShortTitle, ScaleVariant Variant, bool IsMajor = false);

    // Pierwsze trzy poznaje się w klasie 3
    private static readonly ScaleKind[] Kinds =
    {
        new(new("dur", "dur", "gama durowa"), "dur", ScaleVariant.Natural, IsMajor: true),
        new(new("moll-n", "moll naturalna", "eolska, bez podwyższeń"), "naturalna", ScaleVariant.Natural),
        new(new("moll-h", "moll harmoniczna", "podwyższony VII stopień"), "harmoniczna", ScaleVariant.Harmonic),
        new(new("moll-d", "moll dorycka", "podwyższone VI i VII"), "dorycka", ScaleVariant.Dorian),
        new(new("moll-m", "moll melodyczna", "w górę dorycka, w dół eolska"), "melodyczna", ScaleVariant.Melodic)
    };

    private readonly EarDeck _deck;

    public ScaleExercise(Random? random = null) : base(random) => _deck = new EarDeck(Random);

    public override bool HasClef => true;

    public override EarSetting GetSetting(DictationLevel level) => new("Sposób grania", Playbacks, Playbacks[0]);

    // W górę odmiana melodyczna brzmi tak samo jak dorycka
    public override IReadOnlyList<EarTopic> GetTopics(DictationLevel level, string? setting) => Kinds
        .Where(kind => kind.Variant != ScaleVariant.Melodic || setting is null or UpAndDown)
        .Select((kind, index) => new EarTopic(
            kind.Answer.Code, kind.ShortTitle, $"{kind.Answer.Title}: {kind.Answer.Description}", level.Number >= 4 || index < 3))
        .ToList();

    public override void Reset() => _deck.Reset();

    public override EarQuestion Create(EarRequest request)
    {
        var kinds = Kinds.Where(kind => request.Topics.Contains(kind.Answer.Code)).ToList();
        var code = _deck.Draw(kinds.Select(kind => kind.Answer.Code));
        var kind = kinds.First(item => item.Answer.Code == code);
        var tonality = Pick(EarKeys.Get(request.Level, kind.IsMajor));
        var (score, row) = request.Setting == Melody
            ? CreateMelody(tonality, kind.Variant, request.Bass)
            : CreateScale(tonality, kind.Variant, request.Bass, request.Setting == OnlyUp);
        return new EarQuestion(
            request.Setting == Melody ? "W jakiej gamie jest ta melodia?" : "Jaka to gama?",
            kinds.Select(item => item.Answer).ToList(), kind.Answer, score, Explain(tonality, kind))
        {
            Solution = new SheetRow[] { row }
        };
    }

    private static string Explain(Tonality tonality, ScaleKind kind)
    {
        if (kind.IsMajor)
        {
            return $"To gama {tonality}.";
        }

        var raised = tonality.CreateScale(kind.Variant, bass: false).Take(8)
            .Where(note => IsRaised(tonality, note)).Select(note => note.LetterName).ToList();
        return kind.Variant switch
        {
            ScaleVariant.Natural => $"To {tonality} naturalna (eolska): bez podwyższonych stopni.",
            ScaleVariant.Harmonic => $"To {tonality} harmoniczna: podwyższony jest VII stopień ({raised[0]}).",
            ScaleVariant.Dorian => $"To {tonality} dorycka: podwyższone są VI i VII stopień ({raised[0]}, {raised[1]}).",
            _ => $"To {tonality} melodyczna: w górę ma {raised[0]} i {raised[1]}, a w dół wraca do naturalnej."
        };
    }

    /// <summary>Dźwięk inny, niż wynika ze znaków przykluczowych.</summary>
    private static bool IsRaised(Tonality tonality, MusicNote note) => !EarKeys.Contains(tonality, note);

    private static (IReadOnlyList<NoteSound.ScoreTone>, SheetRow) CreateScale(Tonality tonality, ScaleVariant variant, bool bass, bool isOnlyUp)
    {
        const int octave = 8;
        var scale = tonality.CreateScale(variant, bass);
        var notes = isOnlyUp ? scale.Take(octave)
            : variant == ScaleVariant.Melodic ? scale
            : scale.Concat(scale.Reverse().Skip(1));
        var sheet = notes
            .Select(note => new SheetNote(note, Color: IsRaised(tonality, note) ? EarSheet.Accent : null))
            .ToList();
        return (EarScore.CreateMelody(sheet.Select(item => item.Note), step: 0.42, last: 1.1), EarSheet.CreateRow(tonality, bass, sheet, octave));
    }

    // Stopnie gamy z długościami. Początek zawiera tercję, a zakończenie VI i VII stopień, więc słychać tryb i odmianę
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

    private (IReadOnlyList<NoteSound.ScoreTone>, SheetRow) CreateMelody(Tonality tonality, ScaleVariant variant, bool bass)
    {
        const double tempo = 104;
        var (name, openings, endings) = Pick(Phrases);
        var metre = Metre.All.First(item => item.ToString() == name);
        var scale = tonality.CreateScale(variant, bass);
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

        return (
            EarScore.CreateBars(bars, metre, tempo),
            EarSheet.CreateRow(tonality, metre, bass, bars, (note, _) => IsRaised(tonality, note.Note) ? note with { Color = EarSheet.Accent } : note));
    }
}
