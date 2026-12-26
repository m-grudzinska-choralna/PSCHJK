using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

public partial class DictationViewModel
{
    /// <summary>Klasa albo własny zakres, wspólny dla wszystkich ćwiczeń.</summary>
    public StudyLevel SelectedLevel
    {
        get => _study.SelectedLevel;
        set => _study.SelectedLevel = value;
    }

    [ObservableProperty]
    private IReadOnlyList<DictationOption<Tonality>> _tonalities = Array.Empty<DictationOption<Tonality>>();

    [ObservableProperty]
    private DictationOption<Tonality>? _selectedTonality;

    [ObservableProperty]
    private IReadOnlyList<DictationOption<Metre>> _metres = Array.Empty<DictationOption<Metre>>();

    [ObservableProperty]
    private DictationOption<Metre>? _selectedMetre;

    /// <summary>Odmiany moll do wyboru.</summary>
    [ObservableProperty]
    private IReadOnlyList<DictationOption<MinorVariant>> _variants = Array.Empty<DictationOption<MinorVariant>>();

    [ObservableProperty]
    private DictationOption<MinorVariant>? _selectedVariant;

    [ObservableProperty]
    private IReadOnlyList<int> _barCounts = Array.Empty<int>();

    [ObservableProperty]
    private int? _selectedBarCount;

    [ObservableProperty]
    private IReadOnlyList<DictationOption<DictationSong>> _songs = Array.Empty<DictationOption<DictationSong>>();

    [ObservableProperty]
    private DictationOption<DictationSong>? _selectedSong;

    /// <summary>Sam rytm zamiast melodii w dyktandach, które można robić na oba sposoby.</summary>
    [ObservableProperty]
    private bool _isRhythmOnly;

    [ObservableProperty]
    private bool _isBass;

    [ObservableProperty]
    private bool _giveFirstNote = true;

    /// <summary>W dwugłosie uczeń dopisuje głos górny.</summary>
    [ObservableProperty]
    private bool _writesUpper = true;

    [ObservableProperty]
    private double _tempo;

    [ObservableProperty]
    private bool _hasCountIn = true;

    [ObservableProperty]
    private bool _hasPulse;

    [ObservableProperty]
    private bool _rhythmAsMelody;

    [ObservableProperty]
    private bool _playsWritten;

    [ObservableProperty]
    private bool _useSolmization;

    /// <summary>Nagłówek listy, z której biorą się pytania albo zadania.</summary>
    public string TopicsTitle => IsConstruction || IsBars ? "Ćwiczę" : "Pytaj o";

    /// <summary>Lista „Pytaj o”. Zmiany są zapamiętywane osobno dla każdego zakresu i ćwiczenia.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TopicColumns), nameof(HasTopicChanges))]
    private IReadOnlyList<TopicToggle> _topics = Array.Empty<TopicToggle>();

    /// <summary>Lista różni się od tej, którą przewiduje klasa.</summary>
    public bool HasTopicChanges => Topics.Any(topic => topic.IsSelected != topic.Topic.IsSelected);

    private string ExerciseCode => Kind.Kind.ToString();

    /// <summary>Symbole mieszczą się po trzy w rzędzie, a słowa po dwa.</summary>
    public int TopicColumns => Topics.Any(topic => topic.Topic.Title.Length > 8) ? 2 : 3;

    /// <summary>Dodatkowa opcja ćwiczenia, np. sposób grania.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSetting))]
    private EarSetting? _setting;

    public bool HasSetting => Setting is not null;

    [ObservableProperty]
    private EarSettingItem? _selectedSetting;

    [ObservableProperty]
    private IReadOnlyList<int> _chainLengths = Array.Empty<int>();

    /// <summary>Liczba interwałów w łańcuszku.</summary>
    [ObservableProperty]
    private int? _selectedChainLength;

    /// <summary>Wolniejsze granie w rozpoznawaniu; dyktanda mają własne tempo.</summary>
    [ObservableProperty]
    private bool _isSlower;

