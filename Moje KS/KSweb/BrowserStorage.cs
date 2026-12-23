using System.Runtime.InteropServices.JavaScript;

namespace KSweb;

/// <summary>Wywołanie funkcji JavaScript z wwwroot/ks-storage.js, które zapisują postępy w przeglądarce.</summary>
internal static partial class BrowserStorage
{
    [JSImport("globalThis.KsStorage.read")]
    internal static partial string? Read(string key);

    [JSImport("globalThis.KsStorage.write")]
    internal static partial bool Write(string key, string text);
}
