using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Odpowiedź do wyboru w rozpoznawaniu ze słuchu.</summary>
/// <param name="Title">Krótki napis na karcie.</param>
/// <param name="Description">Pełna nazwa albo wyjaśnienie; może być puste.</param>
/// <param name="Picture">Nazwa rysunku na karcie; null oznacza kartę z samym tekstem.</param>
public record EarAnswer(string Code, string Title, string Description, string? Picture = null)
{
    /// <summary>Nazwa w podsumowaniu wyników, gdzie sam symbol z karty byłby niejasny.</summary>
    public string Name { get; init; } = Title;
}

/// <summary>Pozycja listy „Pytaj o”.</summary>
/// <param name="IsSelected">Zaznaczona od razu po wejściu do ćwiczenia; reszta jest dla chętnych.</param>
public sealed record EarTopic(string Code, string Title, string Description, bool IsSelected = true);

/// <summary>Dodatkowa opcja ćwiczenia, np. sposób grania.</summary>
public sealed record EarSetting(string Title, IReadOnlyList<EarSettingItem> Items, EarSettingItem Default);

public sealed record EarSettingItem(string Code, string Name)
{
    public override string ToString() => Name;
}

/// <summary>Fragment pytania do osobnego posłuchania.</summary>
public sealed record EarPart(string Label, IReadOnlyList<NoteSound.ScoreTone> Score);

/// <param name="Topics">Kody zaznaczonych pozycji z <see cref="EarExercise.GetTopics"/>.</param>
/// <param name="Setting">Kod wybranej pozycji z <see cref="EarExercise.GetSetting"/>.</param>
/// <param name="Tonality">Null oznacza losową z zakresu klasy.</param>
public sealed record EarRequest(StudyLevel Level, IReadOnlyList<string> Topics, string? Setting, Tonality? Tonality, bool Bass);

/// <summary>Wylosowane pytanie: co słychać, co można odpowiedzieć i co pokazać po odpowiedzi.</summary>
/// <param name="Text">Pytanie, które zadaje maskotka.</param>
/// <param name="Answers">Karty do wyboru, a wśród nich <paramref name="Correct"/>.</param>
/// <param name="Explanation">Pełne zdanie z rozwiązaniem.</param>
public sealed record EarQuestion(
    string Text, IReadOnlyList<EarAnswer> Answers, EarAnswer Correct, IReadOnlyList<NoteSound.ScoreTone> Score, string Explanation)
{
    public IReadOnlyList<EarPart> Parts { get; init; } = Array.Empty<EarPart>();

    /// <summary>Fragmenty, które zdradzałyby odpowiedź, więc pojawiają się dopiero po niej.</summary>
    public IReadOnlyList<EarPart> SolutionParts { get; init; } = Array.Empty<EarPart>();

    /// <summary>Zapis nutowy pokazywany po odpowiedzi.</summary>
    public IReadOnlyList<SheetRow>? Solution { get; init; }
}

/// <summary>Ćwiczenie, w którym uczeń słucha i wybiera jedną z odpowiedzi.</summary>
public abstract class EarExercise
{
    protected EarExercise(Random? random) => Random = random ?? new Random();

    protected Random Random { get; }

    /// <summary>To, o co można pytać. Zależy też od ustawienia, bo np. gamy granej tylko w górę nie da się rozpoznać jako melodycznej.</summary>
    public abstract IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting);

    /// <summary>Z jednej pozycji zwykle nie byłoby czego wybierać.</summary>
    public virtual int MinTopics => 2;

    public virtual EarSetting? GetSetting(StudyLevel level) => null;

    /// <summary>Tonacje do wyboru w opcjach; pusta lista, gdy wybór nic by nie dawał.</summary>
    public virtual IReadOnlyList<Tonality> GetTonalities(StudyLevel level) => Array.Empty<Tonality>();

    /// <summary>Czy zapis po odpowiedzi może być w kluczu basowym.</summary>
    public virtual bool HasClef => false;

    /// <summary>Bez nagrań instrumentów pytanie nie miałoby sensu.</summary>
    public virtual bool NeedsRecordings => false;

    /// <exception cref="NoMaterialException">Z tego tematu i materiału nie da się ułożyć pytania.</exception>
    public abstract EarQuestion Create(EarRequest request);

    /// <summary>Nowa seria: losowanie zaczyna się od początku.</summary>
    public abstract void Reset();

    protected T Pick<T>(IReadOnlyList<T> items) => items[Random.Next(items.Count)];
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
