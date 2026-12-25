using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Ćwiczenie, w którym uczeń patrzy na nuty i wybiera odpowiedź. Zakres według podstawy programowej, część „rozpoznaje w zapisie”.
/// Ten sam materiał wraca na kartach „Nauki z sową”.
/// </summary>
public abstract class ReadingExercise : EarExercise
{
    /// <summary>Miejsce na akord razem ze znakami, które mogą stać przy każdej nucie.</summary>
    private const double ChordWidth = 9;

    private readonly EarDeck _topics;

    protected ReadingExercise(Random? random) : base(random) => _topics = new EarDeck(Random);

    /// <summary>Dział „Nauki z sową” z tym materiałem.</summary>
    public abstract ReviewKind Review { get; }

    public override bool HasClef => true;

    public override void Reset() => _topics.Reset();

    /// <summary>Karty z zaznaczonych pozycji, po jednej na każdą rzecz do zapamiętania.</summary>
    public abstract IReadOnlyList<ReviewCard> CreateCards(EarRequest request);

    /// <summary>Następny temat z zaznaczonych.</summary>
    protected string DrawTopic(IEnumerable<string> codes) => _topics.Draw(codes);

    /// <param name="code">Stały kod rzeczy do zapamiętania; razem z działem i kluczem tworzy kod postępów.</param>
    /// <param name="level">Trudność: karty o niższej wchodzą wcześniej.</param>
    /// <param name="similar">Odpowiedzi z zaznaczonego materiału, od najbardziej podobnych.</param>
    /// <param name="spare">Odpowiedzi spoza niego, gdy w nim jest ich za mało.</param>
    protected ReviewCard CreateCard(
        EarRequest request, string code, int level, EarAnswer answer, IEnumerable<EarAnswer> similar, IEnumerable<EarAnswer> spare,
        Func<EarQuestion> create)
    {
        // Ten sam znak albo akord wygląda w drugim kluczu inaczej, więc uczy się go osobno
        var clef = !HasClef ? string.Empty : request.Bass ? "basowy|" : "wiolinowy|";
        return new ReviewCard(
            $"{ReviewDeck.GetKeyPrefix(Review)}{clef}{code}", level, () => ReviewQuestion.Create(create()), _ => Describe(answer),
            () => similar.Select(Create), () => spare.Select(Create));

        static Func<NoteNameMode, ReviewAnswer> Create(EarAnswer answer) => _ => Describe(answer);
    }

    private static ReviewAnswer Describe(EarAnswer answer) => new(answer.Title, answer.Description) { Name = answer.Name, Sheet = answer.Sheet };

    // ---- Zapis ----

    /// <summary>Jeden akord albo same znaki przykluczowe. Wymiary pięciolinii nie zależą od pytania.</summary>
    /// <param name="keySignSpace">Miejsce na tyle znaków przykluczowych.</param>
    /// <param name="width">Miejsce na akord w odstępach między liniami.</param>
    protected static IReadOnlyList<SheetRow> CreateChordSheet(
        Tonality key, bool bass, IEnumerable<SheetNote> notes, int keySignSpace = 0, string caption = "", double width = ChordWidth) =>
        CreateSheet(key, bass, new[] { new SheetSlot(notes.ToList(), width, caption) { EndLine = SheetBarLine.Final } }, keySignSpace);

    protected static IReadOnlyList<SheetRow> CreateSheet(Tonality key, bool bass, IReadOnlyList<SheetSlot> slots, int keySignSpace) =>
        new SheetRow[] { new SheetSlotsRow(key, bass, slots, TheoryNotes.GetReadableRange(bass)) { KeySignSpace = keySignSpace } };

    protected static string JoinLetters(IEnumerable<MusicNote> notes) => string.Join("–", notes.Select(note => note.LetterName));
}
