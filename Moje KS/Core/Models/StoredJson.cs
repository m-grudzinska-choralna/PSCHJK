using System;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace KsztalcenieSluchu.Models;

/// <summary>Dane programu zapisywane w przeglądarce jako JSON.</summary>
internal static class StoredJson
{
    /// <summary>
    /// Null, gdy nic jeszcze nie ma albo zapis jest uszkodzony. Uszkodzony trafia do kopii, żeby następna zmiana go nie nadpisała.
    /// </summary>
    public static T? Read<T>(string key, JsonTypeInfo<T> type, Func<T, bool> isValid) where T : class
    {
        var text = ReviewStorage.Read?.Invoke(key);
        if (string.IsNullOrEmpty(text))
        {
            return null;
        }

        var value = Parse(text, type, isValid);
        if (value is null)
        {
            ReviewStorage.Write?.Invoke(key + "-uszkodzone", text);
        }

        return value;
    }

    /// <summary>Null, gdy to nie są poprawne dane.</summary>
    public static T? Parse<T>(string text, JsonTypeInfo<T> type, Func<T, bool> isValid) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize(text, type) is { } value && isValid(value) ? value : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>Zwraca false, gdy nie da się zapisać.</summary>
    public static bool Write<T>(string key, T value, JsonTypeInfo<T> type) =>
        ReviewStorage.Write?.Invoke(key, JsonSerializer.Serialize(value, type)) ?? false;
}
