using System;
using System.IO;
using MeltySynth;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Dźwięki instrumentów z nagranych próbek (bank SoundFont, biblioteka MeltySynth).
/// Dopóki bank nie jest wczytany, <see cref="NoteSound"/> używa dźwięku syntetycznego.
/// </summary>
public static class SampledInstruments
{
    public const int SampleRate = 44100;

    private const double ReleaseSeconds = 0.3;
    private const int Velocity = 100;

    // W General MIDI dziesiąty kanał to zestaw perkusyjny, w którym każdy klawisz jest innym instrumentem
    private const int PercussionChannel = 9;
    private const int SnareDrumKey = 38;

    private static Synthesizer? _synthesizer;

    public static bool IsLoaded => _synthesizer != null;

    /// <summary>Banku nie udało się wczytać i nagrań już nie będzie.</summary>
    public static bool HasFailed { get; private set; }

    /// <summary>Wczytywanie, które zaczyna się dopiero po starcie aplikacji, skończyło się: dobrze albo źle.</summary>
    public static event Action? LoadingFinished;

    public static void Load(Stream soundFont)
    {
        _synthesizer = new Synthesizer(new SoundFont(soundFont), SampleRate);
        LoadingFinished?.Invoke();
    }

    public static void ReportFailure()
    {
        HasFailed = true;
        LoadingFinished?.Invoke();
    }

    /// <summary>Wraca do stanu sprzed wczytania. Program tego nie potrzebuje, ale testy sprawdzają też czekanie na nagrania.</summary>
    internal static void Unload()
    {
        _synthesizer = null;
        HasFailed = false;
    }

    /// <summary>Numer programu General MIDI; null oznacza barwę zawsze syntetyczną („Czysty ton”).</summary>
    internal static int? ProgramOf(NoteTimbre timbre) => timbre switch
    {
        NoteTimbre.Piano => 0,
        NoteTimbre.Harpsichord => 6,
        NoteTimbre.Vibraphone => 11,
        NoteTimbre.Xylophone => 13,
        NoteTimbre.Bells => 14,
        NoteTimbre.Organ => 19,
        NoteTimbre.Guitar => 24,
        NoteTimbre.Violin => 40,
        NoteTimbre.Cello => 42,
        NoteTimbre.Harp => 46,
        NoteTimbre.Trumpet => 56,
        NoteTimbre.Horn => 60,
        NoteTimbre.Saxophone => 65,
        NoteTimbre.Oboe => 68,
        NoteTimbre.Clarinet => 71,
        NoteTimbre.Flute => 73,
        NoteTimbre.Marimba => 12,
        NoteTimbre.Accordion => 21,
        NoteTimbre.DoubleBass => 43,
        NoteTimbre.Timpani => 47,
        NoteTimbre.Trombone => 57,
        NoteTimbre.Tuba => 58,
        NoteTimbre.Bassoon => 70,
        NoteTimbre.SnareDrum => 0,
        NoteTimbre.Pizzicato => 45,
        NoteTimbre.Tremolo => 44,
        _ => null
    };

    /// <summary>Czy bank jest wczytany i zawiera tę barwę.</summary>
    internal static bool CanRender(NoteTimbre timbre) => IsLoaded && ProgramOf(timbre) is not null;

    /// <summary>Próbki mono nuty o podanym numerze MIDI albo null, gdy należy użyć syntezy.</summary>
    internal static short[]? Render(NoteTimbre timbre, int midiKey, double seconds, double volume)
    {
        if (_synthesizer is not { } synthesizer || ProgramOf(timbre) is not { } program)
        {
            return null;
        }

        int held = (int)(seconds * SampleRate);
        int total = held + (int)(ReleaseSeconds * SampleRate);
        var left = new float[total];
        var right = new float[total];

        var (channel, key) = timbre == NoteTimbre.SnareDrum ? (PercussionChannel, SnareDrumKey) : (0, midiKey);
        synthesizer.Reset();
        synthesizer.ProcessMidiMessage(channel, 0xC0, program, 0);
        synthesizer.NoteOn(channel, key, Velocity);
        synthesizer.Render(left.AsSpan(0, held), right.AsSpan(0, held));
        synthesizer.NoteOff(channel, key);
        synthesizer.Render(left.AsSpan(held), right.AsSpan(held));

        float peak = 0;
        for (int i = 0; i < total; i++)
        {
            left[i] = (left[i] + right[i]) / 2;
            peak = Math.Max(peak, Math.Abs(left[i]));
        }

        // Wyrównanie do szczytu: instrumenty w banku mają bardzo różną głośność
        double gain = peak > 0 ? volume * short.MaxValue / peak : 0;
        int fade = SampleRate / 20;
        var samples = new short[total];
        for (int i = 0; i < total; i++)
        {
            samples[i] = (short)(left[i] * gain * Math.Min(1.0, (double)(total - i) / fade));
        }

        return samples;
    }
}
