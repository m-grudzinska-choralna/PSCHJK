using System;
using System.Collections.Generic;
using System.Linq;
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

    [JsonIgnore]
    public bool IsValid => this is { Stars: >= 0, Stickers: not null, Cards: not null, Finished: not null } && Cards.Values.All(card => card is not null);

    public static ReviewProgress Load() =>
        StoredJson.Read(ReviewStorage.Key, ReviewJsonContext.Default.ReviewProgress, progress => progress.IsValid) ?? new ReviewProgress();

    /// <summary>Zwraca false, gdy postępów nie da się zapisać.</summary>
    public bool Save() => StoredJson.Write(ReviewStorage.Key, this, ReviewJsonContext.Default.ReviewProgress);

    /// <summary>Ile kart z tego działu uczeń umie na pamięć.</summary>
    public int CountMastered(ReviewKind kind) =>
        Cards.Count(card => card.Value.IsMastered && card.Key.StartsWith(ReviewDeck.GetKeyPrefix(kind), StringComparison.Ordinal));

    /// <summary>Zamienia wszystkie postępy na podane, np. z pliku.</summary>
    public void Replace(ReviewProgress other) => (Stars, Stickers, Cards, Finished) = (other.Stars, other.Stickers, other.Cards, other.Finished);
}

/// <summary>Miejsce zapisu postępów, wyników i ustawień. Ustawia je projekt przeglądarkowy (localStorage), tak jak <see cref="NoteSound.BrowserPlayer"/>.</summary>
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
