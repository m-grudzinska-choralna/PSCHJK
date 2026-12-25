using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Krótkie nagrania śpiewaków, zespołów i instrumentów. Każde jest osobnym plikiem i wczytuje się dopiero wtedy, gdy ma zabrzmieć,
/// więc program nie uruchamia się przez nie wolniej.
/// </summary>
public static class SoundClips
{
    // Tyle ostatnich nagrań zostaje w pamięci: uczeń może chcieć posłuchać jeszcze raz
    private const int MaxLoaded = 4;

    private static readonly List<(string Name, short[] Samples)> Loaded = new();

    /// <summary>Pobiera plik o podanej nazwie, bez rozszerzenia. Ustawiane przez projekt, który uruchamia program.</summary>
    public static Func<string, Task<byte[]>>? Fetch { get; set; }

    /// <summary>Próbki z częstotliwością <see cref="SampledInstruments.SampleRate"/>.</summary>
    /// <exception cref="SoundClipException">Nagrania nie udało się pobrać.</exception>
    internal static async Task<short[]> GetAsync(string name, CancellationToken cancellation)
    {
        var index = Loaded.FindIndex(clip => clip.Name == name);
        if (index >= 0)
        {
            return Loaded[index].Samples;
        }

        short[] samples;
        try
        {
            samples = Decode(await (Fetch ?? throw new InvalidOperationException("Brak źródła nagrań."))(name));
        }
        catch (Exception error)
        {
            throw new SoundClipException($"Nie udało się wczytać nagrania {name}.", error);
        }

        Loaded.Add((name, samples));
        if (Loaded.Count > MaxLoaded)
        {
            Loaded.RemoveAt(0);
        }

        cancellation.ThrowIfCancellationRequested();
        return samples;
    }

    /// <summary>Zapomina wczytane nagrania. Potrzebne tylko w testach.</summary>
    internal static void Clear() => Loaded.Clear();

    // ---- Plik WAV: jeden kanał, IMA ADPCM, cztery bity na próbkę ----

    private const int AdpcmFormat = 0x11;

    private static readonly int[] IndexChanges = { -1, -1, -1, -1, 2, 4, 6, 8 };

    private static readonly int[] Steps =
    {
        7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209,
        230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749,
        3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623,
        27086, 29794, 32767
    };

    internal static short[] Decode(byte[] file)
    {
        var (rate, blockSize, data) = Read(file);
        var samples = new List<short>(2 * data.Length);
        for (var start = 0; start + 4 <= data.Length; start += blockSize)
        {
            // Blok zaczyna się od całej próbki i numeru kroku, a dalej są same różnice, po dwie w bajcie
            int value = BitConverter.ToInt16(data.Span[start..]);
            var index = Math.Clamp((int)data.Span[start + 2], 0, Steps.Length - 1);
            samples.Add((short)value);
            foreach (var pair in data.Span[(start + 4)..Math.Min(start + blockSize, data.Length)])
            {
                Add(pair & 15);
                Add(pair >> 4);
            }

            void Add(int code)
            {
                var step = Steps[index];
                var change = (step >> 3) + ((code & 1) != 0 ? step >> 2 : 0) + ((code & 2) != 0 ? step >> 1 : 0) + ((code & 4) != 0 ? step : 0);
                value = Math.Clamp((code & 8) != 0 ? value - change : value + change, short.MinValue, short.MaxValue);
                index = Math.Clamp(index + IndexChanges[code & 7], 0, Steps.Length - 1);
                samples.Add((short)value);
            }
        }

        return Resample(samples, SampledInstruments.SampleRate / rate);
    }

    private static (int Rate, int BlockSize, ReadOnlyMemory<byte> Data) Read(byte[] file)
    {
        var (rate, blockSize, format) = (0, 0, 0);
        for (var position = 12; position + 8 <= file.Length;)
        {
            var name = System.Text.Encoding.ASCII.GetString(file, position, 4);
            var length = BitConverter.ToInt32(file, position + 4);
            position += 8;
            if (length < 0 || length > file.Length - position && name != "data")
            {
                break;
            }

            switch (name)
            {
                case "fmt ":
                    (format, rate, blockSize) = (BitConverter.ToInt16(file, position), BitConverter.ToInt32(file, position + 4), BitConverter.ToInt16(file, position + 12));
                    break;
                case "data" when format == AdpcmFormat:
                    return (rate, blockSize, file.AsMemory(position, Math.Min(length, file.Length - position)));
            }

            position += length + length % 2;
        }

        throw new FormatException("To nie jest nagranie WAV w formacie IMA ADPCM.");
    }

    // Stare nagrania nie mają wysokich dźwięków, więc mogą mieć mniej próbek; brakujące leżą między sąsiednimi
    private static short[] Resample(IReadOnlyList<short> samples, int factor)
    {
        if (factor <= 1)
        {
            return samples is List<short> list ? list.ToArray() : Array.Empty<short>();
        }

        var result = new short[samples.Count * factor];
        for (var index = 0; index < result.Length; index++)
        {
            var (whole, part) = (index / factor, index % factor);
            var next = samples[Math.Min(whole + 1, samples.Count - 1)];
            result[index] = (short)(samples[whole] + (next - samples[whole]) * part / factor);
        }

        return result;
    }
}

/// <summary>Nagranie jest niedostępne, np. z powodu przerwy w internecie.</summary>
public sealed class SoundClipException : Exception
{
    public SoundClipException(string message, Exception inner) : base(message, inner)
    {
    }
}
