using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;

[assembly: SupportedOSPlatform("browser")]

namespace KSweb;

/// <summary>Wywołanie funkcji JavaScript z wwwroot/ks-sound.js, która odtwarza WAV w przeglądarce.</summary>
internal static partial class BrowserSound
{
    [JSImport("globalThis.KsSound.playWav")]
    internal static partial void PlayWav(byte[] wav);
}
