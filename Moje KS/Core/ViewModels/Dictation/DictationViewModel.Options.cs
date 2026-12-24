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

    [ObservableProperty]
    private IReadOnlyList<HarmonyToggle> _harmonyToggles = Array.Empty<HarmonyToggle>();

    public IReadOnlyList<HarmonyPlaybackOption> Playbacks { get; } = new HarmonyPlaybackOption[]
    {
        new("kolejno, potem razem", HarmonyPlayback.AscendingThenTogether),
        new("kolejno w górę", HarmonyPlayback.Ascending),
        new("kolejno w dół", HarmonyPlayback.Descending),
        new("razem", HarmonyPlayback.Together),
        new("za każdym razem inaczej", null)
    };

    [ObservableProperty]
    private HarmonyPlaybackOption? _selectedPlayback;

    /// <summary>Te dyktanda program przewiduje jako „melodyczne lub rytmiczne”.</summary>
    public bool IsMaterialVisible =>
        Kind.Kind is DictationKind.Choice or DictationKind.Puzzle or DictationKind.Gaps or DictationKind.Errors or DictationKind.Memory;

    public bool IsTonalityVisible => IsScored && !IsCurrentRhythmOnly;
    public bool IsMetreVisible => IsScored && Kind.Kind != DictationKind.Song;
    public bool IsBarCountVisible => IsMetreVisible;
    public bool IsClefVisible => !IsCurrentRhythmOnly;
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
        SelectedPlayback = Playbacks[0];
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

        // Najpierw puste wybory, żeby lista po zamianie pozycji nie została bez zaznaczenia
        SelectedTonality = null;
        Tonalities = level.Tonalities
            .Where(tonality => Kind.Kind != DictationKind.Song || tonality.IsMajor)
            .Select(tonality => new DictationOption<Tonality>(tonality.Name, tonality))
            .Prepend(new DictationOption<Tonality>("losowa", null))
            .ToList();
        SelectedTonality = Tonalities[0];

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

        HarmonyToggles = (Kind.Kind == DictationKind.Chords ? HarmonyAnswer.GetChords(level) : HarmonyAnswer.GetIntervals(level))
            .Select(answer => new HarmonyToggle(answer, StartNew))
            .ToList();
        NotifyVisibility();
    }

    private void NotifyVisibility()
    {
        OnPropertyChanged(nameof(IsTonalityVisible));
        OnPropertyChanged(nameof(IsClefVisible));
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

    partial void OnSelectedPlaybackChanged(HarmonyPlaybackOption? value) => RestartIfChosen(value);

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
