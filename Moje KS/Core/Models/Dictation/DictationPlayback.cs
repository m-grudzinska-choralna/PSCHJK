using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Zamienia dyktando na dźwięki ułożone w czasie.</summary>
public static class DictationPlayback
{
    private const int Quarter = 16;

    // Stukanie pulsu ma być słyszalne, ale nie zagłuszać melodii
    private const double ClickSeconds = 0.12;
    private const int StrongClick = 96;
    private const int WeakClick = 88;

    private const int CountInBars = 2;

    /// <param name="voices">Głosy brzmiące razem, każdy podzielony na takty.</param>
    /// <param name="tempo">Liczba ćwierćnut na minutę.</param>
    /// <param name="isFlat">Wszystkie nuty na jednej wysokości.</param>
    /// <param name="countIn">Dwa takty stukania jednym dźwiękiem przed początkiem.</param>
    /// <param name="hasPulse">Stukanie przez cały czas.</param>
    public static IReadOnlyList<NoteSound.ScoreTone> Create(
        IReadOnlyList<IReadOnlyList<IReadOnlyList<DictationNote>>> voices, Metre metre, double tempo, bool isFlat, bool countIn, bool hasPulse)
    {
        const int flatKey = 71;
        var unit = 60 / tempo / Quarter;
        var tones = new List<NoteSound.ScoreTone>();
        var start = 0;
        if (countIn)
        {
            for (var bar = 0; bar < CountInBars; bar++)
            {
                AddClicks(start, isSameSound: true);
                start += metre.Length;
            }
        }

        foreach (var voice in voices)
        {
            var position = start;
            foreach (var note in voice.SelectMany(bar => bar))
            {
                if (!note.IsRest)
                {
                    tones.Add(new NoteSound.ScoreTone(
                        position * unit, isFlat ? flatKey : note.Note.MidiKey, note.Duration * unit, voices.Count > 1 ? 0.6 : 0.85));
                }

                position += note.Duration;
            }
        }

        if (hasPulse)
        {
            for (var bar = 0; bar < voices[0].Count; bar++)
            {
                AddClicks(start + bar * metre.Length, isSameSound: false);
            }
        }

        return tones;

        void AddClicks(int from, bool isSameSound)
        {
            // Mocniejsze stuknięcie na początku każdej grupy, w taktach ćwierćnutowych tylko na początku taktu.
            // Przy jednym dźwięku różni się tylko głośnością, żeby nadal było słychać metrum
            var step = 64 / metre.Unit;
            for (var position = 0; position < metre.Length; position += step)
            {
                var isStrong = position == 0 || (metre.Unit == 8 && metre.IsGroupBorder(position));
                tones.Add(new NoteSound.ScoreTone(
                    (from + position) * unit, isStrong || isSameSound ? StrongClick : WeakClick, ClickSeconds, isStrong ? 0.35 : 0.2, NoteTimbre.Xylophone));
            }
        }
    }

    /// <summary>Utrwalenie tonacji: rozłożony trójdźwięk toniczny w górę i w dół, a potem cały akord.</summary>
    public static IReadOnlyList<NoteSound.ScoreTone> CreateTonic(Tonality tonality, bool bass)
    {
        const double step = 0.45;
        var scale = tonality.CreateScale(ScaleVariant.Natural, bass);
        var chord = new[] { 0, 2, 4 }.Select(index => scale[index].MidiKey).ToList();
        var melody = new[] { chord[0], chord[1], chord[2], chord[1], chord[0] };
        return melody.Select((key, index) => new NoteSound.ScoreTone(index * step, key, step, 0.8))
            .Concat(chord.Select(key => new NoteSound.ScoreTone(melody.Length * step + 0.15, key, 1.4, 0.45)))
            .ToList();
    }

    public static IReadOnlyList<NoteSound.ScoreTone> CreateHarmony(IReadOnlyList<MusicNote> notes, HarmonyPlayback playback)
    {
        const double step = 0.75;
        var tones = new List<NoteSound.ScoreTone>();
        if (playback != HarmonyPlayback.Together)
        {
            var ordered = playback == HarmonyPlayback.Descending ? notes.Reverse() : notes;
            tones.AddRange(ordered.Select((note, index) => new NoteSound.ScoreTone(index * step, note.MidiKey, step, 0.8)));
        }

        if (playback is HarmonyPlayback.Together or HarmonyPlayback.AscendingThenTogether)
        {
            var start = tones.Count == 0 ? 0 : tones.Count * step + 0.25;
            tones.AddRange(notes.Select(note => new NoteSound.ScoreTone(start, note.MidiKey, 1.6, 1.3 / notes.Count)));
        }

        return tones;
    }
}
