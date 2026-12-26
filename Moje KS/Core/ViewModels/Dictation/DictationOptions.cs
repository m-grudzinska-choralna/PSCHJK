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

/// <summary>Kafelek z rodzajem ćwiczenia na ekranie wyboru.</summary>
public partial class DictationKindTile : ObservableObject
{
    private readonly Action<DictationKindInfo> _select;

    public DictationKindTile(DictationKindInfo info, Action<DictationKindInfo> select)
    {
        Info = info;
        _select = select;
    }

    public DictationKindInfo Info { get; }

    /// <summary>Program przewiduje to ćwiczenie dopiero w wyższej klasie.</summary>
    [ObservableProperty]
    private bool _isLater;

    [RelayCommand]
    private void Select() => _select(Info);
}

/// <summary>Kafelki pod wspólnym nagłówkiem na ekranie wyboru.</summary>
public sealed record ExerciseGroupTiles(string Title, IReadOnlyList<DictationKindTile> Tiles);

/// <summary>Fragment do posłuchania.</summary>
public partial class DictationFragment : ObservableObject
{
    private readonly Action _play;

    public DictationFragment(string label, Action play)
    {
        Label = label;
        _play = play;
    }

    public string Label { get; }

    [RelayCommand]
    private void Play() => _play();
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

    /// <param name="value">Długość, ujemna dla pauzy.</param>
    /// <param name="key">Cyfra, która wybiera tę wartość na klawiaturze.</param>
    public DictationValueOption(int value, int key, Action<DictationValueOption> select)
    {
        Duration = Math.Abs(value);
        IsRest = value < 0;
        Key = key;
        _select = select;
        var (rhythm, isDotted, isTriplet) = RhythmicValue.FromDuration(Duration)!.Value;
        Rhythm = rhythm.Name;
        IsDotted = isDotted;
        IsTriplet = isTriplet;
        Name = (IsRest ? Names[Rhythm].Pause : Names[Rhythm].Note) + (isDotted ? " z kropką" : isTriplet ? " w trioli" : string.Empty);
    }

    public int Duration { get; }
    public bool IsRest { get; }
    public int Key { get; }
    public string Rhythm { get; }
    public bool IsDotted { get; }
    public bool IsTriplet { get; }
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

/// <summary>Przycisk metrum.</summary>
public partial class DictationMetreOption : ObservableObject
{
    private readonly Action<DictationMetreOption> _select;

    /// <param name="key">Cyfra, która wybiera to metrum na klawiaturze, dopóki żadne nie jest wybrane.</param>
    public DictationMetreOption(Metre metre, int key, Action<DictationMetreOption> select)
    {
        Metre = metre;
        Key = key;
        _select = select;
    }

    public Metre Metre { get; }
    public int Key { get; }
    public string Name => Metre.ToString();
    public string Tip => $"Takt na {Name}";

    [ObservableProperty]
    private bool _isSelected;

    [RelayCommand]
    private void Select() => _select(this);
}

/// <summary>Przycisk, który podwyższa albo obniża nutę o półton.</summary>
public sealed record DictationSignOption(bool IsSharp, IRelayCommand Command)
{
    public string Tip => IsSharp ? "Podwyższ nutę o półton (Shift + strzałka w górę)" : "Obniż nutę o półton (Shift + strzałka w dół)";
}

/// <summary>Karta: takt układanki, melodia do wyboru albo odpowiedź w rozpoznawaniu ze słuchu.</summary>
public partial class DictationCard : ObservableObject
{
    private readonly Action<DictationCard> _select;

    public DictationCard(Action<DictationCard> select) => _select = select;

    [ObservableProperty]
    private IReadOnlyList<SheetRow>? _rows;

    public bool HasRows => Rows is not null;

