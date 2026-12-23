using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Odtwarza nutę, gdy pojawia się na ekranie. Dźwięk jest generowany w pamięci jako WAV
/// (sinusoida z dwoma harmonicznymi). Odtwarzanie działa na Windows (winmm.dll);
/// na pozostałych systemach jest pomijane.
/// </summary>
public static class NoteSound
{
    private const int SampleRate = 22050;
    private const double NoteSeconds = 0.6;
    private const double Volume = 0.3;

    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndMemory = 0x0004;

    // Półtony od toniki dla c, d, e, f, g, a, h (indeks = NumberInOctave)
    private static readonly int[] SemitonesInLetter = { 0, 2, 4, 5, 7, 9, 11 };

    private static readonly object Gate = new();
    private static GCHandle _pinnedBuffer;
    private static bool _hasPinnedBuffer;

    public static void Play(MusicNote note)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        PlayWindows(BuildWav(FrequencyOf(note)));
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

    private static byte[] BuildWav(double frequency)
    {
        int sampleCount = (int)(NoteSeconds * SampleRate);
        int dataBytes = sampleCount * 2;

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

                // Szybki atak, wygaszanie i krótki fade-out, żeby nie było trzasku
                double envelope = Math.Min(1.0, t / 0.01)
                                * Math.Exp(-3.0 * t)
                                * Math.Min(1.0, (NoteSeconds - t) / 0.02);

                double wave = Math.Sin(2 * Math.PI * frequency * t)
                            + 0.5 * Math.Sin(2 * Math.PI * 2 * frequency * t)
                            + 0.25 * Math.Sin(2 * Math.PI * 3 * frequency * t);

                writer.Write((short)(Volume * envelope * wave / 1.75 * short.MaxValue));
            }
        }

        return stream.ToArray();
    }
}
