using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

[assembly: SupportedOSPlatform("browser")]

namespace KSweb;

/// <summary>Wywołania funkcji JavaScript z wwwroot/ks-sound.js, które odtwarzają WAV w przeglądarce.</summary>
internal static partial class BrowserSound
{
    [JSImport("globalThis.KsSound.playWav")]
    internal static partial void PlayWav(byte[] wav);

    [JSImport("globalThis.KsSound.stop")]
    internal static partial void Stop();
}
