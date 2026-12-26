using System.Runtime.InteropServices.JavaScript;
using System.Threading.Tasks;

namespace KSweb;

/// <summary>Wywołania funkcji JavaScript z wwwroot/ks-tap.js, które grają puls i mierzą, kiedy uczeń uderza.</summary>
internal static partial class BrowserTaps
{
    [JSImport("globalThis.KsTap.prepare")]
    internal static partial void Prepare();

    [JSImport("globalThis.KsTap.record")]
    internal static partial Task<string?> Record(byte[] wav, double seconds);

    [JSImport("globalThis.KsTap.stop")]
    internal static partial void Stop();
}
