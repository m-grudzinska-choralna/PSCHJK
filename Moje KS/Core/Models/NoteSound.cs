using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace KsztalcenieSluchu.Models;

public enum NoteTimbre
{
    Sine,
    Piano,
    Organ,
    Flute,
    Violin,
    Cello,
    Clarinet,
    Oboe,
    Saxophone,
    Trumpet,
    Horn,
    Guitar,
    Harp,
    Harpsichord,
    Vibraphone,
    Xylophone,
    Bells
}

public sealed record TimbreOption(string Label, NoteTimbre Timbre)
{
    public override string ToString() => Label;
}

/// <summary>
/// Odtwarza nutę, gdy pojawia się na ekranie. Dźwięk jest generowany w pamięci jako WAV
/// z próbek (<see cref="SampledInstruments"/>), a bez banku brzmień jako suma harmonicznych. Odtwarzanie działa na Windows (winmm.dll);
/// na pozostałych systemach jest pomijane.
/// </summary>
public static class NoteSound
{
    private const int SampleRate = 22050;
    public const double DefaultNoteSeconds = 0.6;
    public const double MinNoteSeconds = 0.2;
    public const double MaxNoteSeconds = 3.0;

    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndMemory = 0x0004;

    // Półtony od toniki dla c, d, e, f, g, a, h (indeks = NumberInOctave)
    private static readonly int[] SemitonesInLetter = { 0, 2, 4, 5, 7, 9, 11 };

    public static IReadOnlyList<TimbreOption> Timbres { get; } = new[]
    {
        new TimbreOption("Czysty ton", NoteTimbre.Sine),
        new TimbreOption("Fortepian", NoteTimbre.Piano),
        new TimbreOption("Organy", NoteTimbre.Organ),
        new TimbreOption("Flet", NoteTimbre.Flute),
        new TimbreOption("Skrzypce", NoteTimbre.Violin),
        new TimbreOption("Wiolonczela", NoteTimbre.Cello),
        new TimbreOption("Klarnet", NoteTimbre.Clarinet),
        new TimbreOption("Obój", NoteTimbre.Oboe),
        new TimbreOption("Saksofon", NoteTimbre.Saxophone),
        new TimbreOption("Trąbka", NoteTimbre.Trumpet),
        new TimbreOption("Waltornia", NoteTimbre.Horn),
        new TimbreOption("Gitara", NoteTimbre.Guitar),
        new TimbreOption("Harfa", NoteTimbre.Harp),
        new TimbreOption("Klawesyn", NoteTimbre.Harpsichord),
        new TimbreOption("Wibrafon", NoteTimbre.Vibraphone),
        new TimbreOption("Ksylofon", NoteTimbre.Xylophone),
        new TimbreOption("Dzwony", NoteTimbre.Bells)
    };

    private static double _volume = 0.3;
    private static double _duration = DefaultNoteSeconds;
    private static NoteTimbre _timbre = NoteTimbre.Piano;

    /// <summary>Głośność w zakresie 0..1.</summary>
    public static double Volume
    {
        get => _volume;
        set => _volume = Math.Clamp(value, 0.0, 1.0);
    }

    /// <summary>Długość dźwięku w sekundach.</summary>
    public static double Duration
    {
        get => _duration;
        set => _duration = Math.Clamp(value, MinNoteSeconds, MaxNoteSeconds);
    }

    public static NoteTimbre Timbre
    {
        get => _timbre;
        set => _timbre = value;
    }

    private static readonly object Gate = new();
    private static GCHandle _pinnedBuffer;
    private static bool _hasPinnedBuffer;

    /// <summary>
    /// Odtwarzanie w przeglądarce (wersja KSweb). Ustawiane przez projekt przeglądarkowy,
    /// bo wywołanie JavaScript jest dostępne tylko w jego kompilacji.
    /// </summary>
    public static Action<byte[]>? BrowserPlayer { get; set; }

    public static void Play(MusicNote note)
    {
        if (OperatingSystem.IsBrowser())
        {
            BrowserPlayer?.Invoke(BuildNote(note));
            return;
        }

        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        PlayWindows(BuildNote(note));
    }

