using System.Collections.Generic;

namespace KsztalcenieSluchu.Models;

public enum DictationKind
{
    Rhythm,
    Melody,
    MelodyRhythm,
    Memory,
    Gaps,
    Errors,
    Puzzle,
    Choice,
    TwoVoices,
    Song,
    Intervals,
    Chords
}

/// <summary>
/// Rodzaj dyktanda. Podział według programu nauczania kształcenia słuchu PSM I st. w Jeleniej Górze oraz wymagań edukacyjnych
/// dla pierwszego etapu nauczania (dwugłos, zapis znanej piosenki).
/// </summary>
/// <param name="FromClass">Klasa cyklu sześcioletniego, od której program przewiduje to dyktando.</param>
public sealed record DictationKindInfo(DictationKind Kind, string Title, string Description, int FromClass)
{
    public static IReadOnlyList<DictationKindInfo> All { get; } = new DictationKindInfo[]
    {
        new(DictationKind.Choice, "Która melodia?", "Posłuchaj i wskaż właściwy zapis", 1),
        new(DictationKind.Puzzle, "Układanka", "Ustaw pomieszane takty w dobrej kolejności", 1),
        new(DictationKind.Gaps, "Uzupełnianka", "Dopisz brakujące takty", 1),
        new(DictationKind.Rhythm, "Rytmiczne", "Zapisz sam rytm", 1),
        new(DictationKind.Melody, "Melodyczne", "Zapisz same wysokości dźwięków", 1),
        new(DictationKind.MelodyRhythm, "Melodyczno-rytmiczne", "Zapisz melodię razem z rytmem", 2),
        new(DictationKind.Errors, "Znajdź błędy", "Popraw nuty, które brzmią inaczej", 2),
        new(DictationKind.Song, "Znana piosenka", "Zapisz z pamięci melodię, którą znasz", 3),
        new(DictationKind.Memory, "Pamięciowe", "Posłuchaj, zapamiętaj i dopiero zapisz", 4),
        new(DictationKind.TwoVoices, "Dwugłosowe", "Słychać dwa głosy, dopisz jeden z nich", 4),
        new(DictationKind.Intervals, "Interwały", "Rozpoznaj 10 zagranych interwałów", 1),
        new(DictationKind.Chords, "Trójdźwięki", "Rozpoznaj 10 zagranych akordów", 1)
    };

    public string ClassText => FromClass == 1 ? "od klasy 1" : $"od klasy {FromClass}";
}
