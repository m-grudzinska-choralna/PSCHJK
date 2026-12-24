using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Budowanie trójdźwięków i dominanty septymowej od podanej nuty, także w przewrotach.</summary>
public sealed class BuildChordExercise : BuildExercise
{
    public BuildChordExercise(Random? random = null) : base(random)
    {
    }

    public override EarSetting GetSetting(StudyLevel level) => CreateDirectionSetting(Up);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => TheoryChords.GetTopics(level);

    public override BuildTask Create(EarRequest request)
    {
        var chord = TheoryChords.Get(DrawTopic(request.Topics));
        var direction = GetDirection(request.Setting);
        var notes = TheoryNotes.Pick(Random, request, given => TheoryChords.CreateNotes(chord, given, direction));
        var given = direction > 0 ? notes[0] : notes[^1];
        return new BuildTask(
            $"Zbuduj od {TheoryText.GetMarkedName(given)} {Describe(direction)} {TheoryChords.GetName(chord, isAccusative: true)}.",
            $"Dopisz {(notes.Count == 3 ? "dwie nuty" : "trzy nuty")} {(direction > 0 ? "nad podaną" : "pod podaną")}. Znak dodasz przyciskiem do zaznaczonej nuty.",
            $"{TheoryText.Capitalize(TheoryChords.GetName(chord))} to {string.Join("–", notes.Select(note => note.LetterName))}.",
            Tonality.CMajor, request.Bass, new[] { new BuildSlot(notes) { Given = new[] { given }, EndLine = SheetBarLine.Final } })
        {
            Playback = BuildPlayback.Harmony,
            SlotWidth = 12,
            Direction = direction,
            Explain = check => Explain(chord, notes, check.Slots[0].Written),
            CreateResults = check => new[] { CreateResult(chord.Name, check.IsRight, TheoryChords.Identify(check.Slots[0].Written)?.Name) }
        };
    }

    private static string Explain(HarmonyAnswer chord, IReadOnlyList<MusicNote> expected, IReadOnlyList<MusicNote> written)
    {
        var structure = $"Od dołu ma być: {TheoryChords.DescribeIntervals(expected)}.";
        if (TheoryChords.Identify(written) is { } found && found != chord)
        {
            return $"To jest {TheoryChords.GetName(found)}. {structure}";
        }

        return written.Select(note => note.MidiKey).SequenceEqual(expected.Select(note => note.MidiKey))
            ? $"Brzmi tak samo, ale zapis jest inny. {structure}"
            : structure;
    }
}
