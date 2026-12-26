using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Odpowiedź do wyboru w rozpoznawaniu ze słuchu i z nut.</summary>
/// <param name="Title">Krótki napis na karcie.</param>
/// <param name="Description">Pełna nazwa albo wyjaśnienie; może być puste.</param>
/// <param name="Picture">Nazwa rysunku na karcie; null oznacza kartę z samym tekstem.</param>
public record EarAnswer(string Code, string Title, string Description, string? Picture = null)
{
    /// <summary>
    /// Nazwa w podsumowaniu wyników, gdzie sam symbol z karty byłby niejasny. Pusta, gdy wybór tej karty nie mówi, z czym uczeń
    /// pomylił to, co słyszał.
    /// </summary>
    public string Name { get; init; } = Title;

    /// <summary>Nuty na karcie; null oznacza kartę bez nut.</summary>
    public IReadOnlyList<SheetRow>? Sheet { get; init; }

    /// <summary>Napis na karcie po odpowiedzi; null, gdy się nie zmienia.</summary>
    public string? SolvedTitle { get; init; }

    /// <summary>Te same nuty po odpowiedzi, już z podpisem.</summary>
    public IReadOnlyList<SheetRow>? Solution { get; init; }
}

/// <summary>Fragment pytania do osobnego posłuchania.</summary>
public sealed record EarPart(string Label, IReadOnlyList<NoteSound.ScoreTone> Score);

/// <summary>Wylosowane pytanie: co słychać, co można odpowiedzieć i co pokazać po odpowiedzi.</summary>
/// <param name="Text">Pytanie, które zadaje maskotka.</param>
/// <param name="Answers">Karty do wyboru, a wśród nich <paramref name="Correct"/>.</param>
/// <param name="Explanation">Pełne zdanie z rozwiązaniem.</param>
public sealed record EarQuestion(
    string Text, IReadOnlyList<EarAnswer> Answers, EarAnswer Correct, IReadOnlyList<NoteSound.ScoreTone> Score, string Explanation)
{
    /// <summary>To, co sprawdza pytanie, w podsumowaniu wyników.</summary>
    public string Asked { get; init; } = Correct.Name;

    /// <summary>Kolejność, w której trzeba ułożyć wszystkie karty; <see cref="Correct"/> jest wtedy pierwsza. Null, gdy wybiera się jedną.</summary>
    public IReadOnlyList<EarAnswer>? Order { get; init; }

    public IReadOnlyList<EarPart> Parts { get; init; } = Array.Empty<EarPart>();

    /// <summary>Fragmenty, które zdradzałyby odpowiedź, więc pojawiają się dopiero po niej.</summary>
    public IReadOnlyList<EarPart> SolutionParts { get; init; } = Array.Empty<EarPart>();

    /// <summary>Zapis nutowy, na który uczeń patrzy przed odpowiedzią. Potem w tym samym miejscu staje <see cref="Solution"/>.</summary>
    public IReadOnlyList<SheetRow>? Sheet { get; init; }

    /// <summary>W pytaniu o słowo: ono samo, a po odpowiedzi razem ze znaczeniem. W „Nauce z sową” stoi w miejscu nut.</summary>
    public (string Asked, string Solved)? Word { get; init; }

    /// <summary>Zapis jest długi, więc karty stoją pod nim, a nie obok. Nuty na samych kartach są wtedy mniejsze.</summary>
    public bool IsWide { get; init; }

    /// <summary>Zapis nutowy pokazywany po odpowiedzi.</summary>
    public IReadOnlyList<SheetRow>? Solution { get; init; }

    /// <summary>Nagranie, które słychać w pytaniu. Podpis pojawia się po odpowiedzi, bo by ją zdradzał.</summary>
    public Recording? Source { get; init; }

    /// <summary>Dźwięk zdradziłby odpowiedź, więc słychać go dopiero po niej; zobacz <see cref="TopicExercise.IsRead"/>.</summary>
    public bool IsRead { get; init; }

    /// <summary>Koło kwintowe, na które uczeń patrzy przed odpowiedzią. Potem w tym samym miejscu staje <see cref="SolvedCircle"/>.</summary>
    public CircleDiagram? Circle { get; init; }

    public CircleDiagram? SolvedCircle { get; init; }
}

/// <summary>Ćwiczenie, w którym uczeń słucha albo patrzy na nuty i wybiera jedną z odpowiedzi.</summary>
public abstract class EarExercise : TopicExercise
{
    protected EarExercise(Random? random) : base(random)
    {
    }

    /// <summary>Z jednej pozycji zwykle nie byłoby czego wybierać.</summary>
    public override int MinTopics => 2;

    /// <exception cref="NoMaterialException">Z tego tematu i materiału nie da się ułożyć pytania.</exception>
    public abstract EarQuestion Create(EarRequest request);
}

/// <summary>Talia do losowania: każda pozycja trafia się równie często, a żadna nie wraca zaraz po sobie.</summary>
internal sealed class EarDeck
{
    private readonly Random _random;
    private readonly Queue<string> _upcoming = new();
    private string? _last;

    public EarDeck(Random random) => _random = random;

    public void Reset() => _upcoming.Clear();

