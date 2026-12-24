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
}
