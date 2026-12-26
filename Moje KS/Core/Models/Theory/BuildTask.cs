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

/// <summary>Funkcja do wyboru pod akordem.</summary>
/// <param name="Text">Oznaczenie, np. „°S” albo „D7”.</param>
public sealed record BuildSymbol(string Text, string Name);

/// <summary>Melodia nad pięciolinią ucznia, nuta nad nutą. Rytm ma taki sam jak zapis ucznia.</summary>
/// <param name="Tonality">Tonacja, której znaki stoją przy kluczu.</param>
/// <param name="Notes">Po jednej nucie na miejsce.</param>
public sealed record BuildPattern(Tonality Tonality, IReadOnlyList<MusicNote> Notes);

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

    /// <summary>Wartość nuty, gdy zapis ma rytm. Uczeń jej nie wybiera.</summary>
    public int Duration { get; init; } = RhythmicValue.Whole;

    /// <summary>Dolna pięciolinia w zadaniu na dwóch pięcioliniach; null, gdy zadanie ma jedną.</summary>
    public bool? Bass { get; init; }

    /// <summary>Funkcja, którą uczeń ma podpisać akord; null, gdy nie ma czego podpisywać.</summary>
    public string? Symbol { get; init; }

    /// <summary>Wybór oktawy inny niż w całym zadaniu.</summary>
    public BuildOctaves? Octaves { get; init; }

    public bool IsEditable => NeededCount > 0 || Symbol is not null;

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

    // Na dwóch pięcioliniach jest miejsce na wszystkie głosy z ChordProgression, a na więcej brakowałoby wysokości
    private static readonly (int From, int To) UpperStaffRange = (20, 34);
    private static readonly (int From, int To) LowerStaffRange = (9, 20);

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

    // ---- Melodie ----

    /// <summary>Metrum, gdy zapisem jest melodia z rytmem.</summary>
    public Metre? Metre { get; init; }

    /// <summary>Melodia, którą uczeń przepisuje w innym miejscu; null, gdy nie ma czego przepisywać.</summary>
    public BuildPattern? Pattern { get; init; }

    /// <summary>To, czego można posłuchać od początku.</summary>
    public IReadOnlyList<EarPart> Parts { get; init; } = Array.Empty<EarPart>();

    // ---- Zadania ze słuchu ----

    /// <summary>To, co uczeń ma zapisać; null, gdy zadanie jest tylko z teorii.</summary>
    public IReadOnlyList<NoteSound.ScoreTone>? Heard { get; init; }

    /// <summary>Całe rozwiązanie, gdy jest w nim więcej niż w zapisie ucznia, np. wszystkie głosy, a nie sam bas.</summary>
    public IReadOnlyList<SheetRow>? Whole { get; init; }

    /// <summary>Całe rozwiązanie widać także po dobrej odpowiedzi.</summary>
    public bool ShowsWhole { get; init; }

    /// <summary>Funkcje do wyboru pod akordami. Bez nich uczeń pisze nuty.</summary>
    public IReadOnlyList<BuildSymbol> Symbols { get; init; } = Array.Empty<BuildSymbol>();

    /// <summary>Ułatwienia po pierwszej pomyłce, np. sam bas.</summary>
    public IReadOnlyList<EarPart> Aids { get; init; } = Array.Empty<EarPart>();

    /// <summary>Dźwięki zapisu ucznia; null, gdy wystarczą nuty miejsc po kolei.</summary>
    public Func<BuildAnswer, IReadOnlyList<NoteSound.ScoreTone>>? CreateOwnScore { get; init; }

    /// <summary>Po dwa miejsca na akord: górna pięciolinia, a za nią dolna.</summary>
    public bool IsGrandStaff => Slots.Any(slot => slot.Bass is not null);

    /// <summary>Wyjaśnienie pomyłki, które nie podaje całego rozwiązania.</summary>
    public required Func<BuildCheck, string> Explain { get; init; }

    /// <summary>Odpowiedzi do podsumowania „Co już umiem”.</summary>
    public required Func<BuildCheck, IReadOnlyList<StudyAnswer>> CreateResults { get; init; }

    /// <summary>Wysokości, które mieszczą się na pięciolinii, gdy jest ich mniej niż zwykle.</summary>
    public (int From, int To)? VoiceRange { get; init; }

    public (int From, int To) Range => VoiceRange ?? GetRange(Bass);

    /// <summary>Wysokości, na których można pisać w podanym miejscu.</summary>
    public (int From, int To) GetSlotRange(int slot) => Slots[slot].Bass switch
    {
        null => Range,
        true => LowerStaffRange,
        false => UpperStaffRange
    };

    /// <summary>Tonacja, której znaki stoją przy kluczu w rozwiązaniu.</summary>
    public Tonality SolutionKey => Signs == BuildSigns.AtNotes ? Tonality.CMajor : Tonality;

    public static (int From, int To) GetRange(bool bass) => bass ? BassRange : TrebleRange;

    /// <summary>Zapis rozwiązania.</summary>
    public IReadOnlyList<SheetRow> CreateSolution() => Whole ?? CreateStaves(
        SolutionKey, Slots.Select(slot => new SheetSlot(
            slot.Notes.Concat(slot.Optional.Where(IsReadable)).OrderBy(note => note.Number).Select(note => new SheetNote(note)).ToList(),
            SlotWidth, slot.SolutionCaption ?? slot.Caption) { EndLine = slot.EndLine, Duration = slot.Duration }).ToList());

    /// <summary>Dźwięki zapisu.</summary>
    /// <param name="slots">Nuty kolejnych miejsc.</param>
    public IReadOnlyList<NoteSound.ScoreTone> CreateScore(IEnumerable<IReadOnlyList<MusicNote>> slots)
    {
        if (Metre is not null)
        {
            // Puste miejsca nie brzmią, więc zaczęty zapis słychać bez przerw
            return CreateMelody(slots.Zip(Slots).Where(item => item.First.Count > 0).Select(item => (item.First[0], item.Second.Duration)));
        }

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

    /// <summary>Melodia z rytmem, bez odliczania.</summary>
    internal static IReadOnlyList<NoteSound.ScoreTone> CreateMelody(IEnumerable<(MusicNote Note, int Duration)> notes)
    {
        const double quarter = 0.55;
        var tones = new List<NoteSound.ScoreTone>();
        var start = 0;
        foreach (var (note, duration) in notes)
        {
            tones.Add(new NoteSound.ScoreTone(start * quarter / RhythmicValue.Quarter, note.MidiKey, duration * quarter / RhythmicValue.Quarter, 0.85));
            start += duration;
        }

        return tones;
    }

    public IReadOnlyList<NoteSound.ScoreTone> CreateScore() => Heard ?? CreateScore(Slots.Select(slot => slot.Notes));

    /// <summary>Zapis ucznia, a nad nim melodia do przepisania.</summary>
    internal IReadOnlyList<SheetRow> CreateRows(Tonality key, IReadOnlyList<SheetSlot> slots, string? keySignColor = null)
    {
        var staves = CreateStaves(key, slots, keySignColor);
        return Pattern is not { } pattern ? staves : staves
            .Prepend(CreateStaff(pattern.Tonality, slots.Zip(pattern.Notes, (slot, note) => new SheetSlot(new[] { new SheetNote(note) }, slot.Width)
            {
                EndLine = slot.EndLine,
                Duration = slot.Duration
            }).ToList()))
            .ToList();
    }

    private SheetSlotsRow CreateStaff(Tonality key, IReadOnlyList<SheetSlot> slots, string? keySignColor = null) => new(key, Bass, slots, Range)
    {
        KeySignColor = keySignColor,
        // Nuty obu melodii stoją jedna pod drugą, choć znaków przy kluczu jest różnie
        KeySignSpace = Signs == BuildSigns.AtClef ? Tonality.MaxKeySigns
            : Pattern is null ? 0
            : Math.Max(Pattern.Tonality.KeySignLetters.Count, Tonality.KeySignLetters.Count),
        Metre = Metre,
        HasCaptions = Metre is null
    };

    private IReadOnlyList<SheetRow> CreateStaves(Tonality key, IReadOnlyList<SheetSlot> slots, string? keySignColor = null) => IsGrandStaff
        ? new SheetRow[]
        {
            new SheetSlotsRow(key, Bass: false, slots.Where((_, index) => index % 2 == 0).ToList(), UpperStaffRange) { Staff = SheetGrandStaff.Upper },
            new SheetSlotsRow(key, Bass: true, slots.Where((_, index) => index % 2 == 1).ToList(), LowerStaffRange) { Staff = SheetGrandStaff.Lower }
        }
        : new SheetRow[] { CreateStaff(key, slots, keySignColor) };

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
    /// <summary>Funkcja podpisana przez ucznia.</summary>
    public string? Symbol { get; init; }

    /// <summary>Zawsze prawda, gdy uczeń nie podpisuje akordów.</summary>
    public bool IsSymbolRight { get; init; } = true;

    public bool IsRight => IsSymbolRight && Wrong.Count == 0 && Expected.All(note => Written.Any(note.IsSame));
}
