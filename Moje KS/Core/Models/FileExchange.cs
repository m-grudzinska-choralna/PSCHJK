using System;
using System.Threading.Tasks;

namespace KsztalcenieSluchu.Models;

/// <summary>Pliki użytkownika. Ustawia je projekt przeglądarkowy, tak jak <see cref="ReviewStorage"/>.</summary>
public static class FileExchange
{
    /// <summary>Nazwa i treść pliku (.json albo .html), który trafia do folderu pobranych; wynik mówi, czy się udało.</summary>
    public static Func<string, string, bool>? Save { get; set; }

    /// <summary>Prosi o wybranie pliku tekstowego z podanymi rozszerzeniami, np. „.json”. Null, gdy żadnego nie wybrano.</summary>
    public static Func<string, Task<string?>>? Open { get; set; }

    /// <summary>To samo dla pliku, który nie musi być tekstem: jego nazwa i zawartość.</summary>
    public static Func<string, Task<(string Name, byte[] Data)?>>? OpenBytes { get; set; }
}
