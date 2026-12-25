using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Pozycja do zaznaczenia w zakresie materiału.</summary>
public partial class StudyToggle : ObservableObject
{
    private readonly Action _changed;

    public StudyToggle(string code, string title, string description, Action changed)
    {
        Code = code;
        Title = title;
        Description = description;
        _changed = changed;
    }

    public string Code { get; }
    public string Title { get; }

    /// <summary>Pełna nazwa w podpowiedzi.</summary>
    public string Description { get; }

    /// <summary>Grupa rytmiczna narysowana na przycisku zamiast napisu.</summary>
    public RhythmCell? Rhythm { get; init; }

    public bool HasRhythm => Rhythm is not null;

    /// <summary>Najmniejsza szerokość przycisku.</summary>
    public double Width { get; init; } = 60;

    /// <summary>Pozycja potrzebna w każdym zakresie.</summary>
    public bool IsLocked { get; init; }

    public bool CanChange => !IsLocked;

    [ObservableProperty]
    private bool _isSelected;

    partial void OnIsSelectedChanged(bool value) => _changed();
}

/// <summary>Część ekranu z zakresem: nagłówek i przyciski.</summary>
/// <param name="Hint">Wyjaśnienie pod nagłówkiem; może być puste.</param>
public sealed record StudySection(string Title, string Hint, IReadOnlyList<StudyToggle> Items)
{
    public bool HasHint => Hint.Length > 0;
}

/// <summary>Układanie własnego zakresu: nazwa, klasa, od której się zaczyna, i zaznaczony materiał.</summary>
public partial class StudyLevelEditor : ObservableObject
{
    private const int MaxNameLength = 40;

    // Dziewięć w wierszu, więc pod tonacją durową stoi jej molowa równoległa
    private const double TonalityWidth = 96;

    private readonly IReadOnlyCollection<string> _otherNames;
    private readonly StudySection _tonalities;
    private readonly StudySection _metres;
    private readonly StudySection _rhythms;
    private readonly StudySection _compoundRhythms;
    private readonly StudySection _features;
    private readonly StudySection _intervals;
    private readonly StudySection _chords;
    private bool _isLoading;

    /// <param name="otherNames">Nazwy zajęte przez klasy i pozostałe zakresy.</param>
    /// <param name="isNew">Zakresu nie ma jeszcze na liście.</param>
    public StudyLevelEditor(OwnLevel own, IReadOnlyCollection<string> otherNames, bool isNew)
    {
        _otherNames = otherNames;
        Code = own.Code;
        IsNew = isNew;
        _name = own.Name;
        _selectedClass = Classes[own.Class - 1];
        _tonalities = new StudySection("Tonacje", string.Empty, StudyLevel.AllTonalities
            .Select(tonality => Create(tonality.Name, tonality.Name, DescribeSigns(tonality), TonalityWidth)).ToList());
        _metres = new StudySection("Metra", string.Empty, StudyLevel.AllMetreItems
            .Select(metre => Create(metre.ToString(), metre.ToString(), $"takt {metre}")).ToList());
        _rhythms = new StudySection("Rytmy w taktach 2/4, 3/4 i 4/4", "Półnuta z kropką i cała nuta kończą dyktanda.", CreateRhythms(isCompound: false));
        _compoundRhythms = new StudySection("Rytmy w taktach 3/8 i 6/8", string.Empty, CreateRhythms(isCompound: true));
        _features = new StudySection("Dodatki w dyktandach", "Trafiają się co kilka dyktand rytmicznych, melodycznych i pamięciowych.", DictationFeature.All
            .Select(feature => Create(feature.Code, feature.Title, feature.Name, width: 96)).ToList());
        _intervals = new StudySection("Interwały", string.Empty, StudyLevel.AllIntervals
            .Select(interval => interval.Symbol == IntervalStep.Tritone
                ? Create(interval.Symbol, IntervalStep.TritoneText, "tryton, czyli kwarta zwiększona albo kwinta zmniejszona")
                : Create(interval.Symbol, interval.Symbol, interval.FullName)).ToList());
        _chords = new StudySection("Trójdźwięki i D7", string.Empty, HarmonyAnswer.AllChords
            .Select(chord => Create(chord.Code, chord.Title, chord.Description, width: 78)).ToList());
        Sections = new[] { _tonalities, _metres, _rhythms, _compoundRhythms, _features, _intervals, _chords };
        Show(own);
    }

