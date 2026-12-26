using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Sprawdza, z jakim opóźnieniem uczeń słyszy dźwięk: gra równe uderzenia, a uczeń stuka razem z nimi. Słuchawki bez kabla spóźniają się
/// nawet o ćwierć sekundy, a przeglądarka nie zawsze o tym wie.
/// </summary>
internal static class TapCalibration
{
    /// <summary>Wolno, bo duże opóźnienie nie może wyglądać jak uderzenie przed następnym dźwiękiem.</summary>
    private const double Step = 1;
    private const int Count = 10;

    // Przy pierwszych uderzeniach uczeń dopiero łapie tempo
    private const int Ignored = 3;
    private const int Needed = 5;
    private const double MaxSpread = 0.06;

    public const double Seconds = Count * Step;

    public static IReadOnlyList<NoteSound.ScoreTone> CreateScore()
    {
        const int key = 96;
        const double seconds = 0.12;
        return Enumerable.Range(0, Count).Select(index => new NoteSound.ScoreTone(index * Step, key, seconds, 0.35, NoteTimbre.Xylophone)).ToList();
    }

    /// <summary>Opóźnienie w sekundach albo null, gdy uderzeń jest za mało lub są za nierówne.</summary>
    public static double? FindDelay(IEnumerable<double> taps)
    {
        var delays = taps
            .Select(time => (Index: (int)Math.Round((time - Step / 4) / Step), Time: time))
            .Where(tap => tap.Index is >= Ignored and < Count)
            .GroupBy(tap => tap.Index)
            .Select(group => group.First().Time - group.Key * Step)
            .Order()
            .ToList();
        if (delays.Count < Needed)
        {
            return null;
        }

        var middle = delays[delays.Count / 2];
        var spread = delays.Select(delay => Math.Abs(delay - middle)).Order().ElementAt(delays.Count / 2);
        return spread > MaxSpread ? null : middle;
    }
}
