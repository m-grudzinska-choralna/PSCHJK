using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Tests;

/// <summary>Przeglądarka, w której uczeń uderza w podanych chwilach. Prawdziwego dźwięku nie ma.</summary>
internal sealed class Taps : IDisposable
{
    private readonly (Action?, Func<byte[], double, Task<string?>>?, Action?) _previous = (TapRecorder.Preparer, TapRecorder.Player, TapRecorder.Stopper);
    private TaskCompletionSource<string?>? _waiting;

    public Taps()
    {
        TapRecorder.Preparer = () => IsPrepared = true;
        TapRecorder.Player = (wav, seconds) =>
        {
            (Wav, Seconds) = (wav, seconds);
            Recordings++;
            if (!IsHeld)
            {
                return Task.FromResult(Lines);
            }

            _waiting = new TaskCompletionSource<string?>();
            return _waiting.Task;
        };
        TapRecorder.Stopper = () => _waiting?.TrySetResult(string.Empty);
    }

    /// <summary>To, co odda przeglądarka; null oznacza, że nie włączyła dźwięku.</summary>
    public string? Lines { get; set; } = string.Empty;

    /// <summary>Nagranie trwa, dopóki uczeń go nie przerwie albo nie wywoła się <see cref="Finish"/>.</summary>
    public bool IsHeld { get; set; }

    public bool IsPrepared { get; private set; }
    public byte[]? Wav { get; private set; }
    public double Seconds { get; private set; }
    public int Recordings { get; private set; }

    public static string Format(IEnumerable<(double Time, string Place)> taps) =>
        string.Join("\n", taps.Select(tap => FormattableString.Invariant($"{tap.Time:0.0000} {tap.Place}")));

    /// <summary>Uderzenia spacją.</summary>
    public void Tap(IEnumerable<double> times) => Lines = Format(times.Select(time => (time, "Space")));

    public void Finish() => _waiting!.SetResult(Lines);

    public void Dispose() => (TapRecorder.Preparer, TapRecorder.Player, TapRecorder.Stopper) = _previous;
}
