using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Dział „Nauki z sową”.</summary>
public enum ReviewKind
{
    Notes,
    Keys,
    Intervals,
    Symbols,
    Chords,
    Scales,
    Tonalities,
    Functions,
    Signs,
    Terms,
    WorkElements,
    Epochs,
    Circle
}

/// <summary>Podpis kafelka z odpowiedzią.</summary>
/// <param name="LowLines">Podkreślenia oktawy kontra (1) i subkontra (2).</param>
public sealed record ReviewAnswer(string Title, string Subtitle = "", int LowLines = 0)
{
    /// <summary>Nazwa w wynikach; null, gdy wynika z podpisu kafelka.</summary>
    public string? Name { get; init; }

    /// <summary>Rysunek na kafelku zamiast podpisu.</summary>
    public IReadOnlyList<SheetRow>? Sheet { get; init; }
}

/// <summary>To, co uczeń widzi w pytaniu: nuty na pięciolinii, klawisz, symbol albo zapis z ćwiczenia.</summary>
public sealed record ReviewQuestion(IReadOnlyList<MusicNote> Notes, MusicSymbol? Symbol = null)
{
    /// <summary>Treść pytania; null, gdy jest wspólna dla całego działu.</summary>
    public string? Text { get; private init; }

    public IReadOnlyList<SheetRow>? Sheet { get; private init; }

    /// <summary>Zapis pokazywany po odpowiedzi w miejscu <see cref="Sheet"/>.</summary>
    public IReadOnlyList<SheetRow>? Solution { get; private init; }

    /// <summary>Słowo, o które chodzi, a po odpowiedzi razem ze znaczeniem.</summary>
    public (string Asked, string Solved)? Word { get; private init; }

    /// <summary>Pełne zdanie z rozwiązaniem.</summary>
    public string? Explanation { get; private init; }

    public static ReviewQuestion Create(EarQuestion question) =>
        new(Array.Empty<MusicNote>()) 
        {
            Text = question.Text, Sheet = question.Sheet, Solution = question.Solution, Word = question.Word, Explanation = question.Explanation
        };
}

/// <param name="Key">Stały klucz, pod którym zapisują się postępy.</param>
/// <param name="Level">Trudność; nowe karty o niższej wchodzą wcześniej.</param>
/// <param name="Similar">Błędne odpowiedzi z wybranego materiału, od najbardziej podobnych.</param>
/// <param name="Spare">Błędne odpowiedzi spoza materiału, gdy w nim jest ich za mało.</param>
public sealed record ReviewCard(
    string Key,
    int Level,
    Func<ReviewQuestion> CreateQuestion,
    Func<NoteNameMode, ReviewAnswer> Answer,
    Func<IEnumerable<Func<NoteNameMode, ReviewAnswer>>> Similar,
    Func<IEnumerable<Func<NoteNameMode, ReviewAnswer>>> Spare)
{
    /// <summary>Poprawna odpowiedź i różne od niej błędne, w losowej kolejności.</summary>
    public IReadOnlyList<ReviewAnswer> CreateChoices(int count, NoteNameMode nameMode, Random random)
    {
        var correct = Answer(nameMode);

        // Kilka zapasowych podobnych odpowiedzi, żeby kafelki nie były za każdym razem te same
        var wrong = Similar().Select(answer => answer(nameMode)).Where(answer => answer != correct).Distinct()
            .Take(count + 2).OrderBy(_ => random.Next()).Take(count - 1).ToList();
        wrong.AddRange(Spare().Select(answer => answer(nameMode))
            .Where(answer => answer != correct && !wrong.Contains(answer)).Distinct().Take(count - 1 - wrong.Count).ToList());
        return wrong.Append(correct).OrderBy(_ => random.Next()).ToList();
    }
}

/// <summary>Karty do powtórek z materiału ustawionego w opcjach.</summary>
public static class ReviewDeck
{
    private static readonly Random Random = new();

    /// <summary>Początek kluczy, pod którymi zapisują się postępy kart działu.</summary>
    public static string GetKeyPrefix(ReviewKind kind) => kind switch
    {
        ReviewKind.Notes => "nuta|",
        ReviewKind.Keys => "klawisz|",
        ReviewKind.Intervals => "interwal|",
        ReviewKind.Symbols => "symbol|",
        ReviewKind.Chords => "akord|",
        ReviewKind.Scales => "gama|",
        ReviewKind.Tonalities => "tonacja|",
        ReviewKind.Functions => "funkcja|",
        ReviewKind.Signs => "znak|",
        ReviewKind.Terms => "slowo|",
        ReviewKind.Epochs => "epoka|",
        ReviewKind.Circle => "kolo|",
        _ => "dzielo|"
    };

    public static IReadOnlyList<ReviewCard> ForNotes(NoteRangeSettings settings)
    {
        var notes = settings.SelectedChromaticSigns
            .SelectMany(sign => Enumerable.Range(settings.FromNumber, settings.ToNumber - settings.FromNumber + 1)
                .Select(number => new MusicNote(number, sign)))
            .ToList();
        var rhythmicValues = settings.SelectedRhythmicValues;
        var clef = settings.Clef;
        return notes.Select(note => CreateNoteCard(
            $"{GetKeyPrefix(ReviewKind.Notes)}{clef}|{note.Number}|{note.ChromaticSign}",
            note,
            () => new MusicNote(note.Number, note.ChromaticSign, rhythmicValues[Random.Next(rhythmicValues.Count)]),
            notes,
            other => other.Number != note.Number || other.ChromaticSign != note.ChromaticSign)).ToList();
    }

