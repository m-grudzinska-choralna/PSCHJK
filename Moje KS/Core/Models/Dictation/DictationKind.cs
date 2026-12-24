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
    Chords,
    Scales,
    Degrees,
    Functions,
    Cadences,
    MelodyFeatures,
    IntervalChain,
    IntervalSearch,
    MelodyEnds,
    Instruments
}

/// <summary>Sposób odpowiadania.</summary>
public enum DictationMode
{
    /// <summary>Zapis nutami.</summary>
    Writing,

    /// <summary>Układanie taktów.</summary>
    Puzzle,

    /// <summary>Wybór jednego z kilku zapisów.</summary>
    Choice,

    /// <summary>Seria pytań z odpowiedziami do wyboru.</summary>
    Series,

    /// <summary>Seria, w której odpowiedzią są dwie nuty wskazane w melodii.</summary>
    Search,

    /// <summary>Zapis kolejnych interwałów symbolami.</summary>
    Chain
}

/// <summary>
/// Rodzaj dyktanda albo ćwiczenia słuchu. Podział według programu nauczania kształcenia słuchu PSM I st. w Jeleniej Górze oraz wymagań
/// edukacyjnych dla pierwszego etapu nauczania (dwugłos, zapis znanej piosenki). Rozpoznawanie ze słuchu obejmuje to, co wymienia
/// podstawa programowa, a więc i test CEA w klasie 6.
/// </summary>
/// <param name="FromClass">Klasa cyklu sześcioletniego, od której program przewiduje to ćwiczenie.</param>
/// <param name="Area">Dział na ekranie „Co już umiem”.</param>
public sealed record DictationKindInfo(
    DictationKind Kind, string Title, string Description, int FromClass, StudyArea Area, DictationMode Mode = DictationMode.Writing)
{
    public static IReadOnlyList<DictationKindInfo> All { get; } = new DictationKindInfo[]
    {
        new(DictationKind.Choice, "Która melodia?", "Posłuchaj i wskaż właściwy zapis", 1, StudyArea.Melody, DictationMode.Choice),
        new(DictationKind.Puzzle, "Układanka", "Ustaw pomieszane takty w dobrej kolejności", 1, StudyArea.Melody, DictationMode.Puzzle),
        new(DictationKind.Gaps, "Uzupełnianka", "Dopisz brakujące takty", 1, StudyArea.Melody),
        new(DictationKind.Rhythm, "Rytmiczne", "Zapisz sam rytm", 1, StudyArea.Rhythm),
        new(DictationKind.Melody, "Melodyczne", "Zapisz same wysokości dźwięków", 1, StudyArea.Melody),
        new(DictationKind.MelodyRhythm, "Melodyczno-rytmiczne", "Zapisz melodię razem z rytmem", 2, StudyArea.Melody),
        new(DictationKind.Errors, "Znajdź błędy", "Popraw nuty, które brzmią inaczej", 2, StudyArea.Melody),
        new(DictationKind.Song, "Znana piosenka", "Zapisz z pamięci melodię, którą znasz", 3, StudyArea.Melody),
        new(DictationKind.Memory, "Pamięciowe", "Posłuchaj, zapamiętaj i dopiero zapisz", 4, StudyArea.Melody),
        new(DictationKind.TwoVoices, "Dwugłosowe", "Słychać dwa głosy, dopisz jeden z nich", 4, StudyArea.Melody),
        new(DictationKind.Intervals, "Interwały", "Rozpoznaj 10 zagranych interwałów", 1, StudyArea.Intervals, DictationMode.Series),
        new(DictationKind.Chords, "Trójdźwięki", "Rozpoznaj 10 zagranych akordów", 1, StudyArea.Chords, DictationMode.Series),
        new(DictationKind.Degrees, "Stopnie gamy", "Wskaż, który stopień gamy słyszysz", 1, StudyArea.Scales, DictationMode.Series),
        new(DictationKind.MelodyFeatures, "Cechy melodii", "W górę czy w dół? Na dwa czy na trzy? Dur czy moll?", 1, StudyArea.Melody, DictationMode.Series),
        new(DictationKind.Instruments, "Jaki to instrument?", "Posłuchaj i zgadnij, co gra", 1, StudyArea.Music, DictationMode.Series),
        new(DictationKind.IntervalChain, "Łańcuszek interwałów", "Zapisz kolejne interwały melodii", 2, StudyArea.Intervals, DictationMode.Chain),
        new(DictationKind.IntervalSearch, "Znajdź interwał", "Wskaż podany interwał w nutach", 2, StudyArea.Intervals, DictationMode.Search),
        new(DictationKind.Scales, "Gamy", "Rozpoznaj dur i odmiany moll", 3, StudyArea.Scales, DictationMode.Series),
        new(DictationKind.Functions, "Funkcje harmoniczne", "Tonika, subdominanta czy dominanta?", 4, StudyArea.Chords, DictationMode.Series),
        new(DictationKind.MelodyEnds, "Początek i koniec", "Jaki interwał zaczyna albo kończy melodię?", 4, StudyArea.Intervals, DictationMode.Series),
        new(DictationKind.Cadences, "Kadencje", "Mała, wielka, zawieszona, plagalna czy zwodnicza?", 5, StudyArea.Chords, DictationMode.Series)
    };

    /// <summary>Uczeń rozpoznaje, a nie zapisuje melodii.</summary>
    public bool IsRecognition => Mode is DictationMode.Series or DictationMode.Search or DictationMode.Chain;

    /// <summary>Te dyktanda program przewiduje jako „melodyczne lub rytmiczne”.</summary>
    public bool IsMelodyOrRhythm => Kind is DictationKind.Choice or DictationKind.Puzzle or DictationKind.Gaps or DictationKind.Errors or DictationKind.Memory;

    public string ClassText => FromClass == 1 ? "od klasy 1" : $"od klasy {FromClass}";
}
