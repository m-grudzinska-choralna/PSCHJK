using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KsztalcenieSluchu.Models;

/// <summary>Dyktando w przeglądarce i w linku. Nazwy mają po jednej literze, żeby link był krótki.</summary>
internal sealed class OwnDictationData
{
    /// <summary>Tytuł.</summary>
    public string? T { get; set; }

    /// <summary>Tonacja.</summary>
    public string? K { get; set; }

    /// <summary>Metrum.</summary>
    public string? M { get; set; }

    /// <summary>Klucz basowy.</summary>
    public bool B { get; set; }

    /// <summary>Sam rytm.</summary>
    public bool R { get; set; }

    /// <summary>Długość przedtaktu.</summary>
    public int U { get; set; }

    /// <summary>Tempo.</summary>
    public double? S { get; set; }

    /// <summary>Nuty.</summary>
    public string? N { get; set; }

    /// <summary>Ćwiczenie z linku.</summary>
    public string? E { get; set; }

    /// <summary>W ćwiczeniu z linku sam rytm.</summary>
    public bool O { get; set; }

    public static OwnDictationData Create(OwnDictation dictation) => new()
    {
        T = dictation.Title,
        K = dictation.Tonality.Name,
        M = dictation.Metre.ToString(),
        B = dictation.Bass,
        R = dictation.IsRhythmOnly,
        U = dictation.Upbeat,
        S = dictation.Tempo,
        N = dictation.CreateCode()
    };

    /// <summary>Null, gdy zapis jest uszkodzony.</summary>
    public OwnDictation? Read()
    {
        if (string.IsNullOrWhiteSpace(T) || T.Length > OwnDictation.MaxTitle + 1
            || Tonality.All.FirstOrDefault(item => item.Name == K) is not { } tonality
            || Metre.All.FirstOrDefault(item => item.IsWritten && item.ToString() == M) is not { } metre
            || OwnDictation.ParseCode(N, B) is not { } bars)
        {
            return null;
        }

        var dictation = new OwnDictation(T, tonality, metre, B, bars)
        {
            IsRhythmOnly = R,
            Upbeat = U,
            Tempo = S is >= OwnDictation.SlowestTempo and <= OwnDictation.FastestTempo ? S : null
        };
        return dictation.IsValid ? dictation : null;
    }
}

/// <summary>Dyktanda wczytane na tym urządzeniu: z plików nauczyciela albo z jego linków.</summary>
public sealed class OwnDictationBook
{
    public const string Key = "moje-ks-dyktanda";
    public const int MaxCount = 60;

    private readonly List<OwnDictation> _items;

    private OwnDictationBook(List<OwnDictation> items) => _items = items;

    /// <summary>Od najnowszego.</summary>
    public IReadOnlyList<OwnDictation> Items => _items;

    public event Action? Changed;

    public static OwnDictationBook Load() => new(
        (StoredJson.Read(Key, OwnDictationJsonContext.Default.ListOwnDictationData, items => items.All(item => item is not null)) ?? new())
            .Select(item => item.Read()).OfType<OwnDictation>().Take(MaxCount).ToList());

    /// <summary>To samo dyktando, wczytane drugi raz, zastępuje poprzednie.</summary>
    /// <returns>False, gdy przeglądarka nie pozwala zapisywać. Dyktando działa wtedy do zamknięcia programu.</returns>
    public bool Add(OwnDictation dictation)
    {
        _items.RemoveAll(item => item.IsSameAs(dictation));
        _items.Insert(0, dictation);
        _items.RemoveRange(Math.Min(_items.Count, MaxCount), Math.Max(0, _items.Count - MaxCount));
        return Save();
    }

    public bool Replace(OwnDictation old, OwnDictation dictation)
    {
        _items[_items.IndexOf(old)] = dictation;
        return Save();
    }

    public bool Remove(OwnDictation dictation)
    {
        _items.Remove(dictation);
        return Save();
    }

    private bool Save()
    {
        var isSaved = StoredJson.Write(Key, _items.Select(OwnDictationData.Create).ToList(), OwnDictationJsonContext.Default.ListOwnDictationData);
        Changed?.Invoke();
        return isSaved;
    }
}

/// <summary>
/// Link do ćwiczenia z dyktandem nauczyciela. Cała melodia jest w adresie po znaku #, a tej części przeglądarka nie wysyła na serwer.
/// </summary>
public static class OwnDictationLink
{
    private const string Marker = "#dyktando=";