    public string Draw(IEnumerable<string> codes)
    {
        var available = codes.ToArray();
        while (_upcoming.TryDequeue(out var next))
        {
            // Pozycje mogły się zmienić od potasowania
            if (available.Contains(next))
            {
                return _last = next;
            }
        }

        _random.Shuffle(available);
        if (available.Length > 1 && available[0] == _last)
        {
            (available[0], available[^1]) = (available[^1], available[0]);
        }

        foreach (var code in available)
        {
            _upcoming.Enqueue(code);
        }

        return _last = _upcoming.Dequeue();
    }
}

/// <summary>Losuje „tak” albo „nie”: na każde dziesięć razy po pięć, ale w kolejności, której nie da się przewidzieć.</summary>
internal sealed class EarCoin
{
    private static readonly string[] Sides = Enumerable.Range(0, 10).Select(index => index % 2 == 0 ? $"tak{index}" : $"nie{index}").ToArray();

    private readonly EarDeck _deck;

    public EarCoin(Random random) => _deck = new EarDeck(random);

    public void Reset() => _deck.Reset();

    public bool Flip() => _deck.Draw(Sides).StartsWith("tak", StringComparison.Ordinal);
}

/// <summary>Tonacje w ćwiczeniach słuchu.</summary>
internal static class EarKeys
{
    /// <summary>Tonacje zakresu, a w klasie 3 dodatkowo e-moll i d-moll: wtedy poznaje się odmiany gam molowych z jednym znakiem.</summary>
    public static IReadOnlyList<Tonality> Get(StudyLevel level) => Tonality.All
        .Where(tonality => level.Tonalities.Contains(tonality)
            || (level is { Number: 3, IsOwn: false } && !tonality.IsMajor && tonality.KeySignLetters.Count <= 1))
        .ToList();

    /// <summary>Tonacje w podanym trybie. Gdy własny zakres takich nie ma, zastępują je równoległe, które mają te same znaki.</summary>
    public static IReadOnlyList<Tonality> Get(StudyLevel level, bool isMajor)
    {
        var known = Get(level);
        var chosen = known.Where(tonality => tonality.IsMajor == isMajor).ToList();
        return chosen.Count > 0 ? chosen : known.Select(tonality => tonality.Relative).ToList();
    }

    /// <summary>Czy dźwięk jest zgodny ze znakami przykluczowymi.</summary>
    public static bool Contains(Tonality tonality, MusicNote note) =>
        note.MidiKey == new MusicNote(note.Number, DictationGenerator.GetKeySign(tonality, note.Number)).MidiKey;
}

/// <summary>Układa dźwięki pytania w czasie.</summary>
internal static class EarScore
{
    /// <summary>Kolejne dźwięki w równych odstępach; ostatni brzmi dłużej.</summary>
    public static IReadOnlyList<NoteSound.ScoreTone> CreateMelody(IEnumerable<MusicNote> notes, double step, double last, double gain = 0.85)
    {
        var keys = notes.Select(note => note.MidiKey).ToList();
        return keys
            .Select((key, index) => new NoteSound.ScoreTone(index * step, key, index == keys.Count - 1 ? last : step, gain))
            .ToList();
    }

    /// <summary>Części jedna po drugiej, rozdzielone ciszą.</summary>
    public static IReadOnlyList<NoteSound.ScoreTone> Join(double pause, params IReadOnlyList<NoteSound.ScoreTone>[] parts)
    {
        var tones = new List<NoteSound.ScoreTone>();
        var start = 0d;
        foreach (var part in parts)
        {
            tones.AddRange(part.Select(tone => tone with { Start = start + tone.Start }));
            start += part.Max(tone => tone.Start + tone.Seconds) + pause;
        }

        return tones;
    }

    /// <summary>Melodia podzielona na takty, bez odliczania.</summary>
    /// <param name="tempo">Liczba ćwierćnut na minutę.</param>
    public static IReadOnlyList<NoteSound.ScoreTone> CreateBars(IReadOnlyList<IReadOnlyList<DictationNote>> bars, Metre metre, double tempo) =>
        DictationPlayback.Create(new[] { bars }, metre, tempo, isFlat: false, countIn: false, hasPulse: false);
}

/// <summary>Zapis nutowy rozwiązań.</summary>
internal static class EarSheet
{
    /// <summary>Kolor nut, na które warto zwrócić uwagę. Czerwony i zielony oznaczają błąd i poprawną odpowiedź.</summary>
    public const string Accent = "#D9480F";

    public const string Right = "#1F7A3D";
    public const string Wrong = "#D32F2F";

    /// <summary>Nuty bez metrum, w taktach o podanej długości.</summary>
    public static SheetBarsRow CreateRow(Tonality tonality, bool bass, IReadOnlyList<SheetNote> notes, int? barLength = null) =>
        new(tonality, SheetBuilder.CreateBars(bass, notes, barLength ?? notes.Count));

    /// <summary>Melodia z metrum, w której nuty można pokolorować albo podpisać według ich numeru.</summary>
    /// <param name="change">Dostaje numer nuty liczony od początku melodii, razem z pauzami.</param>
    public static SheetBarsRow CreateRow(
        Tonality tonality, Metre metre, bool bass, IReadOnlyList<IReadOnlyList<DictationNote>> bars, Func<SheetNote, int, SheetNote>? change = null)
    {
        var row = DictationSheet.CreateRow(tonality, metre, bass, isRhythmOnly: false, bars);
        if (change is null)
        {
            return row;
        }

        var next = 0;
        return row with
        {
            Bars = row.Bars.Select(bar => bar with { Notes = bar.Notes.Select(note => change(note, next++)).ToList() }).ToList()
        };
    }
}