    /// <summary>Zakres materiału rozpoznawania: wybrany przez ucznia, a w ćwiczeniu dla starszych klasa, od której się je robi.</summary>
    private StudyLevel ExerciseLevel => SelectedLevel.Number >= Kind.FromClass ? SelectedLevel : StudyLevel.Classes[Kind.FromClass - 1];

    public bool IsMaterialVisible => Kind.IsMelodyOrRhythm;

    public bool IsTonalityVisible => IsScored ? !IsCurrentRhythmOnly && !IsOwn : Tonalities.Count > 0;

    /// <summary>W rozpoznawaniu tonację podaje samo pytanie.</summary>
    public bool IsTonicVisible => IsScored && !IsCurrentRhythmOnly && IsPlayVisible;

    public bool IsVariantVisible => !IsOwn && Allows(DictationFeature.MinorVariants) && SelectedTonality?.Value?.IsMajor != true
        && SelectedLevel.Tonalities.Any(tonality => !tonality.IsMajor);

    /// <summary>W „Powtarzanym rytmie” metrum trzeba rozpoznać.</summary>
    public bool IsMetreVisible => IsScored && !IsOwn && Kind.Kind is not (DictationKind.Song or DictationKind.RhythmPattern);

    /// <summary>Odliczanie i puls. W „Powtarzanym rytmie” zdradzałyby metrum, a przy śpiewaniu są zawsze przed wzorem.</summary>
    public bool IsPulseVisible => IsScored && !IsPattern && !IsPerforming;
    public bool IsBarCountVisible => IsMetreVisible;
    public bool IsClefVisible => _exercise?.HasClef ?? (!IsCurrentRhythmOnly && !IsOwn);
    // Przy pytaniu o tempo wolniejsze granie zmieniałoby odpowiedź
    public bool IsSlowerVisible => !IsScored && (!IsTheory || IsChordWriting) && _exercise is not { HasFixedTempo: true };
    public bool IsRhythmAsMelodyVisible => IsCurrentRhythmOnly && !IsPattern && !IsTapping;
    public bool IsVoiceVisible => Kind.Kind == DictationKind.TwoVoices;
    public bool IsSongVisible => Kind.Kind == DictationKind.Song;
    public bool IsWrittenSoundVisible => IsWriting && !IsCurrentRhythmOnly;
    public bool IsSolmizationVisible => IsWrittenSoundVisible || IsSinging;
    public bool IsFirstNoteVisible =>
        !IsCurrentRhythmOnly && IsWriting && Kind.Kind is not (DictationKind.Errors or DictationKind.Gaps or DictationKind.FinishMelody);

    /// <summary>W dwugłosie klucz basowy dotyczy tylko głosu dolnego.</summary>
    public string BassText => IsVoiceVisible ? "Dolny głos w kluczu basowym" : "Klucz basowy";

    private bool IsCurrentRhythmOnly => Kind.Kind is DictationKind.Rhythm or DictationKind.RhythmPattern or DictationKind.Tapping || (IsMaterialVisible && IsRhythmOnly && !IsExam);

    /// <summary>Listy zależne od klasy. Wybór wraca do losowania i domyślnej liczby taktów.</summary>
    private void ApplyLevel()
    {
        Tempo = SelectedLevel.DefaultTempo;
        foreach (var tile in Kinds)
        {
            tile.IsLater = tile.Info.FromClass > SelectedLevel.Number;
        }

        var own = SelectedOwn?.Value;
        PrepareKind();
        PrepareOwn(own);
    }

