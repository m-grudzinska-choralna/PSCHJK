using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Skąd biorą się znaki tonacji w zapisie ucznia.</summary>
public enum BuildSigns
{
    /// <summary>Stoją już przy kluczu.</summary>
    Given,

    /// <summary>Uczeń dopisuje je przy kluczu.</summary>
    AtClef,

    /// <summary>Uczeń dopisuje je przy nutach, a przy kluczu nic nie stoi.</summary>
    AtNotes
}

/// <summary>Czy uczeń może wybrać oktawę.</summary>
public enum BuildOctaves
{
    /// <summary>Oktawa wynika z podanej nuty albo z polecenia.</summary>
    Exact,

    /// <summary>Każde miejsce może być w innej oktawie.</summary>
    Any,

    /// <summary>Całość może być w innej oktawie, bo o następnym miejscu decyduje poprzednie, np. rozwiązanie po D7.</summary>
    AnyTogether
}

/// <summary>Jak brzmi zapis.</summary>
public enum BuildPlayback
{
    /// <summary>Miejsca kolejno; akordy w całości.</summary>
    Notes,

    /// <summary>Miejsca kolejno, wolniej, bo są w nich akordy.</summary>
    Chords,

    /// <summary>Wszystkie nuty kolejno, a potem razem.</summary>
    Harmony
}

/// <summary>Miejsce na pięciolinii: jedna nuta albo kilka nut stojących jedna nad drugą.</summary>
/// <param name="Notes">Dobry zapis razem z nutami podanymi, od najniższej.</param>
/// <param name="Caption">Podpis pod miejscem, np. „T” albo „e¹”.</param>
public sealed record BuildSlot(IReadOnlyList<MusicNote> Notes, string Caption = "")
{
    /// <summary>Nuty, które stoją od początku. Uczeń ich nie zmienia.</summary>
    public IReadOnlyList<MusicNote> Given { get; init; } = Array.Empty<MusicNote>();

    /// <summary>Nuty, które uczeń może dopisać, ale nie musi.</summary>
    public IReadOnlyList<MusicNote> Optional { get; init; } = Array.Empty<MusicNote>();

    /// <summary>Podpis w rozwiązaniu, gdy wcześniej zdradzałby odpowiedź.</summary>
    public string? SolutionCaption { get; init; }

    public SheetBarLine EndLine { get; init; }

    public bool IsEditable => NeededCount > 0;

    /// <summary>Tyle nut uczeń musi wpisać.</summary>
    public int NeededCount => Notes.Count - Given.Count;

    /// <summary>Tyle nut uczeń może wpisać.</summary>
    public int Capacity => NeededCount + Optional.Count;
}

/// <summary>Zadanie, w którym uczeń pisze na pięciolinii to, co każe polecenie.</summary>
/// <param name="Text">Polecenie.</param>
/// <param name="Hint">Wskazówka, jak zacząć.</param>
/// <param name="Explanation">Pełne zdanie z rozwiązaniem.</param>
public sealed record BuildTask(string Text, string Hint, string Explanation, Tonality Tonality, bool Bass, IReadOnlyList<BuildSlot> Slots)
{
    // Miejsce na pięciolinii i trzy linie dodane z każdej strony. Dalej się nie klika, a wysokość jest zawsze taka sama
    private static readonly (int From, int To) TrebleRange = (18, 39);
    private static readonly (int From, int To) BassRange = (7, 28);

    public BuildSigns Signs { get; init; }
    public BuildOctaves Octaves { get; init; }
    public BuildPlayback Playback { get; init; }

    /// <summary>Szerokość miejsca w odstępach między liniami.</summary>
    public double SlotWidth { get; init; } = 9;

    private readonly bool _hasDoubleSigns;

    /// <summary>W zapisie mogą być podwójne krzyżyki i bemole. Zawsze mogą, gdy wymaga ich rozwiązanie, np. gama gis-moll harmoniczna.</summary>
    public bool HasDoubleSigns
    {
        get => _hasDoubleSigns || Slots.SelectMany(slot => slot.Notes).Any(note => note.ChromaticSign is "double-sharp" or "double-flat");
        init => _hasDoubleSigns = value;
    }

    /// <summary>Litery z klawiatury wpisują nuty. Bez tego wystarczyłoby przepisać litery z polecenia.</summary>
    public bool HasLetterKeys { get; init; } = true;

    /// <summary>Kierunek, w którym buduje się od podanej nuty: 1 w górę, -1 w dół. W tę stronę idą też nuty wpisywane literami.</summary>
    public int Direction { get; init; }

