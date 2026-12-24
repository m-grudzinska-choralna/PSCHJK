using System;
using System.IO;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Tests;

/// <summary>Ten sam bank brzmień, którego używa program. Jest wspólny dla wszystkich testów, więc każdy sam ustawia stan, którego potrzebuje.</summary>
internal static class Recordings
{
    /// <summary>Pobrany przed pierwszym testem.</summary>
    public static byte[] Bank { get; set; } = Array.Empty<byte>();

    public static void Load()
    {
        if (!SampledInstruments.IsLoaded)
        {
            SampledInstruments.Load(new MemoryStream(Bank));
        }
    }
}
