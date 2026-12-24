using System;
using System.IO;
using System.Net.Http;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Browser;
using KsztalcenieSluchu;
using KsztalcenieSluchu.Models;

[assembly: SupportedOSPlatform("browser")]

internal sealed partial class Program
{
    private static async Task Main(string[] args)
    {
        NoteSound.BrowserPlayer = KSweb.BrowserSound.PlayWav;
        NoteSound.BrowserStopper = KSweb.BrowserSound.Stop;
        ReviewStorage.Read = KSweb.BrowserStorage.Read;
        ReviewStorage.Write = KSweb.BrowserStorage.Write;

        await BuildAvaloniaApp()
            .WithInterFont()
            .StartBrowserAppAsync("out");

        // args[0] to adres strony (main.js). Bank jest duży, więc wczytujemy go już po starcie.
        await LoadSoundFontAsync(new Uri(new Uri(args[0]), "soundfont/GeneralUser-GS.sf2"));
    }

    private static async Task LoadSoundFontAsync(Uri address)
    {
        try
        {
            using var client = new HttpClient();
            byte[] bytes = await client.GetByteArrayAsync(address);
            SampledInstruments.Load(new MemoryStream(bytes));
            Console.WriteLine("Wczytano bank brzmień.");
        }
        catch (Exception error)
        {
            // Bez banku aplikacja działa dalej na dźwięku syntetycznym
            Console.WriteLine($"Nie udało się wczytać banku brzmień: {error.Message}");
        }
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>();
}
