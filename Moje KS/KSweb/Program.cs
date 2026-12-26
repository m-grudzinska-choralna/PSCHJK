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
    // Cloudflare przyjmuje pliki do 25 MiB, więc bank jest podzielony na części. Kolejność ma znaczenie.
    // Cały plik leży w folderze soundfont obok projektów.
    private static readonly string[] SoundFontParts =
    {
        "soundfont/GeneralUser-GS.sf2.part1",
        "soundfont/GeneralUser-GS.sf2.part2"
    };

    private static async Task Main(string[] args)
    {
        NoteSound.BrowserPlayer = KSweb.BrowserSound.PlayWav;
        NoteSound.BrowserStopper = KSweb.BrowserSound.Stop;
        TapRecorder.Preparer = KSweb.BrowserTaps.Prepare;
        TapRecorder.Player = KSweb.BrowserTaps.Record;
        TapRecorder.Stopper = KSweb.BrowserTaps.Stop;
        VoiceRecorder.Checker = KSweb.BrowserMicrophone.IsAvailable;
        VoiceRecorder.Preparer = KSweb.BrowserMicrophone.Prepare;
        VoiceRecorder.Player = KSweb.BrowserMicrophone.Record;
        VoiceRecorder.Stopper = KSweb.BrowserMicrophone.Stop;
        ReviewStorage.Read = KSweb.BrowserStorage.Read;
        ReviewStorage.Write = KSweb.BrowserStorage.Write;
        WorksheetLink.PageAddress = args[0];
        FileExchange.Save = KSweb.BrowserFiles.Save;
        FileExchange.Open = KSweb.BrowserFiles.Open;
        FileExchange.OpenBytes = KSweb.BrowserFiles.OpenBytesAsync;
        SoundClips.Fetch = name => FetchClipAsync(new Uri(args[0]), name);

        await BuildAvaloniaApp()
            .WithInterFont()
            .StartBrowserAppAsync("out");

        // args[0] to adres strony (main.js). Bank jest duży, więc wczytujemy go już po starcie.
        await LoadSoundFontAsync(new Uri(args[0]));
    }

    private static async Task<byte[]> FetchClipAsync(Uri baseAddress, string name)
    {
        using var client = new HttpClient();
        return await client.GetByteArrayAsync(new Uri(baseAddress, $"nagrania/{name}.wav"));
    }

    private static async Task LoadSoundFontAsync(Uri baseAddress)
    {
        var current = string.Empty;
        try
        {
            using var client = new HttpClient();
            using var soundFont = new MemoryStream();
            foreach (var part in SoundFontParts)
            {
                current = part;
                soundFont.Write(await client.GetByteArrayAsync(new Uri(baseAddress, part)));
            }

            current = "połączone części";
            soundFont.Position = 0;
            SampledInstruments.Load(soundFont);
            Console.WriteLine("Wczytano bank brzmień.");
        }
        catch (Exception error)
        {
            // Bez banku aplikacja działa dalej na dźwięku syntetycznym
            Console.Error.WriteLine($"Nie udało się wczytać banku brzmień ({current}): {error.Message}");
            SampledInstruments.ReportFailure();
        }
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>();
}
