using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

public partial class DictationViewModel
{
    private const string ClassKey = "moje-ks-dyktanda-klasa";

    public IReadOnlyList<DictationLevel> Levels => DictationLevel.All;

    /// <summary>Klasa ucznia, zapamiętywana między uruchomieniami.</summary>
    [ObservableProperty]
    private DictationLevel _selectedLevel = DictationLevel.All[0];

    [ObservableProperty]
    private IReadOnlyList<DictationOption<Tonality>> _tonalities = Array.Empty<DictationOption<Tonality>>();

    [ObservableProperty]
    private DictationOption<Tonality>? _selectedTonality;

    [ObservableProperty]
    private IReadOnlyList<DictationOption<Metre>> _metres = Array.Empty<DictationOption<Metre>>();

    [ObservableProperty]
    private DictationOption<Metre>? _selectedMetre;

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

    /// <summary>Lista „Pytaj o”.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TopicColumns))]
    private IReadOnlyList<TopicToggle> _topics = Array.Empty<TopicToggle>();

    /// <summary>Symbole mieszczą się po trzy w rzędzie, a słowa po dwa.</summary>
    public int TopicColumns => Topics.Any(topic => topic.Topic.Title.Length > 8) ? 2 : 3;

    /// <summary>Dodatkowa opcja ćwiczenia, np. sposób grania.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSetting))]
    private EarSetting? _setting;

    public bool HasSetting => Setting is not null;

    [ObservableProperty]
    private EarSettingItem? _selectedSetting;

    // Ustawienia wybrane przez użytkownika wracają po zmianie klasy i po powrocie do ćwiczenia
    private readonly Dictionary<DictationKind, string> _chosenSettings = new();

    [ObservableProperty]
    private IReadOnlyList<int> _chainLengths = Array.Empty<int>();

    /// <summary>Liczba interwałów w łańcuszku.</summary>
    [ObservableProperty]
    private int? _selectedChainLength;

    /// <summary>Wolniejsze granie w rozpoznawaniu; dyktanda mają własne tempo.</summary>
    [ObservableProperty]
    private bool _isSlower;

    /// <summary>Zakres materiału rozpoznawania: klasa ucznia, a w ćwiczeniu dla starszych ta, od której się je robi.</summary>
    private DictationLevel ExerciseLevel => Levels[Math.Max(SelectedLevel.Number, Kind.FromClass) - 1];

    /// <summary>Te dyktanda program przewiduje jako „melodyczne lub rytmiczne”.</summary>
    public bool IsMaterialVisible =>
        Kind.Kind is DictationKind.Choice or DictationKind.Puzzle or DictationKind.Gaps or DictationKind.Errors or DictationKind.Memory;

    public bool IsTonalityVisible => IsScored ? !IsCurrentRhythmOnly : Tonalities.Count > 0;

    /// <summary>W rozpoznawaniu tonację podaje samo pytanie.</summary>
    public bool IsTonicVisible => IsScored && !IsCurrentRhythmOnly;

    public bool IsMetreVisible => IsScored && Kind.Kind != DictationKind.Song;
    public bool IsBarCountVisible => IsMetreVisible;
    public bool IsClefVisible => IsSeries ? _exercise?.HasClef == true : !IsCurrentRhythmOnly;
    public bool IsSlowerVisible => Kind.IsRecognition && _exercise?.NeedsRecordings != true;
    public bool IsRhythmAsMelodyVisible => IsCurrentRhythmOnly;
    public bool IsVoiceVisible => Kind.Kind == DictationKind.TwoVoices;
    public bool IsSongVisible => Kind.Kind == DictationKind.Song;
    public bool IsWrittenSoundVisible => IsWriting && !IsCurrentRhythmOnly;
    public bool IsFirstNoteVisible =>
        !IsCurrentRhythmOnly && IsWriting && Kind.Kind is not (DictationKind.Errors or DictationKind.Gaps);

    /// <summary>W dwugłosie klucz basowy dotyczy tylko głosu dolnego.</summary>
    public string BassText => IsVoiceVisible ? "Dolny głos w kluczu basowym" : "Klucz basowy";

    private bool IsCurrentRhythmOnly => Kind.Kind == DictationKind.Rhythm || (IsMaterialVisible && IsRhythmOnly);

