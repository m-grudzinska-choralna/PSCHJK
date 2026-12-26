using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Jak uczeń trafił w nutę.</summary>
public enum TapMark
{
    Good,
    Early,
    Late,
    Missed
}

/// <summary>
/// Porównuje uderzenia z rytmem. Uderzenie wszystkich nut o tyle samo za późno nie psuje rytmu, a bywa winą sprzętu, np. słuchawek bez
/// kabla, więc najpierw szuka się stałego przesunięcia. Dopiero potem każda nuta ma być w swoim miejscu względem pulsu.
/// </summary>
internal sealed record TapCheck(IReadOnlyList<IReadOnlyList<TapMark>> Marks, int Extra, double Shift, double Drift)
{
    // Najdalej tyle sekund od nuty uderzenie jeszcze do niej należy. Między szybkimi nutami jest to połowa odstępu
    private const double WidestWindow = 0.3;

    // Tyle może się pomylić uczeń, który gra równo. Przy szybkich nutach mniej, bo inaczej dwie ósemki uszłyby za ósemkę z kropką i szesnastkę
    private const double WidestTolerance = 0.12;
    private const double ToleranceShare = 0.35;

    private const double MaxShift = 0.25;
    private const double ShiftStep = 0.01;

    /// <summary>O tyle sekund uczeń spóźnia się albo wyprzedza, zanim warto mu o tym powiedzieć.</summary>
    private const double NoticedShift = 0.09;

    private const double MaxDrift = 0.2;
    private const double DriftStep = 0.02;
    private const double NoticedDrift = 0.04;

    public int Good => Marks.Sum(voice => voice.Count(mark => mark == TapMark.Good));

    public int Notes => Marks.Sum(voice => voice.Count);

    /// <summary>Nuty i uderzenia ponad to, co w nutach.</summary>
    public int Total => Notes + Extra;

    public bool IsPerfect => Good == Total;
    public bool IsHurrying => IsClear && Drift <= -NoticedDrift;
    public bool IsSlowing => IsClear && Drift >= NoticedDrift;
    public bool IsAllLate => IsClear && Shift >= NoticedShift;
    public bool IsAllEarly => IsClear && Shift <= -NoticedShift;

    // Z kilku przypadkowych uderzeń nie wynika, jak uczeń gra
    private bool IsClear => 2 * Marks.Sum(voice => voice.Count(mark => mark != TapMark.Missed)) >= Notes;

    /// <param name="onsets">Początki nut kolejnych głosów w sekundach.</param>
    /// <param name="taps">Uderzenia dla tych samych głosów.</param>
    public static TapCheck Create(IReadOnlyList<IReadOnlyList<double>> onsets, IReadOnlyList<IReadOnlyList<double>> taps)
    {
        var voices = onsets.Zip(taps, (notes, hits) => new Voice(notes, hits)).ToList();
        var start = onsets.Where(notes => notes.Count > 0).Min(notes => notes[0]);
        var (roughShift, drift) = FindTempo(voices, start);

        // Kto połowę nut gra dobrze, a połowę za późno, ten nie jest cały czas trochę spóźniony
        var shift = roughShift + GetMiddle(voices.SelectMany(voice => voice.GetDistances(time => (time - start) * drift + roughShift)));
        var marks = new List<IReadOnlyList<TapMark>>();
        var extra = 0;
        foreach (var voice in voices)
        {
            var found = voice.Match(time => (time - start) * drift + shift, out var unused);
            extra += unused;
            marks.Add(found.Select((tap, index) => GetMark(voice, index, tap - shift)).ToList());
        }

        return new TapCheck(marks, extra, shift, drift);
    }