    /// <summary>Numer taktu albo wariantu dyktanda.</summary>
    public int Index { get; init; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TitleLines))]
    private string _title = string.Empty;

    /// <summary>Opis znaku albo słowa jest często za długi na jeden wiersz.</summary>
    public IReadOnlyList<string> TitleLines => Title.Length > LongTitle ? TextLines.Wrap(Title, 2) : new[] { Title };

    private const int LongTitle = 24;

    public string Description { get; init; } = string.Empty;
    public bool HasDescription => Description.Length > 0;
    public EarAnswer? Answer { get; init; }
    public bool HasPicture => Answer?.Picture is not null;

    /// <summary>Po odpowiedzi na karcie stanie dłuższy napis, więc od początku jest na niego miejsce.</summary>
    public bool IsNamedLater => Answer?.SolvedTitle is not null;

    /// <summary>Numer nadany karcie przy układaniu kolejności, liczony od 1.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPlace))]
    private int? _place;

    public bool HasPlace => Place is not null;

    [ObservableProperty]
    private bool _isRight;

    [ObservableProperty]
    private bool _isMistake;

    [ObservableProperty]
    private bool _isFaded;

    /// <summary>Wybrana w próbnym teście, zanim wiadomo, czy dobrze.</summary>
    [ObservableProperty]
    private bool _isChosen;

    [RelayCommand]
    private void Select() => _select(this);
}

/// <summary>Pozycja listy „Pytaj o”.</summary>
public partial class TopicToggle : ObservableObject
{
    private readonly Action<TopicToggle> _changed;

    public TopicToggle(EarTopic topic, bool isSelected, Action<TopicToggle> changed)
    {
        Topic = topic;
        _isSelected = isSelected;
        _changed = changed;
    }

    public EarTopic Topic { get; }

    [ObservableProperty]
    private bool _isSelected;

    partial void OnIsSelectedChanged(bool value) => _changed(this);
}

/// <summary>Miejsce na jeden interwał łańcuszka.</summary>
public partial class IntervalSlot : ObservableObject
{
    private readonly Action<IntervalSlot> _select;

    public IntervalSlot(int index, Action<IntervalSlot> select)
    {
        Index = index;
        _select = select;
    }

    public int Index { get; }
    public string Number => (Index + 1).ToString(CultureInfo.InvariantCulture);
    public string Text => Step?.Text ?? "?";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text))]
    private IntervalStep? _step;

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private bool _isRight;

    [ObservableProperty]
    private bool _isMistake;

    /// <summary>Wpisuje interwał albo usuwa go (null); oznaczenie po sprawdzeniu przestaje obowiązywać.</summary>
    public void Enter(IntervalStep? step)
    {
        Step = step;
        IsRight = IsMistake = false;
    }

    public void Mark(bool isRight)
    {
        IsRight = isRight;
        IsMistake = !isRight;
    }

    [RelayCommand]
    private void Select() => _select(this);
}

/// <summary>Przycisk interwału z kierunkiem.</summary>
public partial class IntervalKey : ObservableObject
{
    private readonly Action<IntervalStep> _enter;

    public IntervalKey(IntervalStep step, Action<IntervalStep> enter)
    {
        Step = step;
        _enter = enter;
    }

    public IntervalStep Step { get; }
    public string Text => Step.Text;
    public string Name => Step.Name;

    [RelayCommand]
    private void Enter() => _enter(Step);
}

/// <summary>Interwał w górę i pod nim ten sam w dół.</summary>
/// <param name="Down">Null w prymie, bo nie ma kierunku.</param>
public sealed record IntervalKeyPair(IntervalKey Up, IntervalKey? Down)
{
    public bool HasDown => Down is not null;
}

/// <summary>Przycisk funkcji, którą podpisuje się akord.</summary>
public partial class SymbolKey : ObservableObject
{
    private readonly Action<BuildSymbol> _enter;

    /// <param name="key">Cyfra, która wybiera tę funkcję na klawiaturze.</param>
    public SymbolKey(BuildSymbol symbol, int key, Action<BuildSymbol> enter)
    {
        Symbol = symbol;
        Tip = $"{symbol.Name} (klawisz {key})";
        _enter = enter;
    }

    public BuildSymbol Symbol { get; }

    public string Tip { get; }

    [RelayCommand]
    private void Enter() => _enter(Symbol);
}
