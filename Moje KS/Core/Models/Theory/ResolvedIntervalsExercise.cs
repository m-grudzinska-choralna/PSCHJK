using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Trytony i interwały charakterystyczne gamy molowej harmonicznej z rozwiązaniem.</summary>
public sealed class ResolvedIntervalsExercise : BuildExercise
{
    private const int DegreeCount = 7;
    private const int Third = 2;
    private const int Fourth = 3;
    private const int Sixth = 5;
    private const int Leading = 6;

    /// <param name="Lower">Stopień dolnego dźwięku, liczony od 0.</param>
    private sealed record Characteristic(string Symbol, int Lower, int Upper, bool IsMinorOnly);

    private static readonly Characteristic[] All =
    {
        new("4<", Fourth, Leading, IsMinorOnly: false),
        new("5>", Leading, Fourth, IsMinorOnly: false),
        new("2<", Sixth, Leading, IsMinorOnly: true),
        new("7>", Leading, Sixth, IsMinorOnly: true),
        new("4>", Leading, Third, IsMinorOnly: true),
        new("5<", Third, Leading, IsMinorOnly: true)
    };

    public ResolvedIntervalsExercise(Random? random = null) : base(random)
    {
    }

    public override int SeriesLength => 5;

    public override EarSetting? GetSetting(StudyLevel level) => CreateSignSetting(level, BuildSigns.Given);

    public override IReadOnlyList<Tonality> GetTonalities(StudyLevel level) => EarKeys.Get(level);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => All
        .Select(item => new EarTopic(
            Find(item.Symbol).Code, item.Symbol, $"{Find(item.Symbol).FullName}, {(item.IsMinorOnly ? "w moll harmonicznej" : "w dur i w moll harmonicznej")}"))
        .ToList();

    private static MusicInterval Find(string symbol) => MusicInterval.All.First(interval => interval.Symbol == symbol);

    public override BuildTask Create(EarRequest request)
    {
        // W gamie durowej są tylko trytony
        var available = All
            .Where(item => request.Topics.Contains(Find(item.Symbol).Code) && !(item.IsMinorOnly && request.Tonality is { IsMajor: true }))
            .ToList();
        if (available.Count == 0)
        {
            throw new NoMaterialException("W gamie durowej nie ma zaznaczonych interwałów.");
        }

        var symbol = DrawTopic(available.Select(item => item.Symbol));
        var item = available.First(other => other.Symbol == symbol);
        var tonality = DrawTonality(request, item.IsMinorOnly ? EarKeys.Get(request.Level, isMajor: false) : GetTonalities(request.Level));
        return CreateTask(item, tonality, request.Bass, GetSigns(request.Setting));
    }

    private static BuildTask CreateTask(Characteristic item, Tonality tonality, bool bass, BuildSigns signs)
    {
        var interval = Find(item.Symbol);
        var lower = TheoryNotes.GetNumber(tonality, item.Lower, bass);
        var upper = lower + (item.Upper - item.Lower + DegreeCount) % DegreeCount;
        var resolved = (Lower: lower + GetStep(item.Lower), Upper: upper + GetStep(item.Upper));
        var shift = TheoryNotes.GetCentredShift(new[] { lower, upper, resolved.Lower, resolved.Upper }, bass);
        IReadOnlyList<MusicNote> Create(int first, int second) =>
            new[] { TheoryNotes.GetScaleNote(tonality, first + shift), TheoryNotes.GetScaleNote(tonality, second + shift) };
        var (tense, calm) = (Create(lower, upper), Create(resolved.Lower, resolved.Upper));
        var target = MusicInterval.FindBetween(calm[0], calm[1])!.Value.Interval;

        // W moll tryton jest też między II a VI stopniem, więc trzeba powiedzieć, o który chodzi
        var place = !item.IsMinorOnly && !tonality.IsMajor ? $" na {TheoryText.GetNumeral(item.Lower)} stopniu" : string.Empty;
        string List(IReadOnlyList<MusicNote> notes) => $"{notes[0].LetterName}–{notes[1].LetterName}";
        return new BuildTask(
            $"Zapisz w {tonality}{(tonality.IsMajor ? string.Empty : " harmonicznej")} {TheoryText.GetAccusative(interval)} ({interval.Symbol}){place} i rozwiąż.",
            $"{DescribeSigns(signs)}Zapisz interwał, a obok ten, na który się rozwiązuje. Oktawa może być dowolna.",
            $"{TheoryText.Capitalize(interval.FullName)} {List(tense)} rozwiązuje się na {TheoryText.GetAccusative(target)}: {List(calm)}.",
            tonality, bass, new[]
            {
                new BuildSlot(tense, interval.Symbol) { EndLine = SheetBarLine.Single },
                new BuildSlot(calm, "rozwiązanie") { SolutionCaption = target.Symbol, EndLine = SheetBarLine.Final }
            })
        {
            Signs = signs,
            Octaves = BuildOctaves.AnyTogether,
            Playback = BuildPlayback.Chords,
            Explain = check => Explain(check, item, tonality),
            CreateResults = check => new[] { CreateResult($"{interval.FullName} z rozwiązaniem", check.IsRight) }
        };
    }

    /// <summary>VII stopień wchodzi na tonikę, IV i VI schodzą o stopień, a III zostaje.</summary>
    private static int GetStep(int degree) => degree switch
    {
        Leading => 1,
        Third => 0,
        _ => -1
    };

    private static string Explain(BuildCheck check, Characteristic item, Tonality tonality)
    {
        if (!check.IsKeyRight)
        {
            return ExplainKey(tonality);
        }

        var (slot, index) = check.FirstMistake!.Value;
        if (index > 0)
        {
            var other = item.Lower == Leading ? item.Upper : item.Lower;
            var movement = other == Third ? "a III zostaje na miejscu"
                : $"a {TheoryText.GetNumeral(other)} schodzi w dół na {TheoryText.GetNumeral(other - 1)}";
            return $"Interwał jest dobry, a rozwiązanie nie. VII stopień idzie w górę na I, {movement}.";
        }

        var degrees = $"{TheoryText.GetNumeral(item.Lower)} a {TheoryText.GetNumeral(item.Upper)}";
        return slot.Written.Select(note => note.Number).SequenceEqual(slot.Expected.Select(note => note.Number))
            ? $"Miejsca są dobre, a znaki nie. {ExplainSigns(tonality)}"
            : $"Ten interwał leży między {degrees} stopniem gamy.";
    }
}
