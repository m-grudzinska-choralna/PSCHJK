using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Jednotaktowy motyw i progresja, czyli powtarzanie go coraz wyżej albo coraz niżej w tej samej gamie.</summary>
/// <param name="Notes">Odległości od pierwszego dźwięku taktu w stopniach gamy i długości.</param>
internal sealed record MelodyMotif(Metre Metre, IReadOnlyList<(int Step, int Duration)> Notes)
{
    /// <summary>Do słuchania i czytania.</summary>
    public static IReadOnlyList<MelodyMotif> All { get; } =
        Create("2/4", "0:8 1:8 2:8 0:8", "0:4 2:8 1:8", "0:8 2:8 1:4", "2:8 1:8 0:4", "0:4 1:8 2:8", "2:8 0:8 1:4", "0:8 1:8 2:4")
            .Concat(Create("3/4", "0:4 1:4 2:4", "0:2 1:8 2:8", "2:4 1:4 0:4", "0:4 2:4 1:4", "0:8 1:8 2:4 0:4")).ToList();

    /// <summary>Do pisania: bez ósemek, bo na pięciolinii z miejscami na nuty nie ma belek.</summary>
    public static IReadOnlyList<MelodyMotif> Simple { get; } =
        Create("3/4", "0:4 1:4 2:4", "2:4 1:4 0:4", "0:4 2:4 1:4", "2:4 0:4 1:4", "0:2 1:4", "0:2 2:4", "2:2 1:4")
            .Concat(Create("4/4", "0:4 1:4 2:2", "2:4 1:4 0:2", "0:4 2:4 1:2", "0:2 2:4 1:4", "0:2 1:4 2:4", "2:2 0:4 1:4")).ToList();

    /// <param name="codes">Kolejne nuty motywu: stopień i wartość, np. „2:8” to ósemka o tercję wyżej niż najniższy dźwięk.</param>
    private static IEnumerable<MelodyMotif> Create(string metre, params string[] codes) => codes.Select(code => new MelodyMotif(
        Metre.All.First(item => item.ToString() == metre),
        code.Split(' ').Select(note => note.Split(':')).Select(parts => (int.Parse(parts[0]), RhythmicValue.Parse(parts[1])[0])).ToList()));

    /// <summary>Takt z motywem.</summary>
    /// <param name="start">Numer nuty na stopniu zerowym.</param>
    public IReadOnlyList<DictationNote> CreateBar(Tonality tonality, int start) =>
        Notes.Select(note => DictationGenerator.CreateScaleNote(tonality, start + note.Step, note.Duration)).ToList();

    /// <summary>Kolejne ogniwa, każde przesunięte o tyle samo stopni. Zero oznacza zwykłe powtarzanie.</summary>
    public IReadOnlyList<IReadOnlyList<DictationNote>> CreateSequence(Tonality tonality, int start, int step, int count) =>
        Enumerable.Range(0, count).Select(link => CreateBar(tonality, start + link * step)).ToList();

    /// <summary>Numery nut, od których cała progresja mieści się w zakresie.</summary>
    public IReadOnlyList<int> GetStarts((int From, int To) range, int step, int count)
    {
        var last = (count - 1) * step;
        var lowest = Math.Min(0, last) + Notes.Min(note => note.Step);
        var highest = Math.Max(0, last) + Notes.Max(note => note.Step);
        return Enumerable.Range(range.From, range.To - range.From + 1)
            .Where(start => start + lowest >= range.From && start + highest <= range.To)
            .ToList();
    }

    /// <summary>Takt z samą toniką, która leży najbliżej podanej nuty.</summary>
    public IReadOnlyList<DictationNote> CreateEnding(Tonality tonality, int previous) => new[]
    {
        DictationGenerator.CreateScaleNote(
            tonality,
            Enumerable.Range(previous - 3, 7).Where(number => DictationGenerator.GetDegree(tonality, number) == 0).MinBy(number => Math.Abs(number - previous)),
            Metre.Length)
    };
}

/// <summary>Karty z tym, co dzieje się z motywem. Te same w słuchaniu i w czytaniu nut.</summary>
internal static class SequenceAnswers
{
    /// <summary>Każde powtórzenie motywu ma swój kolor.</summary>
    public static readonly string[] Colors = { "#1257A8", EarSheet.Accent, "#7B2CBF" };

    public static readonly EarAnswer Rising = new("rising", "progresja w górę", "motyw coraz wyżej", "progresja-gora");
    public static readonly EarAnswer Falling = new("falling", "progresja w dół", "motyw coraz niżej", "progresja-dol");
    public static readonly EarAnswer Repeated = new("repeated", "powtórzenie", "motyw bez zmian", "powtorzenie");

    public static IReadOnlyList<EarAnswer> All { get; } = new[] { Rising, Falling, Repeated };
}
