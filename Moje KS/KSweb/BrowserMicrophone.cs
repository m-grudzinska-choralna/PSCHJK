using System.Runtime.InteropServices.JavaScript;
using System.Threading.Tasks;

namespace KSweb;

/// <summary>Wywołania funkcji JavaScript z wwwroot/ks-mic.js, które grają puls i mierzą, jak wysoko uczeń śpiewa.</summary>
internal static partial class BrowserMicrophone
{
    [JSImport("globalThis.KsMic.isAvailable")]
    internal static partial bool IsAvailable();

    [JSImport("globalThis.KsMic.prepare")]
    internal static partial void Prepare();

    [JSImport("globalThis.KsMic.record")]
    internal static partial Task<string?> Record(byte[] wav, double seconds);

    [JSImport("globalThis.KsMic.stop")]
    internal static partial void Stop();
}
