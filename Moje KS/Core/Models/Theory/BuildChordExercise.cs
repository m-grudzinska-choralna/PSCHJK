using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Budowanie trójdźwięków i dominanty septymowej od podanej nuty, także w przewrotach.</summary>
public sealed class BuildChordExercise : BuildExercise
{
    private const int Octave = 7;
    private const int OctaveSemitones = 12;

    /// <summary>Przewroty D7 są w programach szkół, ale nie w podstawie, więc tylko dla chętnych.</summary>
    private static readonly HarmonyAnswer[] Extra = new[] { ("d7-1", "D6/5", 1), ("d7-2", "D4/3", 2), ("d7-3", "D2", 3) }
        .Select(item => new HarmonyAnswer(
            item.Item1, item.Item2, $"D7, {TheoryText.GetNumeral(item.Item3 - 1)} przewrót",
            HarmonyAnswer.AllChords.First(chord => chord.Code == "d7").Intervals, item.Item3, FromClass: 6))
        .ToArray();

    private static readonly HarmonyAnswer[] All = HarmonyAnswer.AllChords.Concat(Extra).ToArray();

    public BuildChordExercise(Random? random = null) : base(random)
    {
    }

    public override EarSetting GetSetting(StudyLevel level) => CreateDirectionSetting(Up);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => level.Chords
        .Select(chord => new EarTopic(chord.Code, chord.Title, chord.Description))
        .Concat(Extra.Where(_ => level.Number >= 6 && level.Chords.Any(chord => chord.Code == "d7"))
            .Select(chord => new EarTopic(chord.Code, chord.Title, chord.Description, IsSelected: false)))
        .ToList();

    public override BuildTask Create(EarRequest request)
    {
        var code = DrawTopic(request.Topics);
        var chord = All.First(item => item.Code == code);
        var direction = GetDirection(request.Setting);
        var notes = PickNotes(request, given => CreateNotes(chord, given, direction));
        var given = direction > 0 ? notes[0] : notes[^1];
        return new BuildTask(
            $"Zbuduj od {TheoryText.GetMarkedName(given)} {Describe(direction)} {GetName(chord, isAccusative: true)}.",
            $"Dopisz {(notes.Count == 3 ? "dwie nuty" : "trzy nuty")} {(direction > 0 ? "nad podaną" : "pod podaną")}. Znak dodasz przyciskiem do zaznaczonej nuty.",
            $"{TheoryText.Capitalize(GetName(chord, isAccusative: false))} to {string.Join("–", notes.Select(note => note.LetterName))}.",
            Tonality.CMajor, request.Bass, new[] { new BuildSlot(notes) { Given = new[] { given }, EndLine = SheetBarLine.Final } })
        {
            Playback = BuildPlayback.Harmony,
            SlotWidth = 12,
            Direction = direction,
            Explain = check => Explain(chord, notes, check.Slots[0].Written),
            CreateResults = check => new[] { CreateResult(chord.Name, check.IsRight, Identify(check.Slots[0].Written)?.Name) }
        };
    }

    /// <summary>Akord z podaną nutą na dole albo na górze; null, gdy nie da się go tak zapisać.</summary>
    private static IReadOnlyList<MusicNote>? CreateNotes(HarmonyAnswer chord, MusicNote given, int direction)
    {
        var shape = GetShape(chord);
        var (steps, semitones) = direction > 0 ? shape[0] : shape[^1];
        var notes = shape.Select(tone => given.Move(tone.Steps - steps, tone.Semitones - semitones)).OfType<MusicNote>().ToList();
        return notes.Count == shape.Count ? notes : null;
    }

    /// <summary>Odległości składników od podstawy, od najniższego.</summary>
    private static IReadOnlyList<(int Steps, int Semitones)> GetShape(HarmonyAnswer chord) => chord.Intervals
        .Select(interval => (Steps: interval.Degrees - 1, interval.Semitones))
        .Prepend((Steps: 0, Semitones: 0))
        .Select((tone, index) => index < chord.Inversion ? (Steps: tone.Steps + Octave, Semitones: tone.Semitones + OctaveSemitones) : tone)
        .OrderBy(tone => tone.Steps)
        .ToList();

    /// <summary>Akord, który tworzą podane nuty; null, gdy to żaden z poznawanych.</summary>
    internal static HarmonyAnswer? Identify(IReadOnlyList<MusicNote> notes) => All.FirstOrDefault(chord =>
    {
        var shape = GetShape(chord);
        return shape.Count == notes.Count && shape.Zip(notes).All(pair =>
            pair.Second.Number - notes[0].Number == pair.First.Steps - shape[0].Steps
            && pair.Second.MidiKey - notes[0].MidiKey == pair.First.Semitones - shape[0].Semitones);
    });

    private static string GetName(HarmonyAnswer chord, bool isAccusative)
    {
        var parts = chord.Code.Split('-');
        var inversion = parts.Length == 1 ? string.Empty : $" w {TheoryText.GetNumeral(chord.Inversion - 1)} przewrocie";
        return parts[0] switch
        {
            "d7" when chord.Inversion == 0 => isAccusative ? "dominantę septymową (D7)" : "dominanta septymowa",
            "d7" => $"D7{inversion} ({chord.Title})",
            var mode => $"trójdźwięk {mode switch { "dur" => "durowy", "moll" => "molowy", "zm" => "zmniejszony", _ => "zwiększony" }}{inversion}"
                + (isAccusative && chord.Inversion > 0 ? $" ({(chord.Inversion == 1 ? "6" : "6/4")})" : string.Empty)
        };
    }

    private static string Explain(HarmonyAnswer chord, IReadOnlyList<MusicNote> expected, IReadOnlyList<MusicNote> written)
    {
        var intervals = expected.Zip(expected.Skip(1), (lower, upper) => MusicInterval.FindBetween(lower, upper)!.Value.Interval.FullName).ToList();
        var structure = $"Od dołu ma być: {TheoryText.Join(intervals)}.";
        if (Identify(written) is { } found && found != chord)
        {
            return $"To jest {GetName(found, isAccusative: false)}. {structure}";
        }

        return written.Select(note => note.MidiKey).SequenceEqual(expected.Select(note => note.MidiKey))
            ? $"Brzmi tak samo, ale zapis jest inny. {structure}"
            : structure;
    }
}
