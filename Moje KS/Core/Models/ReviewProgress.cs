using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KsztalcenieSluchu.Models;

/// <summary>Stan nauki jednej karty.</summary>
public sealed class ReviewCardState
{
    /// <summary>Liczba osiągniętych poziomów; od niej zależy odstęp do następnej powtórki.</summary>
    public int Stage { get; set; }

    /// <summary>Karta nowa albo zapomniana: wraca jeszcze tego samego dnia.</summary>
    public bool IsLearning { get; set; } = true;

    /// <summary>Poprawne odpowiedzi z rzędu w trakcie nauki.</summary>
    public int Steps { get; set; }

    public DateOnly Due { get; set; }

    public bool IsMastered { get; set; }
}

/// <summary>Postępy ucznia zapisywane między uruchomieniami.</summary>
public sealed class ReviewProgress
{
    public int Stars { get; set; }

    /// <summary>Zdobyte naklejki: kod i liczba sztuk.</summary>
    public Dictionary<string, int> Stickers { get; set; } = new();

    public Dictionary<string, ReviewCardState> Cards { get; set; } = new();

    /// <summary>Dzień, w którym ostatnio przyznano naklejkę za skończenie powtórek w danym ćwiczeniu.</summary>
    public Dictionary<string, DateOnly> Finished { get; set; } = new();

    public static ReviewProgress Load()
    {
        var text = ReviewStorage.Read?.Invoke(ReviewStorage.Key);
        if (string.IsNullOrEmpty(text))
        {
            return new ReviewProgress();
        }

        try
        {
            var progress = JsonSerializer.Deserialize(text, ReviewJsonContext.Default.ReviewProgress);
            if (progress is { Stickers: not null, Cards: not null, Finished: not null })
            {
                return progress;
            }
        }
        catch (JsonException)
        {
            // Poniżej zapis trafia do kopii, żeby następna odpowiedź go nie nadpisała
        }

        ReviewStorage.Write?.Invoke(ReviewStorage.Key + "-uszkodzone", text);
        return new ReviewProgress();
    }

    /// <summary>Zwraca false, gdy postępów nie da się zapisać.</summary>
    public bool Save() =>
        ReviewStorage.Write?.Invoke(ReviewStorage.Key, JsonSerializer.Serialize(this, ReviewJsonContext.Default.ReviewProgress)) ?? false;
}

/// <summary>Miejsce zapisu postępów. Ustawia je projekt przeglądarkowy (localStorage), tak jak <see cref="NoteSound.BrowserPlayer"/>.</summary>
public static class ReviewStorage
{
    public const string Key = "moje-ks-powtorki";

    public static Func<string, string?>? Read { get; set; }

    /// <summary>Klucz i treść; wynik mówi, czy zapis się udał.</summary>
    public static Func<string, string, bool>? Write { get; set; }
}

// Generator kodu, bo w przeglądarce serializacja przez refleksję jest wyłączona
[JsonSerializable(typeof(ReviewProgress))]
internal sealed partial class ReviewJsonContext : JsonSerializerContext
{
}
