using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Zamienia dyktando na dźwięki ułożone w czasie.</summary>
public static class DictationPlayback
{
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
    /// <param name="upbeat">Długość przedtaktu, od którego zaczyna się pierwszy głos. Odliczanie kończy się wtedy odpowiednio wcześniej.</param>
    public static IReadOnlyList<NoteSound.ScoreTone> Create(
        IReadOnlyList<IReadOnlyList<IReadOnlyList<DictationNote>>> voices, Metre metre, double tempo, bool isFlat, bool countIn, bool hasPulse,
        int upbeat = 0)
    {
        const int flatKey = 71;
        var unit = GetUnit(tempo);
        var tones = new List<NoteSound.ScoreTone>();
        var start = countIn ? CountInBars * metre.Length - upbeat : 0;
        var end = start;
        AddClicks(0, start, isSameSound: true);

        foreach (var voice in voices)
        {
            var position = start;
            DictationNote? previous = null;
            foreach (var note in voice.SelectMany(bar => bar))
            {
                if (previous is { IsTied: true } && previous.CanBeTiedTo(note, isFlat))
                {
                    tones[^1] = tones[^1] with { Seconds = tones[^1].Seconds + note.Duration * unit };
                }
                else if (!note.IsRest)
                {
                    tones.Add(new NoteSound.ScoreTone(
                        position * unit, isFlat ? flatKey : note.Note.MidiKey, note.Duration * unit, voices.Count > 1 ? 0.6 : 0.85));
                }

                position += note.Duration;
                previous = note;
            }

            end = Math.Max(end, position);
        }

        if (hasPulse)
        {
            // Przedtakt jest końcem taktu
            var firstBar = upbeat > 0 ? start + upbeat - metre.Length : start;
            for (var bar = firstBar; bar < end; bar += metre.Length)
            {
                AddClicks(bar, bar + metre.Length, isSameSound: false);
            }
        }

        return tones;

        // Stukanie od początku taktu, ale tylko wtedy, gdy trwa odliczanie albo melodia
        void AddClicks(int from, int to, bool isSameSound)
        {
            // Mocniejsze stuknięcie na początku każdej grupy, w taktach ćwierćnutowych tylko na początku taktu.
            // Przy jednym dźwięku różni się tylko głośnością, żeby nadal było słychać metrum
            for (var time = from; time < to; time += metre.Beat)
            {
                if (!isSameSound && (time < start || time >= end))
                {
                    continue;
                }

                var position = (time - from) % metre.Length;
                var isStrong = position == 0 || (metre.Unit == 8 && metre.IsGroupBorder(position));
                tones.Add(new NoteSound.ScoreTone(
                    time * unit, isStrong || isSameSound ? StrongClick : WeakClick, ClickSeconds, isStrong ? 0.35 : 0.2, NoteTimbre.Xylophone));
            }
        }
    }

    /// <summary>Dwa takty odliczania, a potem sam puls przez cały czas, w którym uczeń śpiewa albo stuka.</summary>
    public static IReadOnlyList<NoteSound.ScoreTone> CreatePulse(Dictation dictation, double tempo)
    {
        var silence = dictation.Bars
            .Select(bar => (IReadOnlyList<DictationNote>)bar.Select(note => note with { IsRest = true, IsTied = false }).ToList())
            .ToList();
        return Create(new[] { silence }, dictation.Metre, tempo, isFlat: false, countIn: true, hasPulse: true, dictation.Upbeat);
    }

    /// <summary>Sekundy od początku odliczania do pierwszej nuty.</summary>
    public static double GetCountInSeconds(Dictation dictation, double tempo) =>
        (CountInBars * dictation.Metre.Length - dictation.Upbeat) * GetUnit(tempo);

    /// <summary>Jak długo trwa odliczanie i cała melodia.</summary>
    public static double GetSeconds(Dictation dictation, double tempo) =>
        GetCountInSeconds(dictation, tempo) + dictation.Bars.SelectMany(bar => bar).Sum(note => note.Duration) * GetUnit(tempo);

    /// <summary>Sekundy od początku odliczania do początku dźwięku.</summary>
    public static double GetStart(Dictation dictation, DictationSound sound, double tempo) =>
        GetCountInSeconds(dictation, tempo) + (Enumerable.Range(0, sound.Bar).Sum(dictation.GetLength) + sound.Position) * GetUnit(tempo);

    /// <summary>Sekundy, które trwa najkrótsza jednostka długości nut.</summary>
    public static double GetUnit(double tempo) => 60 / tempo / RhythmicValue.Quarter;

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