    private static double GetMiddle(IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        return sorted.Count == 0 ? 0 : (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2;
    }

    private static TapMark GetMark(Voice voice, int index, double? tap)
    {
        if (tap is not { } time)
        {
            return TapMark.Missed;
        }

        var distance = time - voice.Onsets[index];
        return Math.Abs(distance) <= voice.GetTolerance(index) ? TapMark.Good : distance < 0 ? TapMark.Early : TapMark.Late;
    }

    // Najlepsze dopasowanie wśród wszystkich przesunięć i zmian tempa. Zmiana tempa musi się wyraźnie opłacać
    private static (double Shift, double Drift) FindTempo(IReadOnlyList<Voice> voices, double start)
    {
        const double driftCost = 1;
        const double shiftCost = 0.1;
        var best = (Score: double.NegativeInfinity, Shift: 0d, Drift: 0d);
        var count = voices.Sum(voice => voice.Onsets.Count);
        for (var driftIndex = -(int)Math.Round(MaxDrift / DriftStep); driftIndex <= (int)Math.Round(MaxDrift / DriftStep); driftIndex++)
        {
            for (var shiftIndex = -(int)Math.Round(MaxShift / ShiftStep); shiftIndex <= (int)Math.Round(MaxShift / ShiftStep); shiftIndex++)
            {
                var (shift, drift) = (shiftIndex * ShiftStep, driftIndex * DriftStep);
                var score = voices.Sum(voice => voice.GetScore(time => (time - start) * drift + shift))
                    - count * (driftCost * Math.Abs(drift) + shiftCost * Math.Abs(shift));
                if (score > best.Score + 1e-9)
                {
                    best = (score, shift, drift);
                }
            }
        }

        return (best.Shift, best.Drift);
    }

    private sealed class Voice
    {
        private readonly IReadOnlyList<double> _taps;
        private readonly IReadOnlyList<double> _gaps;

        public Voice(IReadOnlyList<double> onsets, IReadOnlyList<double> taps)
        {
            Onsets = onsets;
            _taps = taps.Order().ToList();
            _gaps = onsets
                .Select((onset, index) => Math.Min(
                    index > 0 ? onset - onsets[index - 1] : double.PositiveInfinity,
                    index + 1 < onsets.Count ? onsets[index + 1] - onset : double.PositiveInfinity))
                .ToList();
        }

        public IReadOnlyList<double> Onsets { get; }

        public double GetTolerance(int index) => Math.Min(WidestTolerance, _gaps[index] * ToleranceShare);

        private double GetWindow(int index) => Math.Min(WidestWindow, _gaps[index] / 2);

        /// <summary>Uderzenie dla każdej nuty; null, gdy go nie było. Każde uderzenie należy najwyżej do jednej nuty.</summary>
        /// <param name="getDelay">O ile sekund później uczeń gra nutę z podanej chwili.</param>
        public IReadOnlyList<double?> Match(Func<double, double> getDelay, out int unused)
        {
            var found = new double?[Onsets.Count];
            var index = 0;
            unused = 0;
            foreach (var tap in _taps)
            {
                while (index < Onsets.Count && tap > GetExpected(index) + GetWindow(index))
                {
                    index++;
                }

                if (index == Onsets.Count || tap < GetExpected(index) - GetWindow(index))
                {
                    // Dzieci często stukają już przy odliczaniu. To nie jest błąd
                    unused += index > 0 ? 1 : 0;
                }
                else if (found[index] is not { } other)
                {
                    found[index] = tap;
                }
                else
                {
                    unused++;
                    found[index] = Math.Abs(tap - GetExpected(index)) < Math.Abs(other - GetExpected(index)) ? tap : other;
                }
            }

            return found;

            double GetExpected(int note) => Onsets[note] + getDelay(Onsets[note]);
        }

        /// <summary>O ile uderzenia są później, niż wynika z przesunięcia i tempa.</summary>
        public IEnumerable<double> GetDistances(Func<double, double> getDelay) => Match(getDelay, out _)
            .Select((tap, index) => tap - Onsets[index] - getDelay(Onsets[index]))
            .OfType<double>();

        /// <summary>Im bliżej nut są uderzenia, tym więcej: najwyżej jeden punkt za nutę.</summary>
        public double GetScore(Func<double, double> getDelay)
        {
            var found = Match(getDelay, out _);
            return found.Select((tap, index) => tap is not { } time ? 0
                : 1 - Math.Pow((time - Onsets[index] - getDelay(Onsets[index])) / GetWindow(index), 2)).Sum();
        }
    }
}
