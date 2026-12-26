using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>
/// Dyktanda, rozpoznawanie ze słuchu i zadania z teorii: wybór rodzaju, słuchanie, zapis i sprawdzanie. Opcje, serie pytań, łańcuszek
/// interwałów i zadania na pięciolinii są w osobnych częściach klasy.
/// </summary>
public partial class DictationViewModel : ViewModelBase
{
    /// <summary>Wymagania dla klasy 6: „zapis po trzy- lub czterokrotnej prezentacji”.</summary>
    private const int MemoryPlays = 4;
    private const int StarsForFirstTry = 3;

    private readonly Random _random = new();
    private readonly DictationGenerator _generator = new();
    private readonly ReviewViewModel _review;
    private readonly StudyViewModel _study;
    private readonly StudyResults _results;
    private readonly OwnDictationBook _own;
    private Dictation? _dictation;

    /// <summary>Dyktando razem z rozwiązaniem. Ekran go nie pokazuje, ale testy muszą je znać.</summary>
    internal Dictation? Dictation => _dictation;

    /// <summary>To, co zabrzmiało ostatnio.</summary>
    internal IReadOnlyList<NoteSound.ScoreTone>? LastScore { get; private set; }

    private DictationAnswer? _answer;
    private int _mistakenBars;
    private bool _isEdited;
    private CancellationTokenSource? _playback;
    private int _checks;
    private bool _isLoading = true;

    /// <param name="review">Zbiera gwiazdki i naklejki, wspólne z „Nauką z sową”.</param>
    /// <param name="study">Zakres materiału wspólny z „Rozpoznawaniem”.</param>
    /// <param name="results">Wyniki do ekranu „Co już umiem”.</param>
    /// <param name="book">Zestawy od nauczyciela, które uczeń już rozwiązał.</param>
    /// <param name="own">Dyktanda nauczyciela, wczytane z plików albo z linków.</param>
    public DictationViewModel(
        ReviewViewModel review, StudyViewModel? study = null, StudyResults? results = null, WorksheetBook? book = null, OwnDictationBook? own = null)
    {
        _own = own ?? OwnDictationBook.Load();
        _own.Changed += OnOwnChanged;
        _review = review;
        _study = study ?? new StudyViewModel();
        _results = results ?? new StudyResults();
        Exam = new ExamViewModel(_results, review, book);
        Kinds = DictationKindInfo.All.Select(info => new DictationKindTile(info, Open)).ToList();
        Ratings = CreateRatings();
        ApplyLevel();
        _isLoading = false;
        _study.LevelChanged += OnLevelChanged;
        SampledInstruments.LoadingFinished += OnRecordingsLoadingFinished;
        ConnectExam();
    }

    internal IReadOnlyList<DictationKindTile> Kinds { get; }

    /// <summary>Dział otwarty z menu.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Groups))]
    private ExerciseSection _section = ExerciseSection.Dictations;

    public IReadOnlyList<ExerciseGroupTiles> Groups => Kinds
        .Where(tile => tile.Info.Group.Section == Section)
        .GroupBy(tile => tile.Info.Group)
        .Select(group => new ExerciseGroupTiles(group.Key.Title, group.ToList()))
        .ToList();

    /// <summary>Wyłącza melodyjki po odpowiedzi i samoczynne granie pytań. Dyktanda grają zawsze, bo bez dźwięku nie mają sensu.</summary>
    public bool IsSoundEnabled { get; set; } = true;

    /// <summary>Ekran wyboru rodzaju dyktanda.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsExercise))]
    private bool _isGallery = true;

