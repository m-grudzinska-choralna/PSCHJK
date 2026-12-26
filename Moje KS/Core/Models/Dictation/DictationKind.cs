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
    Instruments,
    WriteNotes,
    WriteScale,
    BuildInterval,
    KeyChords,
    BuildChord,
    ResolvedIntervals,
    ReadChords,
    ReadKeys,
    ReadFunctions,
    ReadScales,
    TrueOrFalse,
    WhichNotation,
    SoundOrder,
    SameOrDifferent,
    HowMany,
    RhythmPattern,
    Performance,
    Signs,
    Terms,
    Works,
    WorkElements,
    Dances,
    Voices,
    Epochs,
    EpochSounds,
    WriteCadence,
    CircleOfFifths,
    BarOrder,
    FinishMelody,
    Transposition,
    WriteSequence,
    ReadSequences,
    Singing,
    Tapping,
    FolkInstruments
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
    Chain,

    /// <summary>Seria zadań, w których uczeń pisze na pięciolinii to, co każe polecenie.</summary>
    Construction,

    /// <summary>Seria zadań, w których uczeń zapisuje usłyszane akordy.</summary>
    ChordWriting,

    /// <summary>Seria pytań o to, co jest w nutach. Posłuchać można dopiero po odpowiedzi.</summary>
    Reading,

    /// <summary>Seria zadań, w których uczeń stawia kreski taktowe, łączy nuty belkami i dopisuje wartości.</summary>
    Bars,

    /// <summary>Seria, w której karty dostają numery w takiej kolejności, w jakiej zabrzmiały.</summary>
    Order,

    /// <summary>Śpiewanie z nut: program podaje tonację i tempo, a uczeń sam ocenia się po porównaniu ze wzorem.</summary>
    Singing,

    /// <summary>Wystukiwanie rytmu: program odlicza i mierzy, kiedy uczeń uderza.</summary>
    Tapping
}

/// <summary>Dział z ćwiczeniami: osobna pozycja w menu i ekran wyboru.</summary>
/// <param name="Title">Nazwa w menu i nagłówek ekranu.</param>
public sealed record ExerciseSection(string Title, string Description)
{
    private const string LaterCards = "Szare karty są dla starszych klas, ale możesz spróbować.";

    public static ExerciseSection Dictations { get; } = new("Dyktanda", $"Wybierz klasę w opcjach i rodzaj ćwiczenia. {LaterCards}");

    public static ExerciseSection Theory { get; } = new("Teoria", $"Wybierz klasę w opcjach i ćwiczenie. Piszesz, czytasz nuty i poznajesz znaki, a posłuchać możesz potem. {LaterCards}");

    public static IReadOnlyList<ExerciseSection> All { get; } = new[] { Dictations, Theory };
}

/// <summary>Grupa kafelków na ekranie wyboru.</summary>
public sealed record ExerciseGroup(string Title, ExerciseSection Section)
{
    public static ExerciseGroup Writing { get; } = new("Zapisz, co słyszysz", ExerciseSection.Dictations);
    public static ExerciseGroup Listening { get; } = new("Rozpoznaj ze słuchu", ExerciseSection.Dictations);
    public static ExerciseGroup Comparing { get; } = new("Porównaj i policz", ExerciseSection.Dictations);
    public static ExerciseGroup Performing { get; } = new("Śpiewaj i stukaj", ExerciseSection.Dictations);
    public static ExerciseGroup Building { get; } = new("Zbuduj i zapisz", ExerciseSection.Theory);
    public static ExerciseGroup Reading { get; } = new("Rozpoznaj w zapisie", ExerciseSection.Theory);
    public static ExerciseGroup Knowledge { get; } = new("Wiedza o muzyce", ExerciseSection.Theory);
}

