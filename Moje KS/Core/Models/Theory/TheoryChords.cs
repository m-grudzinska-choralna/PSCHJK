using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Trójdźwięki i D7 na pięciolinii: budowa, nazwy i rozpoznawanie zapisu.</summary>
internal static class TheoryChords
{
    private const string Seventh = "d7";
    private const int Octave = 7;
    private const int OctaveSemitones = 12;

    /// <summary>Przewroty D7 są w programach szkół, ale nie w podstawie, więc tylko dla chętnych.</summary>
    private static readonly HarmonyAnswer[] Extra = new[] { ("d7-1", "D6/5", 1), ("d7-2", "D4/3", 2), ("d7-3", "D2", 3) }
        .Select(item => new HarmonyAnswer(
            item.Item1, item.Item2, $"D7, {TheoryText.GetNumeral(item.Item3 - 1)} przewrót",
            HarmonyAnswer.AllChords.First(chord => chord.Code == Seventh).Intervals, item.Item3, FromClass: 6))
        .ToArray();

    public static IReadOnlyList<HarmonyAnswer> All { get; } = HarmonyAnswer.AllChords.Concat(Extra).ToList();

    /// <summary>Akordy zakresu, a w klasie 6 dla chętnych także przewroty D7.</summary>
    public static IReadOnlyList<EarTopic> GetTopics(StudyLevel level) => level.Chords
        .Select(chord => new EarTopic(chord.Code, chord.Title, chord.Description))
        .Concat(Extra.Where(_ => level.Number >= 6 && level.Chords.Any(chord => chord.Code == Seventh))
            .Select(chord => new EarTopic(chord.Code, chord.Title, chord.Description, IsSelected: false)))
        .ToList();

    public static HarmonyAnswer Get(string code) => All.First(chord => chord.Code == code);

    /// <summary>Akord z podaną nutą na dole (1) albo na górze (-1); null, gdy nie da się go tak zapisać.</summary>
    public static IReadOnlyList<MusicNote>? CreateNotes(HarmonyAnswer chord, MusicNote given, int direction)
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

    /// <summary>Najłatwiej pomylić ten sam tryb w innym przewrocie albo inny tryb w tej samej postaci.</summary>
    public static bool AreSimilar(HarmonyAnswer first, HarmonyAnswer second) =>
        first.Inversion == second.Inversion || GetMode(first) == GetMode(second);

    private static string GetMode(HarmonyAnswer chord) => chord.Code.Split('-')[0];

    /// <summary>Miejsce prymy akordu wśród nut od najniższej.</summary>
    public static int GetRootIndex(HarmonyAnswer chord) => (chord.Intervals.Count + 1 - chord.Inversion) % (chord.Intervals.Count + 1);

    /// <summary>Akord, który tworzą podane nuty; null, gdy to żaden z poznawanych.</summary>
    public static HarmonyAnswer? Identify(IReadOnlyList<MusicNote> notes) => All.FirstOrDefault(chord =>
    {
        var shape = GetShape(chord);
        return shape.Count == notes.Count && shape.Zip(notes).All(pair =>
            pair.Second.Number - notes[0].Number == pair.First.Steps - shape[0].Steps
            && pair.Second.MidiKey - notes[0].MidiKey == pair.First.Semitones - shape[0].Semitones);
    });

    /// <summary>Np. „trójdźwięk molowy w I przewrocie”.</summary>
    /// <param name="isAccusative">Biernik z symbolem, tak jak w poleceniu.</param>
    public static string GetName(HarmonyAnswer chord, bool isAccusative = false)
    {
        var inversion = chord.Inversion == 0 ? string.Empty : $" w {TheoryText.GetNumeral(chord.Inversion - 1)} przewrocie";
        return GetMode(chord) switch
        {
            Seventh when chord.Inversion == 0 => isAccusative ? "dominantę septymową (D7)" : "dominanta septymowa",
            Seventh => $"D7{inversion} ({chord.Title})",
            var mode => $"trójdźwięk {mode switch { "dur" => "durowy", "moll" => "molowy", "zm" => "zmniejszony", _ => "zwiększony" }}{inversion}"
                + (isAccusative && chord.Inversion > 0 ? $" ({(chord.Inversion == 1 ? "6" : "6/4")})" : string.Empty)
        };
    }

    /// <summary>Interwały między kolejnymi nutami od dołu, np. „tercja wielka i tercja mała”.</summary>
    public static string DescribeIntervals(IReadOnlyList<MusicNote> notes) => TheoryText.Join(
        notes.Zip(notes.Skip(1), (lower, upper) => MusicInterval.FindBetween(lower, upper)!.Value.Interval.FullName).ToList());
}