    public bool IsExercise => !IsGallery && !IsExamPage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(IsWriting), nameof(IsPuzzle), nameof(IsChoice), nameof(IsSeries), nameof(IsSearch), nameof(IsChain), nameof(IsConstruction), nameof(IsChordWriting), nameof(IsBars),
        nameof(IsReading), nameof(IsOrder), nameof(IsComparing), nameof(IsKnowledge), nameof(IsTheory), nameof(HasTopics), nameof(TopicsTitle),
        nameof(IsMelodyShown), nameof(IsScored), nameof(HasCheckButton), nameof(HasClearButton), nameof(HasRemoveButton), nameof(RemoveButtonText),
        nameof(IsMaterialVisible), nameof(IsTonalityVisible), nameof(IsTonicVisible), nameof(IsMetreVisible), nameof(IsBarCountVisible),
        nameof(IsFirstNoteVisible), nameof(IsRhythmAsMelodyVisible), nameof(IsVoiceVisible), nameof(IsSongVisible), nameof(IsSlowerVisible),
        nameof(IsWrittenSoundVisible), nameof(IsPulseVisible), nameof(IsVariantVisible), nameof(IsPattern), nameof(IsConsequent), nameof(IsTransposition), nameof(IsWrittenSequence), nameof(IsSinging), nameof(IsTapping), nameof(IsPerforming), nameof(IsSolmizationVisible), nameof(IsCompact), nameof(SolutionTitle), nameof(SolutionButtonText), nameof(BassText), nameof(PlayButtonText))]
    private DictationKindInfo _kind = DictationKindInfo.All[0];

    public bool IsPuzzle => Kind.Mode == DictationMode.Puzzle;
    public bool IsChoice => Kind.Mode == DictationMode.Choice;

    /// <summary>Seria pytań z odpowiedziami na kartach.</summary>
    public bool IsSeries => Kind.Mode is DictationMode.Series or DictationMode.Reading or DictationMode.Order;

    /// <summary>Seria, w której karty układa się w kolejności.</summary>
    public bool IsOrder => Kind.Mode == DictationMode.Order;

    public bool IsSearch => Kind.Mode == DictationMode.Search;
    public bool IsChain => Kind.Mode == DictationMode.Chain;

    /// <summary>Zadanie do napisania na pięciolinii, z teorii albo ze słuchu.</summary>
    public bool IsConstruction => Kind.Mode is DictationMode.Construction or DictationMode.ChordWriting;

    /// <summary>Uczeń zapisuje akordy, które słyszy.</summary>
    public bool IsChordWriting => Kind.Mode == DictationMode.ChordWriting;
    public bool IsReading => Kind.Mode == DictationMode.Reading;

    /// <summary>Porównywanie i liczenie: na kartach albo obok nich mogą być nuty.</summary>
    public bool IsComparing => Kind.Group == ExerciseGroup.Comparing;
    public bool IsKnowledge => Kind.Group == ExerciseGroup.Knowledge;

    /// <summary>Ćwiczenie z działu „Teoria”: uczeń pisze albo czyta nuty, a dźwięk tylko pomaga.</summary>
    public bool IsTheory => IsConstruction || IsReading || IsBars;

    /// <summary>Dyktando zapisywane nutami.</summary>
    public bool IsWriting => Kind.Mode == DictationMode.Writing;

    /// <summary>Dyktando z melodią albo rytmem w taktach.</summary>
    public bool IsScored => Kind.IsDictation;

    /// <summary>W małym oknie przyciski i napisy maleją, a treść zaczyna się u góry.</summary>
    public bool IsCompact => !Kind.IsDictation || IsPerforming;

    /// <summary>Seria pytań albo zadań z wybranych pozycji listy „Pytaj o”.</summary>
    public bool HasTopics => IsSeries || IsSearch || IsConstruction || IsBars;

    /// <summary>Nuty bez możliwości wpisywania: szukanie interwału i łańcuszek.</summary>
    public bool IsMelodyShown => IsSearch || IsChain;

    public bool HasClearButton => !IsExamReview && (IsWriting || IsPuzzle || IsChain || IsConstruction || IsOrder || IsBars);
    public bool HasCheckButton => HasClearButton && !IsExam;
    public bool HasRemoveButton => !IsExamReview && (IsWriting || IsChain || IsConstruction);
    public string RemoveButtonText => IsChain ? "Usuń interwał" : HasSymbols ? "Usuń funkcję" : "Usuń nutę";

    [ObservableProperty]
    private string _message = string.Empty;

    [ObservableProperty]
    private MascotMood _mood;

    /// <summary>Tonacja, metrum i liczba taktów albo postęp serii.</summary>
    [ObservableProperty]
    private string _details = string.Empty;

    [ObservableProperty]
    private IReadOnlyList<SheetRow>? _rows;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSolution), nameof(IsSolutionBelow), nameof(Signatures), nameof(HasOwnPlayback))]
    private IReadOnlyList<SheetRow>? _solutionRows;

    public bool HasSolution => SolutionRows is not null;

    /// <summary>Rozwiązanie zadania z teorii stoi obok zapisu ucznia, a wszystkich innych ćwiczeń pod spodem.</summary>
    public bool IsSolutionBelow => HasSolution && !IsConstruction && !IsCircleShown;

    [ObservableProperty]
    private IReadOnlyList<DictationFragment> _fragments = Array.Empty<DictationFragment>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PlayButtonText))]
    [NotifyCanExecuteChangedFor(nameof(TogglePlaybackCommand))]
    private bool _isPlaying;

    public string PlayButtonText => IsPlayLimited ? IsPlaying ? "Słuchaj…" : "▶  Posłuchaj"
        : IsPlaying ? "■  Zatrzymaj"
        : IsConstruction && !IsChordWriting && !IsFinished ? "▶  Mój zapis"
        : HasTopics ? "▶  Posłuchaj"
        : IsSinging ? _singingStep == SingingStep.Comparing ? "▶  Wzór" : "▶  Odliczanie"
        : IsTapping ? _tapTask?.IsByEar == true ? "▶  Posłuchaj" : "▶  Wzór"
        : IsConsequent ? IsFinished ? "▶  Przykład" : "▶  Poprzednik"
        : "▶  Całość";

    [ObservableProperty]
    private string _playsText = string.Empty;

    private int _plays;

    /// <summary>W dyktandzie pamięciowym słucha się najwyżej cztery razy, tylko przed pisaniem i zawsze w całości.</summary>
    private bool CanListen => IsExamRunning ? _example!.PlaysLeft > 0
        : !Kind.IsDictation
        ? GetRecognitionScore() is not null
        : IsPattern ? _pattern is not null
        : _dictation is not null && (Kind.Kind != DictationKind.Memory || IsFinished || (_plays < MemoryPlays && _answer?.IsStarted != true));

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(IsPaletteVisible), nameof(AreIntervalKeysVisible), nameof(IsTaskPaletteVisible), nameof(AreBarValuesVisible), nameof(IsEditing), nameof(HasOwnPlayback),
        nameof(PlayButtonText), nameof(IsNextReady), nameof(IsRatingVisible), nameof(HasSingingStep), nameof(IsSingingStepMain), nameof(TapText), nameof(IsTapMain), nameof(AreNotesShown))]
    [NotifyCanExecuteChangedFor(nameof(CheckCommand), nameof(ShowSolutionCommand), nameof(RemoveCommand), nameof(ClearCommand))]
    private bool _isFinished;

    public bool IsEditing => !IsFinished;
    public bool IsPaletteVisible => IsWriting && !IsFinished && !NeedsMetre;
    public bool AreIntervalKeysVisible => IsChain && !IsFinished;

    /// <summary>Po sprawdzeniu można porównać swój zapis z dyktandem albo z rozwiązaniem.</summary>
    public bool HasOwnPlayback => !IsExamRunning && !(IsExam && Exam.IsKey) && (IsChordWriting ? _work?.IsStarted == true : IsConstruction ? HasSolution : IsConsequent ? _answer?.IsStarted == true : (IsWriting || IsChain) && (_checks > 0 || IsFinished));

    public string NextButtonText => IsExam ? !Exam.IsLastExample ? "Dalej" : Exam.IsRunning ? Exam.FinishText : Exam.IsKey ? "Zamknij" : "Wyniki"
        : !HasTopics ? "Następne" : IsFinished && _questionNumber >= SeriesLength ? "Nowa seria" : "Dalej";

    [ObservableProperty]
    private IReadOnlyList<DictationValueOption> _values = Array.Empty<DictationValueOption>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PitchKeys))]
    private IReadOnlyList<DictationPitchOption> _pitches = Array.Empty<DictationPitchOption>();

    /// <summary>Przyciski dźwięków i zaraz za nimi, w tym samym rzędzie, przyciski znaków.</summary>
    public IReadOnlyList<object> PitchKeys => !AreSignsVisible
        ? Pitches
        : Pitches.Append<object>(new DictationSignOption(IsSharp: true, RaiseNoteCommand)).Append(new DictationSignOption(IsSharp: false, LowerNoteCommand)).ToList();

    [ObservableProperty]
    private bool _areValuesVisible;

    [ObservableProperty]
    private bool _arePitchesVisible;

    /// <summary>Takt, który uczeń właśnie zapisuje albo poprawia.</summary>
    public int? ActiveBar => IsPaletteVisible ? _answer?.ActiveBar : null;

    /// <summary>Uczeń może połączyć nuty łukiem.</summary>
    [ObservableProperty]
    private bool _isTieVisible;

    /// <summary>Od zaznaczonej nuty, a bez zaznaczenia od ostatniej, prowadzi łuk.</summary>
    [ObservableProperty]
    private bool _isTied;

    /// <summary>Krzyżyk i bemol są potrzebne tylko w tonacjach molowych z podwyższonym VII stopniem.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PitchKeys))]
    private bool _areSignsVisible;

    [ObservableProperty]
    private IReadOnlyList<DictationCard> _pool = Array.Empty<DictationCard>();

    [ObservableProperty]
    private IReadOnlyList<DictationCard> _placed = Array.Empty<DictationCard>();

    [ObservableProperty]
    private IReadOnlyList<DictationCard> _choices = Array.Empty<DictationCard>();

    /// <summary>Wejście do działu: zawsze zaczyna się od wyboru rodzaju.</summary>
    public void ShowSection(ExerciseSection section)
    {
        ShowGallery();
        Section = section;
    }

    [RelayCommand]
    private void ShowGallery()
    {
        StopPlayback();
        IsGallery = true;
        HideExam();
    }

    /// <summary>Otwiera ćwiczenie polecone na ekranie „Co już umiem”.</summary>
    /// <param name="isRhythmOnly">Sam rytm w dyktandzie, które ma dwa warianty.</param>
    public void Practise(DictationKindInfo info, bool isRhythmOnly)
    {
        ShowSection(info.Group.Section);
        if (info.IsMelodyOrRhythm)
        {
            IsRhythmOnly = isRhythmOnly;
        }

        Open(info);
    }

    private void Open(DictationKindInfo info) => Open(info, own: null);

    private void Open(DictationKindInfo info, OwnDictation? own)
    {
        HideExam();
        _isLoading = true;
        Kind = info;
        PrepareKind();
        PrepareOwn(own);
        _isLoading = false;
        IsGallery = false;
        StartNew();
    }

    /// <summary>Usuwa z ekranu poprzednie pytanie albo dyktando.</summary>
    private void ResetExercise()
    {
        _checks = 0;
        _plays = 0;
        _isMarked = false;
        _isEdited = false;
        _dictation = null;
        _pattern = null;
        _answer = null;
        _chain = null;
        _question = null;
        _search = null;
        _task = null;
        _work = null;
        _barTask = null;
        _barWork = null;
        _singing = null;
        _tapTask = null;
        _tapCheck = null;
        _hasNames = false;
        _isRated = false;
        Circle = null;
        Rows = null;
        SolutionRows = null;
        Fragments = Array.Empty<DictationFragment>();
        Choices = Pool = Placed = Array.Empty<DictationCard>();
        Comment = string.Empty;
        IsFinished = false;
        Mood = MascotMood.Asking;
    }

    /// <summary>Zaczęła się nowa seria: z menu, po ostatnim pytaniu poprzedniej albo po zmianie opcji.</summary>
    public event Action? Started;

    /// <summary>Nowe dyktando albo nowa seria pytań według opcji.</summary>
    private void StartNew()
    {
        // Zmiana klasy przy zasadach albo wynikach testu niczego nie zaczyna
        if (_isLoading || !IsExercise || IsExam)
        {
            return;
        }

        StopPlayback();
        ResetExercise();
        if (HasTopics)
        {
            StartSeries();
            Started?.Invoke();
            return;
        }

        if (IsChain)
        {
            StartChain();
            return;
        }

        if (IsSinging)
        {
            StartSinging();
            return;
        }

        if (IsTapping)
        {
            StartTapping();
            return;
        }

        Dictation dictation;
        try
        {
            dictation = _generator.Create(new DictationRequest(
                Kind.Kind, SelectedLevel, SelectedTonality?.Value, SelectedMetre?.Value, SelectedBarCount ?? SelectedLevel.DefaultBars, IsBass,
                IsCurrentRhythmOnly && !IsPattern, WritesUpper, SelectedSong?.Value, HasFeatures: true, IsVariantVisible ? SelectedVariant?.Value : null)
            {
                Own = Own
            });
        }
        catch (NoMaterialException)
        {
            ShowNoMaterial();
            Message = IsOwn ? NoOwnMaterial : Message;
            return;
        }

        if (IsPattern)
        {
            StartPattern(dictation);
            NotifyState();
            return;
        }

        _dictation = dictation;
        CreateFragments(dictation);
        Details = Describe(dictation, hasVariant: false);
        if (IsPuzzle)
        {
            StartPuzzle(dictation);
        }
        else if (IsChoice)
        {
            StartChoice(dictation);
        }
        else
        {
            StartWriting(dictation, IsConsequent
                ? DictationAnswer.CreateConsequent(dictation, GiveStart)
                : DictationAnswer.Create(dictation, GiveFirstNote && !dictation.IsRhythmOnly, _random));
        }

        NotifyState();
    }

    internal const string NoMaterial =
        "Z tego zakresu nie da się ułożyć takiego ćwiczenia. Dodaj materiał przyciskiem „Zmień ten zakres” albo wybierz inne opcje.";

    internal const string NoOwnMaterial = "Z tej melodii nie da się ułożyć takiego ćwiczenia. Wybierz inne ćwiczenie albo dyktando.";

    /// <summary>Puste ćwiczenie z wyjaśnieniem: własny zakres ma za mało materiału, np. sam jeden rytm do układanki.</summary>
    private void ShowNoMaterial()
    {
        Rows = null;
        Fragments = Array.Empty<DictationFragment>();
        Choices = Pool = Placed = Array.Empty<DictationCard>();
        Slots = Array.Empty<IntervalSlot>();
        IntervalKeys = Array.Empty<IntervalKeyPair>();
        AreValuesVisible = ArePitchesVisible = AreSignsVisible = IsTieVisible = false;
        Details = Comment = string.Empty;
        Message = NoMaterial;
        NotifyState();
    }

    /// <param name="hasVariant">Odmianę moll uczeń ma usłyszeć, więc jej nazwa pojawia się dopiero po odpowiedzi.</param>
    private static string Describe(Dictation dictation, bool hasVariant) =>
        (dictation.IsRhythmOnly ? string.Empty : $"{dictation.Tonality}{(hasVariant && dictation.Variant is { } variant ? $" {variant.Name}" : string.Empty)} · ")
        + $"{dictation.Metre} · {DescribeBars(dictation.NumberedBars)}" + (dictation.Upbeat > 0 ? " z przedtaktem" : string.Empty);

    private static string DescribeBars(int count) => count switch { 1 => "1 takt", 2 or 3 or 4 => $"{count} takty", _ => $"{count} taktów" };

    private void CreateFragments(Dictation dictation)
    {
        var count = dictation.NumberedBars;
        var upbeatBars = dictation.Bars.Count - count;
        if (Kind.Kind is DictationKind.Memory or DictationKind.FinishMelody)
        {
            Fragments = Array.Empty<DictationFragment>();
            return;
        }

        // Dłuższe ma tylko nauczyciel. Osiem przycisków zabrałoby w niskim oknie miejsce na nuty
        var length = count <= 3 ? 1 : count <= 8 ? 2 : 4;
        Fragments = Enumerable.Range(0, (count + length - 1) / length)
            .Select(index => (First: index * length, Count: Math.Min(length, count - index * length)))
            .Select(part => new DictationFragment(
                part.Count == 1 ? $"Takt {part.First + 1}" : $"Takty {part.First + 1}–{part.First + part.Count}",
                // Przedtakt należy do pierwszego fragmentu
                () => _ = part.First == 0 ? PlayBars(0, part.Count + upbeatBars) : PlayBars(part.First + upbeatBars, part.Count)))
            .ToList();
    }

    private void NotifyState()
    {
        PlaysText = IsExamRunning ? IsPlayLimited ? $"Zostało odsłuchań: {_example!.PlaysLeft}" : string.Empty
            : Kind.Kind != DictationKind.Memory || IsFinished || _dictation is null ? string.Empty
            : _answer?.IsStarted == true ? "Teraz piszesz z pamięci"
            : $"Zostało odsłuchań: {MemoryPlays - _plays}";
        OnPropertyChanged(nameof(NextButtonText));
        OnPropertyChanged(nameof(IsNextReady));
        OnPropertyChanged(nameof(IsSheetShown));
        OnPropertyChanged(nameof(IsSheetWide));
        OnPropertyChanged(nameof(Source));
        OnPropertyChanged(nameof(HasSource));
        OnPropertyChanged(nameof(HasOwnPlayback));
        OnPropertyChanged(nameof(IsPaletteVisible));
        OnPropertyChanged(nameof(ArePatternMetresVisible));
        OnPropertyChanged(nameof(AreIntervalKeysVisible));
        OnPropertyChanged(nameof(IsTaskPaletteVisible));
        OnPropertyChanged(nameof(HasSymbols));
        OnPropertyChanged(nameof(RemoveButtonText));
        OnPropertyChanged(nameof(AreDoubleSignsVisible));
        OnPropertyChanged(nameof(AreKeySignsVisible));
        OnPropertyChanged(nameof(SelectedSign));
        OnPropertyChanged(nameof(PlayButtonText));
        OnPropertyChanged(nameof(AreNotesShown));
        OnPropertyChanged(nameof(CanLookAgain));
        OnPropertyChanged(nameof(CanTap));
        OnPropertyChanged(nameof(HasTwoHands));
        OnPropertyChanged(nameof(RightPadText));
        OnPropertyChanged(nameof(IsRatingVisible));
        OnPropertyChanged(nameof(HasSingingStep));
        OnPropertyChanged(nameof(CanUseMicrophone));
        OnPropertyChanged(nameof(SingingStepText));
        TogglePlaybackCommand.NotifyCanExecuteChanged();
        NextCommand.NotifyCanExecuteChanged();
        CheckCommand.NotifyCanExecuteChanged();
        ShowSolutionCommand.NotifyCanExecuteChanged();
        RemoveCommand.NotifyCanExecuteChanged();
        ClearCommand.NotifyCanExecuteChanged();
    }

    // ---- Słuchanie ----

    [RelayCommand(CanExecute = nameof(CanTogglePlayback), AllowConcurrentExecutions = true)]
    private async Task TogglePlayback()
    {
        if (IsPlaying && !IsPlayLimited)
        {
            StopPlayback();
            return;
        }

        if (IsExamRunning)
        {
            await PlayExample(_example!);
            return;
        }

        if (GetRecognitionScore() is { } score)
        {
            await PlayForRecognition(score);
        }
        else if (_singing is not null)
        {
            await PlaySinging();
        }
        else if (_tapTask is { } tapTask)
        {
            await Play(tapTask.CreateModel(Tempo));
        }
        else if (_pattern is { } melody)
        {
            await Play(CreatePatternScore(melody));
        }
        else if (_dictation is { } dictation)
        {
            await PlayBars(0, GetPlayedBars(dictation));
        }
    }

    private bool CanTogglePlayback() => IsPlayLimited ? !IsPlaying && CanListen : IsPlaying || CanListen;

    /// <summary>To, co słychać w rozpoznawaniu i w zadaniach; null w dyktandach i wtedy, gdy nie ma jeszcze pytania.</summary>
    private IReadOnlyList<NoteSound.ScoreTone>? GetRecognitionScore() => Kind.Mode switch
    {
        DictationMode.Series or DictationMode.Order when !IsHeardLater => _question?.Score,
        DictationMode.Series or DictationMode.Reading => IsFinished && _question?.Score is { Count: > 0 } score ? score : null,
        DictationMode.Search when _search is { } search =>
            EarScore.CreateBars(search.Melody.Bars, search.Melody.Metre, ExerciseLevel.DefaultTempo + 12),
        DictationMode.Chain when _chain is { } chain => CreateChainScore(chain.Notes),
        DictationMode.Construction => CreateTaskScore(isOwn: !IsFinished),
        DictationMode.ChordWriting => CreateTaskScore(isOwn: false),
        DictationMode.Bars => IsFinished ? _barTask?.CreateScore() : null,
        _ => null
    };

    private Task PlayForRecognition(IReadOnlyList<NoteSound.ScoreTone> score)
    {
        const double slowdown = 1.4;
        return Play(IsSlower && IsSlowerVisible
            ? score.Select(tone => tone with { Start = tone.Start * slowdown, Seconds = tone.Seconds * slowdown }).ToList()
            : score);
    }

    private async Task PlayBars(int first, int count)
    {
        if (_dictation is not { } dictation || !CanListen)
        {
            return;
        }

        _plays++;
        NotifyState();
        await Play(CreateScore(_singing?.Sung ?? dictation, first, count));
    }

    private IReadOnlyList<NoteSound.ScoreTone> CreateScore(Dictation dictation, int first, int count)
    {
        var voices = new List<IReadOnlyList<IReadOnlyList<DictationNote>>> { dictation.Bars.Skip(first).Take(count).ToList() };
        if (dictation.GivenVoice is { } given)
        {
            voices.Add(given.Bars.Skip(first).Take(count).ToList());
        }

        // W teście każdy słyszy to samo, bez własnych ustawień
        var upbeat = first == 0 ? dictation.Upbeat : 0;
        return IsExamRunning
            ? DictationPlayback.Create(voices, dictation.Metre, Level.DefaultTempo, isFlat: dictation.IsRhythmOnly, countIn: true, hasPulse: false, upbeat)
            : DictationPlayback.Create(
                voices, dictation.Metre, Tempo, dictation.IsRhythmOnly && !RhythmAsMelody, HasCountIn && !IsSinging, HasPulse && !IsSinging, upbeat);
    }

    /// <summary>Podaje tonację: rozłożony trójdźwięk toniczny i akord.</summary>
    [RelayCommand]
    private async Task PlayTonic()
    {
        if (_singing is { } singing)
        {
            await Play(singing.CreateIntro(SelectedLevel, _random));
        }
        else if (_dictation is { } dictation)
        {
            await Play(DictationPlayback.CreateTonic(dictation.Tonality, dictation.Bass));
        }
    }

    [RelayCommand]
    private async Task PlayOwn()
    {
        if (_chain is { } chain)
        {
            await PlayForRecognition(CreateChainScore(GetEnteredNotes(chain)));
        }
        else if (CreateTaskScore(isOwn: true) is { } own)
        {
            await PlayForRecognition(own);
        }
        else if (_dictation is { } dictation && _answer is { } answer && answer.Notes.Any(bar => bar.Count > 0))
        {
            await Play(DictationPlayback.Create(
                new[] { answer.Notes }, dictation.Metre, Tempo, dictation.IsRhythmOnly, HasCountIn, HasPulse, dictation.Upbeat));
        }
    }

    private const string RecordingFailed = "Nie udało się wczytać nagrania. Sprawdź internet i naciśnij „Posłuchaj” jeszcze raz.";

    // Napis, który zastąpiła wiadomość o niewczytanym nagraniu
    private string? _hiddenMessage;

    private async Task Play(IReadOnlyList<NoteSound.ScoreTone> score)
    {
        StopPlayback();
        if (_hiddenMessage is { } hidden)
        {
            Message = Message == RecordingFailed ? hidden : Message;
            _hiddenMessage = null;
        }

        LastScore = score;
        var playback = new CancellationTokenSource();
        _playback = playback;
        IsPlaying = true;
        try
        {
            await NoteSound.PlayScoreAsync(score, playback.Token);
        }
        catch (OperationCanceledException)
        {
            // Przerwane przez StopPlayback
        }
        catch (SoundClipException) when (_playback != playback)
        {
            // Uczeń słucha już czegoś innego
        }
        catch (SoundClipException)
        {
            _hiddenMessage = Message;
            Message = RecordingFailed;
        }
        finally
        {
            if (_playback == playback)
            {
                _playback = null;
                IsPlaying = false;
            }

            playback.Dispose();
        }
    }

    public void StopPlayback()
    {
        var playback = _playback;
        _playback = null;
        IsPlaying = IsHearing = false;
        StopRecording();
        playback?.Cancel();
    }

    // ---- Zapis nutami ----

    private void StartWriting(Dictation dictation, DictationAnswer answer)
    {
        _answer = answer;
        _mistakenBars = DictationAnswer.CountMistakenBars(dictation);

        var rhythm = Level.GetValues(dictation.Metre)
            .Concat(dictation.Bars.SelectMany(bar => bar).Select(note => note.IsRest ? -note.Duration : note.Duration))
            .Distinct()
            .OrderBy(value => value < 0)
            .ThenByDescending(Math.Abs);
        AreValuesVisible = Kind.Kind != DictationKind.Melody;
        ArePitchesVisible = !dictation.IsRhythmOnly;
        AreSignsVisible = ArePitchesVisible && (!dictation.Tonality.IsMajor || Allows(DictationFeature.Alteration));
        IsTieVisible = Allows(DictationFeature.Tie);
        Values = rhythm.Select((value, index) => new DictationValueOption(value, index + 1, SelectValue)).ToList();
        CreatePitches();
        SetCurrentValue(Values.FirstOrDefault(value => value is { Duration: RhythmicValue.Quarter, IsRest: false }) ?? Values[0]);
        Message = Kind.Kind switch
        {
            DictationKind.Rhythm => "Posłuchaj i zapisz rytm.",
            DictationKind.RhythmPattern => "Zapisz rytm jednego taktu.",
            DictationKind.Melody => "Posłuchaj i zapisz wysokości dźwięków. Rytm wpisze się sam.",
            DictationKind.MelodyRhythm => "Posłuchaj i zapisz melodię razem z rytmem.",
            DictationKind.Memory => "Słuchaj i zapamiętaj. Gdy zaczniesz pisać, nie posłuchasz już drugi raz.",
            DictationKind.Gaps => "Posłuchaj i uzupełnij puste takty.",
            DictationKind.Errors => (_mistakenBars == 1 ? "W jednym takcie jest błąd." : $"Błędy są w {_mistakenBars} taktach.")
                + " Kliknij złą nutę i popraw ją.",
            DictationKind.TwoVoices => dictation.GivenVoice!.IsUpper ? "Górny głos jest podany. Dopisz dolny." : "Dolny głos jest podany. Dopisz górny.",
            DictationKind.FinishMelody => DescribeConsequent(dictation),
            DictationKind.Song => $"Zapisz z pamięci: {dictation.Title}. Spróbuj najpierw bez słuchania.",
            _ => string.Empty
        };
        ShowAnswer();
    }

    /// <summary>Czy w tym dyktandzie mogą być takie nuty. Uczeń nie wie, czy są.</summary>
    private bool Allows(DictationFeature feature) => Own is { } own
        // Nauczyciel mógł użyć wszystkiego, bez względu na klasę
        ? feature == DictationFeature.Tie ? own.HasTies || feature.IsIn(Kind.Kind, IsCurrentRhythmOnly) : !IsCurrentRhythmOnly
        : Level.Features.Contains(feature) && feature.IsIn(Kind.Kind, IsCurrentRhythmOnly);

    private (int From, int To) GetPitchRange(Dictation dictation)
    {
        var (from, to) = dictation.GivenVoice is { IsUpper: true } ? dictation.Bass ? (12, 23) : (20, 27)
            : dictation.GivenVoice is not null ? (27, 34)
            : Level.GetRange(dictation.Bass);
        var numbers = dictation.Bars.Concat(dictation.Mistaken ?? dictation.Bars).SelectMany(bar => bar)
            .Where(note => !note.IsRest).Select(note => note.Note.Number).ToList();
        return (Math.Min(from, numbers.Min()), Math.Max(to, numbers.Max()));
    }

    private void CreatePitches()
    {
        if (_dictation is not { IsRhythmOnly: false } dictation)
        {
            Pitches = Array.Empty<DictationPitchOption>();
            return;
        }

        var (from, to) = GetPitchRange(dictation);
        var raised = DictationGenerator.GetRaisedNotes(
            dictation.Tonality, from, to, Allows(DictationFeature.MinorVariants) || (IsConsequent && Level.Features.Contains(DictationFeature.MinorVariants))).ToHashSet();
        Pitches = Enumerable.Range(from, to - from + 1)
            .SelectMany(number => raised.Contains(number)
                ? new[] { DictationGenerator.GetKeySign(dictation.Tonality, number), DictationGenerator.GetRaisedSign(dictation.Tonality, number) }
                    .Select(sign => new MusicNote(number, sign))
                : new[] { new MusicNote(number, DictationGenerator.GetKeySign(dictation.Tonality, number)) })
            .Select(note => new DictationPitchOption(note, UseSolmization, SelectPitch))
            .ToList();
    }

    private DictationValueOption? _currentValue;

    private void SetCurrentValue(DictationValueOption value)
    {
        _currentValue = value;
        ShowSelectedValue();
    }

    // Przy zaznaczonej nucie przyciski pokazują jej wartość. Pauza i sam rytm wpisują się od razu, więc nic nie zostaje wybrane.
    private void ShowSelectedValue()
    {
        var selected = _answer?.SelectedNote;
        foreach (var option in Values)
        {
            option.IsSelected = selected is not null
                ? option.Duration == selected.Duration && option.IsRest == selected.IsRest
                : ArePitchesVisible && option == _currentValue;
        }
    }

    private void SelectValue(DictationValueOption option)
    {
        if (!IsPaletteVisible || _answer is not { } answer || _dictation is not { } dictation)
        {
            return;
        }

        if (answer.SelectedNote is { } selected)
        {
            answer.ReplaceSelected(option.IsRest
                ? DictationNote.CreateRest(option.Duration, dictation.Bass)
                : selected.IsRest
                    ? CreateNote(answer.LastNote?.Note ?? Pitches.FirstOrDefault()?.Note ?? GetMiddleNote(dictation), option.Duration)
                    : selected.WithDuration(option.Duration));
            OnEdited();
        }
        else if (option.IsRest)
        {
            Add(DictationNote.CreateRest(option.Duration, dictation.Bass));
        }
        else if (dictation.IsRhythmOnly)
        {
            Add(CreateNote(GetMiddleNote(dictation), option.Duration));
        }
        else
        {
            SetCurrentValue(option);
        }
    }

    /// <summary>Dodaje albo usuwa łuk od zaznaczonej nuty do następnej, a bez zaznaczenia od ostatniej.</summary>
    [RelayCommand]
    private void ToggleTie()
    {
        if (!IsPaletteVisible || !IsTieVisible || _answer is not { } answer)
        {
            return;
        }

        if (answer.ToggleTie())
        {
            OnEdited();
        }
        else
        {
            ShowHint(answer.TieNote is null ? "Najpierw wpisz nutę, od której poprowadzisz łuk." : "Pauzy nie łączy się łukiem.");
        }
    }

    private static MusicNote GetMiddleNote(Dictation dictation) => new(dictation.Bass ? DictationNote.MiddleBass : DictationNote.MiddleTreble);

    private static DictationNote CreateNote(MusicNote note, int duration) => DictationNote.Create(note.Number, note.ChromaticSign, duration);

    private void SelectPitch(DictationPitchOption option) => EnterPitch(option.Note);

    private void EnterPitch(MusicNote note)
    {
        if (!IsPaletteVisible || _answer is not { } answer || _dictation is not { IsRhythmOnly: false })
        {
            return;
        }

        if (answer.SelectedNote is { } selected)
        {
            answer.ReplaceSelected(CreateNote(note, selected.Duration));
            PlayWritten(note);
            OnEdited();
            return;
        }

        var duration = Kind.Kind == DictationKind.Melody ? answer.NextGivenDuration : _currentValue?.Duration;
        if (duration is { } value && Add(CreateNote(note, value)))
        {
            PlayWritten(note);
        }
    }

    private bool Add(DictationNote note)
    {
        if (_answer is not { } answer)
        {
            return false;
        }

        if (answer.TargetBar is not { } bar)
        {
            ShowHint($"Wszystkie takty są już pełne. Kliknij „{CheckName}” albo popraw wybraną nutę.");
            return false;
        }

        if (!answer.Add(note))
        {
            ShowHint($"Ta wartość nie zmieści się już {(_dictation?.GetNumber(bar) is { } number ? $"w takcie {number}" : "w przedtakcie")}.");
            return false;
        }

        OnEdited();
        return true;
    }

    private void ShowHint(string text)
    {
        Mood = MascotMood.Comforting;
        Say(text);
    }

    // W zadaniach polecenie zostaje na ekranie, więc sowa mówi pod nim
    private void Say(string text)
    {
        if (IsTheory)
        {
            Comment = text;
        }
        else
        {
            Message = text;
        }
    }

    private void PlayWritten(MusicNote note)
    {
        if (PlaysWritten && !IsPlaying && !IsExamRunning)
        {
            NoteSound.Play(note);
        }
    }

    /// <summary>Kliknięcie w pusty takt wybiera go, a w zapisie z wysokościami od razu wpisuje nutę na tej linii.</summary>
    [RelayCommand]
    private void PlaceNote(SheetPlace? place)
    {
        if (IsConstruction && place is not null)
        {
            Edit(work => work.Place(place.BarIndex, place.NoteNumber));
            return;
        }

        if (place is null || !IsPaletteVisible || _answer is not { } answer || _dictation is not { } dictation)
        {
            return;
        }

        answer.Select(null);
        answer.ChooseBar(place.BarIndex);
        if (answer.TargetBar != place.BarIndex)
        {
            ShowHint($"{(dictation.GetNumber(place.BarIndex) is { } full ? $"Takt {full}" : "Przedtakt")} jest już pełny. Kliknij w nutę, żeby ją zmienić.");
            ShowAnswer();
            return;
        }

        if (dictation.IsRhythmOnly)
        {
            ShowAnswer();
            return;
        }

        var (from, to) = GetPitchRange(dictation);
        var number = Math.Clamp(place.NoteNumber, from - 1, to + 1);
        EnterPitch(new MusicNote(number, DictationGenerator.GetKeySign(dictation.Tonality, number)));
        ShowAnswer();
    }

    [RelayCommand]
    private void SelectNote(int? index)
    {
        if (IsConstruction)
        {
            // Nutę zadania zaznacza kliknięcie w jej miejsce, więc tu trafia tylko klawisz Escape
            _work?.Deselect();
            ShowWork();
        }
        else if (IsBars)
        {
            SelectBlank(work => work.Select(index));
        }
        else if (IsPaletteVisible && _answer is { } answer)
        {
            answer.Select(index == answer.Selected ? null : index);
            ShowAnswer();
        }
    }

    [RelayCommand(CanExecute = nameof(CanRemove))]
    private void Remove()
    {
        if (IsChain)
        {
            RemoveInterval();
        }
        else if (IsConstruction)
        {
            Edit(work => work.Remove());
        }
        else if (IsOrder)
        {
            RemoveLastPlace();
        }
        else if (IsWriting)
        {
            _answer?.Remove();
            OnEdited();
        }
        else if (Placed.Count > 0)
        {
            MoveCard(Placed[^1]);
        }
    }

    private bool CanRemove() => !IsFinished && Kind.Mode switch
    {
        DictationMode.Writing => _answer?.IsStarted == true,
        DictationMode.Puzzle => Placed.Count > 0,
        DictationMode.Chain => Slots.Any(slot => slot.Step is not null),
        DictationMode.Construction or DictationMode.ChordWriting => _work?.HasEntries == true,
        DictationMode.Order => Choices.Any(card => card.Place is not null),
        _ => false
    };

    [RelayCommand(CanExecute = nameof(CanClear))]
    private void Clear()
    {
        if (IsChain)
        {
            ClearChain();
        }
        else if (IsConstruction)
        {
            Edit(work => work.Clear());
        }
        else if (IsBars)
        {
            EditBars(work => work.Clear());
        }
        else if (IsOrder)
        {
            ClearOrder();
        }
        else if (IsWriting)
        {
            _answer?.Clear();
            OnEdited();
        }
        else
        {
            ClearCards();
            Pool = Pool.Concat(Placed).ToList();
            Placed = Array.Empty<DictationCard>();
            NotifyState();
        }
    }

    // Zapis z błędami bez podanych nut nie miałby czego poprawiać
    private bool CanClear() => IsConstruction ? !IsFinished && _work?.IsStarted == true
        : IsBars ? !IsFinished && _barWork?.IsStarted == true
        : CanRemove() && Kind.Kind != DictationKind.Errors;

    [RelayCommand]
    private void RaiseNote() => MoveNote(1, changeSign: true);

    [RelayCommand]
    private void LowerNote() => MoveNote(-1, changeSign: true);

    /// <summary>Przesuwa zaznaczoną nutę, a bez zaznaczenia ostatnią, o stopień albo o półton.</summary>
    public void MoveNote(int step, bool changeSign)
    {
        if (IsConstruction)
        {
            MoveTaskNote(step, changeSign);
            return;
        }

        if (!IsPaletteVisible || _answer is not { } answer || _dictation is not { IsRhythmOnly: false } dictation)
        {
            return;
        }

        var hadSelection = answer.Selected is not null;
        if (!hadSelection)
        {
            answer.MoveSelection(-1);
        }

        if (answer.SelectedNote is { IsRest: false } note && Move(note.Note, step, changeSign, dictation) is { } moved)
        {
            answer.ReplaceSelected(CreateNote(moved, note.Duration));
            PlayWritten(moved);
        }

        if (!hadSelection)
        {
            answer.Select(null);
        }

        OnEdited();
    }

    private static MusicNote? Move(MusicNote note, int step, bool changeSign, Dictation dictation)
    {
        if (!changeSign)
        {
            var number = note.Number + step;
            var (lowest, highest) = dictation.Bass ? (5, 26) : (18, 40);
            return number < lowest || number > highest ? null : new MusicNote(number, DictationGenerator.GetKeySign(dictation.Tonality, number));
        }

        var signs = new[] { "double-flat", "flat", "none", "sharp", "double-sharp" };
        var index = Array.IndexOf(signs, note.ChromaticSign) + step;
        return index < 0 || index >= signs.Length ? null : new MusicNote(note.Number, signs[index]);
    }

    /// <summary>Litera z klawiatury: dźwięk o tej nazwie najbliższy poprzedniemu.</summary>
    public void EnterLetter(char letter)
    {
        if (IsConstruction)
        {
            EnterTaskLetter(letter);
            return;
        }

        var nearest = _answer?.SelectedNote is { IsRest: false } selected ? selected.Note.Number : _answer?.LastNote?.Note.Number;
        if (Pitches.Where(pitch => pitch.Note.BaseLetterName[0] == letter)
                .MinBy(pitch => Math.Abs(pitch.Note.Number - (nearest ?? DictationNote.MiddleTreble))) is { } option)
        {
            SelectPitch(option);
        }
    }

    /// <summary>Cyfra: wartość rytmiczna w zapisie albo karta z odpowiedzią.</summary>
    public void SelectByDigit(int key)
    {
        if (IsSinging)
        {
            Ratings.ElementAtOrDefault(key - 1)?.SelectCommand.Execute(null);
        }
        else if (NeedsMetre)
        {
            PatternMetres.FirstOrDefault(option => option.Key == key)?.SelectCommand.Execute(null);
        }
        else if (HasSymbols && key <= SymbolKeys.Count)
        {
            EnterSymbol(SymbolKeys[key - 1].Symbol);
        }
        else if (AreBarValuesVisible && key <= BarValues.Count)
        {
            EnterBarValue(BarValues[key - 1]);
        }
        else if (IsSeries && key <= Choices.Count)
        {
            SelectAnswer(Choices[key - 1]);
        }
        else if (IsWriting && AreValuesVisible && Values.FirstOrDefault(value => value.Key == key) is { } option)
        {
            SelectValue(option);
        }
    }

    public void MoveSelection(int step)
    {
        if (IsTaskPaletteVisible)
        {
            _work?.MoveSelection(step);
            ShowWork();
        }
        else if (AreBarValuesVisible)
        {
            SelectBlank(work => work.MoveSelection(step));
        }
        else if (IsPaletteVisible)
        {
            _answer?.MoveSelection(step);
            ShowAnswer();
        }
    }

    public bool HasSelection => IsPaletteVisible ? _answer?.Selected is not null : IsTaskPaletteVisible && _work?.SelectedNote is not null;

    private void OnEdited()
    {
        if (Mood != MascotMood.Asking)
        {
            Mood = MascotMood.Asking;
            Message = $"Pisz dalej, a potem kliknij „{CheckName}”.";
        }

        _isEdited = true;
        _isMarked = false;
        ShowAnswer();
        OnExamAnswered();
    }

    private bool _isMarked;

    private void ShowAnswer()
    {
        if (_answer is not { } answer || _dictation is not { } dictation)
        {
            return;
        }

        var written = new SheetBarsRow(
            dictation.IsRhythmOnly ? Tonality.CMajor : dictation.Tonality,
            answer.CreateSheet(isEditable: !IsFinished, isMarked: _isMarked), dictation.Metre, dictation.IsRhythmOnly)
        {
            ReservesTriplets = AreValuesVisible && Values.Any(value => value.IsTriplet)
        };
        if (dictation.GivenVoice is { } given)
        {
            var row = DictationSheet.CreateRow(dictation.Tonality, dictation.Metre, given.Bass, isRhythmOnly: false, given.Bars);
            Rows = given.IsUpper
                ? new SheetRow[] { row with { IsJoinedToNext = true }, written }
                : new SheetRow[] { written with { IsJoinedToNext = true }, row };
        }
        else
        {
            Rows = new SheetRow[] { written };
        }

        IsTied = answer.TieNote is { IsTied: true };
        ShowSelectedValue();
        NotifyState();
    }

    // ---- Układanka i wybór zapisu ----

    private void StartPuzzle(Dictation dictation)
    {
        // Takty w dobrej kolejności niczego by nie wymagały
        var order = Enumerable.Range(0, dictation.Bars.Count).ToList();
        IReadOnlyList<int> shuffled;
        do
        {
            shuffled = _generator.Shuffle(order);
        }
        while (shuffled.Select((bar, place) => IsBarFor(dictation, bar, place)).All(isRight => isRight));

        Pool = shuffled.Select(index =>
        {
            var row = DictationSheet.CreateRow(
                dictation.Tonality, dictation.Metre, dictation.Bass, dictation.IsRhythmOnly, new[] { dictation.Bars[index] });
            return new DictationCard(MoveCard)
            {
                Index = index,
                Rows = new SheetRow[] { row with { Bars = new[] { row.Bars[0] with { EndLine = SheetBarLine.Single } } } }
            };
        }).ToList();
        Placed = Array.Empty<DictationCard>();
        Message = "Posłuchaj i klikaj takty w takiej kolejności, w jakiej je słyszysz.";
    }

    // Dwa takie same takty rytmu można zamienić miejscami
    private static bool IsBarFor(Dictation dictation, int bar, int place) => dictation.IsSameBar(dictation.Bars[bar], dictation.Bars[place]);

    private void MoveCard(DictationCard card)
    {
        if (IsFinished)
        {
            return;
        }

        ClearCards();
        if (Pool.Contains(card))
        {
            Pool = Pool.Where(item => item != card).ToList();
            Placed = Placed.Append(card).ToList();
        }
        else
        {
            Placed = Placed.Where(item => item != card).ToList();
            Pool = Pool.Append(card).ToList();
        }

        Mood = MascotMood.Asking;
        Message = Pool.Count > 0 ? "Który takt jest następny?" : "Gotowe? Kliknij „Sprawdź”. Kliknięty takt wraca na dół.";
        NotifyState();
    }

    private void ClearCards()
    {
        foreach (var card in Pool.Concat(Placed))
        {
            card.IsRight = card.IsMistake = false;
        }
    }

    private void StartChoice(Dictation dictation)
    {
        Choices = dictation.Variants.Select((bars, index) => new DictationCard(SelectVariant)
        {
            Index = index,
            Title = ((char)('A' + index)).ToString(),
            Rows = new SheetRow[] { DictationSheet.CreateRow(dictation.Tonality, dictation.Metre, dictation.Bass, dictation.IsRhythmOnly, bars) }
        }).ToList();
        Message = dictation.IsRhythmOnly ? "Posłuchaj. Który rytm słyszysz?" : "Posłuchaj. Którą melodię słyszysz?";
    }

    private void SelectVariant(DictationCard card)
    {
        if (IsFinished || _dictation is not { } dictation)
        {
            return;
        }

        var isCorrect = dictation.IsSame(dictation.Variants[card.Index]);
        Record(new StudyAnswer { Right = isCorrect ? 1 : 0, Total = 1 });
        foreach (var other in Choices)
        {
            other.IsRight = dictation.IsSame(dictation.Variants[other.Index]);
            other.IsMistake = other == card && !isCorrect;
            other.IsFaded = !other.IsRight && other != card;
        }

        IsFinished = true;
        if (isCorrect)
        {
            Praise("Brawo, to ten zapis!", 1);
        }
        else
        {
            Comfort($"To był zapis {Choices.First(item => item.IsRight).Title}. Posłuchaj jeszcze raz i porównaj.");
        }

        NotifyState();
    }

    // ---- Sprawdzanie ----

    [RelayCommand(CanExecute = nameof(CanCheck))]
    private void Check()
    {
        if (IsConstruction)
        {
            CheckTask();
            return;
        }

        if (IsBars)
        {
            CheckBars();
            return;
        }

        if (IsOrder)
        {
            CheckOrder();
            return;
        }

        // Zbędny łuk to zwykle pomyłka w pisaniu, a nie w słuchaniu
        if (IsWriting && _answer is { HasBrokenTie: true })
        {
            ShowHint(IsCurrentRhythmOnly
                ? "Łuk musi prowadzić do następnej nuty. Popraw go albo usuń."
                : "Łuk przedłuża nutę tylko wtedy, gdy następna ma tę samą wysokość. Popraw go albo usuń.");
            return;
        }

        StopPlayback();
        _checks++;
        if (IsPuzzle)
        {
            CheckPuzzle();
        }
        else if (IsChain)
        {
            CheckChain();
        }
        else if (IsPattern)
        {
            CheckPattern();
        }
        else if (IsConsequent)
        {
            CheckConsequent();
        }
        else
        {
            CheckWriting();
        }

        NotifyState();
    }

    private bool CanCheck() => !IsFinished && Kind.Mode switch
    {
        DictationMode.Writing => _answer?.IsStarted == true,
        DictationMode.Puzzle => Pool.Count == 0 && Placed.Count > 0,
        DictationMode.Chain => Slots.Count > 0 && Slots.All(slot => slot.Step is not null),
        DictationMode.Construction or DictationMode.ChordWriting => _work?.IsStarted == true,
        DictationMode.Bars => _barWork?.IsStarted == true,
        DictationMode.Order => Choices.Count > 0 && Choices.All(card => card.Place is not null),
        _ => false
    };

    private void CheckPuzzle()
    {
        var dictation = _dictation!;
        for (var index = 0; index < Placed.Count; index++)
        {
            Placed[index].IsRight = IsBarFor(dictation, Placed[index].Index, index);
            Placed[index].IsMistake = !Placed[index].IsRight;
        }

        RecordFirst(() => new StudyAnswer { Right = Placed.Count(card => card.IsRight), Total = Placed.Count });
        if (Placed.All(card => card.IsRight))
        {
            IsFinished = true;
            SolutionRows = CreateSolution(dictation);
            Praise("Brawo, wszystkie takty są na swoich miejscach!", _checks == 1 ? 2 : 1);
        }
        else
        {
            Comfort($"Na swoim miejscu: {Placed.Count(card => card.IsRight)} z {Placed.Count}. Posłuchaj jeszcze raz.");
        }
    }

    private void CheckWriting()
    {
        var answer = _answer!;
        answer.Select(null);
        var (correct, total) = answer.Check();
        RecordFirst(answer.CreateResult);
        _isMarked = true;
        if (answer.IsCorrect)
        {
            IsFinished = true;
            ShowAnswer();
            Details = Describe(_dictation!, hasVariant: true);
            Praise(_checks == 1 ? "Brawo, bezbłędnie!" : "Brawo, wszystko poprawione!", _checks == 1 ? StarsForFirstTry : 1);
            return;
        }

        ShowAnswer();
        var wrong = answer.GetWrongBars();
        Comfort($"Dobrze: {correct} z {total}. Popraw {DescribeWrongBars(_dictation!, wrong)}.");
    }

    // Przedtakt nie ma numeru
    private static string DescribeWrongBars(Dictation dictation, IReadOnlyList<int> bars)
    {
        var numbers = bars.Select(dictation.GetNumber).OfType<int>().ToList();
        var text = numbers.Count == 0 ? string.Empty : $"{(numbers.Count == 1 ? "takt" : "takty")}: {string.Join(", ", numbers)}";
        return numbers.Count == bars.Count ? text : numbers.Count == 0 ? "przedtakt" : $"przedtakt i {text}";
    }

    // ---- Wyniki ----

    private void Record(params StudyAnswer[] answers) => _results.Add(StudyExercise.Get(Kind.Kind, IsCurrentRhythmOnly), answers);

    /// <summary>Do wyników liczy się tylko pierwsze sprawdzenie, bo następne to już poprawki.</summary>
    private void RecordFirst(Func<StudyAnswer> create)
    {
        if (_checks == 1)
        {
            Record(create());
        }
    }

    [RelayCommand(CanExecute = nameof(CanShowSolution))]
    private void ShowSolution()
    {
        StopPlayback();
        if (IsChain)
        {
            ShowChainSolution();
            NotifyState();
            return;
        }

        if (IsConstruction)
        {
            ShowTaskSolution();
            return;
        }

        if (IsBars)
        {
            ShowBarSolution();
            return;
        }

        if (IsOrder)
        {
            ShowOrderSolution();
            return;
        }

        if (IsPattern)
        {
            ShowPatternSolution();
            return;
        }

        if (_dictation is not { } dictation)
        {
            return;
        }

        if (IsWriting)
        {
            _answer!.Select(null);
            _answer.Check();
            _isMarked = true;
            // Kto od razu ogląda rozwiązanie, ten jeszcze nie odpowiadał
            if (_checks == 0 && _isEdited && _answer.IsStarted)
            {
                Record(_answer.CreateResult());
            }
        }

        IsFinished = true;
        SolutionRows = CreateSolution(dictation);
        Details = Describe(dictation, hasVariant: true);
        ShowAnswer();
        Mood = MascotMood.Comforting;
        Message = IsConsequent ? "Tak można skończyć tę melodię, ale dobrych zakończeń jest wiele." : "Posłuchaj i śledź zapis w nutach.";
        NotifyState();
    }

    private bool CanShowSolution() =>
        !IsFinished && HasCheckButton && (_dictation is not null || _pattern is not null || _chain is not null || _task is not null || _barTask is not null || _question is not null);

    // Poprzednik i tak stoi wyżej, więc z melodii do dokończenia wystarczy sam następnik
    private static IReadOnlyList<SheetRow> CreateSolution(Dictation dictation) => new SheetRow[]
    {
        DictationSheet.CreateRow(
            dictation.Tonality, dictation.Metre, dictation.Bass, dictation.IsRhythmOnly, dictation.Bars.Skip(dictation.ConsequentStart).ToList(),
            offset: dictation.ConsequentStart, dictation.Upbeat)
    };

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void Next()
    {
        if (IsExam)
        {
            MoveExam();
            return;
        }

        StopPlayback();
        if (HasTopics && _questionNumber < SeriesLength)
        {
            ShowQuestion(play: true);
        }
        else if (!MoveToNextOwn())
        {
            StartNew();
        }
    }

    // W serii najpierw trzeba odpowiedzieć, a dyktando można zamienić na inne w każdej chwili
    private bool CanGoNext() => IsExam || !HasTopics || IsFinished;

    private void Praise(string text, int stars)
    {
        Mood = MascotMood.Happy;
        Say(text + AddStars(stars));
        PlayFeedback(isCorrect: true);
    }

    private void Comfort(string text, int stars = 0)
    {
        Mood = MascotMood.Comforting;
        Say(text + AddStars(stars));
        PlayFeedback(isCorrect: false);
    }

    private string AddStars(int stars)
    {
        if (stars == 0)
        {
            return string.Empty;
        }

        var hasSticker = _review.AddOutsideStars(stars);
        return $" Gwiazdki: +{stars}." + (hasSticker ? " Masz nową naklejkę w albumie sowy!" : string.Empty);
    }

    private void PlayFeedback(bool isCorrect)
    {
        if (IsSoundEnabled)
        {
            StopPlayback();

            // Składanie dźwięku chwilę trwa, więc najpierw pokazuje się wynik
            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                if (!IsPlaying)
                {
                    NoteSound.PlayFeedback(isCorrect);
                }
            }, Avalonia.Threading.DispatcherPriority.Background);
        }
    }

    /// <summary>Enter: najpierw sprawdza albo prowadzi do następnego kroku, a po skończonym dyktandzie losuje następne.</summary>
    public void Confirm()
    {
        if (!IsExercise)
        {
            return;
        }

        if (IsFinished || IsExam)
        {
            Next();
        }
        else if (IsSinging)
        {
            MoveSinging();
        }
        else if (IsTapping)
        {
            TapCommand.Execute(null);
        }
        else if (HasCheckButton && CanCheck())
        {
            Check();
        }
    }
}