    public static IReadOnlyList<ReviewCard> ForKeys(NoteRangeSettings settings)
    {
        var notes = KeyQuestionGenerator.CreateNotes(settings);

        // Druga nazwa tego samego klawisza nie może być błędną odpowiedzią
        return notes.Select(note => CreateNoteCard(
            $"{GetKeyPrefix(ReviewKind.Keys)}{note.Number}|{note.ChromaticSign}", note, () => note, notes, other => other.MidiKey != note.MidiKey)).ToList();
    }

    public static IReadOnlyList<ReviewCard> ForIntervals(NoteRangeSettings settings, IEnumerable<MusicInterval> intervals)
    {
        var generators = intervals
            .Select(interval => (Interval: interval, Pairs: new IntervalPairGenerator(interval, settings)))
            .Where(item => item.Pairs.Count > 0)
            .ToList();
        var available = generators.Select(item => item.Interval).ToList();
        return generators.Select(item => new ReviewCard(
            $"{GetKeyPrefix(ReviewKind.Intervals)}{settings.Clef}|{item.Interval.Code}",
            0,
            () => new ReviewQuestion(item.Pairs.DrawNext().Notes),
            mode => Describe(item.Interval, mode),
            () => OrderBySize(available, item.Interval),
            () => OrderBySize(MusicInterval.All, item.Interval))).ToList();

        static IEnumerable<Func<NoteNameMode, ReviewAnswer>> OrderBySize(IEnumerable<MusicInterval> source, MusicInterval interval) => source
            .OrderBy(other => IsBasic(other) ? 0 : 1)
            .ThenBy(other => Math.Abs(other.Degrees - interval.Degrees) + Math.Abs(other.Semitones - interval.Semitones))
            .Select(other => (Func<NoteNameMode, ReviewAnswer>)(mode => Describe(other, mode)));

        static bool IsBasic(MusicInterval interval) => interval.Quality is "czysta" or "mała" or "wielka";
    }

    public static IReadOnlyList<ReviewCard> ForSymbols(IReadOnlyList<MusicSymbol> symbols) =>
        symbols.Select(symbol => new ReviewCard(
            $"{GetKeyPrefix(ReviewKind.Symbols)}{symbol.Code}",
            0,
            () => new ReviewQuestion(Array.Empty<MusicNote>(), symbol),
            _ => new ReviewAnswer(symbol.Name),
            () => Shuffle(symbols),
            () => Shuffle(SymbolQuestionGenerator.AllSymbols))).ToList();

    private static IEnumerable<Func<NoteNameMode, ReviewAnswer>> Shuffle(IEnumerable<MusicSymbol> symbols) => symbols
        .OrderBy(_ => Random.Next())
        .Select(symbol => (Func<NoteNameMode, ReviewAnswer>)(_ => new ReviewAnswer(symbol.Name)));

    private static ReviewCard CreateNoteCard(
        string key, MusicNote note, Func<MusicNote> createNote, IReadOnlyList<MusicNote> deck, Func<MusicNote, bool> isWrong)
    {
        IEnumerable<Func<NoteNameMode, ReviewAnswer>> Order(IEnumerable<MusicNote> source) => source
            .Where(isWrong)
            .OrderBy(other => Math.Abs(other.Number - note.Number))
            .ThenBy(_ => Random.Next())
            .Select(other => (Func<NoteNameMode, ReviewAnswer>)(mode => Describe(other, mode)));

        var level = note.ChromaticSign switch { "none" => 0, "flat" or "sharp" => 1, _ => 2 };
        return new ReviewCard(
            key,
            level,
            () => new ReviewQuestion(new[] { createNote() }),
            mode => Describe(note, mode),
            () => Order(deck),
            () => Order(Enumerable.Range(0, NoteRangeSettings.Notes.Count).Select(number => new MusicNote(number, note.ChromaticSign))));
    }

    private static ReviewAnswer Describe(MusicNote note, NoteNameMode mode)
    {
        if (mode == NoteNameMode.Solmization)
        {
            return new ReviewAnswer(note.SolmizationName, note.ChromaticSign switch
            {
                "flat" => "z bemolem",
                "sharp" => "z krzyżykiem",
                "double-flat" => "z podwójnym bemolem",
                "double-sharp" => "z podwójnym krzyżykiem",
                _ => string.Empty
            });
        }

        var name = NoteRangeSettings.Notes[note.Number];
        return new ReviewAnswer(
            NoteRangeSettings.ToDisplayName(name, note.ChromaticSign),
            mode == NoteNameMode.Full ? note.FullName : string.Empty,
            NoteRangeSettings.GetLetterLowLineCount(name));
    }

    private static ReviewAnswer Describe(MusicInterval interval, NoteNameMode mode) =>
        new(interval.Symbol, mode == NoteNameMode.Full ? interval.FullName : string.Empty);
}
