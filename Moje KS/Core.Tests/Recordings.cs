using System;
using System.IO;
using System.Threading.Tasks;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Tests;

/// <summary>Ten sam bank brzmień, którego używa program. Jest wspólny dla wszystkich testów, więc każdy sam ustawia stan, którego potrzebuje.</summary>
internal static class Recordings
{
    /// <summary>Pobrany przed pierwszym testem.</summary>
    public static byte[] Bank { get; set; } = Array.Empty<byte>();

    /// <summary>Pobiera plik ze strony programu, np. „nagrania/alt-1.wav”.</summary>
    public static Func<string, Task<byte[]>> Download { get; set; } = _ => throw new InvalidOperationException();

    public static void Load()
    {
        if (!SampledInstruments.IsLoaded)
        {
            SampledInstruments.Load(new MemoryStream(Bank));
        }
    }
}