    public static string Create(OwnDictation dictation, DictationKind kind, bool isRhythmOnly)
    {
        var data = OwnDictationData.Create(dictation);
        (data.E, data.O) = (kind.ToString(), isRhythmOnly);
        return WorksheetLink.CreateAddress(Marker, JsonSerializer.SerializeToUtf8Bytes(data, OwnDictationJsonContext.Default.OwnDictationData));
    }

    /// <returns>False i null, gdy to zwykły adres, a true i null, gdy link jest uszkodzony.</returns>
    public static (bool IsLink, OwnDictationTask? Task) Read(string? address)
    {
        if (WorksheetLink.FindContent(address, Marker) is not { } content)
        {
            return (false, null);
        }

        if (WorksheetLink.Unpack(content) is not { } bytes)
        {
            return (true, null);
        }

        var data = StoredJson.Parse(Encoding.UTF8.GetString(bytes), OwnDictationJsonContext.Default.OwnDictationData, _ => true);
        return data?.Read() is { } dictation && Enum.TryParse<DictationKind>(data.E, out var kind) && OwnDictationTask.CanBe(dictation, kind, data.O)
            ? (true, new OwnDictationTask(dictation, kind, data.O))
            : (true, null);
    }
}

/// <summary>Ćwiczenie z dyktandem nauczyciela.</summary>
public sealed record OwnDictationTask(OwnDictation Dictation, DictationKind Kind, bool IsRhythmOnly)
{
    private const int LongestCards = 8;
    private const int ShortestPuzzle = 4;

    /// <summary>Powtórzone takty można zamienić miejscami, ale z samych powtórek nie byłoby czego układać.</summary>
    private const int DistinctPuzzleBars = 3;

    private static readonly DictationKind[] Kinds =
    {
        DictationKind.MelodyRhythm, DictationKind.Rhythm, DictationKind.Memory, DictationKind.Gaps, DictationKind.Errors, DictationKind.Puzzle, DictationKind.Choice
    };

    /// <summary>Napis na przycisku.</summary>
    public string Title => Kind == DictationKind.MelodyRhythm || (Kind == DictationKind.Rhythm && Dictation.IsRhythmOnly) ? "Zapis całości"
        : Kind == DictationKind.Rhythm ? "Sam rytm"
        : DictationKindInfo.All.First(info => info.Kind == Kind).Title;

    /// <summary>Ćwiczenia, które da się zrobić z tej melodii.</summary>
    public static IReadOnlyList<OwnDictationTask> GetAll(OwnDictation dictation) => Kinds
        .Select(kind => new OwnDictationTask(dictation, kind, dictation.IsRhythmOnly || kind == DictationKind.Rhythm))
        .Where(task => CanBe(dictation, task.Kind, task.IsRhythmOnly))
        .ToList();

    /// <summary>Ćwiczenie ma gdzie wybrać dyktando nauczyciela.</summary>
    public static bool IsFor(DictationKind kind) => Kinds.Contains(kind);

    /// <summary>Czy z melodii da się zrobić takie ćwiczenie.</summary>
    public static bool CanBe(OwnDictation dictation, DictationKind kind, bool isRhythmOnly) => (isRhythmOnly || !dictation.IsRhythmOnly) && kind switch
    {
        DictationKind.MelodyRhythm => !isRhythmOnly,
        DictationKind.Rhythm => isRhythmOnly,
        DictationKind.Memory => true,
        // W podanym takcie nie może zaczynać się dźwięk, który uczeń ma dokończyć
        DictationKind.Gaps => dictation.Bars.Count > 1 && dictation.Bars.All(bar => !bar[^1].IsTied),
        DictationKind.Errors => !dictation.HasTies && dictation.Bars.Count > 1,
        DictationKind.Choice => !dictation.HasTies && dictation.Bars.Count is > 1 and <= LongestCards,
        // Niepełny takt pasowałby tylko w jednym miejscu
        DictationKind.Puzzle => !dictation.HasTies && dictation.Upbeat == 0 && dictation.Bars.Count is >= ShortestPuzzle and <= LongestCards
            && dictation.Bars.Select(bar => DictationNote.Describe(bar, isRhythmOnly)).Distinct().Count() >= DistinctPuzzleBars,
        _ => false
    };
}

[JsonSourceGenerationOptions(DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(OwnDictationData))]
[JsonSerializable(typeof(List<OwnDictationData>))]
internal sealed partial class OwnDictationJsonContext : JsonSerializerContext
{
}