/// <summary>
/// Rodzaj dyktanda, ćwiczenia słuchu albo zadania z teorii. Podział dyktand według programu nauczania kształcenia słuchu PSM I st.
/// w Jeleniej Górze oraz wymagań edukacyjnych dla pierwszego etapu nauczania (dwugłos, zapis znanej piosenki). Rozpoznawanie ze słuchu
/// i zapisywanie obejmują to, co wymienia podstawa programowa, a więc i test CEA w klasie 6.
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
        new(DictationKind.RhythmPattern, "Powtarzany rytm", "Rozpoznaj metrum i zapisz rytm, który ciągle wraca", 5, StudyArea.Rhythm),
        new(DictationKind.WriteCadence, "Zapisz kadencję", "Podpisz funkcje, zapisz bas, górny głos albo akordy", 5, StudyArea.Chords, DictationMode.ChordWriting),
        new(DictationKind.Intervals, "Interwały", "Rozpoznaj 10 zagranych interwałów", 1, StudyArea.Intervals, DictationMode.Series),
        new(DictationKind.Chords, "Trójdźwięki", "Rozpoznaj 10 zagranych akordów", 1, StudyArea.Chords, DictationMode.Series),
        new(DictationKind.Degrees, "Stopnie gamy", "Wskaż, który stopień gamy słyszysz", 1, StudyArea.Scales, DictationMode.Series),
        new(DictationKind.MelodyFeatures, "Cechy melodii", "W górę czy w dół? Na dwa czy na trzy? Dur czy moll?", 1, StudyArea.Melody, DictationMode.Series),
        new(DictationKind.Instruments, "Jaki to instrument?", "Posłuchaj i zgadnij, co gra", 1, StudyArea.Music, DictationMode.Series),
        new(DictationKind.Voices, "Głosy i zespoły", "Sopran czy alt? Kwartet czy orkiestra?", 4, StudyArea.Music, DictationMode.Series),
        new(DictationKind.Performance, "Jak to zagrano?", "Głośno czy cicho, szybko czy wolno, legato czy staccato?", 1, StudyArea.Music, DictationMode.Series),
        new(DictationKind.IntervalChain, "Łańcuszek interwałów", "Zapisz kolejne interwały melodii", 2, StudyArea.Intervals, DictationMode.Chain),
        new(DictationKind.IntervalSearch, "Znajdź interwał", "Wskaż podany interwał w nutach", 2, StudyArea.Intervals, DictationMode.Search),
        new(DictationKind.Scales, "Gamy", "Rozpoznaj dur i odmiany moll", 3, StudyArea.Scales, DictationMode.Series),
        new(DictationKind.Functions, "Funkcje harmoniczne", "Tonika, subdominanta czy dominanta?", 4, StudyArea.Chords, DictationMode.Series),
        new(DictationKind.MelodyEnds, "Początek i koniec", "Jaki interwał zaczyna albo kończy melodię?", 4, StudyArea.Intervals, DictationMode.Series),
        new(DictationKind.Cadences, "Kadencje", "Mała, wielka, zawieszona, plagalna czy zwodnicza?", 5, StudyArea.Chords, DictationMode.Series),
        new(DictationKind.Works, "Faktura i forma", "Co się zmienia? Ile jest głosów? ABA czy rondo?", 4, StudyArea.Music, DictationMode.Series),
        new(DictationKind.Dances, "Tańce narodowe", "Krakowiak, kujawiak, mazur, oberek czy polonez?", 5, StudyArea.Music, DictationMode.Series),
        new(DictationKind.EpochSounds, "Jaka to epoka?", "Barok, klasycyzm czy romantyzm? Posłuchaj i zgadnij", 5, StudyArea.Music, DictationMode.Series),
        new(DictationKind.FolkInstruments, "Instrumenty ludowe", "Dudy, cymbały czy burczybas?", 5, StudyArea.Music, DictationMode.Series),
        new(DictationKind.TrueOrFalse, "Prawda czy fałsz?", "Czy zabrzmiało to, co widzisz w nutach?", 2, StudyArea.Comparing, DictationMode.Series),
        new(DictationKind.WhichNotation, "Który zapis?", "Posłuchaj i wskaż właściwe nuty", 2, StudyArea.Comparing, DictationMode.Series),
        new(DictationKind.SoundOrder, "Jaka kolejność?", "Ponumeruj nuty tak, jak po sobie brzmią", 2, StudyArea.Comparing, DictationMode.Order),
        new(DictationKind.SameOrDifferent, "Takie same czy różne?", "Porównaj dwa trójdźwięki", 2, StudyArea.Comparing, DictationMode.Series),
        new(DictationKind.HowMany, "Ile razy?", "Policz interwały w melodii albo akordy", 2, StudyArea.Comparing, DictationMode.Series),
        new(DictationKind.Singing, "Zaśpiewaj z nut", "Zaśpiewaj melodię, a potem porównaj ją ze wzorem", 1, StudyArea.Singing, DictationMode.Singing),
        new(DictationKind.Tapping, "Wystukaj rytm", "Stukaj równo z pulsem i zobacz, jak poszło", 1, StudyArea.Rhythm, DictationMode.Tapping),
        new(DictationKind.WriteNotes, "Zapisz nuty", "Postaw na pięciolinii nuty o podanych nazwach", 1, StudyArea.Notes, DictationMode.Construction),
        new(DictationKind.WriteScale, "Zapisz gamę", "Durowa i odmiany molowej", 1, StudyArea.Scales, DictationMode.Construction),
        new(DictationKind.BuildInterval, "Zbuduj interwał", "Dopisz nutę, żeby powstał podany interwał", 2, StudyArea.Intervals, DictationMode.Construction),
        new(DictationKind.KeyChords, "Akordy w tonacji", "Triada, D7 z rozwiązaniem i trójdźwięki na stopniach", 2, StudyArea.Chords, DictationMode.Construction),
        new(DictationKind.BuildChord, "Zbuduj trójdźwięk", "Dopisz do podanej nuty resztę akordu", 3, StudyArea.Chords, DictationMode.Construction),
        new(DictationKind.ResolvedIntervals, "Rozwiąż interwał", "Trytony i interwały charakterystyczne", 5, StudyArea.Intervals, DictationMode.Construction),
        new(DictationKind.BarOrder, "Porządek w takcie", "Kreski taktowe, belki i brakujące nuty", 2, StudyArea.Rhythm, DictationMode.Bars),
        new(DictationKind.FinishMelody, "Dokończ melodię", "Do poprzednika dopisz własny następnik", 4, StudyArea.Melody),
        new(DictationKind.Transposition, "Transpozycja", "Przepisz melodię wyżej, niżej albo w innej tonacji", 4, StudyArea.Melody, DictationMode.Construction),
        new(DictationKind.WriteSequence, "Dopisz progresję", "Zobacz, jak wędruje motyw, i pisz dalej", 6, StudyArea.Melody, DictationMode.Construction),
        new(DictationKind.ReadChords, "Trójdźwięki w zapisie", "Nazwij akord, który widzisz", 1, StudyArea.Chords, DictationMode.Reading),
        new(DictationKind.ReadKeys, "Jaka to tonacja?", "Po znakach przy kluczu albo po melodii", 2, StudyArea.Scales, DictationMode.Reading),
        new(DictationKind.ReadFunctions, "Funkcje w zapisie", "Triada, D7 i trójdźwięki na stopniach", 2, StudyArea.Chords, DictationMode.Reading),
        new(DictationKind.ReadScales, "Gamy w zapisie", "Dur czy moll i jaka odmiana?", 3, StudyArea.Scales, DictationMode.Reading),
        new(DictationKind.ReadSequences, "Progresja w zapisie", "Dokąd i o ile przesuwa się motyw?", 6, StudyArea.Melody, DictationMode.Reading),
        new(DictationKind.Signs, "Znaki w nutach", "Jak się nazywają i co oznaczają?", 1, StudyArea.Notes, DictationMode.Reading),
        new(DictationKind.Terms, "Włoskie określenia", "Allegro, dolce, a tempo: co to znaczy?", 3, StudyArea.Music, DictationMode.Reading),
        new(DictationKind.CircleOfFifths, "Koło kwintowe", "Ile znaków ma tonacja i z którą jest spokrewniona?", 4, StudyArea.Scales, DictationMode.Reading),
        new(DictationKind.WorkElements, "Elementy i formy", "Co to jest harmonika, polifonia, rondo?", 4, StudyArea.Music, DictationMode.Reading),
        new(DictationKind.Epochs, "Epoki i kompozytorzy", "Kto, kiedy i co skomponował?", 5, StudyArea.Music, DictationMode.Reading)
    };

    /// <summary>Melodia albo rytm do zapisania, ułożenia, wskazania, zaśpiewania lub wystukania.</summary>
    public bool IsDictation => Mode is DictationMode.Writing or DictationMode.Puzzle or DictationMode.Choice or DictationMode.Singing or DictationMode.Tapping;

    public ExerciseGroup Group => Mode switch
    {
        DictationMode.Construction or DictationMode.Bars => ExerciseGroup.Building,
        DictationMode.ChordWriting => ExerciseGroup.Writing,
        DictationMode.Singing or DictationMode.Tapping => ExerciseGroup.Performing,
        // Zapisuje się tak jak dyktando, ale to, co się samemu ułoży
        _ when Kind == DictationKind.FinishMelody => ExerciseGroup.Building,
        DictationMode.Reading when Kind is DictationKind.Signs or DictationKind.Terms or DictationKind.WorkElements or DictationKind.Epochs
            or DictationKind.CircleOfFifths => ExerciseGroup.Knowledge,
        DictationMode.Reading => ExerciseGroup.Reading,
        _ when Area == StudyArea.Comparing => ExerciseGroup.Comparing,
        _ => IsDictation ? ExerciseGroup.Writing : ExerciseGroup.Listening
    };

    /// <summary>Te dyktanda program przewiduje jako „melodyczne lub rytmiczne”.</summary>
    public bool IsMelodyOrRhythm => Kind is DictationKind.Choice or DictationKind.Puzzle or DictationKind.Gaps or DictationKind.Errors or DictationKind.Memory;

    public string ClassText => FromClass == 1 ? "od klasy 1" : $"od klasy {FromClass}";
}