    /// <summary>Wyjaśnienie pomyłki, które nie podaje całego rozwiązania.</summary>
    public required Func<BuildCheck, string> Explain { get; init; }

    /// <summary>Odpowiedzi do podsumowania „Co już umiem”.</summary>
    public required Func<BuildCheck, IReadOnlyList<StudyAnswer>> CreateResults { get; init; }

    public (int From, int To) Range => GetRange(Bass);

    /// <summary>Tonacja, której znaki stoją przy kluczu w rozwiązaniu.</summary>
    public Tonality SolutionKey => Signs == BuildSigns.AtNotes ? Tonality.CMajor : Tonality;

    public static (int From, int To) GetRange(bool bass) => bass ? BassRange : TrebleRange;

    /// <summary>Zapis rozwiązania.</summary>
    public IReadOnlyList<SheetRow> CreateSolution() => CreateRows(
        SolutionKey, Slots.Select(slot => new SheetSlot(
            slot.Notes.Concat(slot.Optional.Where(IsReadable)).OrderBy(note => note.Number).Select(note => new SheetNote(note)).ToList(),
            SlotWidth, slot.SolutionCaption ?? slot.Caption) { EndLine = slot.EndLine }).ToList());

    /// <summary>Dźwięki zapisu.</summary>
    /// <param name="slots">Nuty kolejnych miejsc.</param>
    public IReadOnlyList<NoteSound.ScoreTone> CreateScore(IEnumerable<IReadOnlyList<MusicNote>> slots)
    {
        var written = slots.Where(notes => notes.Count > 0).ToList();
        if (Playback == BuildPlayback.Harmony)
        {
            return DictationPlayback.CreateHarmony(written.SelectMany(notes => notes).ToList(), HarmonyPlayback.AscendingThenTogether);
        }

        var (step, last) = Playback == BuildPlayback.Chords ? (1.1, 1.8) : (0.45, 1.1);
        return written
            .SelectMany((notes, index) => notes.Select(note => new NoteSound.ScoreTone(
                index * step, note.MidiKey, index == written.Count - 1 ? last : step, notes.Count == 1 ? 0.85 : 1.3 / notes.Count)))
            .ToList();
    }

    public IReadOnlyList<NoteSound.ScoreTone> CreateScore() => CreateScore(Slots.Select(slot => slot.Notes));

    internal IReadOnlyList<SheetRow> CreateRows(Tonality key, IReadOnlyList<SheetSlot> slots, string? keySignColor = null) => new SheetRow[]
    {
        new SheetSlotsRow(key, Bass, slots, Range) { KeySignColor = keySignColor, KeySignSpace = Signs == BuildSigns.AtClef ? Tonality.MaxKeySigns : 0 }
    };

    // Bardzo niski dźwięk, którego nie trzeba pisać, tylko utrudniałby czytanie
    private bool IsReadable(MusicNote note) => note.Number >= (Bass ? 9 : 21);
}

/// <summary>Wynik sprawdzenia całego zadania.</summary>
/// <param name="IsKeyRight">Dobre znaki przy kluczu. Zawsze prawda, gdy uczeń ich nie pisze.</param>
public sealed record BuildCheck(bool IsKeyRight, IReadOnlyList<BuildSlotCheck> Slots)
{
    public bool IsRight => IsKeyRight && Slots.All(slot => slot.IsRight);

    /// <summary>Pierwsze miejsce z pomyłką razem z jego numerem.</summary>
    internal (BuildSlotCheck Slot, int Index)? FirstMistake => Slots
        .Select((slot, index) => (Slot: slot, Index: index))
        .Where(item => !item.Slot.IsRight)
        .Select(item => ((BuildSlotCheck, int)?)item)
        .FirstOrDefault();
}

/// <summary>Wynik sprawdzenia jednego miejsca.</summary>
/// <param name="Expected">Dobry zapis w oktawie, w której pisał uczeń.</param>
/// <param name="Written">Nuty ucznia razem z podanymi, od najniższej.</param>
/// <param name="Wrong">Nuty ucznia, których nie ma w dobrym zapisie.</param>
public sealed record BuildSlotCheck(IReadOnlyList<MusicNote> Expected, IReadOnlyList<MusicNote> Written, IReadOnlyList<MusicNote> Wrong)
{
    public bool IsRight => Wrong.Count == 0 && Expected.All(note => Written.Any(note.IsSame));
}
