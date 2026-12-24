using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Rozpoznawanie zapisanych gam: tryb i odmiana.</summary>
public sealed class ReadScalesExercise : ReadingExercise
{
    private const string OnlyUp = "up";
    private const string UpAndDown = "up-down";
    private const string Melody = "melody";

    private const int MaxKeySigns = 3;

    private static readonly EarSettingItem[] Forms =
    {
        new(OnlyUp, "gamę w górę"),
        new(UpAndDown, "gamę w górę i w dół"),
        new(Melody, "melodię w tej gamie")
    };

    public ReadScalesExercise(Random? random = null) : base(random)
    {
    }

    public override ReviewKind Review => ReviewKind.Scales;

    public override EarSetting GetSetting(StudyLevel level) => new("Pokaż", Forms, Forms[0]);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) =>
        ScaleKind.GetTopics(level, hasMelodic: setting == UpAndDown);

    public override EarQuestion Create(EarRequest request)
    {
        var kinds = GetKinds(request);
        return Create(request, ScaleKind.Get(DrawTopic(kinds.Select(kind => kind.Answer.Code))), kinds);
    }

    private static List<ScaleKind> GetKinds(EarRequest request) => ScaleKind.All.Where(kind => request.Topics.Contains(kind.Answer.Code)).ToList();

    private EarQuestion Create(EarRequest request, ScaleKind kind, IReadOnlyList<ScaleKind> kinds)
    {
        var tonality = Pick(EarKeys.Get(request.Level, kind.IsMajor));
        var answers = kinds.Select(item => item.Answer).ToList();
        if (request.Setting == Melody)
        {
            var (bars, metre) = kind.CreateMelody(tonality, request.Bass, Random);
            return new EarQuestion(
                "W jakiej gamie jest ta melodia?", answers, kind.Answer, EarScore.CreateBars(bars, metre, request.Level.DefaultTempo), kind.Explain(tonality))
            {
                Sheet = new[] { EarSheet.CreateRow(tonality, metre, request.Bass, bars) },
                Solution = new[] { ScaleKind.CreateMelodyRow(tonality, metre, request.Bass, bars) },
                IsWide = true
            };
        }

        var scale = tonality.CreateScale(kind.Variant, request.Bass);
        var notes = request.Setting != UpAndDown ? scale.Take(ScaleKind.Octave).ToList()
            : kind.Variant == ScaleVariant.Melodic ? scale
            : scale.Concat(scale.Reverse().Skip(1)).ToList();
        return new EarQuestion(
            "Jaka to gama?", answers, kind.Answer, EarScore.CreateMelody(notes, step: 0.42, last: 1.1), kind.Explain(tonality))
        {
            Sheet = CreateScaleSheet(tonality, request.Bass, notes, isSolved: false),
            Solution = CreateScaleSheet(tonality, request.Bass, notes, isSolved: true),
            IsWide = true
        };
    }

    // W rozwiązaniu podwyższone stopnie mają kolor i numer
    private static IReadOnlyList<SheetRow> CreateScaleSheet(Tonality tonality, bool bass, IReadOnlyList<MusicNote> notes, bool isSolved) =>
        CreateSheet(tonality, bass, notes.Select((note, index) =>
        {
            var isMarked = isSolved && ScaleKind.IsRaised(tonality, note);
            return new SheetSlot(
                new[] { new SheetNote(note, Color: isMarked ? EarSheet.Accent : null) }, notes.Count > ScaleKind.Octave ? 4 : 5,
                isMarked ? TheoryText.GetNumeral(DictationGenerator.GetDegree(tonality, note.Number)) : string.Empty)
            {
                EndLine = index == notes.Count - 1 ? SheetBarLine.Final : index == ScaleKind.Octave - 1 ? SheetBarLine.Single : SheetBarLine.None
            };
        }).ToList(), MaxKeySigns);

    public override IReadOnlyList<ReviewCard> CreateCards(EarRequest request)
    {
        var kinds = GetKinds(request);
        return kinds.Select((kind, index) => CreateCard(
            request, kind.Answer.Code, index, kind.Answer, kinds.Select(item => item.Answer),
            ScaleKind.All.Where(item => item.Variant != ScaleVariant.Melodic).Select(item => item.Answer),
            () => Create(request, kind, kinds))).ToList();
    }
}
