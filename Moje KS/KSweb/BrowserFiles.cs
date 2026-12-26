using System;
using System.Runtime.InteropServices.JavaScript;
using System.Threading.Tasks;

namespace KSweb;

/// <summary>Wywołania funkcji JavaScript z wwwroot/ks-files.js, które zapisują i otwierają pliki użytkownika.</summary>
internal static partial class BrowserFiles
{
    [JSImport("globalThis.KsFiles.save")]
    internal static partial bool Save(string name, string text);

    [JSImport("globalThis.KsFiles.open")]
    internal static partial Task<string?> Open(string extensions);

    [JSImport("globalThis.KsFiles.openBytes")]
    private static partial Task<string?> OpenBytes(string extensions);

    // JavaScript nie umie oddać tablicy bajtów z zadania, więc plik przychodzi jako tekst: nazwa, a w drugim wierszu zawartość w Base64
    internal static async Task<(string Name, byte[] Data)?> OpenBytesAsync(string extensions)
    {
        if (await OpenBytes(extensions) is not { } file)
        {
            return null;
        }

        var end = file.LastIndexOf('\n');
        return (file[..end], Convert.FromBase64String(file[(end + 1)..]));
    }
}
