using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace KsztalcenieSluchu.Models;

public enum TapHand
{
    Right,
    Left
}

/// <param name="Time">Sekundy od początku dźwięku, który w tej chwili było słychać.</param>
/// <param name="X">Miejsce w oknie, w które uczeń kliknął; null przy klawiszu.</param>
/// <param name="Key">Kod klawisza z przeglądarki, np. „KeyF”; null przy kliknięciu.</param>
public readonly record struct Tap(double Time, double? X, string? Key)
{
    // Lewa połowa klawiatury, dzielona tak jak przy pisaniu dziesięcioma palcami
    private static readonly HashSet<string> LeftKeys = "QWERTASDFGZXCVB".Select(letter => $"Key{letter}")
        .Concat(Enumerable.Range(1, 5).Select(digit => $"Digit{digit}")).Append("Backquote").Append("IntlBackslash").Append("ArrowLeft").ToHashSet();

    public static bool IsLeftKey(string key) => LeftKeys.Contains(key);

    /// <param name="middle">Granica między polem lewej i prawej ręki.</param>
    public TapHand GetHand(double middle) => (Key is { } key ? IsLeftKey(key) : X < middle) ? TapHand.Left : TapHand.Right;
}

/// <summary>Dźwięku nie udało się włączyć, więc nie wiadomo, kiedy były uderzenia.</summary>
public sealed class TapRecorderException : Exception
{
}

/// <summary>
/// Gra dźwięk i zapisuje, w której jego chwili uczeń uderzał. Czas mierzy przeglądarka: <see cref="NoteSound"/> nie wie dokładnie, kiedy
/// dźwięk zabrzmiał, a zdarzenia docierają do programu z różnym opóźnieniem.
/// </summary>
public static class TapRecorder
{
    /// <summary>Włącza dźwięk od razu po kliknięciu, bo później przeglądarka na to nie pozwala.</summary>
    public static Action? Preparer { get; set; }

    /// <summary>Gra WAV i przez podaną liczbę sekund zbiera uderzenia, po jednym w wierszu; null oznacza, że dźwięk nie działa.</summary>
    public static Func<byte[], double, Task<string?>>? Player { get; set; }

    public static Action? Stopper { get; set; }

    /// <param name="seconds">Jak długo czekać na uderzenia.</param>
    /// <exception cref="TapRecorderException">Przeglądarka nie włączyła dźwięku.</exception>
    public static async Task<IReadOnlyList<Tap>> RecordAsync(IReadOnlyList<NoteSound.ScoreTone> score, double seconds, CancellationToken cancellation)
    {
        Preparer?.Invoke();
        var wav = await NoteSound.RenderScoreAsync(score, cancellation);
        cancellation.ThrowIfCancellationRequested();
        var recording = Player?.Invoke(wav, seconds) ?? Task.FromResult<string?>(null);
        using var stopping = cancellation.Register(() => Stopper?.Invoke());
        var lines = await recording;
        cancellation.ThrowIfCancellationRequested();
        return Parse(lines ?? throw new TapRecorderException());
    }

    private static IReadOnlyList<Tap> Parse(string lines) => lines.Split('\n', StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Split(' '))
        .Select(parts => (Time: ToNumber(parts[0]), Place: parts[1]))
        .Select(tap => tap.Place[0] == '@' ? new Tap(tap.Time, ToNumber(tap.Place[1..]), Key: null) : new Tap(tap.Time, X: null, tap.Place))
        .OrderBy(tap => tap.Time)
        .ToList();

    private static double ToNumber(string text) => double.Parse(text, CultureInfo.InvariantCulture);
}
