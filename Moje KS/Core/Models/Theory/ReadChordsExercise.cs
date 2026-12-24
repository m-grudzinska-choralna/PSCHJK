using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Rozpoznawanie zapisanych trójdźwięków: tryb, postać i przewrót, a potem także D7.</summary>
public sealed class ReadChordsExercise : ReadingExercise
{
    public ReadChordsExercise(Random? random = null) : base(random)
    {
    }

    public override ReviewKind Review => ReviewKind.Chords;

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => TheoryChords.GetTopics(level);

    public override EarQuestion Create(EarRequest request)
    {
        var answers = GetChords(request);
        return Create(request, TheoryChords.Get(DrawTopic(answers.Select(chord => chord.Code))), answers);
    }

    private static List<HarmonyAnswer> GetChords(EarRequest request) =>
        TheoryChords.All.Where(chord => request.Topics.Contains(chord.Code)).ToList();

    private EarQuestion Create(EarRequest request, HarmonyAnswer chord, IReadOnlyList<HarmonyAnswer> answers)
    {
        var notes = TheoryNotes.Pick(Random, request, lowest => TheoryChords.CreateNotes(chord, lowest, direction: 1));
        var root = chord.Inversion == 0 ? (int?)null : TheoryChords.GetRootIndex(chord);
        return new EarQuestion(
            "Jaki to akord?", answers, chord, DictationPlayback.CreateHarmony(notes, HarmonyPlayback.AscendingThenTogether),
            $"To {TheoryChords.GetName(chord)}: {JoinLetters(notes)}. Od dołu: {TheoryChords.DescribeIntervals(notes)}."
                + (root is null ? string.Empty : " Pomarańczowa nuta to pryma."))
        {
            Sheet = CreateChordSheet(Tonality.CMajor, request.Bass, notes.Select(note => new SheetNote(note))),
            Solution = CreateChordSheet(
                Tonality.CMajor, request.Bass, notes.Select((note, index) => new SheetNote(note, Color: index == root ? EarSheet.Accent : null)),
                caption: chord.Title)
        };
    }

    public override IReadOnlyList<ReviewCard> CreateCards(EarRequest request)
    {
        var chords = GetChords(request);
        return chords.Select(chord => CreateCard(
            request, chord.Code, chord.FromClass, chord, SortBySimilarity(chord, chords), SortBySimilarity(chord, TheoryChords.All),
            () => Create(request, chord, chords))).ToList();

        IEnumerable<HarmonyAnswer> SortBySimilarity(HarmonyAnswer chord, IEnumerable<HarmonyAnswer> source) =>
            source.OrderBy(other => TheoryChords.AreSimilar(chord, other) ? 0 : 1).ThenBy(_ => Random.Next());
    }
}
