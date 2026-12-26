using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KsztalcenieSluchu.Models;

public enum WorksheetLinkState
{
    /// <summary>To zwykły adres programu.</summary>
    None,

    Ready,

    /// <summary>Program losuje już inaczej niż wtedy, gdy powstał link.</summary>
    Outdated,

    /// <summary>Link jest ucięty albo zmieniony.</summary>
    Damaged
}

/// <summary>
/// Link z zestawem dla jednego ucznia albo dla całej klasy (uczeń nr 0), a wtedy uczeń sam wybiera swój numer. Cały zestaw jest w adresie po znaku #. Tej części przeglądarka nie wysyła na serwer, a serwer
/// niczego nie musi pamiętać.
/// </summary>
public static class WorksheetLink
{
    private const string Marker = "#zestaw=";

    /// <summary>Po tej literze widać, że link jest cały. Bez niej komunikatory gubiłyby też kreskę z końca adresu.</summary>
    private const char End = 'K';

    /// <summary>Największy zestaw ma kilka kilobajtów. Dłuższych danych nie warto rozpakowywać.</summary>
    private const int MaxLength = 32 * 1024;

    /// <summary>Adres otwartej strony; ustawia go projekt przeglądarkowy.</summary>
    public static string? PageAddress { get; set; }

    /// <summary>Linki z tego komputera nie otworzą się na innym.</summary>
    public static bool IsLocal => !Uri.TryCreate(PageAddress, UriKind.Absolute, out var address) || address.IsLoopback || address.IsFile;

    public static string Create(Worksheet sheet, int pupil) => CreateAddress(Marker, Serialize(sheet, pupil, sheet.Pupils));

    /// <summary>Adres programu z danymi po znaku #.</summary>
    internal static string CreateAddress(string marker, byte[] data)
    {
        var address = PageAddress ?? string.Empty;
        address = address.Split('#', '?')[0];
        using var packed = new MemoryStream();
        using (var deflate = new DeflateStream(packed, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            deflate.Write(data);
        }

        return address + marker + Convert.ToBase64String(packed.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_') + End;
    }

    public static (WorksheetLinkState State, Worksheet? Sheet, int Pupil) Read(string? address)
    {
        if (FindContent(address, Marker) is not { } text)
        {
            return (WorksheetLinkState.None, null, 0);
        }

        if (Parse(text) is not { } data)
        {
            return (WorksheetLinkState.Damaged, null, 0);
        }

        // Nowsza wersja mogła zmienić także resztę zapisu, więc najpierw ona
        if (data.V != Worksheet.CurrentVersion)
        {
            return (WorksheetLinkState.Outdated, null, 0);
        }

        var sheet = new Worksheet
        {
            Version = data.V,
            Number = data.N,
            Class = data.C,
            Own = data.O,
            IsLimited = data.L,
            Pupils = data.U,
            Tasks = data.T?.Select(task => new WorksheetTask { Kind = task?.K ?? string.Empty, Count = task?.N ?? 0, Setting = task?.S, Topics = task?.T }).ToList() ?? new()
        };
        return sheet.IsValid && data.U is >= 1 and <= Worksheet.MaxPupils && data.P >= 0 && data.P <= data.U
            ? (WorksheetLinkState.Ready, sheet, data.P)
            : (WorksheetLinkState.Damaged, null, 0);
    }

    /// <summary>To, co jest w adresie po znaczniku; null, gdy go tam nie ma.</summary>
    internal static string? FindContent(string? address, string marker) =>
        address?.IndexOf(marker, StringComparison.Ordinal) is { } start and >= 0 ? address[(start + marker.Length)..].Trim() : null;

    /// <summary>Liczba zależna od całej treści zestawu. Kod z wynikiem pasuje tylko do zestawu, z którego jest.</summary>
    internal static uint GetFingerprint(Worksheet sheet) => Hash(Serialize(sheet, pupil: 0, pupils: 0));

    // FNV-1a: zawsze taka sama, w przeciwieństwie do GetHashCode
    internal static uint Hash(ReadOnlySpan<byte> data)
    {
        var hash = 2166136261;
        foreach (var item in data)
        {
            hash = unchecked((hash ^ item) * 16777619);
        }

        return hash;
    }

    private static byte[] Serialize(Worksheet sheet, int pupil, int pupils) => JsonSerializer.SerializeToUtf8Bytes(new LinkData
    {
        V = sheet.Version,
        N = sheet.Number,
        C = sheet.Class,
        O = sheet.Own is null ? null : HideName(sheet.Own),
        L = sheet.IsLimited,
        P = pupil,
        U = pupils,
        T = sheet.Tasks.Select(task => new LinkTask { K = task.Kind, N = task.Count, S = task.Setting, T = task.Topics }).ToList()
    }, WorksheetJsonContext.Default.LinkData);

    // Nauczyciel mógł wpisać w nazwie zakresu imię ucznia
    private static OwnLevel HideName(OwnLevel own) => StudyLevel.Create(own).ToOwn("zestaw", "Zakres z zestawu");

    private static LinkData? Parse(string text)
    {
        try
        {
            return Unpack(text) is { } data ? JsonSerializer.Deserialize(data, WorksheetJsonContext.Default.LinkData) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Dane z adresu; null, gdy są ucięte, uszkodzone albo za długie.</summary>
    internal static byte[]? Unpack(string text)
    {
        if (text.Length < 2 || text[^1] != End)
        {
            return null;
        }

        try
        {
            var code = text[..^1].Replace('-', '+').Replace('_', '/');
            using var packed = new MemoryStream(Convert.FromBase64String(code.PadRight((code.Length + 3) / 4 * 4, '=')));
            using var deflate = new DeflateStream(packed, CompressionMode.Decompress);
            var data = new byte[MaxLength];
            var length = deflate.ReadAtLeast(data, MaxLength, throwOnEndOfStream: false);
            return length == MaxLength ? null : data[..length];
        }
        catch (Exception error) when (error is FormatException or InvalidDataException)
        {
            return null;
        }
    }
}

/// <summary>Zestaw w linku. Nazwy mają po jednej literze, żeby link był krótki.</summary>
internal sealed class LinkData
{
    /// <summary>Wersja losowania.</summary>
    public int V { get; set; }

    /// <summary>Numer losowania.</summary>
    public int N { get; set; }

    /// <summary>Klasa.</summary>
    public int C { get; set; }

    /// <summary>Własny zakres.</summary>
    public OwnLevel? O { get; set; }

    /// <summary>Ćwiczenia.</summary>
    public List<LinkTask>? T { get; set; }

    /// <summary>Ograniczone słuchanie.</summary>
    public bool L { get; set; }

    /// <summary>Numer ucznia; zero w linku dla całej klasy.</summary>
    public int P { get; set; }

    /// <summary>Liczba uczniów.</summary>
    public int U { get; set; }
}

internal sealed class LinkTask
{
    /// <summary>Ćwiczenie.</summary>
    public string? K { get; set; }

    /// <summary>Liczba przykładów.</summary>
    public int N { get; set; }

    /// <summary>Dodatkowa opcja.</summary>
    public string? S { get; set; }

    /// <summary>Pozycje „Pytaj o”.</summary>
    public List<string>? T { get; set; }
}

// Generator kodu, bo w przeglądarce serializacja przez refleksję jest wyłączona
[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(LinkData))]
[JsonSerializable(typeof(WorksheetBook))]
internal sealed partial class WorksheetJsonContext : JsonSerializerContext
{
}
