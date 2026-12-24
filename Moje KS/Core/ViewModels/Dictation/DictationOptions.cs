using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Pozycja listy; Value null oznacza losowanie.</summary>
public sealed record DictationOption<T>(string Name, T? Value) where T : class
{
    public override string ToString() => Name;
}

public sealed record HarmonyPlaybackOption(string Name, HarmonyPlayback? Value)
{
    public override string ToString() => Name;
}

/// <summary>Kafelek z rodzajem dyktanda na ekranie wyboru.</summary>
public partial class DictationKindTile : ObservableObject
{
    private readonly Action<DictationKindInfo> _select;

    public DictationKindTile(DictationKindInfo info, Action<DictationKindInfo> select)
    {
        Info = info;
        _select = select;
    }

    public DictationKindInfo Info { get; }

    /// <summary>Program przewiduje to dyktando dopiero w wyższej klasie.</summary>
    [ObservableProperty]
    private bool _isLater;

    [RelayCommand]
    private void Select() => _select(Info);
}

/// <summary>Fragment do posłuchania.</summary>
public partial class DictationFragment : ObservableObject
{
    private readonly Action<DictationFragment> _play;

    public DictationFragment(string label, int firstBar, int barCount, Action<DictationFragment> play)
    {
        Label = label;
        FirstBar = firstBar;
        BarCount = barCount;
        _play = play;
    }

    public string Label { get; }
    public int FirstBar { get; }
    public int BarCount { get; }

    [RelayCommand]
    private void Play() => _play(this);
}

/// <summary>Przycisk wartości rytmicznej nuty albo pauzy.</summary>
public partial class DictationValueOption : ObservableObject
{
    private static readonly Dictionary<string, (string Note, string Pause)> Names = new()
    {
        ["cala_nuta"] = ("cała nuta", "pauza całonutowa"),
        ["polnuta"] = ("półnuta", "pauza półnutowa"),
        ["cwiercnuta"] = ("ćwierćnuta", "pauza ćwierćnutowa"),
        ["osemka"] = ("ósemka", "pauza ósemkowa"),
        ["szesnastka"] = ("szesnastka", "pauza szesnastkowa")
    };

    private readonly Action<DictationValueOption> _select;

    /// <param name="value">Długość w sześćdziesięcioczwórkach, ujemna dla pauzy.</param>
    /// <param name="key">Cyfra, która wybiera tę wartość na klawiaturze.</param>
    public DictationValueOption(int value, int key, Action<DictationValueOption> select)
    {
        Duration = Math.Abs(value);
        IsRest = value < 0;
        Key = key;
        _select = select;
        var (rhythm, isDotted) = RhythmicValue.FromDuration(Duration)!.Value;
        Rhythm = rhythm.Name;
        IsDotted = isDotted;
        Name = (IsRest ? Names[Rhythm].Pause : Names[Rhythm].Note) + (isDotted ? " z kropką" : string.Empty);
    }

    public int Duration { get; }
    public bool IsRest { get; }
    public int Key { get; }
    public string Rhythm { get; }
    public bool IsDotted { get; }
    public string Name { get; }
    public string Tip => Key <= 9 ? $"{Name} (klawisz {Key})" : Name;

    [ObservableProperty]
    private bool _isSelected;

    [RelayCommand]
    private void Select() => _select(this);
}

/// <summary>Przycisk dźwięku.</summary>
public partial class DictationPitchOption : ObservableObject
{
    private readonly Action<DictationPitchOption> _select;

    public DictationPitchOption(MusicNote note, bool useSolmization, Action<DictationPitchOption> select)
    {
        Note = note;
        _select = select;
        Name = useSolmization
            ? note.SolmizationName + note.ChromaticSign switch { "sharp" => "♯", "flat" => "♭", _ => string.Empty }
            : note.OctaveNumber > 2 ? note.LetterName : note.LetterName.ToUpper(CultureInfo.InvariantCulture);
        Octave = note.OctaveNumber >= 4 ? (note.OctaveNumber - 3).ToString(CultureInfo.InvariantCulture) : string.Empty;
    }

    public MusicNote Note { get; }
    public string Name { get; }
    public string Octave { get; }
    public string Tip => Note.FullName;

    [RelayCommand]
    private void Select() => _select(this);
}

/// <summary>Karta z zapisem: takt układanki, melodia do wyboru albo odpowiedź w interwałach i trójdźwiękach.</summary>
public partial class DictationCard : ObservableObject
{
    private readonly Action<DictationCard> _select;

    public DictationCard(Action<DictationCard> select) => _select = select;

    public IReadOnlyList<SheetRow>? Rows { get; init; }

    /// <summary>Numer taktu albo wariantu dyktanda.</summary>
    public int Index { get; init; }

    public string Title { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public HarmonyAnswer? Answer { get; init; }

    [ObservableProperty]
    private bool _isRight;

    [ObservableProperty]
    private bool _isMistake;

    [ObservableProperty]
    private bool _isFaded;

    [RelayCommand]
    private void Select() => _select(this);
}

/// <summary>Interwał albo trójdźwięk, o który program ma pytać.</summary>
public partial class HarmonyToggle : ObservableObject
{
    private readonly Action _changed;

    public HarmonyToggle(HarmonyAnswer answer, Action changed)
    {
        Answer = answer;
        _changed = changed;
    }

    public HarmonyAnswer Answer { get; }

    [ObservableProperty]
    private bool _isSelected = true;

    partial void OnIsSelectedChanged(bool value) => _changed();
}
