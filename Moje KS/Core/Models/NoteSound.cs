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
    Flute
}

public sealed record TimbreOption(string Label, NoteTimbre Timbre)
{
    public override string ToString() => Label;
}

/// <summary>
/// Odtwarza nutę, gdy pojawia się na ekranie. Dźwięk jest generowany w pamięci jako WAV
/// (suma harmonicznych z obwiednią zależną od barwy). Odtwarzanie działa na Windows (winmm.dll);
/// na pozostałych systemach jest pomijane.
/// </summary>
public static class NoteSound
{
    private const int SampleRate = 22050;
    private const double NoteSeconds = 0.6;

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
        new TimbreOption("Flet", NoteTimbre.Flute)
    };

    private static double _volume = 0.3;
    private static NoteTimbre _timbre = NoteTimbre.Piano;

    /// <summary>Głośność w zakresie 0..1.</summary>
    public static double Volume
    {
        get => _volume;
        set => _volume = Math.Clamp(value, 0.0, 1.0);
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
            BrowserPlayer?.Invoke(BuildWav(FrequencyOf(note), ShapeOf(Timbre)));
            return;
        }

        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        PlayWindows(BuildWav(FrequencyOf(note), ShapeOf(Timbre)));
    }

    /// <summary>
    /// Wysokość dźwięku: oktawa o indeksie k zawiera c..h w oktawie C(k+2), np. oktawa „mała” (3)
    /// to c1 = C4 = 261,6 Hz. Numer MIDI: C4 = 60.
    /// </summary>
    private static double FrequencyOf(MusicNote note)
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
        return 440.0 * Math.Pow(2.0, (midi - 69) / 12.0);
    }

    private readonly record struct Shape(double[] Harmonics, double Attack, double Decay);

    /// <summary>Amplitudy kolejnych harmonicznych, czas narastania i tempo wygaszania dla barwy.</summary>
    private static Shape ShapeOf(NoteTimbre timbre) => timbre switch
    {
        NoteTimbre.Sine => new Shape(new[] { 1.0 }, 0.01, 1.5),
        NoteTimbre.Piano => new Shape(new[] { 1.0, 0.5, 0.25, 0.12 }, 0.01, 3.0),
        NoteTimbre.Organ => new Shape(new[] { 1.0, 0.6, 0.4, 0.2 }, 0.03, 0.0),
        NoteTimbre.Flute => new Shape(new[] { 1.0, 0.08, 0.04 }, 0.08, 0.8),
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

    private static byte[] BuildWav(double frequency, Shape shape)
    {
        int sampleCount = (int)(NoteSeconds * SampleRate);
        int dataBytes = sampleCount * 2;

        // Harmoniczne powyżej częstotliwości Nyquista pomijamy, żeby nie powodować aliasingu
        var usable = new List<(double Amplitude, int Multiple)>();
        for (int h = 0; h < shape.Harmonics.Length; h++)
        {
            int multiple = h + 1;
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
            writer.Write(SampleRate);
            writer.Write(SampleRate * 2);        // bajty na sekundę
            writer.Write((short)2);              // bajty na próbkę
            writer.Write((short)16);             // bity na próbkę

            writer.Write(Encoding.ASCII.GetBytes("data"));
            writer.Write(dataBytes);

            for (int i = 0; i < sampleCount; i++)
            {
                double t = (double)i / SampleRate;

                double wave = 0;
                foreach (var (amplitude, multiple) in usable)
                {
                    wave += amplitude * Math.Sin(2 * Math.PI * frequency * multiple * t);
                }
                wave /= amplitudeSum;

                // Narastanie, wygaszanie barwy i krótki fade-out, żeby nie było trzasku
                double envelope = Math.Min(1.0, t / shape.Attack)
                                * Math.Exp(-shape.Decay * t)
                                * Math.Min(1.0, (NoteSeconds - t) / 0.03);

                writer.Write((short)(Volume * envelope * wave * short.MaxValue));
            }
        }

        return stream.ToArray();
    }
}