    private static byte[] BuildNote(MusicNote note)
    {
        int midi = MidiKeyOf(note);
        short[]? sampled = SampledInstruments.Render(Timbre, midi, Duration, Volume);
        if (sampled != null)
        {
            return ToWav(sampled, SampledInstruments.SampleRate);
        }

        double frequency = 440.0 * Math.Pow(2.0, (midi - 69) / 12.0);
        return ToWav(Synthesize(frequency, ShapeOf(Timbre)), SampleRate);
    }

    /// <summary>
    /// Wysokość dźwięku: oktawa o indeksie k zawiera c..h w oktawie C(k+2), np. oktawa „mała” (3)
    /// to c1 = C4 = 261,6 Hz. Numer MIDI: C4 = 60.
    /// </summary>
    private static int MidiKeyOf(MusicNote note)
    {
        int alteration = note.ChromaticSign switch
        {
            "sharp" => 1,
            "flat" => -1,
            "double-sharp" => 2,
            "double-flat" => -2,
            _ => 0
        };

        int midi = 12 * (note.OctaveNumber + 2) + SemitonesInLetter[note.NumberInOctave] + alteration;
        return midi;
    }

    /// <param name="Ratios">Krotności częstotliwości podstawowej; null oznacza kolejne harmoniczne 1, 2, 3…</param>
    /// <param name="Vibrato">Względne wychylenie częstotliwości (0 = bez wibrata).</param>
    private readonly record struct Shape(
        double[] Harmonics, double Attack, double Decay, double[]? Ratios = null, double Vibrato = 0);

    private const double VibratoRate = 5.5;

    /// <summary>Amplitudy składowych, czas narastania i tempo wygaszania dla barwy.</summary>
    private static Shape ShapeOf(NoteTimbre timbre) => timbre switch
    {
        NoteTimbre.Sine => new Shape(new[] { 1.0 }, 0.01, 1.5),
        NoteTimbre.Piano => new Shape(new[] { 1.0, 0.5, 0.25, 0.12 }, 0.01, 3.0),
        NoteTimbre.Organ => new Shape(new[] { 1.0, 0.6, 0.4, 0.2 }, 0.03, 0.0),
        NoteTimbre.Flute => new Shape(new[] { 1.0, 0.08, 0.04 }, 0.08, 0.8),
        NoteTimbre.Violin => new Shape(new[] { 1.0, 0.7, 0.5, 0.35, 0.25, 0.18, 0.12, 0.08 }, 0.09, 0.3, Vibrato: 0.006),
        NoteTimbre.Cello => new Shape(new[] { 1.0, 0.9, 0.6, 0.5, 0.2, 0.15, 0.1 }, 0.12, 0.5, Vibrato: 0.004),
        NoteTimbre.Clarinet => new Shape(new[] { 1.0, 0.04, 0.75, 0.05, 0.5, 0.05, 0.25 }, 0.04, 0.3),
        NoteTimbre.Oboe => new Shape(new[] { 0.5, 0.8, 1.0, 0.6, 0.4, 0.25, 0.15 }, 0.04, 0.4),
        NoteTimbre.Saxophone => new Shape(new[] { 1.0, 0.8, 0.55, 0.45, 0.3, 0.2, 0.1 }, 0.05, 0.6, Vibrato: 0.005),
        NoteTimbre.Trumpet => new Shape(new[] { 0.8, 1.0, 0.85, 0.7, 0.45, 0.3, 0.2, 0.1 }, 0.04, 0.5),
        NoteTimbre.Horn => new Shape(new[] { 1.0, 0.5, 0.3, 0.15, 0.06 }, 0.08, 0.4),
        NoteTimbre.Guitar => new Shape(new[] { 1.0, 0.7, 0.45, 0.2, 0.15, 0.08 }, 0.005, 5.0),
        NoteTimbre.Harp => new Shape(new[] { 1.0, 0.35, 0.15, 0.06 }, 0.005, 4.0),
        NoteTimbre.Harpsichord => new Shape(new[] { 1.0, 0.85, 0.7, 0.6, 0.45, 0.35, 0.25, 0.18 }, 0.002, 4.5),
        NoteTimbre.Vibraphone => new Shape(new[] { 1.0, 0.25, 0.08 }, 0.005, 2.5, new[] { 1.0, 4.0, 10.0 }, 0.004),
        NoteTimbre.Xylophone => new Shape(new[] { 1.0, 0.4, 0.15 }, 0.002, 9.0, new[] { 1.0, 3.0, 6.0 }),
        NoteTimbre.Bells => new Shape(new[] { 1.0, 0.6, 0.35, 0.2 }, 0.002, 3.5, new[] { 1.0, 2.76, 5.4, 8.93 }),
        _ => new Shape(new[] { 1.0 }, 0.01, 1.5)
    };