    private void PrepareKind()
    {
        var level = SelectedLevel;
        _exercise = IsSeries || IsConstruction || IsBars ? TopicExercise.Create(Kind.Kind) : null;
        PrepareTopics();

        // Najpierw puste wybory, żeby lista po zamianie pozycji nie została bez zaznaczenia
        SelectedTonality = null;
        var tonalities = !IsScored
            ? _exercise?.GetTonalities(ExerciseLevel) ?? Array.Empty<Tonality>()
            : Kind.Kind == DictationKind.Song ? EarKeys.Get(level, isMajor: true) : level.Tonalities;
        Tonalities = tonalities.Count == 0
            ? Array.Empty<DictationOption<Tonality>>()
            : tonalities
                .Select(tonality => new DictationOption<Tonality>(tonality.Name, tonality))
                .Prepend(new DictationOption<Tonality>("losowa", null))
                .ToList();
        SelectedTonality = Tonalities.FirstOrDefault();

        SelectedMetre = null;
        Metres = DictationGenerator.GetMetres(Kind.Kind, level)
            .Select(metre => new DictationOption<Metre>(metre.ToString(), metre))
            .Prepend(new DictationOption<Metre>("losowe", null))
            .ToList();
        SelectedMetre = Metres[0];

        SelectedVariant = null;
        Variants = MinorVariant.All
            .Select(variant => new DictationOption<MinorVariant>(variant.Name, variant))
            .Prepend(new DictationOption<MinorVariant>("losowa", null))
            .ToList();
        SelectedVariant = Variants[0];

        SelectedSong = null;
        Songs = DictationSong.GetFor(level, Math.Max(level.Number, Kind.FromClass))
            .Select(song => new DictationOption<DictationSong>(song.Title, song))
            .Prepend(new DictationOption<DictationSong>("losowa", null))
            .ToList();
        SelectedSong = Songs[0];

        PrepareBarCounts(chosen: null);

        SelectedChainLength = null;
        ChainLengths = IntervalChainGenerator.Lengths;
        SelectedChainLength = IntervalChainGenerator.GetDefaultLength(ExerciseLevel);
        NotifyVisibility();
    }

    private void PrepareBarCounts(int? chosen)
    {
        // Układanka z dwóch taktów nie miałaby czego układać
        var lowest = Kind.Kind is DictationKind.Puzzle ? 4 : IsConsequent ? DictationGenerator.ShortestPeriod : 2;
        var highest = IsSinging && SelectedSetting?.Code == SingingTask.InOtherKey ? SingingTask.LongestInOtherKey
            : IsTapping ? TapTask.GetLongest(SelectedSetting?.Code)
            : 8;
        SelectedBarCount = null;
        BarCounts = new[] { 2, 4, 8 }.Where(count => count >= lowest && count <= highest).ToList();
        SelectedBarCount = chosen is { } count && BarCounts.Contains(count) ? count
            : IsPattern ? PatternBars
            // W klasach 5 i 6 uczeń pisze sam cztery takty, tak jak w dyktandach
            : IsConsequent && SelectedLevel.Number >= 5 ? 2 * DictationGenerator.ShortestPeriod
            : Math.Clamp(IsTapping ? TapTask.GetDefaultBars(SelectedSetting?.Code, SelectedLevel) : SelectedLevel.DefaultBars, lowest, highest);
    }

    /// <summary>Lista „Pytaj o” i dodatkowa opcja według klasy.</summary>
    private void PrepareTopics()
    {
        SelectedSetting = null;
        Setting = IsSinging ? SingingTask.GetSetting(SelectedLevel) : IsTapping ? TapTask.GetSetting(SelectedLevel) : _exercise?.GetSetting(ExerciseLevel);

        // Opcja wybrana przez użytkownika wraca po zmianie klasy i po powrocie do ćwiczenia
        var chosen = _study.GetOption(ExerciseCode);
        SelectedSetting = Setting?.Items.FirstOrDefault(item => item.Code == chosen) ?? Setting?.Default;
        CreateTopics();
    }

