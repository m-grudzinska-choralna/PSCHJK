using System.Collections.Generic;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Comparing;

/// <summary>Jeden interwał, akord albo jedna gama odczytana z nut.</summary>
/// <param name="Notes">W kolejności zapisu, a zapisane razem od najniższej.</param>
internal sealed record ReadExample(IReadOnlyList<SheetNote> Notes, bool IsTogether, string Caption)
{
    public IReadOnlyList<int> Keys => Notes.Select(note => note.Note.MidiKey).ToList();

    /// <summary>Symbol z tabel poniżej, rozpoznany po samych nutach.</summary>
    public string Title => SheetReader.Recognise(Notes.Select(note => note.Note).ToList());

    /// <summary>Czy te nuty, tak zapisane, brzmią jak podane dźwięki.</summary>
    public bool Matches(IReadOnlyList<NoteSound.ScoreTone> score)
    {
        var isTogether = score.Select(tone => tone.Start).Distinct().Count() == 1;
        return IsTogether == isTogether && (isTogether ? Reader.GetChords(score)[0] : Reader.GetKeys(score)).SequenceEqual(Keys);
    }
}

/// <summary>Czyta nuty tak, jak uczeń. Wzorce są spisane ręcznie, a nie policzone przez program.</summary>
internal static class SheetReader
{
    /// <summary>Symbol, odległość w stopniach i w półtonach oraz pełna nazwa.</summary>
    private static readonly (string Symbol, string Steps, string Semitones, string Name)[] Intervals =
    {
        ("1", "0", "0", "pryma czysta"), ("2>", "1", "1", "sekunda mała"), ("2", "1", "2", "sekunda wielka"), ("3>", "2", "3", "tercja mała"),
        ("3", "2", "4", "tercja wielka"), ("4", "3", "5", "kwarta czysta"), ("4<", "3", "6", "kwarta zwiększona"),
        ("5>", "4", "6", "kwinta zmniejszona"), ("5", "4", "7", "kwinta czysta"), ("6>", "5", "8", "seksta mała"),
        ("6", "5", "9", "seksta wielka"), ("7", "6", "10", "septyma mała"), ("7<", "6", "11", "septyma wielka"), ("8", "7", "12", "oktawa czysta")
    };

    /// <summary>Symbol, odległości od najniższej nuty w stopniach i w półtonach oraz pełna nazwa.</summary>
    private static readonly (string Symbol, string Steps, string Semitones, string Name)[] Chords =
    {
        ("dur", "2 4", "4 7", "trójdźwięk durowy"), ("moll", "2 4", "3 7", "trójdźwięk molowy"),
        ("zm", "2 4", "3 6", "trójdźwięk zmniejszony"), ("zw", "2 4", "4 8", "trójdźwięk zwiększony"),
        ("dur 6", "2 5", "3 8", "trójdźwięk durowy w I przewrocie"), ("moll 6", "2 5", "4 9", "trójdźwięk molowy w I przewrocie"),
        ("dur 6/4", "3 5", "5 9", "trójdźwięk durowy w II przewrocie"), ("moll 6/4", "3 5", "5 8", "trójdźwięk molowy w II przewrocie"),
        ("D7", "2 4 6", "4 7 10", "dominanta septymowa")
    };

    private static readonly Dictionary<string, string> Scales = new()
    {
        ["2 4 5 7 9 11 12"] = "dur", ["2 3 5 7 8 10 12"] = "naturalna", ["2 3 5 7 8 11 12"] = "harmoniczna", ["2 3 5 7 9 11 12"] = "dorycka"
    };

    public static string Recognise(IReadOnlyList<MusicNote> notes)
    {
        var sorted = notes.OrderBy(note => note.Number).ToList();
        var steps = string.Join(" ", sorted.Skip(1).Select(note => note.Number - sorted[0].Number));
        var semitones = string.Join(" ", sorted.Skip(1).Select(note => note.MidiKey - sorted[0].MidiKey));
        if (notes.Count == 8)
        {
            Assert.Equal("1 2 3 4 5 6 7", steps);
            return Scales[semitones];
        }

        return (notes.Count == 2 ? Intervals : Chords).Single(item => item.Steps == steps && item.Semitones == semitones).Symbol;
    }

    /// <summary>Nazwa, którą mówi sowa: interwał z symbolem, akord bez niego.</summary>
    public static string GetName(string symbol) => Intervals.FirstOrDefault(item => item.Symbol == symbol).Name is { } name
        ? $"{name} ({symbol})"
        : Chords.Single(item => item.Symbol == symbol).Name;

    /// <summary>Tryton ma na liście „Pytaj o” jedną pozycję, a w nutach dwa zapisy.</summary>
    public static string ToTopic(string symbol) => symbol is "4<" or "5>" ? "4< 5>" : symbol;

    public static SheetSlotsRow GetRow(IReadOnlyList<SheetRow>? rows) => Assert.IsType<SheetSlotsRow>(Assert.Single(rows!));

    /// <summary>Przykłady rozdzielone kreskami taktowymi. Puste miejsce to przykład bez nut.</summary>
    public static IReadOnlyList<ReadExample> Read(IReadOnlyList<SheetRow>? rows)
    {
        var examples = new List<ReadExample>();
        var slots = new List<SheetSlot>();
        foreach (var slot in GetRow(rows).Slots)
        {
            slots.Add(slot);
            if (slot.EndLine != SheetBarLine.None)
            {
                Assert.All(slots.Skip(1), item => Assert.Empty(item.Caption));
                examples.Add(new ReadExample(slots.SelectMany(item => item.Notes).ToList(), slots[0].Notes.Count > 1, slots[0].Caption));
                slots.Clear();
            }
        }

        Assert.Empty(slots);
        return examples;
    }
}
