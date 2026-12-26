using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Jak uczeń zaśpiewał nutę.</summary>
public enum SungMark
{
    Good,

    /// <summary>Za nisko.</summary>
    Low,

    /// <summary>Za wysoko.</summary>
    High,

    /// <summary>Nie słychać śpiewu.</summary>
    Missed
}

/// <summary>Dźwięk do zaśpiewania; <paramref name="Start"/> i <paramref name="Seconds"/> liczą się tak jak w <see cref="VoicePitch"/>.</summary>
internal sealed record SungNote(double Start, double Seconds, int Key);

/// <summary>
/// Porównuje śpiew z melodią. Każdy śpiewa w swojej oktawie, zaczyna trochę po pulsie i nie trafia idealnie, a mikrofon dodaje własne
/// opóźnienie. Dlatego najpierw szuka się oktawy i opóźnienia wspólnych dla całej melodii, a dopiero potem ocenia każdą nutę.
/// </summary>
/// <param name="Shift">O tyle półtonów cała melodia jest wyżej (niżej, gdy liczba jest ujemna); zero oznacza właściwą tonację.</param>
internal sealed record SungCheck(IReadOnlyList<SungMark> Marks, int Shift)
{
    /// <summary>Tyle półtonów od nuty jest jeszcze czysto: trochę więcej niż ćwierć tonu, bo głos dziecka się waha.</summary>
    private const double Tolerance = 0.6;

    /// <summary>W krótszej nucie (sekundy) słychać też sąsiednie, więc wystarczy trafić z dokładnością do półtonu.</summary>
    private const double ShortNote = 0.2;

    private const double ShortNoteTolerance = 1.1;

    // Sekundy: tyle wcześniej i tyle później niż puls może się zaczynać śpiew, zwykle trochę później
    private const double Usual = 0.1;
    private const double Earliest = -0.2;
    private const double Latest = 0.6;
    private const double DelayStep = 0.02;

    // Głos dochodzi do nuty z dołu albo z góry, a na końcu przechodzi do następnej
    private const double SkippedStart = 0.25;
    private const double SkippedEnd = 0.1;

    /// <summary>Tyle nuty musi być słychać, żeby ją ocenić.</summary>
    private const double HeardShare = 0.35;

    /// <summary>Tyle dźwięków trzeba zaśpiewać. Kilka pojedynczych to może być sam puls z głośnika.</summary>
    private const double SungShare = 1 / 3d;

    private const int Octave = 12;

    public int Good => Marks.Count(mark => mark == SungMark.Good);

    public bool IsPerfect => Good == Marks.Count && Shift == 0;

    /// <summary>Nie było śpiewu albo mikrofon go nie słyszał.</summary>
    public bool IsSilent => Marks.Count(mark => mark != SungMark.Missed) < SungShare * Marks.Count;

    public static SungCheck Create(IReadOnlyList<SungNote> notes, IReadOnlyList<VoicePitch> heard)
    {
        var voice = RemoveNoise(heard);
        var (delay, shift) = FindPlace(notes, voice);
        return new SungCheck(notes.Select(note => GetMark(note, voice, delay, shift)).ToList(), shift);
    }

    // Szum i echo pulsu z głośnika są dużo cichsze od śpiewu
    private static IReadOnlyList<VoicePitch> RemoveNoise(IReadOnlyList<VoicePitch> heard)
    {
        const double loudShare = 0.9;
        const double quietest = 0.1;
        if (heard.Count == 0)
        {
            return heard;
        }

        var loud = heard.Select(pitch => pitch.Loudness).Order().ElementAt((int)(loudShare * (heard.Count - 1)));
        return heard.Where(pitch => pitch.Loudness >= quietest * loud).ToList();
    }

    /// <summary>Najlepsze opóźnienie i przesunięcie całej melodii. Właściwa tonacja ma pierwszeństwo przed inną.</summary>
    private static (double Delay, int Shift) FindPlace(IReadOnlyList<SungNote> notes, IReadOnlyList<VoicePitch> voice)
    {
        // Kto pomylił kilka nut, ten nie śpiewa w innej tonacji
        const double clearlyBetter = 1.5;
        var (best, right) = ((Score: 0d, Delay: 0d, Shift: 0), (Score: 0d, Delay: 0d, Shift: 0));
        for (var index = 0; index <= (int)Math.Round((Latest - Earliest) / DelayStep); index++)
        {
            var delay = Earliest + index * DelayStep;
            var scores = GetScores(notes, voice, delay);

            // Przy powtarzanym dźwięku pasuje wiele opóźnień, a najbliższe zwykłego jest najbardziej prawdopodobne
            const double rareness = 0.2;
            var likelihood = 1 - rareness * Math.Abs(delay - Usual);
            for (var shift = 0; shift < Octave; shift++)
            {
                var place = (Score: scores[shift] * likelihood, delay, shift <= Octave / 2 ? shift : shift - Octave);
                best = place.Score > best.Score ? place : best;
                right = shift == 0 && place.Score > right.Score ? place : right;
            }
        }

        var chosen = best.Score > clearlyBetter * right.Score ? best : right;
        return (chosen.Delay, chosen.Shift);
    }

    /// <summary>Ile pomiarów pasuje do melodii przesuniętej o 0–11 półtonów, bez względu na oktawę.</summary>
    private static double[] GetScores(IReadOnlyList<SungNote> notes, IReadOnlyList<VoicePitch> voice, double delay)
    {
        var scores = new double[Octave];
        var current = 0;
        foreach (var pitch in voice)
        {
            var time = pitch.Time - delay;
            while (current < notes.Count && notes[current].Start + notes[current].Seconds <= time)
            {
                current++;
            }

            if (current == notes.Count)
            {
                break;
            }

            if (notes[current].Start <= time)
            {
                // Między dwoma półtonami pomiar liczy się po części do obu
                var difference = pitch.Key - notes[current].Key;
                var lower = (int)Math.Floor(difference);
                scores[Wrap(lower)] += 1 - (difference - lower);
                scores[Wrap(lower + 1)] += difference - lower;
            }
        }

        return scores;

        static int Wrap(int shift) => ((shift % Octave) + Octave) % Octave;
    }

    private static SungMark GetMark(SungNote note, IReadOnlyList<VoicePitch> voice, double delay, int shift)
    {
        var from = note.Start + delay + SkippedStart * note.Seconds;
        var to = note.Start + delay + (1 - SkippedEnd) * note.Seconds;
        var distances = voice.Where(pitch => pitch.Time >= from && pitch.Time <= to)
            .Select(pitch => pitch.Key - note.Key - shift)
            .Select(distance => distance - Octave * Math.Round(distance / Octave))
            .Order()
            .ToList();
        if (distances.Count < HeardShare * (to - from) / VoiceRecorder.Step)
        {
            return SungMark.Missed;
        }

        // Środkowy pomiar pomija stuknięcia pulsu i pomyłki w liczeniu wysokości
        var middle = distances[distances.Count / 2];
        return Math.Abs(middle) <= (note.Seconds < ShortNote ? ShortNoteTolerance : Tolerance) ? SungMark.Good : middle < 0 ? SungMark.Low : SungMark.High;
    }
}