    private void InitializeOptions()
    {
        if (int.TryParse(ReviewStorage.Read?.Invoke(ClassKey), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            && Levels.FirstOrDefault(level => level.Number == number) is { } saved)
        {
            SelectedLevel = saved;
        }

        ApplyLevel();
    }

    /// <summary>Listy zależne od klasy. Wybór wraca do losowania i domyślnej liczby taktów.</summary>
    private void ApplyLevel()
    {
        Tempo = SelectedLevel.DefaultTempo;
        foreach (var tile in Kinds)
        {
            tile.IsLater = tile.Info.FromClass > SelectedLevel.Number;
        }

        PrepareKind();
    }

    private void PrepareKind()
    {
        var level = SelectedLevel;
        _exercise = IsSeries ? CreateExercise(Kind.Kind) : null;
        PrepareTopics();

        // Najpierw puste wybory, żeby lista po zamianie pozycji nie została bez zaznaczenia
        SelectedTonality = null;
        var tonalities = Kind.IsRecognition
            ? _exercise?.GetTonalities(ExerciseLevel) ?? Array.Empty<Tonality>()
            : level.Tonalities.Where(tonality => Kind.Kind != DictationKind.Song || tonality.IsMajor).ToList();
        Tonalities = tonalities.Count == 0
            ? Array.Empty<DictationOption<Tonality>>()
            : tonalities
                .Select(tonality => new DictationOption<Tonality>(tonality.Name, tonality))
                .Prepend(new DictationOption<Tonality>("losowa", null))
                .ToList();
        SelectedTonality = Tonalities.FirstOrDefault();

        SelectedMetre = null;
        Metres = level.Metres
            .Where(metre => DictationGenerator.IsMetreAvailable(Kind.Kind, metre))
            .Select(metre => new DictationOption<Metre>(metre.ToString(), metre))
            .Prepend(new DictationOption<Metre>("losowe", null))
            .ToList();
        SelectedMetre = Metres[0];

        SelectedSong = null;
        Songs = DictationSong.All
            .Where(song => song.FromClass <= Math.Max(level.Number, Kind.FromClass))
            .Select(song => new DictationOption<DictationSong>(song.Title, song))
            .Prepend(new DictationOption<DictationSong>("losowa", null))
            .ToList();
        SelectedSong = Songs[0];

        // Układanka z dwóch taktów nie miałaby czego układać
        var lowest = Kind.Kind is DictationKind.Puzzle ? 4 : 2;
        SelectedBarCount = null;
        BarCounts = new[] { 2, 4, 8 }.Where(count => count >= lowest).ToList();
        SelectedBarCount = Math.Max(lowest, level.DefaultBars);

        SelectedChainLength = null;
        ChainLengths = IntervalChainGenerator.Lengths;
        SelectedChainLength = IntervalChainGenerator.GetDefaultLength(ExerciseLevel);
        NotifyVisibility();
    }

    /// <summary>Lista „Pytaj o” i dodatkowa opcja według klasy.</summary>
    private void PrepareTopics()
    {
        Topics = Array.Empty<TopicToggle>();
        SelectedSetting = null;
        Setting = _exercise?.GetSetting(ExerciseLevel);
        var chosen = _chosenSettings.GetValueOrDefault(Kind.Kind);
        SelectedSetting = Setting?.Items.FirstOrDefault(item => item.Code == chosen) ?? Setting?.Default;
        CreateTopics();
    }

    /// <summary>Pozycje, które już były na liście, zostają zaznaczone tak jak przedtem.</summary>
    private void CreateTopics()
    {
        var previous = Topics.ToDictionary(topic => topic.Topic.Code, topic => topic.IsSelected);
        var topics = IsSearch
            ? IntervalSearchGenerator.GetTopics(ExerciseLevel)
            : _exercise?.GetTopics(ExerciseLevel, SelectedSetting?.Code) ?? Array.Empty<EarTopic>();
        Topics = topics
            .Select(topic => new TopicToggle(topic, previous.TryGetValue(topic.Code, out var isSelected) ? isSelected : topic.IsSelected, StartNew))
            .ToList();
    }

    private void NotifyVisibility()
    {
        OnPropertyChanged(nameof(IsTonalityVisible));
        OnPropertyChanged(nameof(IsTonicVisible));
        OnPropertyChanged(nameof(IsClefVisible));
        OnPropertyChanged(nameof(IsSlowerVisible));
        OnPropertyChanged(nameof(IsRhythmAsMelodyVisible));
        OnPropertyChanged(nameof(IsWrittenSoundVisible));
        OnPropertyChanged(nameof(IsFirstNoteVisible));
    }

    partial void OnSelectedLevelChanged(DictationLevel value)
    {
        if (_isLoading || value is null)
        {
            return;
        }

        ReviewStorage.Write?.Invoke(ClassKey, value.Number.ToString(CultureInfo.InvariantCulture));
        _isLoading = true;
        ApplyLevel();
        _isLoading = false;
        StartNew();
    }

    // Pusty wybór pojawia się tylko podczas wymiany listy
    partial void OnSelectedTonalityChanged(DictationOption<Tonality>? value) => RestartIfChosen(value);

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

        _chosenSettings[Kind.Kind] = value.Code;
        CreateTopics();
        StartNew();
    }

    partial void OnSelectedBarCountChanged(int? value) => RestartIfChosen(value);

    partial void OnIsRhythmOnlyChanged(bool value)
    {
        NotifyVisibility();
        StartNew();
    }

    partial void OnIsBassChanged(bool value) => StartNew();

    partial void OnGiveFirstNoteChanged(bool value) => StartNew();

    partial void OnWritesUpperChanged(bool value) => StartNew();

    partial void OnUseSolmizationChanged(bool value) => CreatePitches();

    private void RestartIfChosen(object? value)
    {
        if (value is not null)
        {
            StartNew();
        }
    }
}
