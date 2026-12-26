using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace KsztalcenieSluchu.Models;

/// <summary>Wysokość głosu w jednej chwili.</summary>
/// <param name="Time">Sekundy od początku dźwięku, który gra program.</param>
/// <param name="Key">Numer dźwięku MIDI z ułamkiem: 60,5 to ćwierć tonu nad c¹.</param>
public readonly record struct VoicePitch(double Time, double Key, double Loudness);

public enum VoiceFailure
{
    /// <summary>Uczeń albo przeglądarka nie zgadza się na mikrofon.</summary>
    Refused,

    /// <summary>Nie ma mikrofonu.</summary>
    Missing,

    Failed
}

public sealed class VoiceRecorderException : Exception
{
    public VoiceRecorderException(VoiceFailure failure) => Failure = failure;

    public VoiceFailure Failure { get; }
}

/// <summary>
/// Gra dźwięk i podaje, jak wysoko uczeń przy nim śpiewa. Wysokość liczy przeglądarka, a program dostaje tylko liczby: głosu nikt nie
/// zapisuje ani nie wysyła.
/// </summary>
public static class VoiceRecorder
{
    /// <summary>Co tyle sekund jest pomiar; tyle samo podaje wwwroot/ks-mic.js.</summary>
    public const double Step = 0.02;

    /// <summary>Czy przeglądarka umie używać mikrofonu na tej stronie.</summary>
    public static Func<bool>? Checker { get; set; }

    /// <summary>Włącza dźwięk od razu po kliknięciu, bo później przeglądarka na to nie pozwala.</summary>
    public static Action? Preparer { get; set; }

    /// <summary>
    /// Gra WAV i przez podaną liczbę sekund słucha. Zwraca pomiary, po jednym w wierszu, albo jedno słowo z powodem niepowodzenia.
    /// </summary>
    public static Func<byte[], double, Task<string?>>? Player { get; set; }

    public static Action? Stopper { get; set; }

    public static bool IsAvailable => Checker?.Invoke() == true;

    /// <param name="seconds">Jak długo słuchać.</param>
    /// <exception cref="VoiceRecorderException">Mikrofon nie działa.</exception>
    public static async Task<IReadOnlyList<VoicePitch>> RecordAsync(IReadOnlyList<NoteSound.ScoreTone> score, double seconds, CancellationToken cancellation)
    {
        Preparer?.Invoke();
        var wav = await NoteSound.RenderScoreAsync(score, cancellation);
        cancellation.ThrowIfCancellationRequested();
        var recording = Player?.Invoke(wav, seconds) ?? Task.FromResult<string?>(null);
        using var stopping = cancellation.Register(() => Stopper?.Invoke());
        var lines = await recording;
        cancellation.ThrowIfCancellationRequested();
        return lines switch
        {
            "refused" => throw new VoiceRecorderException(VoiceFailure.Refused),
            "missing" => throw new VoiceRecorderException(VoiceFailure.Missing),
            null or "failed" => throw new VoiceRecorderException(VoiceFailure.Failed),
            _ => Parse(lines)
        };
    }

    private static IReadOnlyList<VoicePitch> Parse(string lines) => lines.Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Split(' ').Select(number => double.Parse(number, CultureInfo.InvariantCulture)).ToArray())
        .Select(numbers => new VoicePitch(numbers[0], numbers[1], numbers[2]))
        .ToList();
}
