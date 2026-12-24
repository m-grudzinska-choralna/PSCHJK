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

    private readonly EarDeck _deck;

    public ScaleExercise(Random? random = null) : base(random) => _deck = new EarDeck(Random);

    public override bool HasClef => true;

    public override EarSetting GetSetting(StudyLevel level) => new("Sposób grania", Playbacks, Playbacks[0]);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) =>
        ScaleKind.GetTopics(level, hasMelodic: setting is null or UpAndDown);

    public override void Reset() => _deck.Reset();

    public override EarQuestion Create(EarRequest request)
    {
        var kinds = ScaleKind.All.Where(kind => request.Topics.Contains(kind.Answer.Code)).ToList();
        var kind = ScaleKind.Get(_deck.Draw(kinds.Select(item => item.Answer.Code)));
        var tonality = Pick(EarKeys.Get(request.Level, kind.IsMajor));
        var (score, row) = request.Setting == Melody
            ? CreateMelody(tonality, kind, request.Bass)
            : CreateScale(tonality, kind.Variant, request.Bass, request.Setting == OnlyUp);
        return new EarQuestion(
            request.Setting == Melody ? "W jakiej gamie jest ta melodia?" : "Jaka to gama?",
            kinds.Select(item => item.Answer).ToList(), kind.Answer, score, kind.Explain(tonality))
        {
            Solution = new[] { row }
        };
    }

    private static (IReadOnlyList<NoteSound.ScoreTone>, SheetRow) CreateScale(Tonality tonality, ScaleVariant variant, bool bass, bool isOnlyUp)
    {
        var scale = tonality.CreateScale(variant, bass);
        var notes = isOnlyUp ? scale.Take(ScaleKind.Octave)
            : variant == ScaleVariant.Melodic ? scale
            : scale.Concat(scale.Reverse().Skip(1));
        var sheet = notes
            .Select(note => new SheetNote(note, Color: ScaleKind.IsRaised(tonality, note) ? EarSheet.Accent : null))
            .ToList();
        return (
            EarScore.CreateMelody(sheet.Select(item => item.Note), step: 0.42, last: 1.1),
            EarSheet.CreateRow(tonality, bass, sheet, ScaleKind.Octave));
    }

    private (IReadOnlyList<NoteSound.ScoreTone>, SheetRow) CreateMelody(Tonality tonality, ScaleKind kind, bool bass)
    {
        const double tempo = 104;
        var (bars, metre) = kind.CreateMelody(tonality, bass, Random);
        return (EarScore.CreateBars(bars, metre, tempo), ScaleKind.CreateMelodyRow(tonality, metre, bass, bars));
    }
}
