using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Tests;

/// <summary>Przeglądarka z mikrofonem, przez który słychać podany śpiew. Prawdziwego dźwięku nie ma.</summary>
internal sealed class Microphone : IDisposable
{
    private readonly (Func<bool>?, Action?, Func<byte[], double, Task<string?>>?, Action?) _previous =
        (VoiceRecorder.Checker, VoiceRecorder.Preparer, VoiceRecorder.Player, VoiceRecorder.Stopper);

    private TaskCompletionSource<string?>? _waiting;

    public Microphone()
    {
        VoiceRecorder.Checker = () => IsAvailable;
        VoiceRecorder.Preparer = () => IsPrepared = true;
        VoiceRecorder.Player = (_, seconds) =>
        {
            Seconds = seconds;
            Recordings++;
            if (!IsHeld)
            {
                return Task.FromResult(Lines);
            }

            _waiting = new TaskCompletionSource<string?>();
            return _waiting.Task;
        };
        VoiceRecorder.Stopper = () => _waiting?.TrySetResult(null);
    }

    public bool IsAvailable { get; set; } = true;

    /// <summary>To, co odda przeglądarka.</summary>
    public string? Lines { get; set; } = string.Empty;

    /// <summary>Słuchanie trwa, dopóki uczeń go nie przerwie.</summary>
    public bool IsHeld { get; set; }

    public bool IsPrepared { get; private set; }
    public double Seconds { get; private set; }
    public int Recordings { get; private set; }

    /// <summary>Pomiary śpiewu, który trwa prawie przez całą nutę. Między nutami jest krótki oddech.</summary>
    public static IReadOnlyList<VoicePitch> Sing(IEnumerable<SungNote> notes, Func<int, SungNote, double?> getKey, double delay = 0.1)
    {
        const double breath = 0.04;
        return notes.SelectMany((note, index) => getKey(index, note) is not { } key
                ? Array.Empty<VoicePitch>()
                : Enumerable.Range(0, (int)((note.Seconds - breath) / VoiceRecorder.Step))
                    .Select(step => new VoicePitch(note.Start + delay + step * VoiceRecorder.Step, key, 0.1)))
            .ToList();
    }

    public void Hear(IEnumerable<VoicePitch> pitches) =>
        Lines = string.Join("\n", pitches.Select(pitch => FormattableString.Invariant($"{pitch.Time:0.000} {pitch.Key:0.00} {pitch.Loudness:0.0000}")));

    public void Dispose() => (VoiceRecorder.Checker, VoiceRecorder.Preparer, VoiceRecorder.Player, VoiceRecorder.Stopper) = _previous;
}
