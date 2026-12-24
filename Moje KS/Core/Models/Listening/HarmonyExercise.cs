using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Rozpoznawanie interwałów albo trójdźwięków i dominanty septymowej.</summary>
public sealed class HarmonyExercise : EarExercise
{
    private const string AnyPlayback = "any";

    private static readonly EarSettingItem[] Playbacks =
    {
        new(nameof(HarmonyPlayback.AscendingThenTogether), "kolejno, potem razem"),
        new(nameof(HarmonyPlayback.Ascending), "kolejno w górę"),
        new(nameof(HarmonyPlayback.Descending), "kolejno w dół"),
        new(nameof(HarmonyPlayback.Together), "razem"),
        new(AnyPlayback, "losowy")
    };

    private readonly bool _isChords;
    private readonly HarmonyGenerator _generator;

    /// <param name="isChords">Akordy zamiast interwałów.</param>
    public HarmonyExercise(bool isChords, Random? random = null) : base(random)
    {
        _isChords = isChords;
        _generator = new HarmonyGenerator(Random);
    }

    public override bool HasClef => true;

    public override EarSetting GetSetting(DictationLevel level) => new("Sposób grania", Playbacks, Playbacks[0]);

    public override IReadOnlyList<EarTopic> GetTopics(DictationLevel level, string? setting) =>
        GetAnswers(level).Select(answer => new EarTopic(answer.Code, answer.Title, answer.Description)).ToList();

    public override void Reset() => _generator.Reset();

    public override EarQuestion Create(EarRequest request)
    {
        var answers = GetAnswers(request.Level).Where(answer => request.Topics.Contains(answer.Code)).ToList();

        // Młodszy uczeń nie przeczytałby zapisu w rodzaju des – as
        var question = _generator.Create(answers, request.Bass, maxSigns: request.Level.Number <= 3 ? 1 : int.MaxValue);
        var playback = request.Setting is { } setting && setting != AnyPlayback
            ? Enum.Parse<HarmonyPlayback>(setting)
            : (HarmonyPlayback)Random.Next(Enum.GetValues<HarmonyPlayback>().Length);
        return new EarQuestion(
            _isChords ? "Jaki to akord?" : "Jaki to interwał?", answers, question.Answer,
            DictationPlayback.CreateHarmony(question.Notes, playback), Explain(question.Answer))
        {
            Solution = new SheetRow[] { EarSheet.CreateRow(Tonality.CMajor, request.Bass, CreateNotes(question, playback)) }
        };
    }

    private IReadOnlyList<HarmonyAnswer> GetAnswers(DictationLevel level) =>
        _isChords ? HarmonyAnswer.GetChords(level) : HarmonyAnswer.GetIntervals(level);

    private string Explain(HarmonyAnswer answer) => _isChords && answer.Intervals.Count == 2
        ? $"To trójdźwięk {answer.Description}."
        : $"To {answer.Description}.";

    private static IReadOnlyList<SheetNote> CreateNotes(HarmonyQuestion question, HarmonyPlayback playback)
    {
        var notes = playback == HarmonyPlayback.Together && question.Notes.Count == 2
            ? SheetBuilder.CreateHarmonicIntervals(question.Notes, showLower: true, showUpper: true)
            : question.Notes.Select(note => new SheetNote(note));
        return notes.Select(note => note with { Caption = string.Empty }).ToList();
    }
}