    public string Code { get; }
    public bool IsNew { get; }
    public string Title => IsNew ? "Nowy zakres materiału" : "Zakres materiału";
    public bool CanDelete => !IsNew;
    public IReadOnlyList<StudyLevel> Classes => StudyLevel.Classes;
    public IReadOnlyList<StudySection> Sections { get; }
    public IReadOnlyList<string> TrebleNotes => NoteRangeSettings.TrebleNotes;
    public IReadOnlyList<string> BassNotes => NoteRangeSettings.BassNotes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem), nameof(CanSave))]
    private string _name;

    /// <summary>Od klasy zależy trudność melodii i to, które ćwiczenia są dla ucznia.</summary>
    [ObservableProperty]
    private StudyLevel _selectedClass;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem), nameof(CanSave))]
    private string _trebleFrom = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem), nameof(CanSave))]
    private string _trebleTo = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem), nameof(CanSave))]
    private string _bassFrom = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Problem), nameof(CanSave))]
    private string _bassTo = string.Empty;

    /// <summary>Czego brakuje, żeby zapisać zakres; pusty, gdy wszystko jest w porządku.</summary>
    public string Problem
    {
        get
        {
            var name = Name?.Trim() ?? string.Empty;
            return name.Length == 0 ? "Wpisz nazwę zakresu."
                : name.Length > MaxNameLength ? $"Nazwa może mieć najwyżej {MaxNameLength} znaków."
                : _otherNames.Contains(name, StringComparer.CurrentCultureIgnoreCase) ? "Taka nazwa już jest. Wpisz inną."
                : !_tonalities.Items.Any(item => item.IsSelected) ? "Zaznacz co najmniej jedną tonację."
                : !_metres.Items.Any(item => item.IsSelected) ? "Zaznacz co najmniej jedno metrum."
                : IsReversed(TrebleFrom, TrebleTo) || IsReversed(BassFrom, BassTo) ? "Najniższa nuta musi leżeć pod najwyższą."
                : string.Empty;
        }
    }

    public bool CanSave => Problem.Length == 0;

    /// <summary>Program pyta, czy na pewno usunąć zakres.</summary>
    [ObservableProperty]
    private bool _isDeleting;

    [RelayCommand]
    private void AskDelete() => IsDeleting = true;

    [RelayCommand]
    private void Keep() => IsDeleting = false;

    /// <summary>Zaznacza dokładnie to, co ma klasa.</summary>
    [RelayCommand]
    private void Reset() => Show(SelectedClass.ToOwn(Code, Name));

    // Zmiana klasy zaczyna układanie od jej materiału
    partial void OnSelectedClassChanged(StudyLevel value)
    {
        if (!_isLoading && value is not null)
        {
            Reset();
        }
    }

    public OwnLevel CreateLevel() => new()
    {
        Code = Code,
        Name = Name.Trim(),
        Class = SelectedClass.Number,
        Tonalities = GetSelected(_tonalities),
        Metres = GetSelected(_metres),
        Intervals = GetSelected(_intervals),
        Chords = GetSelected(_chords),
        Rhythms = GetSelected(_rhythms).Concat(GetSelected(_compoundRhythms)).ToList(),
        Features = GetSelected(_features),
        TrebleFrom = NoteRangeSettings.NoteNumber(TrebleFrom),
        TrebleTo = NoteRangeSettings.NoteNumber(TrebleTo),
        BassFrom = NoteRangeSettings.NoteNumber(BassFrom),
        BassTo = NoteRangeSettings.NoteNumber(BassTo)
    };

    private void Show(OwnLevel own)
    {
        _isLoading = true;
        SelectedClass = Classes[own.Class - 1];
        Mark(_tonalities, own.Tonalities);
        Mark(_metres, own.Metres);
        Mark(_rhythms, own.Rhythms);
        Mark(_compoundRhythms, own.Rhythms);
        Mark(_features, own.Features);
        Mark(_intervals, own.Intervals);
        Mark(_chords, own.Chords);
        TrebleFrom = NoteRangeSettings.Notes[own.TrebleFrom];
        TrebleTo = NoteRangeSettings.Notes[own.TrebleTo];
        BassFrom = NoteRangeSettings.Notes[own.BassFrom];
        BassTo = NoteRangeSettings.Notes[own.BassTo];
        _isLoading = false;
        OnToggled();
    }

    private static void Mark(StudySection section, ICollection<string> codes)
    {
        foreach (var item in section.Items)
        {
            item.IsSelected = item.IsLocked || codes.Contains(item.Code);
        }
    }

    private static List<string> GetSelected(StudySection section) => section.Items.Where(item => item.IsSelected).Select(item => item.Code).ToList();

    private static bool IsReversed(string from, string to) => NoteRangeSettings.NoteNumber(from) >= NoteRangeSettings.NoteNumber(to);

    private IReadOnlyList<StudyToggle> CreateRhythms(bool isCompound) => RhythmCell.All
        .Where(cell => cell.IsCompound == isCompound)
        .Select(cell => new StudyToggle(cell.Code, string.Empty, cell.IsBasic ? $"{cell.Name} (jest w każdym zakresie)" : cell.Name, OnToggled)
        {
            Rhythm = cell,
            IsLocked = cell.IsBasic
        })
        .ToList();

    private StudyToggle Create(string code, string title, string description, double width = 60) =>
        new(code, title, description, OnToggled) { Width = width };

    private static string DescribeSigns(Tonality tonality) => (tonality.KeySign, tonality.KeySignLetters.Count) switch
    {
        (_, 0) => "bez znaków",
        ("krzyzyk", 1) => "1 krzyżyk",
        ("krzyzyk", var count) => $"{count} krzyżyki",
        (_, 1) => "1 bemol",
        (_, var count) => $"{count} bemole"
    };

    private void OnToggled()
    {
        if (!_isLoading)
        {
            OnPropertyChanged(nameof(Problem));
            OnPropertyChanged(nameof(CanSave));
        }
    }
}