    [SupportedOSPlatform("windows")]
    private static void PlayWindows(byte[] wav)
    {
        lock (Gate)
        {
            // Zatrzymaj poprzedni dźwięk, zanim zwolnimy jego bufor.
            PlaySoundWin(IntPtr.Zero, IntPtr.Zero, 0);

            if (_hasPinnedBuffer)
            {
                _pinnedBuffer.Free();
            }

            _pinnedBuffer = GCHandle.Alloc(wav, GCHandleType.Pinned);
            _hasPinnedBuffer = true;

            PlaySoundWin(_pinnedBuffer.AddrOfPinnedObject(), IntPtr.Zero, SndMemory | SndAsync | SndNoDefault);
        }
    }

    [DllImport("winmm.dll", EntryPoint = "PlaySoundW")]
    private static extern bool PlaySoundWin(IntPtr pszSound, IntPtr hmod, uint fdwSound);

    private static short[] Synthesize(double frequency, Shape shape)
    {
        double seconds = Duration;
        int sampleCount = (int)(seconds * SampleRate);
        var samples = new short[sampleCount];

        // Składowe powyżej częstotliwości Nyquista pomijamy, żeby nie powodować aliasingu
        var usable = new List<(double Amplitude, double Multiple)>();
        for (int h = 0; h < shape.Harmonics.Length; h++)
        {
            double multiple = shape.Ratios?[h] ?? h + 1;
            if (frequency * multiple < SampleRate / 2.0)
            {
                usable.Add((shape.Harmonics[h], multiple));
            }
        }
        double amplitudeSum = 0;
        foreach (var (amplitude, _) in usable)
        {
            amplitudeSum += amplitude;
        }

        // Przy dłuższych nutach wygaszanie jest proporcjonalnie wolniejsze, żeby dźwięk nie zanikł przed końcem
        double decay = shape.Decay * Math.Min(1.0, DefaultNoteSeconds / seconds);

        for (int i = 0; i < sampleCount; i++)
        {
            double t = (double)i / SampleRate;

            // Wibrato jako przesunięcie czasu, dzięki temu faza pozostaje ciągła
            double phaseTime = t + shape.Vibrato * (1 - Math.Cos(2 * Math.PI * VibratoRate * t))
                                   / (2 * Math.PI * VibratoRate);

            double wave = 0;
            foreach (var (amplitude, multiple) in usable)
            {
                wave += amplitude * Math.Sin(2 * Math.PI * frequency * multiple * phaseTime);
            }
            wave /= amplitudeSum;

            // Narastanie, wygaszanie barwy i krótki fade-out, żeby nie było trzasku
            double envelope = Math.Min(1.0, t / shape.Attack)
                            * Math.Exp(-decay * t)
                            * Math.Min(1.0, (seconds - t) / 0.03);

            samples[i] = (short)(Volume * envelope * wave * short.MaxValue);
        }

        return samples;
    }

    private static byte[] ToWav(short[] samples, int sampleRate)
    {
        int dataBytes = samples.Length * 2;

        using var stream = new MemoryStream(44 + dataBytes);
        using (var writer = new BinaryWriter(stream, Encoding.ASCII, leaveOpen: true))
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + dataBytes);
            writer.Write(Encoding.ASCII.GetBytes("WAVE"));

            writer.Write(Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16);
            writer.Write((short)1);              // PCM
            writer.Write((short)1);              // mono
            writer.Write(sampleRate);
            writer.Write(sampleRate * 2);        // bajty na sekundę
            writer.Write((short)2);              // bajty na próbkę
            writer.Write((short)16);             // bity na próbkę

            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(dataBytes);

            foreach (short sample in samples)
            {
                writer.Write(sample);
            }
        }

        return stream.ToArray();
    }
}