    private void CreateTopics()
    {
        var topics = IsSearch
            ? IntervalSearchGenerator.GetTopics(ExerciseLevel)
            : _exercise?.GetTopics(ExerciseLevel, SelectedSetting?.Code) ?? Array.Empty<EarTopic>();
        Topics = topics
            .Select(topic => new TopicToggle(topic, _study.IsTopicSelected(ExerciseCode, topic.Code, topic.IsSelected), OnTopicChanged))
            .ToList();
    }

    private void OnTopicChanged(TopicToggle toggle)
    {
        _study.RememberTopic(ExerciseCode, toggle.Topic.Code, toggle.IsSelected, toggle.Topic.IsSelected);
        OnPropertyChanged(nameof(HasTopicChanges));
        StartNew();
    }

    /// <summary>Przywraca listę „Pytaj o”, którą przewiduje klasa.</summary>
    [RelayCommand]
    private void ResetTopics()
    {
        _study.ForgetTopics(ExerciseCode);
        CreateTopics();
        StartNew();
    }

    private void NotifyVisibility()
    {
        OnPropertyChanged(nameof(IsTonalityVisible));
        OnPropertyChanged(nameof(IsVariantVisible));
        OnPropertyChanged(nameof(IsTonicVisible));
        OnPropertyChanged(nameof(IsClefVisible));
        OnPropertyChanged(nameof(IsMetreVisible));
        OnPropertyChanged(nameof(IsBarCountVisible));
        OnPropertyChanged(nameof(IsOwn));
        OnPropertyChanged(nameof(IsSlowerVisible));
        OnPropertyChanged(nameof(IsRhythmAsMelodyVisible));
        OnPropertyChanged(nameof(IsWrittenSoundVisible));
        OnPropertyChanged(nameof(IsSolmizationVisible));
        OnPropertyChanged(nameof(IsFirstNoteVisible));
    }

    private void OnLevelChanged()
    {
        OnPropertyChanged(nameof(SelectedLevel));
        OnPropertyChanged(nameof(IsExamOffered));
        _isLoading = true;
        ApplyLevel();
        _isLoading = false;
        StartNew();
    }

    // Pusty wybór pojawia się tylko podczas wymiany listy
    partial void OnSelectedTonalityChanged(DictationOption<Tonality>? value)
    {
        OnPropertyChanged(nameof(IsVariantVisible));
        RestartIfChosen(value);
    }

    partial void OnSelectedVariantChanged(DictationOption<MinorVariant>? value) => RestartIfChosen(value);

    partial void OnSelectedMetreChanged(DictationOption<Metre>? value) => RestartIfChosen(value);

    partial void OnSelectedSongChanged(DictationOption<DictationSong>? value) => RestartIfChosen(value);

    partial void OnSelectedChainLengthChanged(int? value) => RestartIfChosen(value);

    // Od ustawienia zależy, o co można pytać
    partial void OnSelectedSettingChanged(EarSettingItem? value)
    {
        if (_isLoading || value is null)
        {
            return;
        }

        _study.RememberOption(ExerciseCode, value.Code);
        CreateTopics();
        if (IsPerforming)
        {
            _isLoading = true;
            PrepareBarCounts(IsTapping ? null : SelectedBarCount);
            _isLoading = false;
        }

        StartNew();
    }

    partial void OnSelectedBarCountChanged(int? value) => RestartIfChosen(value);

    partial void OnIsRhythmOnlyChanged(bool value)
    {
        var loading = _isLoading;
        _isLoading = true;
        PrepareOwn(SelectedOwn?.Value);
        _isLoading = loading;
        NotifyVisibility();
        StartNew();
    }

    partial void OnIsBassChanged(bool value) => StartNew();

    partial void OnGiveFirstNoteChanged(bool value) => StartNew();

    partial void OnWritesUpperChanged(bool value) => StartNew();

    partial void OnUseSolmizationChanged(bool value)
    {
        CreatePitches();
        ShowSungNotes();
    }

    private void RestartIfChosen(object? value)
    {
        if (value is not null)
        {
            StartNew();
        }
    }
}
