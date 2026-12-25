using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Browser;
using Avalonia.Controls.ApplicationLifetimes;
using KsztalcenieSluchu.Tests.Runner;

[assembly: SupportedOSPlatform("browser")]

/// <summary>Program z zasobami i stylami Moje KS, który zamiast ćwiczeń pokazuje wyniki testów.</summary>
internal sealed class TestApp : KsztalcenieSluchu.App
{
    public static ResultsView Results { get; } = new();

    public override void OnFrameworkInitializationCompleted() => ((ISingleViewApplicationLifetime)ApplicationLifetime!).MainView = Results;
}

internal static class Program
{
    // args[0] to adres strony (main.js). Po znaku zapytania można podać fragment nazwy testów, np. ?ScaleExercise,
    // a na końcu część zestawu, np. #2/6, żeby sprawdzać go w sześciu przeglądarkach naraz
    private static async Task Main(string[] args)
    {
        await AppBuilder.Configure<TestApp>().WithInterFont().StartBrowserAppAsync("out");
        try
        {
            await RunAllAsync(new Uri(args[0]));
        }
        catch (Exception error)
        {
            TestApp.Results.ShowStatus($"Nie udało się uruchomić testów: {error.Message}");
            Console.Error.WriteLine(error);
        }
    }

    private static async Task RunAllAsync(Uri address)
    {
        await LoadRecordingsAsync(address);
        var tests = TestRunner.Find(Uri.UnescapeDataString(address.Query.TrimStart('?')), address.Fragment.TrimStart('#'));
        Console.WriteLine($"START. Testów: {tests.Count}");
        var time = Stopwatch.StartNew();
        var failed = 0;
        for (var index = 0; index < tests.Count; index++)
        {
            TestApp.Results.ShowProgress(index, tests.Count);

            // Strona ma czas narysować postęp
            await Task.Delay(1);
            var error = await RunAsync(tests[index]);
            TestApp.Results.Add(tests[index], error);
            failed += error is null ? 0 : 1;
        }

        TestApp.Results.ShowEnd(tests.Count, failed, time.Elapsed);
        Console.WriteLine($"KONIEC. Testów: {tests.Count}, źle: {failed}, czas: {time.Elapsed.TotalSeconds:F0} s");
    }

    private static async Task<Exception?> RunAsync(TestCase test)
    {
        var time = Stopwatch.StartNew();
        try
        {
            await test.Run();
            Console.WriteLine($"dobrze {time.ElapsedMilliseconds} ms {test.Group}.{test.Name}");
            return null;
        }
        catch (Exception error)
        {
            Console.WriteLine($"ŹLE {time.ElapsedMilliseconds} ms {test.Group}.{test.Name}\n{error}");
            return error;
        }
    }

    private static async Task LoadRecordingsAsync(Uri address)
    {
        using var client = new HttpClient();
        using var bank = new MemoryStream();
        foreach (var part in new[] { "part1", "part2" })
        {
            bank.Write(await client.GetByteArrayAsync(new Uri(address, $"soundfont/GeneralUser-GS.sf2.{part}")));
        }

        KsztalcenieSluchu.Tests.Recordings.Bank = bank.ToArray();
        KsztalcenieSluchu.Tests.Recordings.Download = name => DownloadAsync(address, name);
        KsztalcenieSluchu.Models.SoundClips.Fetch = name => DownloadAsync(address, $"nagrania/{name}.wav");
    }

    private static async Task<byte[]> DownloadAsync(Uri address, string name)
    {
        using var client = new HttpClient();
        return await client.GetByteArrayAsync(new Uri(address, name));
    }
}
