using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Tests;

/// <summary>Pliki na czas jednego testu, zamiast folderu pobranych i okna wyboru pliku.</summary>
internal sealed class Files : IDisposable
{
    private readonly Func<string, string, bool>? _save = FileExchange.Save;
    private readonly Func<string, Task<string?>>? _open = FileExchange.Open;

    public Files()
    {
        FileExchange.Save = (name, text) =>
        {
            if (CanSave)
            {
                Saved.Add((name, text));
            }

            return CanSave;
        };
        FileExchange.Open = _ => CanOpen ? Task.FromResult(Chosen) : Task.FromException<string?>(new InvalidOperationException("Plik jest za duży"));
    }

    public List<(string Name, string Text)> Saved { get; } = new();
    public bool CanSave { get; set; } = true;
    public bool CanOpen { get; set; } = true;

    /// <summary>Treść pliku, który wybierze uczeń; null, gdy zamknie okno wyboru.</summary>
    public string? Chosen { get; set; }

    public void Dispose() => (FileExchange.Save, FileExchange.Open) = (_save, _open);
}
