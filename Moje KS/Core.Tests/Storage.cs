using System;
using System.Collections.Generic;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Tests;

/// <summary>Pamięć przeglądarki na czas jednego testu. Prawdziwej testy nie ruszają.</summary>
internal sealed class Storage : IDisposable
{
    private readonly Func<string, string?>? _read = ReviewStorage.Read;
    private readonly Func<string, string, bool>? _write = ReviewStorage.Write;

    public Storage()
    {
        ReviewStorage.Read = Saved.GetValueOrDefault;
        ReviewStorage.Write = (key, text) =>
        {
            if (CanWrite)
            {
                Saved[key] = text;
            }

            return CanWrite;
        };
    }

    public Dictionary<string, string> Saved { get; } = new();

    /// <summary>False jak w przeglądarce, która nie pozwala zapisywać.</summary>
    public bool CanWrite { get; set; } = true;

    public void Dispose() => (ReviewStorage.Read, ReviewStorage.Write) = (_read, _write);
}
