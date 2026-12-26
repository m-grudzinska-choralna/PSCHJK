using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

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
    Bells,

    // Tylko w rozpoznawaniu instrumentów, z nagrań
    DoubleBass,
    Bassoon,
    Trombone,
    Tuba,
    Accordion,
    Marimba,
    Timpani,
    SnareDrum,

    // Skrzypce szarpane i smyczek szybko w tę i z powrotem
    Pizzicato,
    Tremolo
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

    /// <summary>Zatrzymuje dźwięk w przeglądarce; ustawiane razem z <see cref="BrowserPlayer"/>.</summary>
    public static Action? BrowserStopper { get; set; }

    /// <summary>Odtwarza nuty jedna po drugiej.</summary>
    public static void Play(params MusicNote[] notes) =>
        PlayTones(notes.Select(note => new Tone(note.MidiKey, Timbre, Duration)).ToList());

    /// <summary>
    /// Odtwarza melodię w rytmie zapisanym wartościami nut. Zadanie kończy się, gdy melodia wybrzmi,
    /// a po przerwaniu przez <paramref name="cancellation"/> dźwięk od razu milknie.
    /// </summary>
    /// <param name="tempo">Liczba ćwierćnut na minutę.</param>
    public static async Task PlayMelodyAsync(IReadOnlyList<MusicNote> notes, double tempo, CancellationToken cancellation)
    {
        var quarter = (double)RhythmicValue.Get("cwiercnuta").Duration;
        var tones = notes
            .Select(note => (note.MidiKey, Seconds: note.Duration / quarter * 60 / tempo))
            .Select(item => new Tone(item.MidiKey, Timbre, item.Seconds, Advance: item.Seconds))
            .ToList();

        // Długa melodia powstaje przez zauważalny czas, więc między dźwiękami ekran musi móc się odświeżyć
        var sampled = CanSample(tones);
        var rendered = new Dictionary<Tone, short[]>();
        foreach (var tone in tones.Distinct())
        {
            await Task.Delay(1, cancellation);
            rendered.Add(tone, Render(tone, sampled));
        }

        var sampleRate = SampleRateOf(sampled);
        var samples = Mix(tones, tones.Select(tone => rendered[tone]).ToList(), sampleRate);
        PlayWav(ToWav(samples, sampleRate));

        // Milknie już w chwili przerwania, więc nie uciszy dźwięku, który zacznie się zaraz po nim
        using var stopping = cancellation.Register(Stop);
        await Task.Delay(TimeSpan.FromSeconds((double)samples.Length / sampleRate), cancellation);
    }

    /// <param name="Start">Początek dźwięku w sekundach od początku nagrania.</param>
    /// <param name="Timbre">Null oznacza barwę wybraną w ustawieniach.</param>
    public readonly record struct ScoreTone(double Start, int MidiKey, double Seconds, double Gain = 1, NoteTimbre? Timbre = null)
    {
        /// <summary>Nagranie z <see cref="SoundClips"/>, które brzmi zamiast nuty.</summary>
        public string? Clip { get; init; }

        public static ScoreTone CreateClip(string name, double seconds) => new(0, 0, seconds) { Clip = name };
    }

    // W dyktandzie te same dźwięki brzmią wiele razy, a ich składanie w przeglądarce trwa
    private const int MaxRenderedTones = 150;
    private static readonly Dictionary<(Tone, double Volume, bool Sampled), short[]> RenderedTones = new();

    /// <summary>
    /// Odtwarza dźwięki zaczynające się w podanych chwilach, także kilka naraz i z pauzami. Zadanie kończy się po wybrzmieniu
    /// ostatniego, a po przerwaniu przez <paramref name="cancellation"/> dźwięk od razu milknie.
    /// </summary>
    public static async Task PlayScoreAsync(IReadOnlyList<ScoreTone> score, CancellationToken cancellation)
    {
        if (score.Count == 0)
        {
            return;
        }

        var (samples, sampleRate) = await MixScoreAsync(score, cancellation);
        PlayWav(ToWav(samples, sampleRate));
        using var stopping = cancellation.Register(Stop);
        await Task.Delay(TimeSpan.FromSeconds((double)samples.Length / sampleRate), cancellation);
    }

    /// <summary>WAV z tym, co gra <see cref="PlayScoreAsync"/>.</summary>
    internal static async Task<byte[]> RenderScoreAsync(IReadOnlyList<ScoreTone> score, CancellationToken cancellation)
    {
        var (samples, sampleRate) = await MixScoreAsync(score, cancellation);
        return ToWav(samples, sampleRate);
    }

    private static async Task<(short[] Samples, int SampleRate)> MixScoreAsync(IReadOnlyList<ScoreTone> score, CancellationToken cancellation)
    {
        var sorted = score.OrderBy(tone => tone.Start).ToList();

        // Wspólna część bez położenia w czasie, żeby jednakowe dźwięki składać raz
        var sounds = sorted.Select(tone => new Tone(tone.MidiKey, tone.Timbre ?? Timbre, tone.Seconds) { Clip = tone.Clip }).ToList();
        var sampled = CanSample(sounds);
        if (RenderedTones.Count > MaxRenderedTones)
        {
            RenderedTones.Clear();
        }

        var samples = new List<short[]>();
        foreach (var sound in sounds)
        {
            if (sound.Clip is { } clip)
            {
                samples.Add(Prepare(await SoundClips.GetAsync(clip, cancellation), sampled));
                continue;
            }

            var key = (sound, Volume, sampled);
            if (!RenderedTones.TryGetValue(key, out var rendered))
            {
                await Task.Delay(1, cancellation);
                rendered = Render(sound, sampled);
                RenderedTones[key] = rendered;
            }

            samples.Add(rendered);
        }

        // Tone.Advance to odstęp do następnego dźwięku, więc cisza przed pierwszym nie jest odtwarzana
        var tones = sounds
            .Select((sound, index) => sound with
            {
                Advance = index + 1 < sorted.Count ? sorted[index + 1].Start - sorted[index].Start : sound.Seconds,
                Gain = sorted[index].Gain
            })
            .ToList();
        var sampleRate = SampleRateOf(sampled);
        return (Mix(tones, samples, sampleRate), sampleRate);
    }

    private static void Stop()
    {
        if (OperatingSystem.IsBrowser())
        {
            BrowserStopper?.Invoke();
        }
        else if (OperatingSystem.IsWindows())
        {
            PlaySoundWin(IntPtr.Zero, IntPtr.Zero, 0);
        }
    }

    /// <summary>
    /// Melodyjka po odpowiedzi w powtórkach: po dobrej wesoła, po pomyłce spokojna i trochę smutna.
    /// Kolejne odpowiedzi mają różne melodyjki, żeby się nie znudziły.
    /// </summary>
    public static void PlayFeedback(bool isCorrect) => PlayTones(TakeFeedback(isCorrect));

    /// <summary>Taka sama melodyjka jak w <see cref="PlayFeedback"/>, do zagrania razem z tym, co ma zabrzmieć po niej.</summary>
    public static IReadOnlyList<ScoreTone> CreateFeedback(bool isCorrect)
    {
        var start = 0d;
        var score = new List<ScoreTone>();
        foreach (var tone in TakeFeedback(isCorrect))
        {
            score.Add(new ScoreTone(start, tone.MidiKey, tone.Seconds, tone.Gain, tone.Timbre));
            start += tone.Advance ?? tone.Seconds;
        }

        return score;
    }

    private static List<Tone> TakeFeedback(bool isCorrect) => isCorrect
        ? CreateMelody(HappyMelodies[_nextHappy++ % HappyMelodies.Length], HappyChord, step: 0.13, spread: 0.03)
        : CreateMelody(SadMelodies[_nextSad++ % SadMelodies.Length], SadChord, step: 0.22, spread: 0.06);

    // Numery MIDI: wesołe w C-dur wznoszą się, a smutne w a-moll opadają
    private static readonly int[][] HappyMelodies =
    {
        new[] { 72, 76, 79 },
        new[] { 79, 76, 79, 81 },
        new[] { 76, 79, 81, 79 },
        new[] { 67, 72, 74, 76 }
    };

    private static readonly int[][] SadMelodies =
    {
        new[] { 76, 74, 72 },
        new[] { 72, 74, 71 },
        new[] { 77, 76, 72 }
    };

    private static readonly int[] HappyChord = { 72, 76, 79, 84 };
    private static readonly int[] SadChord = { 69, 64, 60, 57 };
    private static int _nextHappy;
    private static int _nextSad;

    /// <param name="step">Odstęp między dźwiękami melodii w sekundach.</param>
    /// <param name="spread">Odstęp między dźwiękami końcowego akordu, rozłożonego jak na harfie.</param>
    private static List<Tone> CreateMelody(int[] melody, int[] chord, double step, double spread)
    {
        // Suma dźwięków akordu mieści się w skali także przy pełnej głośności
        const double gain = 0.3;
        return melody.Select(key => new Tone(key, NoteTimbre.Harp, 0.35, step, gain))
            .Concat(chord.Select(key => new Tone(key, NoteTimbre.Vibraphone, 0.6, spread, gain)))
            .ToList();
    }

    /// <param name="Advance">Po ilu sekundach zaczyna się następny dźwięk; null oznacza, że dopiero po wybrzmieniu tego.</param>
    private readonly record struct Tone(int MidiKey, NoteTimbre Timbre, double Seconds, double? Advance = null, double Gain = 1)
    {
        public string? Clip { get; init; }
    }

    private static void PlayTones(IReadOnlyList<Tone> tones)
    {
        var sampled = CanSample(tones);
        var sampleRate = SampleRateOf(sampled);
        PlayWav(ToWav(Mix(tones, tones.Select(tone => Render(tone, sampled)).ToList(), sampleRate), sampleRate));
    }

    private static void PlayWav(byte[] wav)
    {
        if (OperatingSystem.IsBrowser())
        {
            BrowserPlayer?.Invoke(wav);
        }
        else if (OperatingSystem.IsWindows())
        {
            PlayWindows(wav);
        }
    }

    // Próbki i synteza mają różną częstotliwość próbkowania, więc nie mogą się mieszać w jednym nagraniu
    private static bool CanSample(IReadOnlyList<Tone> tones) =>
        tones.All(tone => tone.Clip is not null || SampledInstruments.CanRender(tone.Timbre));

    // Nagrania w plikach mają pełną głośność, tak samo jak wyrównane próbki instrumentów. Synteza ma dwa razy mniej próbek
    private static short[] Prepare(short[] clip, bool sampled)
    {
        var step = sampled ? 1 : SampledInstruments.SampleRate / SampleRate;
        var samples = new short[clip.Length / step];
        for (var index = 0; index < samples.Length; index++)
        {
            samples[index] = (short)(clip[index * step] * Volume);
        }

        return samples;
    }

    private static int SampleRateOf(bool sampled) => sampled ? SampledInstruments.SampleRate : SampleRate;

    private static short[] Render(Tone tone, bool sampled) =>
        (sampled ? SampledInstruments.Render(tone.Timbre, tone.MidiKey, tone.Seconds, Volume) : null)
        ?? Synthesize(440.0 * Math.Pow(2.0, (tone.MidiKey - 69) / 12.0), ShapeOf(tone.Timbre), tone.Seconds);

    // Układa dźwięki w czasie; nakładające się sumuje, a gdy suma wykracza poza skalę, ścisza całość zamiast ją obcinać
    private static short[] Mix(IReadOnlyList<Tone> tones, IReadOnlyList<short[]> samples, int sampleRate)
    {
        var starts = new int[tones.Count];
        var position = 0;
        var length = 0;
        for (var index = 0; index < tones.Count; index++)
        {
            starts[index] = position;
            length = Math.Max(length, position + samples[index].Length);
            position += tones[index].Advance is { } advance ? (int)(advance * sampleRate) : samples[index].Length;
        }

        var sum = new double[length];
        for (var index = 0; index < tones.Count; index++)
        {
            for (var offset = 0; offset < samples[index].Length; offset++)
            {
                sum[starts[index] + offset] += samples[index][offset] * tones[index].Gain;
            }
        }

        var peak = 0.0;
        foreach (var value in sum)
        {
            peak = Math.Max(peak, Math.Abs(value));
        }

        var scale = peak > short.MaxValue ? short.MaxValue / peak : 1;
        return Array.ConvertAll(sum, value => (short)(value * scale));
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

    private static short[] Synthesize(double frequency, Shape shape, double seconds)
    {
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
