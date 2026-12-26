using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    private const string NoteExercise = "Rozpoznawanie nut";
    private const string SymbolExercise = "Rozpoznawanie symboli";
    private const string KeyExercise = "Rozpoznawanie klawiszy";
    private const string IntervalExercise = "Rozpoznawanie interwałów";
    private const string TonalityMaterials = "Tonacje";
    private const string RandomNotesSheet = "Losowe nuty";
    private const string RandomIntervalsSheet = "Losowe interwały";
    private const string NoteEditorSheet = "Edytor nut";
    private const string IntervalEditorSheet = "Edytor interwałów";

    private readonly ExerciseSession _session;
    private readonly NoteRangeSettings _noteRange;
    private readonly NoteQuestionGenerator _questionGenerator = new();
    private readonly IntervalQuestionGenerator _intervalGenerator = new();
    private readonly SymbolQuestionGenerator _symbolGenerator = new();
    private readonly KeyQuestionGenerator _keyGenerator = new();
    private readonly OwnDictationBook _own;
    private bool _isInitialized;

    public MainViewModel()
    {
        var exerciseModes = new[]
        {
            NoteExercise,
            SymbolExercise,
            KeyExercise,
            IntervalExercise,
            RandomNotesSheet,
            RandomIntervalsSheet,
            TonalityMaterials,
            NoteEditorSheet,
            IntervalEditorSheet,
            ExerciseSection.Dictations.Title,
            ExerciseSection.Theory.Title
        };

        var results = StudyResults.Load();
        Review = new ReviewViewModel(results);
        Results = new ResultsViewModel(results, Study, Review);
        Results.Practising += Practise;
        var book = WorksheetBook.Load();
        var own = OwnDictationBook.Load();
        Dictation = new DictationViewModel(Review, Study, results, book, own);
        OwnDictations = new OwnDictationsViewModel(own);
        OwnDictations.Opening += PractiseOwn;
        _own = own;
        Worksheets = new WorksheetsViewModel(Study, book, () => results.Today()) { KeyRequested = ShowKey };
        Dictation.Exam.KeyClosed += Worksheets.Reopen;
        Dictation.Started += OnLessonStarted;
        Dictation.PropertyChanged += OnLessonPropertyChanged;
        SignGroups = SignGroup.All.Select(group => new SignGroupToggle(group, CreateNewSymbolQuestion)).ToList();
        _session = new ExerciseSession(exerciseModes);
        _noteRange = new NoteRangeSettings();
        Notes = new ObservableCollection<string>(NoteRangeSettings.Notes);
        TrebleNotes = new ObservableCollection<string>(NoteRangeSettings.TrebleNotes);
        BassNotes = new ObservableCollection<string>(NoteRangeSettings.BassNotes);
        Intervals = MusicInterval.All.Select(interval => new IntervalOption(interval, OnIntervalToggled)).ToList();
        RestoreIntervals();
        RangePresets = new RangePresetOption[]
        {
            new("Według klasy", () => (Study.SelectedLevel.TrebleNotes, Study.SelectedLevel.BassNotes)),
            new("Pełny zakres", () => ((20, 44), (0, 26))),
            new("Własny wybór")
        };
        SelectedExercise = _session.SelectedExercise;
        CurrentRound = _session.CurrentRound;
        SelectedClef = _noteRange.Clef;
        TrebleFrom = _noteRange.TrebleFrom;
        TrebleTo = _noteRange.TrebleTo;
        BassFrom = _noteRange.BassFrom;
        BassTo = _noteRange.BassTo;
        SelectedRangePreset = RangePresets[0];
        ShowPresetNotes();
        UpdateNoteRange();
        SelectedKeyboardRange = KeyboardRanges[0];
        KeyboardFromOctave = KeyboardOctaves[3];
        KeyboardToOctave = KeyboardOctaves[5];
        CurrentQuestion = _questionGenerator.Create(_noteRange, ShowSequential);
        SelectedTimbre = Timbres[1];
        NoteSound.Volume = SoundVolume / 100.0;
        Review.NameMode = NameMode;
        Study.LevelChanged += OnLevelChanged;
        _isInitialized = true;
        StatusMessage = "Gotowe do rozpoczęcia ćwiczenia.";
        OpenLink();
    }

    // Uczeń mógł otworzyć program linkiem od nauczyciela
    private void OpenLink()
    {
        var (state, sheet, pupil) = WorksheetLink.Read(WorksheetLink.PageAddress);
        if (sheet is not null)
        {
            SelectExercise(ExerciseSection.Dictations.Title);
            Dictation.OpenSheet(sheet, pupil, isKey: false);
        }

        LinkMessage = state switch
        {
            WorksheetLinkState.Outdated => "Ten zestaw powstał w innej wersji programu i już się nie otworzy. Poproś nauczyciela o nowy link.",
            WorksheetLinkState.Damaged => "Link do zestawu jest niepełny. Skopiuj go jeszcze raz, od początku do końca, albo poproś nauczyciela o nowy.",
            _ => string.Empty
        };

        var (isLink, task) = OwnDictationLink.Read(WorksheetLink.PageAddress);
        if (task is not null)
        {
            OpenOwn(task);
        }
        else if (isLink)
        {
            LinkMessage = "Link do dyktanda jest niepełny. Skopiuj go jeszcze raz, od początku do końca, albo poproś nauczyciela o nowy.";
        }
    }

    /// <summary>Dyktando z linku zostaje też na liście, więc uczeń wróci do niego bez linku.</summary>
    internal void OpenOwn(OwnDictationTask task)
    {
        _own.Add(task.Dictation);
        PractiseOwn(task);
    }

    private void PractiseOwn(OwnDictationTask task)
    {
        SelectExercise(ExerciseSection.Dictations.Title);
        Dictation.Practise(task);
    }

    private bool ShowKey(Worksheet sheet, int pupil)
    {
        if (Dictation.Exam.IsRunning)
        {
            return false;
        }

        SelectExercise(ExerciseSection.Dictations.Title);
        Dictation.OpenSheet(sheet, pupil, isKey: true);
        return true;
    }

    /// <summary>Dlaczego zestaw z linku się nie otworzył.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLinkMessage))]
    private string _linkMessage = string.Empty;

    public bool HasLinkMessage => LinkMessage.Length > 0;

    [RelayCommand]
    private void HideLinkMessage() => LinkMessage = string.Empty;

    /// <summary>Ekran nauczyciela „Zestawy dla uczniów”.</summary>
    public WorksheetsViewModel Worksheets { get; }

    /// <summary>Ekran nauczyciela „Własne dyktanda”.</summary>
    public OwnDictationsViewModel OwnDictations { get; }

    /// <summary>Klasa albo własny zakres, wspólny dla wszystkich ćwiczeń.</summary>
    public StudyViewModel Study { get; } = new();

    /// <summary>Ekran „Co już umiem”.</summary>
    public ResultsViewModel Results { get; }

    /// <summary>Otwarty jest ekran na wierzchu programu, więc klawisze nie mogą sterować ćwiczeniem pod spodem.</summary>
    public bool HasDialog => Study.IsEditing || Results.IsOpen || Worksheets.IsOpen || OwnDictations.IsOpen || HasLinkMessage;

    private void Practise(StudyExercise exercise)
    {
        if ((exercise.Kind ?? exercise.ReviewSource) is { } kind)
        {
            SelectExercise(kind.Group.Section.Title);
            if (kind.Mode == DictationMode.Reading)
            {
                // Włączona „Nauka z sową” zasłoniłaby serię pytań
                IsReview = exercise.Review is not null;
            }

            Dictation.Practise(kind, exercise.IsRhythmOnly);
            return;
        }

        SelectExercise(exercise.Review switch
        {
            ReviewKind.Notes => NoteExercise,
            ReviewKind.Keys => KeyExercise,
            ReviewKind.Symbols => SymbolExercise,
            _ => IntervalExercise
        });
        IsReview = true;
    }

    /// <summary>Od klasy nie zależą tylko podgląd tonacji i rozpoznawanie symboli.</summary>
    public bool IsLevelVisible => !IsTonalityMaterials && !IsSymbolExercise;

    private void OnLevelChanged()
    {
        ShowPresetNotes();
        RestoreIntervals();
        if (IsLesson || IsTonalityMaterials || IsSymbolExercise)
        {
            UpdateNoteRange();
        }
        else
        {
            ApplyNoteRange();
        }
    }

    public bool IsStudentMode { get; } = Parametry.Ograniczenie.edycjaProgramu == "uczniowie";

    public ObservableCollection<string> Notes { get; }

    private static string N(int number) => NoteRangeSettings.Notes[number];

    public IReadOnlyList<RangePresetOption> RangePresets { get; }

    private bool _isApplyingPreset;

    [ObservableProperty]
    private RangePresetOption _selectedRangePreset;

    public bool IsTrebleCustomRange => (IsTrebleClefSelected || IsRandomNotes) && SelectedRangePreset?.IsCustom == true;
    public bool IsBassCustomRange => (IsBassClefSelected || IsRandomNotes) && SelectedRangePreset?.IsCustom == true;

    public bool IsPresetRangeSelected => SelectedRangePreset?.IsCustom == false;

    public string SelectedRangeText => IsTrebleClefSelected || IsRandomNotes
        ? $"{TrebleFrom} — {TrebleTo}"
        : BassRangeText;

    public string BassRangeText => $"{BassFrom} — {BassTo}";

    partial void OnSelectedRangePresetChanged(RangePresetOption value)
    {
        OnPropertyChanged(nameof(IsTrebleCustomRange));
        OnPropertyChanged(nameof(IsBassCustomRange));
        OnPropertyChanged(nameof(IsPresetRangeSelected));

        if (!_isInitialized || _isApplyingPreset || value is null || value.IsCustom)
        {
            return;
        }

        ShowPresetNotes();
        ApplyNoteRange();
    }

    /// <summary>Wpisuje nuty gotowego zakresu; własny wybór zostaje bez zmian.</summary>
    private void ShowPresetNotes()
    {
        if (SelectedRangePreset?.GetNotes?.Invoke() is not var (treble, bass))
        {
            return;
        }

        _isApplyingPreset = true;
        try
        {
            TrebleFrom = N(treble.From);
            TrebleTo = N(treble.To);
            BassFrom = N(bass.From);
            BassTo = N(bass.To);
        }
        finally
        {
            _isApplyingPreset = false;
        }

        OnPropertyChanged(nameof(SelectedRangeText));
        OnPropertyChanged(nameof(BassRangeText));
    }

    public ObservableCollection<string> TrebleNotes { get; }
    public ObservableCollection<string> BassNotes { get; }

    [ObservableProperty]
    private string _selectedExercise;

    [ObservableProperty]
    private string _statusMessage;

    [ObservableProperty]
    private bool _showAnswers;

    [ObservableProperty]
    private bool _showSequential;

    [ObservableProperty]
    private bool _isAnswerVisible;

    private bool _useLetterNames = true;

    [ObservableProperty]
    private int _currentRound;

    [ObservableProperty]
    private string _selectedClef;

    [ObservableProperty]
    private string _trebleFrom;

    [ObservableProperty]
    private string _trebleTo;

    [ObservableProperty]
    private string _bassFrom;

    [ObservableProperty]
    private string _bassTo;

    private readonly HashSet<string> _chromaticSigns = new(StringComparer.Ordinal) { "none" };
    private readonly HashSet<string> _rhythmicValues = new(StringComparer.Ordinal) { "cala_nuta" };
    private readonly HashSet<string> _rests = new(StringComparer.Ordinal) { "calonutowa" };

    /// <summary>Rodzaje znaków do rozpoznawania symboli. Na początku żaden nie jest wybrany.</summary>
    public IReadOnlyList<SignGroupToggle> SignGroups { get; }

    private IReadOnlyCollection<SignGroup> SelectedSignGroups => SignGroups.Where(toggle => toggle.IsSelected).Select(toggle => toggle.Group).ToList();

    [ObservableProperty]
    private bool _isIntroVisible = true;

    public string WindowTitle => $"Kształcenie Słuchu — {SelectedExercise}";

    public string SymbolicNote
    {
        get
        {
            return NoteRangeSettings.ToDisplayName(CurrentQuestion.Note, CurrentQuestion.Accidental, NameMode);
        }
    }

    public NoteNameMode NameMode => UseFullNames
        ? NoteNameMode.Full
        : UseLetterNames ? NoteNameMode.Letter : NoteNameMode.Solmization;

    public double SymbolicNoteFontSize => UseFullNames ? 26 : 48;

    public bool HasFirstLowLine =>
        UseLetterNames && !UseFullNames && NoteRangeSettings.GetLetterLowLineCount(CurrentQuestion.Note) >= 1;

    public bool HasSecondLowLine =>
        UseLetterNames && !UseFullNames && NoteRangeSettings.GetLetterLowLineCount(CurrentQuestion.Note) >= 2;

    private bool _useFullNames = true;

    public bool UseFullNames
    {
        get => _useFullNames;
        set
        {
            if (SetProperty(ref _useFullNames, value))
            {
                OnPropertyChanged(nameof(NameMode));
                Review.NameMode = NameMode;
                OnPropertyChanged(nameof(IntervalAnswer));
                OnPropertyChanged(nameof(SymbolicNote));
                OnPropertyChanged(nameof(SymbolicNoteFontSize));
                OnPropertyChanged(nameof(HasFirstLowLine));
                OnPropertyChanged(nameof(HasSecondLowLine));
                OnPropertyChanged(nameof(IsLetterNamesSelected));
                OnPropertyChanged(nameof(IsSolmizationNamesSelected));
                OnPropertyChanged(nameof(IsFullNamesSelected));
            }
        }
    }

    public bool UseLetterNames
    {
        get => _useLetterNames;
        set
        {
            if (SetProperty(ref _useLetterNames, value))
            {
                OnPropertyChanged(nameof(NameMode));
                Review.NameMode = NameMode;
                OnPropertyChanged(nameof(SymbolicNote));
                OnPropertyChanged(nameof(HasFirstLowLine));
                OnPropertyChanged(nameof(HasSecondLowLine));
                OnPropertyChanged(nameof(IsLetterNamesSelected));
                OnPropertyChanged(nameof(IsSolmizationNamesSelected));
            }
        }
    }

    public bool IsNoAccidentalSelected
    {
        get => _chromaticSigns.Contains("none");
        set => SetChromaticSign("none", value, nameof(IsNoAccidentalSelected));
    }

    public bool IsFlatSelected
    {
        get => _chromaticSigns.Contains("flat");
        set => SetChromaticSign("flat", value, nameof(IsFlatSelected));
    }

    public bool IsSharpSelected
    {
        get => _chromaticSigns.Contains("sharp");
        set => SetChromaticSign("sharp", value, nameof(IsSharpSelected));
    }

    public bool IsDoubleFlatSelected
    {
        get => _chromaticSigns.Contains("double-flat");
        set => SetChromaticSign("double-flat", value, nameof(IsDoubleFlatSelected));
    }

    public bool IsDoubleSharpSelected
    {
        get => _chromaticSigns.Contains("double-sharp");
        set => SetChromaticSign("double-sharp", value, nameof(IsDoubleSharpSelected));
    }

    public bool IsWholeNoteSelected
    {
        get => _rhythmicValues.Contains("cala_nuta");
        set => SetRhythmicValue("cala_nuta", value, nameof(IsWholeNoteSelected));
    }

    public bool IsHalfNoteSelected
    {
        get => _rhythmicValues.Contains("polnuta");
        set => SetRhythmicValue("polnuta", value, nameof(IsHalfNoteSelected));
    }

    public bool IsQuarterNoteSelected
    {
        get => _rhythmicValues.Contains("cwiercnuta");
        set => SetRhythmicValue("cwiercnuta", value, nameof(IsQuarterNoteSelected));
    }

    public bool IsEighthNoteSelected
    {
        get => _rhythmicValues.Contains("osemka");
        set => SetRhythmicValue("osemka", value, nameof(IsEighthNoteSelected));
    }

    public bool IsSixteenthNoteSelected
    {
        get => _rhythmicValues.Contains("szesnastka");
        set => SetRhythmicValue("szesnastka", value, nameof(IsSixteenthNoteSelected));
    }

    public bool IsWholeRestSelected
    {
        get => _rests.Contains("calonutowa");
        set => SetRest("calonutowa", value, nameof(IsWholeRestSelected));
    }

    public bool IsHalfRestSelected
    {
        get => _rests.Contains("polnutowa");
        set => SetRest("polnutowa", value, nameof(IsHalfRestSelected));
    }

    public bool IsQuarterRestSelected
    {
        get => _rests.Contains("cwiercnutowa");
        set => SetRest("cwiercnutowa", value, nameof(IsQuarterRestSelected));
    }

    public bool IsEighthRestSelected
    {
        get => _rests.Contains("osemkowa");
        set => SetRest("osemkowa", value, nameof(IsEighthRestSelected));
    }

    public bool IsSixteenthRestSelected
    {
        get => _rests.Contains("szesnastkowa");
        set => SetRest("szesnastkowa", value, nameof(IsSixteenthRestSelected));
    }

    private void SetRest(string rest, bool selected, string propertyName)
    {
        if (selected ? _rests.Add(rest) : _rests.Remove(rest))
        {
            OnPropertyChanged(propertyName);
            CreateNewSymbolQuestion();
        }
    }

    private void SetChromaticSign(string sign, bool selected, string propertyName)
    {
        if (SetSelection(_chromaticSigns, sign, selected, "Wybierz co najmniej jeden znak chromatyczny."))
        {
            OnPropertyChanged(propertyName);
            ApplyNoteRangeIfInitialized();
        }
        else if (!selected)
        {
            RestoreToggle(_chromaticSigns, sign, propertyName);
        }
    }

    private void SetRhythmicValue(string value, bool selected, string propertyName)
    {
        if (SetSelection(_rhythmicValues, value, selected, "Wybierz co najmniej jedną wartość rytmiczną."))
        {
            OnPropertyChanged(propertyName);
            ApplyNoteRangeIfInitialized();
        }
        else if (!selected)
        {
            RestoreToggle(_rhythmicValues, value, propertyName);
        }
    }

    // Wiązanie pomija powiadomienie w trakcie zapisu z przycisku oraz powtórzoną wartość,
    // więc przycisk zaznaczy się ponownie dopiero po rzeczywistej zmianie wartości
    private void RestoreToggle(HashSet<string> set, string item, string propertyName) =>
        Avalonia.Threading.Dispatcher.UIThread.Post(() =>
        {
            if (set.Remove(item))
            {
                OnPropertyChanged(propertyName);
                set.Add(item);
                OnPropertyChanged(propertyName);
            }
        });

    private bool SetSelection(HashSet<string> set, string item, bool selected, string lastItemMessage)
    {
        if (selected)
        {
            return set.Add(item);
        }

        // W symbolach wystarczy, że wybrano cokolwiek: wartość rytmiczną, pauzę albo znak
        // Klawisze nie używają podwójnych znaków, więc te nie liczą się jako wybrane
        var selectedCount = IsKeyExercise ? set.Count(KeyQuestionGenerator.IsSupportedSign) : set.Count;
        if (!IsSymbolExercise && selectedCount == 1 && set.Contains(item))
        {
            StatusMessage = lastItemMessage;
            return false;
        }

        return set.Remove(item);
    }

    public bool IsLetterNamesSelected
    {
        get => ShowAnswers && UseLetterNames && !UseFullNames;
        set
        {
            if (value)
            {
                UseFullNames = false;
                UseLetterNames = true;
                ShowAnswers = true;
            }
        }
    }

    public bool IsFullNamesSelected
    {
        get => ShowAnswers && UseFullNames;
        set
        {
            if (value)
            {
                UseFullNames = true;
                ShowAnswers = true;
            }
        }
    }

    public bool IsSolmizationNamesSelected
    {
        get => ShowAnswers && !UseLetterNames && !UseFullNames;
        set
        {
            if (value)
            {
                UseFullNames = false;
                UseLetterNames = false;
                ShowAnswers = true;
            }
        }
    }

    public bool IsNoNamesSelected
    {
        get => !ShowAnswers;
        set
        {
            if (value)
            {
                ShowAnswers = false;
            }
        }
    }
    public bool IsTrebleClefSelected
    {
        get => SelectedClef == "wiolinowy";
        set
        {
            if (value)
            {
                SelectedClef = "wiolinowy";
            }
        }
    }

    public bool IsBassClefSelected
    {
        get => SelectedClef == "basowy";
        set
        {
            if (value)
            {
                SelectedClef = "basowy";
            }
        }
    }

    [ObservableProperty]
    private NoteQuestion _currentQuestion;

    [ObservableProperty]
    private bool _isSoundEnabled = true;

    public string SoundButtonText => IsSoundEnabled ? "Dźwięk: wł." : "Dźwięk: wył.";

    partial void OnIsSoundEnabledChanged(bool value)
    {
        Review.IsSoundEnabled = value;
        Dictation.IsSoundEnabled = value;
        OnPropertyChanged(nameof(SoundButtonText));
    }

    public IReadOnlyList<TimbreOption> Timbres => NoteSound.Timbres;

    [ObservableProperty]
    private double _soundVolume = 30;

    [ObservableProperty]
    private TimbreOption _selectedTimbre;

    [ObservableProperty]
    private double _soundDuration = NoteSound.DefaultNoteSeconds;

    partial void OnSoundVolumeChanged(double value) => NoteSound.Volume = value / 100.0;

    partial void OnSoundDurationChanged(double value) => NoteSound.Duration = value;

    partial void OnSelectedTimbreChanged(TimbreOption value) => NoteSound.Timbre = value.Timbre;

    [RelayCommand]
    private void PlayTestNote()
    {
        Editor.StopPlayback();
        Dictation.StopPlayback();

        // Próbka: a razkreślne (A4 = 440 Hz), niezależnie od bieżącej nuty
        NoteSound.Play(new MusicNote(28));
    }

    partial void OnCurrentQuestionChanged(NoteQuestion value)
    {
        if (IsSoundEnabled)
        {
            NoteSound.Play(value.NoteData);
        }

        OnPropertyChanged(nameof(SymbolicNote));
        OnPropertyChanged(nameof(HasFirstLowLine));
        OnPropertyChanged(nameof(HasSecondLowLine));
    }

    public IReadOnlyList<IntervalOption> Intervals { get; }

    private bool _isRestoringIntervals;

    /// <summary>Zaznaczono inne interwały, niż przewiduje klasa.</summary>
    public bool HasIntervalChanges => Intervals.Any(option => option.IsSelected != option.IsKnown);

    // W nutach tryton jest zapisany jako kwarta zwiększona albo jako kwinta zmniejszona
    private bool IsKnown(MusicInterval interval) => Study.SelectedLevel.Intervals.Any(known =>
        known == interval || (known.Symbol == IntervalStep.Tritone && known.Semitones == interval.Semitones));

    private void RestoreIntervals()
    {
        _isRestoringIntervals = true;
        foreach (var option in Intervals)
        {
            option.IsKnown = IsKnown(option.Interval);
            option.IsSelected = Study.IsTopicSelected(IntervalExercise, option.Interval.Symbol, option.IsKnown);
        }

        _isRestoringIntervals = false;
        OnPropertyChanged(nameof(HasIntervalChanges));
    }

    private void OnIntervalToggled(IntervalOption option)
    {
        if (!_isRestoringIntervals)
        {
            Study.RememberTopic(IntervalExercise, option.Interval.Symbol, option.IsSelected, option.IsKnown);
            OnPropertyChanged(nameof(HasIntervalChanges));
            CreateNewIntervalQuestion();
        }
    }

    /// <summary>Zaznacza interwały, które przewiduje klasa.</summary>
    [RelayCommand]
    private void ResetIntervals()
    {
        Study.ForgetTopics(IntervalExercise);
        RestoreIntervals();
        CreateNewIntervalQuestion();
    }

    public bool IsIntervalExercise => SelectedExercise == IntervalExercise;

    public bool IsSymbolExercise => SelectedExercise == SymbolExercise;

    public bool IsNoteExercise => SelectedExercise == NoteExercise;

    public bool IsKeyExercise => SelectedExercise == KeyExercise;

    public bool IsTonalityMaterials => SelectedExercise == TonalityMaterials;

    public TonalityViewModel Tonality { get; } = new();

    /// <summary>„Losowe nuty” używają obu kluczy naraz, więc nie mają wyboru klucza.</summary>
    public bool IsRandomNotes => SelectedExercise == RandomNotesSheet;

    public RandomNotesViewModel RandomNotes { get; } = new();

    public bool IsRandomIntervals => SelectedExercise == RandomIntervalsSheet;

    public RandomIntervalsViewModel RandomIntervals { get; } = new();

    /// <summary>Dział „Losowe” w górnym menu.</summary>
    public bool IsRandomSheet => IsRandomNotes || IsRandomIntervals;

    public bool IsEditor => SelectedExercise is NoteEditorSheet or IntervalEditorSheet;

    public NoteEditorViewModel Editor { get; } = new();

    public ReviewViewModel Review { get; }

    /// <summary>Dział z ekranem wyboru ćwiczenia: „Dyktanda” albo „Teoria”.</summary>
    public bool IsLesson => ExerciseSection.All.Any(section => section.Title == SelectedExercise);

    public DictationViewModel Dictation { get; }

    /// <summary>Opcje wspólne ćwiczeń; tonacje i działy z ekranem wyboru mają własne.</summary>
    public bool AreExerciseOptionsVisible => !IsTonalityMaterials && !IsLesson;

    /// <summary>Włączona „Nauka z sową”; działa we wszystkich ćwiczeniach, które ją mają.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSequentialOptionVisible), nameof(IsShowAnswersOptionVisible), nameof(IsNoNamesOptionVisible))]
    private bool _isReview;

    private bool _showAnswersBeforeReview;

    public bool IsRecognition => IsNoteNameExercise || IsSymbolExercise || IsIntervalExercise;

    /// <summary>„Naukę z sową” mają ćwiczenia z menu „Rozpoznawanie” i „Rozpoznaj w zapisie” w dziale „Teoria”.</summary>
    public bool IsReviewAvailable => IsRecognition || (IsLesson && Dictation is { IsExercise: true, IsReading: true, ReviewKind: not null, IsExam: false });

    public bool IsReviewVisible => IsReview && IsReviewAvailable;

    /// <summary>Zwykłe pytanie ćwiczenia, zasłonięte podczas nauki z sową.</summary>
    public bool IsQuestionVisible => !IsReviewVisible;

    public bool IsLessonVisible => IsLesson && !IsReviewVisible;

    /// <summary>Podczas próbnego testu w miejscu opcji jest arkusz odpowiedzi.</summary>
    public bool IsExamSheetVisible => IsLesson && Dictation.IsExam;

    // Karty zależą od opcji ćwiczenia, tak samo jak jego pytania
    private void OnLessonStarted()
    {
        if (IsLesson && IsReviewVisible && Dictation.ReviewKind is { } kind)
        {
            Dictation.StopPlayback();
            Review.Reset(kind, Dictation.CreateReviewCards());
        }
    }

    private void OnLessonPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs change)
    {
        if (change.PropertyName is nameof(DictationViewModel.IsGallery) or nameof(DictationViewModel.Kind) or nameof(DictationViewModel.IsExam))
        {
            NotifyReviewVisibility();
        }
    }

    private void NotifyReviewVisibility()
    {
        OnPropertyChanged(nameof(IsReviewAvailable));
        OnPropertyChanged(nameof(IsReviewVisible));
        OnPropertyChanged(nameof(IsQuestionVisible));
        OnPropertyChanged(nameof(IsLessonVisible));
        OnPropertyChanged(nameof(IsExamSheetVisible));
    }

    partial void OnIsReviewChanged(bool value)
    {
        NotifyReviewVisibility();

        // Podczas nauki nazwy są na kafelkach, więc wybór „Nie pokazuj” nie ma sensu
        if (value)
        {
            _showAnswersBeforeReview = ShowAnswers;
            ShowAnswers = true;
        }
        else
        {
            ShowAnswers = _showAnswersBeforeReview;
        }

        if (IsSymbolExercise)
        {
            CreateNewSymbolQuestion();
        }
        else if (IsRecognition)
        {
            CreateNewQuestionForExercise();
        }
        else
        {
            OnLessonStarted();
        }
    }

    public bool IsShowAnswersOptionVisible => IsSymbolExercise && !IsReviewVisible;

    public bool IsNoNamesOptionVisible => !IsStudentMode && !IsReviewVisible;

    public bool IsSequentialOptionVisible => (IsNoteNameExercise || IsSymbolExercise) && !IsReviewVisible;

    public bool AreNoteNamesVisible => IsNoteNameExercise || IsIntervalExercise;

    /// <summary>W edytorze znaki ustawia się przy nucie, a edytor nut ma własny wybór wartości rytmicznych.</summary>
    public bool AreChromaticSignsVisible => !IsEditor;

    public bool AreRhythmicValuesVisible => !IsKeyExercise && !IsEditor;

    /// <summary>Ćwiczenia z pytaniem w <see cref="CurrentQuestion"/>, w których odpowiedzią jest nazwa nuty.</summary>
    public bool IsNoteNameExercise => IsNoteExercise || IsKeyExercise;

    /// <summary>Podwójne znaki chromatyczne są dostępne wszędzie poza klawiszami.</summary>
    public bool AreDoubleAccidentalsVisible => !IsKeyExercise;

    [ObservableProperty]
    private int _keyboardFrom;

    [ObservableProperty]
    private int _keyboardTo;

    public IReadOnlyList<KeyboardRangeOption> KeyboardRanges { get; } = new KeyboardRangeOption[]
    {
        new("Według klucza"),
        new("2 oktawy", 3, 4),
        new("3 oktawy", 3, 5),
        new("4 oktawy", 2, 5),
        new("5 oktaw", 2, 6),
        new("Cała klawiatura", 0, 7),
        new("Własny wybór", IsCustom: true)
    };

    /// <summary>Oktawy do własnego wyboru. Z pięciokreślnej fortepian ma tylko c, które domyka czterokreślną.</summary>
    public IReadOnlyList<string> KeyboardOctaves { get; } =
        MusicNote.Octaves.Where(octave => octave.Number <= 7).Select(octave => octave.Name).ToList();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsClefRangeVisible), nameof(IsKeyboardCustomRange), nameof(IsKeyboardRangeTextVisible))]
    private KeyboardRangeOption _selectedKeyboardRange;

    [ObservableProperty]
    private string _keyboardFromOctave;

    [ObservableProperty]
    private string _keyboardToOctave;

    public bool IsKeyboardCustomRange => SelectedKeyboardRange?.IsCustom == true;

    public bool IsKeyboardRangeTextVisible => SelectedKeyboardRange?.IsByClef == false;

    public string KeyboardRangeText => $"{N(_noteRange.KeyboardFromNumber)} — {N(_noteRange.KeyboardToNumber)}";

    /// <summary>Klucz i zakres nut nie mają znaczenia, gdy klawiatura ma osobno wybrane oktawy.</summary>
    public bool IsClefRangeVisible => !IsKeyExercise || SelectedKeyboardRange?.IsByClef != false;

    partial void OnSelectedKeyboardRangeChanged(KeyboardRangeOption value)
    {
        // Własny wybór zaczyna się od ostatnio pokazanych oktaw
        if (_isInitialized && value is { FromOctave: { } from, ToOctave: { } to })
        {
            SetKeyboardOctaves(from, to);
        }

        ApplyKeyboardRange();
    }

    partial void OnKeyboardFromOctaveChanged(string value)
    {
        if (_isInitialized && !_isSettingOctaves)
        {
            var from = OctaveIndex(value);
            SetKeyboardOctaves(from, Math.Max(from, OctaveIndex(KeyboardToOctave)));
            ApplyKeyboardRange();
        }
    }

    partial void OnKeyboardToOctaveChanged(string value)
    {
        if (_isInitialized && !_isSettingOctaves)
        {
            var to = OctaveIndex(value);
            SetKeyboardOctaves(Math.Min(to, OctaveIndex(KeyboardFromOctave)), to);
            ApplyKeyboardRange();
        }
    }

    private bool _isSettingOctaves;

    private int OctaveIndex(string name) => Math.Max(0, KeyboardOctaves.ToList().IndexOf(name));

    private void SetKeyboardOctaves(int from, int to)
    {
        _isSettingOctaves = true;
        KeyboardFromOctave = KeyboardOctaves[from];
        KeyboardToOctave = KeyboardOctaves[to];
        _isSettingOctaves = false;
    }

    private void ApplyKeyboardRange()
    {
        if (!_isInitialized || SelectedKeyboardRange is not { } range)
        {
            return;
        }

        _noteRange.KeyboardOctaves = range.IsByClef ? null : (OctaveIndex(KeyboardFromOctave), OctaveIndex(KeyboardToOctave));
        OnPropertyChanged(nameof(KeyboardRangeText));
        if (IsKeyExercise)
        {
            CreateNewKeyQuestion();
        }
    }

    public string RecognitionButtonText =>
        IsRecognition ? SelectedExercise : "Rozpoznawanie";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSymbolMissing))]
    private MusicSymbol? _currentSymbol;

    public bool IsSymbolMissing => CurrentSymbol is null;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IntervalAnswer), nameof(IsIntervalMissing))]
    private IntervalQuestion? _currentIntervalQuestion;

    /// <summary>Żaden wybrany interwał nie ma dostępnych nut, więc nie ma o co pytać.</summary>
    public bool IsIntervalMissing => CurrentIntervalQuestion is null;

    public string IntervalAnswer => CurrentIntervalQuestion is not { } question
        ? string.Empty
        : UseFullNames ? $"{question.Interval.Symbol} ({question.Interval.FullName})" : question.Interval.Symbol;

    [RelayCommand]
    private void SelectExercise(string exercise)
    {
        IsIntroVisible = false;
        var showAnswers = ShowAnswers || exercise is IntervalExercise or SymbolExercise or KeyExercise;
        SelectedExercise = exercise;
        _session.SelectExercise(exercise);
        _session.SetShowAnswers(showAnswers);
        if (exercise == SymbolExercise)
        {
            CreateNewSymbolQuestion();
        }
        else if (ExerciseSection.All.FirstOrDefault(section => section.Title == exercise) is { } section)
        {
            Dictation.ShowSection(section);
        }
        else if (exercise != TonalityMaterials)
        {
            RestoreRequiredSelections();
            if (IsEditor)
            {
                // Jak w KS2 edytor zaczyna w kluczu wiolinowym
                RestoreRange(() => SelectedClef = "wiolinowy");
            }

            UpdateNoteRange();
            CreateNewQuestionForExercise();
        }

        RefreshSessionState($"Wybrano tryb: {exercise}.");
    }

    // Symbole pozwalają odznaczyć wszystkie znaki lub wartości, a pozostałe ćwiczenia wymagają co najmniej jednej pozycji
    private void RestoreRequiredSelections()
    {
        if (_chromaticSigns.Count == 0 || (IsKeyExercise && !_chromaticSigns.Any(KeyQuestionGenerator.IsSupportedSign)))
        {
            _chromaticSigns.Add("none");
            OnPropertyChanged(nameof(IsNoAccidentalSelected));
        }

        if (_rhythmicValues.Count == 0)
        {
            _rhythmicValues.Add("cala_nuta");
            OnPropertyChanged(nameof(IsWholeNoteSelected));
        }
    }

    private void CreateNewQuestionForExercise()
    {
        if (IsIntervalExercise)
        {
            CreateNewIntervalQuestion();
        }
        else if (IsKeyExercise)
        {
            CreateNewKeyQuestion();
        }
        else if (IsRandomNotes)
        {
            RandomNotes.Reset(_noteRange);
        }
        else if (IsRandomIntervals)
        {
            RandomIntervals.Reset(_noteRange);
        }
        else if (IsEditor)
        {
            Editor.Reset(_noteRange, intervals: SelectedExercise == IntervalEditorSheet);
        }
        else
        {
            CreateNewQuestion();
        }
    }

    private void CreateNewKeyQuestion()
    {
        if (IsReviewVisible)
        {
            Review.Reset(ReviewKind.Keys, ReviewDeck.ForKeys(_noteRange), _noteRange);
            return;
        }

        KeyboardFrom = _noteRange.KeyboardFromNumber;
        KeyboardTo = _noteRange.KeyboardToNumber;
        _keyGenerator.Reset(_noteRange, ShowSequential);
        ShowKeyQuestion();
    }

    private void ShowKeyQuestion()
    {
        if (_keyGenerator.Current is { } note)
        {
            CurrentQuestion = new NoteQuestion(note, _noteRange.Clef);
        }

        IsAnswerVisible = ShowAnswers && _keyGenerator.IsAnswerShown;
    }

    private void CreateNewSymbolQuestion()
    {
        if (IsReviewVisible)
        {
            Review.Reset(ReviewKind.Symbols, ReviewDeck.ForSymbols(SymbolQuestionGenerator.CreateSymbols(_rhythmicValues, _rests, _chromaticSigns, SelectedSignGroups)), _noteRange);
            return;
        }

        _symbolGenerator.Reset(_rhythmicValues, _rests, _chromaticSigns, SelectedSignGroups, ShowSequential);
        ShowSymbolQuestion();
    }

    private void ShowSymbolQuestion()
    {
        CurrentSymbol = _symbolGenerator.Current;
        IsAnswerVisible = ShowAnswers && _symbolGenerator.IsAnswerShown;
    }

    private void CreateNewIntervalQuestion()
    {
        foreach (var option in Intervals)
        {
            option.Count = IntervalQuestionGenerator.CountPairs(option.Interval, _noteRange);
        }

        var selected = Intervals.Where(option => option.IsSelected).Select(option => option.Interval);
        if (IsReviewVisible)
        {
            Review.Reset(ReviewKind.Intervals, ReviewDeck.ForIntervals(_noteRange, selected), _noteRange);
            return;
        }

        _intervalGenerator.Reset(_noteRange, selected);
        ShowIntervalQuestion();
    }

    private void ShowIntervalQuestion()
    {
        CurrentIntervalQuestion = _intervalGenerator.Current;
        IsAnswerVisible = ShowAnswers && _intervalGenerator.IsAnswerShown;
        if (IsSoundEnabled && CurrentIntervalQuestion is { } question)
        {
            NoteSound.Play(question.Notes.ToArray());
        }
    }

    private void ApplyNoteRange()
    {
        IsIntroVisible = false;
        if (IsSymbolExercise)
        {
            CreateNewSymbolQuestion();
        }
        else if (UpdateNoteRange())
        {
            if (IsEditor)
            {
                // Zmiana klucza lub zakresu nie kasuje wpisanych nut
                Editor.SetRange(_noteRange);
                return;
            }

            CreateNewQuestionForExercise();
        }
    }

    // Zmienia klucz i zakres bez zaczynania ćwiczenia od nowa
    private void RestoreRange(Action change)
    {
        _isApplyingPreset = true;
        try
        {
            change();
        }
        finally
        {
            _isApplyingPreset = false;
        }

        UpdateNoteRange();
        OnPropertyChanged(nameof(SelectedRangeText));
        OnPropertyChanged(nameof(BassRangeText));
    }

    // Każdy ekran edytora ma własny klucz i zakres, więc po przejściu trzeba je pokazać w opcjach
    private void MoveEditor(bool previous)
    {
        Editor.Move(previous);
        if (Editor.Settings is not { } settings)
        {
            return;
        }

        RestoreRange(() =>
        {
            var previousRange = (TrebleFrom, TrebleTo, BassFrom, BassTo);
            SelectedClef = settings.Bass ? "basowy" : "wiolinowy";
            TrebleFrom = N(settings.TrebleFrom);
            TrebleTo = N(settings.TrebleTo);
            BassFrom = N(settings.BassFrom);
            BassTo = N(settings.BassTo);
            if (!SelectedRangePreset.IsCustom && previousRange != (TrebleFrom, TrebleTo, BassFrom, BassTo))
            {
                SelectedRangePreset = RangePresets.FirstOrDefault(IsCurrentRange) ?? RangePresets[^1];
            }
        });
    }

    private bool IsCurrentRange(RangePresetOption preset) =>
        preset.GetNotes?.Invoke() is var (treble, bass)
        && N(treble.From) == TrebleFrom && N(treble.To) == TrebleTo && N(bass.From) == BassFrom && N(bass.To) == BassTo;

    private bool UpdateNoteRange()
    {
        try
        {
            _noteRange.Update(SelectedClef, TrebleFrom, TrebleTo, BassFrom, BassTo, _chromaticSigns.ToList(), _rhythmicValues.ToList());
            return true;
        }
        catch (ArgumentException exception)
        {
            StatusMessage = exception.Message;
            return false;
        }
    }

    [RelayCommand]
    private void GoPrevious()
    {
        _session.Previous();
        MoveQuestion(previous: true);
        RefreshSessionState("Poprzedni ekran sesji ćwiczenia.");
    }

    partial void OnSelectedClefChanged(string value)
    {
        OnPropertyChanged(nameof(IsTrebleClefSelected));
        OnPropertyChanged(nameof(IsBassClefSelected));
        OnPropertyChanged(nameof(IsTrebleCustomRange));
        OnPropertyChanged(nameof(IsBassCustomRange));
        OnPropertyChanged(nameof(SelectedRangeText));
        OnPropertyChanged(nameof(BassRangeText));
        if (_isInitialized && !_isApplyingPreset)
        {
            ApplyNoteRange();
        }
    }
    partial void OnTrebleFromChanged(string value) => ApplyNoteRangeIfInitialized();
    partial void OnTrebleToChanged(string value) => ApplyNoteRangeIfInitialized();
    partial void OnBassFromChanged(string value) => ApplyNoteRangeIfInitialized();
    partial void OnBassToChanged(string value) => ApplyNoteRangeIfInitialized();

    private void ApplyNoteRangeIfInitialized()
    {
        OnPropertyChanged(nameof(SelectedRangeText));
        OnPropertyChanged(nameof(BassRangeText));
        if (_isInitialized && !_isApplyingPreset)
        {
            ApplyNoteRange();
        }
    }

    [RelayCommand]
    private void GoNext()
    {
        _session.Next();
        MoveQuestion(previous: false);
        RefreshSessionState("Następny ekran sesji ćwiczenia.");
    }

    [RelayCommand]
    private void GenerateNewNote()
    {
        MoveQuestion(previous: false);
    }

    [RelayCommand]
    private void HandleSpace()
    {
        // W edytorze KS2 spacja nic nie robi
        if (!IsEditor)
        {
            MoveQuestion(previous: false);
        }
    }

    partial void OnSelectedExerciseChanged(string value)
    {
        Editor.StopPlayback();
        Dictation.StopPlayback();
        OnPropertyChanged(nameof(IsLesson));
        OnPropertyChanged(nameof(IsLevelVisible));
        OnPropertyChanged(nameof(AreExerciseOptionsVisible));
        OnPropertyChanged(nameof(WindowTitle));
        OnPropertyChanged(nameof(IsIntervalExercise));
        OnPropertyChanged(nameof(IsSymbolExercise));
        OnPropertyChanged(nameof(IsNoteExercise));
        OnPropertyChanged(nameof(IsKeyExercise));
        OnPropertyChanged(nameof(IsClefRangeVisible));
        OnPropertyChanged(nameof(IsTonalityMaterials));
        OnPropertyChanged(nameof(IsRandomNotes));
        OnPropertyChanged(nameof(IsRandomIntervals));
        OnPropertyChanged(nameof(IsRandomSheet));
        OnPropertyChanged(nameof(IsEditor));
        OnPropertyChanged(nameof(AreChromaticSignsVisible));
        OnPropertyChanged(nameof(AreRhythmicValuesVisible));
        OnPropertyChanged(nameof(IsRecognition));
        NotifyReviewVisibility();
        OnPropertyChanged(nameof(IsShowAnswersOptionVisible));
        OnPropertyChanged(nameof(IsNoNamesOptionVisible));
        OnPropertyChanged(nameof(IsSequentialOptionVisible));
        OnPropertyChanged(nameof(AreNoteNamesVisible));
        OnPropertyChanged(nameof(IsTrebleCustomRange));
        OnPropertyChanged(nameof(IsBassCustomRange));
        OnPropertyChanged(nameof(SelectedRangeText));
        OnPropertyChanged(nameof(BassRangeText));
        OnPropertyChanged(nameof(IsNoteNameExercise));
        OnPropertyChanged(nameof(AreDoubleAccidentalsVisible));
        OnPropertyChanged(nameof(RecognitionButtonText));

        if (_session.ExerciseModes.Contains(value, StringComparer.Ordinal))
        {
            _session.SelectExercise(value);
            CurrentRound = _session.CurrentRound;
            ShowAnswers = _session.ShowAnswers;
            StatusMessage = $"Wybrano tryb: {value}.";
        }
    }

    partial void OnShowAnswersChanged(bool value)
    {
        _session.SetShowAnswers(value);
        OnPropertyChanged(nameof(IsNoNamesSelected));
        OnPropertyChanged(nameof(IsFullNamesSelected));
        OnPropertyChanged(nameof(IsLetterNamesSelected));
        OnPropertyChanged(nameof(IsSolmizationNamesSelected));
        if (!value)
        {
            IsAnswerVisible = false;
        }
        StatusMessage = value ? "Odpowiedzi są widoczne." : "Odpowiedzi są ukryte.";
    }

    partial void OnShowSequentialChanged(bool value)
    {
        if (IsSymbolExercise)
        {
            CreateNewSymbolQuestion();
            return;
        }

        if (IsKeyExercise)
        {
            CreateNewKeyQuestion();
            return;
        }

        if (!value)
        {
            return;
        }

        _questionGenerator.ResetSequence();
        CreateNewQuestion();
    }

    private void MoveQuestion(bool previous)
    {
        IsIntroVisible = false;
        if (IsReviewVisible)
        {
            if (!previous)
            {
                Review.Advance();
            }

            return;
        }

        if (IsLesson)
        {
            // Klawisze tych ćwiczeń obsługuje widok
            return;
        }

        if (IsTonalityMaterials)
        {
            Tonality.Move(previous);
            return;
        }

        if (IsRandomNotes)
        {
            RandomNotes.Move(previous);
            return;
        }

        if (IsRandomIntervals)
        {
            RandomIntervals.Move(previous);
            return;
        }

        if (IsEditor)
        {
            MoveEditor(previous);
            return;
        }

        if (IsIntervalExercise)
        {
            if (previous)
            {
                _intervalGenerator.Previous(ShowAnswers);
            }
            else
            {
                _intervalGenerator.Next(ShowAnswers);
            }

            ShowIntervalQuestion();
            return;
        }

        if (IsSymbolExercise)
        {
            if (previous)
            {
                _symbolGenerator.Previous(ShowAnswers);
            }
            else
            {
                _symbolGenerator.Next(ShowAnswers);
            }

            ShowSymbolQuestion();
            return;
        }

        if (IsKeyExercise)
        {
            if (previous)
            {
                _keyGenerator.Previous(ShowAnswers);
            }
            else
            {
                _keyGenerator.Next(ShowAnswers);
            }

            ShowKeyQuestion();
            return;
        }

        CurrentQuestion = previous
            ? _questionGenerator.Previous(_noteRange, ShowSequential, ShowAnswers)
            : _questionGenerator.Next(_noteRange, ShowSequential, ShowAnswers);
        IsAnswerVisible = ShowAnswers && _questionGenerator.IsAnswerShown;
    }

    private void CreateNewQuestion()
    {
        if (IsReviewVisible)
        {
            Review.Reset(ReviewKind.Notes, ReviewDeck.ForNotes(_noteRange), _noteRange);
            return;
        }

        CurrentQuestion = _questionGenerator.Create(_noteRange, ShowSequential);
        IsAnswerVisible = false;
    }

    private void RefreshSessionState(string message)
    {
        CurrentRound = _session.CurrentRound;
        ShowAnswers = _session.ShowAnswers;
        StatusMessage = $"{message} Runda: {CurrentRound}.";
    }
}
