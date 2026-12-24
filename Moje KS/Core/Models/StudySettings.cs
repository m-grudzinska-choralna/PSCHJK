using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KsztalcenieSluchu.Models;

/// <summary>Wybrany zakres materiału, własne zakresy i zmiany na listach „Pytaj o”, zapisywane między uruchomieniami.</summary>
public sealed class StudySettings
{
    public const string Key = "moje-ks-zakres";

    // Do grudnia 2026 r. program pamiętał tylko numer klasy z „Dyktand”
    private const string OldClassKey = "moje-ks-dyktanda-klasa";

    /// <summary><see cref="StudyLevel.Code"/> wybranej klasy albo własnego zakresu.</summary>
    public string Selected { get; set; } = string.Empty;

    public List<OwnLevel> Own { get; set; } = new();

    /// <summary>
    /// Pozycje zaznaczone inaczej niż na początku: „+” przed kodem oznacza dodaną, a „-” usuniętą. Kluczem jest zakres i ćwiczenie.
    /// Zapamiętane są tylko zmiany, więc pozycja dodana w nowej wersji programu pojawi się zaznaczona tak, jak przewiduje klasa.
    /// </summary>
    public Dictionary<string, List<string>> Topics { get; set; } = new();

    /// <summary>Dodatkowe opcje ćwiczeń, np. sposób grania: ćwiczenie i kod pozycji.</summary>
    public Dictionary<string, string> Options { get; set; } = new();

    public static StudySettings Load()
    {
        var settings = Read() ?? new StudySettings { Selected = ReviewStorage.Read?.Invoke(OldClassKey) ?? string.Empty };
        settings.Own.RemoveAll(own => own is not { Code: not null, Name: not null, Tonalities: not null, Metres: not null, Intervals: not null, Chords: not null, Rhythms: not null });
        return settings;
    }

    private static StudySettings? Read()
    {
        var text = ReviewStorage.Read?.Invoke(Key);
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        try
        {
            if (JsonSerializer.Deserialize(text, StudyJsonContext.Default.StudySettings)
                is { Selected: not null, Own: not null, Topics: not null, Options: not null } settings)
            {
                return settings;
            }
        }
        catch (JsonException)
        {
            // Poniżej zapis trafia do kopii, żeby następna zmiana go nie nadpisała
        }

        ReviewStorage.Write?.Invoke(Key + "-uszkodzone", text);
        return null;
    }

    /// <summary>Zwraca false, gdy ustawień nie da się zapisać.</summary>
    public bool Save() => ReviewStorage.Write?.Invoke(Key, JsonSerializer.Serialize(this, StudyJsonContext.Default.StudySettings)) ?? false;

    /// <summary>Kod, którego nie ma jeszcze żaden zakres, np. „w3”.</summary>
    public string CreateCode()
    {
        const string prefix = "w";
        var number = 1 + Own.Select(own => own.Code.StartsWith(prefix) && int.TryParse(own.Code[prefix.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var used) ? used : 0)
            .DefaultIfEmpty(0)
            .Max();
        return prefix + number.ToString(CultureInfo.InvariantCulture);
    }
}

// Generator kodu, bo w przeglądarce serializacja przez refleksję jest wyłączona
[JsonSerializable(typeof(StudySettings))]
internal sealed partial class StudyJsonContext : JsonSerializerContext
{
}
