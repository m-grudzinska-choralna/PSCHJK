using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Zakres materiału wspólny dla wszystkich ćwiczeń: wybrana klasa albo własny zakres, i ekran do jego układania.</summary>
public partial class StudyViewModel : ViewModelBase
{
    private readonly StudySettings _settings = StudySettings.Load();
    private StudyLevel _selectedLevel;

    public StudyViewModel()
    {
        _levels = CreateLevels();
        _selectedLevel = Levels.FirstOrDefault(level => level.Code == _settings.Selected) ?? Levels[0];
    }

    /// <summary>Wybrano inną klasę albo zmienił się wybrany własny zakres.</summary>
    public event Action? LevelChanged;

    /// <summary>Klasy, a po nich własne zakresy.</summary>
    [ObservableProperty]
    private IReadOnlyList<StudyLevel> _levels;

    /// <summary>Zapamiętywany między uruchomieniami.</summary>
    public StudyLevel SelectedLevel
    {
        get => _selectedLevel;
        set
        {
            // Podczas wymiany pozycji lista na chwilę traci wybór
            if (value is not null && value != _selectedLevel)
            {
                Select(value);
                Save();
            }
        }
    }

    public string EditButtonText => SelectedLevel.IsOwn ? "Zmień ten zakres" : "Ułóż własny zakres";

    /// <summary>Otwarty ekran układania zakresu; null, gdy jest zamknięty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEditing))]
    private StudyLevelEditor? _editor;

    public bool IsEditing => Editor is not null;

    /// <summary>Przeglądarka nie pozwala zapisywać, więc zakres zniknie po zamknięciu programu.</summary>
    [ObservableProperty]
    private bool _isSaveFailing;

    private IReadOnlyList<StudyLevel> CreateLevels() => StudyLevel.Classes.Concat(_settings.Own.Select(StudyLevel.Create)).ToList();

    private void Select(StudyLevel level)
    {
        _selectedLevel = level;
        _settings.Selected = level.Code;
        OnPropertyChanged(nameof(SelectedLevel));
        OnPropertyChanged(nameof(EditButtonText));
        LevelChanged?.Invoke();
    }

    // Bez miejsca zapisu działa się tak samo, tylko do zamknięcia programu; w Windows i w testach go nie ma
    private void Save() => IsSaveFailing = !_settings.Save() && ReviewStorage.Write is not null;

    // ---- Układanie zakresu ----

    /// <summary>Otwiera wybrany własny zakres, a z klasy zaczyna nowy.</summary>
    [RelayCommand]
    private void Edit() => Editor = SelectedLevel.IsOwn
        ? new StudyLevelEditor(SelectedLevel.ToOwn(SelectedLevel.Code, SelectedLevel.Name), GetOtherNames(SelectedLevel.Code), isNew: false)
        : new StudyLevelEditor(SelectedLevel.ToOwn(_settings.CreateCode(), CreateName(SelectedLevel)), GetOtherNames(code: null), isNew: true);

    /// <summary>Zaczyna nowy zakres od tego, co jest teraz zaznaczone.</summary>
    [RelayCommand]
    private void Copy()
    {
        if (Editor is { } editor)
        {
            var own = editor.CreateLevel();
            (own.Code, own.Name) = (_settings.CreateCode(), FindFreeName(own.Name));
            Editor = new StudyLevelEditor(own, GetOtherNames(code: null), isNew: true);
        }
    }

    [RelayCommand]
    private void SaveLevel()
    {
        if (Editor is not { CanSave: true } editor)
        {
            return;
        }

        var own = editor.CreateLevel();
        var index = _settings.Own.FindIndex(item => item.Code == own.Code);
        if (index < 0)
        {
            _settings.Own.Add(own);
        }
        else
        {
            _settings.Own[index] = own;
        }

        Editor = null;
        Replace(own.Code);
    }

    [RelayCommand]
    private void DeleteLevel()
    {
        if (Editor is not { IsNew: false } editor)
        {
            return;
        }

        var number = SelectedLevel.Number;
        _settings.Own.RemoveAll(own => own.Code == editor.Code);
        foreach (var key in _settings.Topics.Keys.Where(key => key.StartsWith(GetTopicKey(editor.Code, string.Empty), StringComparison.Ordinal)).ToList())
        {
            _settings.Topics.Remove(key);
        }

        Editor = null;
        Replace(StudyLevel.Classes[number - 1].Code);
    }

    [RelayCommand]
    public void CancelEditing() => Editor = null;

    private void Replace(string selected)
    {
        Levels = CreateLevels();
        Select(Levels.First(level => level.Code == selected));
        Save();
    }

    private IReadOnlyCollection<string> GetOtherNames(string? code) =>
        StudyLevel.Classes.Select(level => level.Name).Concat(_settings.Own.Where(own => own.Code != code).Select(own => own.Name)).ToList();

    private string CreateName(StudyLevel level) => FindFreeName($"{level.Name}, mój zakres");

    private string FindFreeName(string name)
    {
        var used = GetOtherNames(code: null);
        return Enumerable.Range(1, int.MaxValue).Select(number => number == 1 ? name : $"{name} {number}").First(item => !used.Contains(item));
    }

    // ---- Listy „Pytaj o” ----

    private static string GetTopicKey(string level, string exercise) => $"{level}|{exercise}";

    private string GetTopicKey(string exercise) => GetTopicKey(SelectedLevel.Code, exercise);

    /// <summary>Czy pozycja jest zaznaczona: tak jak zostawił ją uczeń, a bez zmian tak, jak przewiduje klasa.</summary>
    public bool IsTopicSelected(string exercise, string topic, bool isDefault) =>
        _settings.Topics.TryGetValue(GetTopicKey(exercise), out var changes)
            ? isDefault ? !changes.Contains($"-{topic}") : changes.Contains($"+{topic}")
            : isDefault;

    public void RememberTopic(string exercise, string topic, bool isSelected, bool isDefault)
    {
        var key = GetTopicKey(exercise);
        var changes = _settings.Topics.GetValueOrDefault(key) ?? new List<string>();
        changes.RemoveAll(change => change[1..] == topic);
        if (isSelected != isDefault)
        {
            changes.Add((isSelected ? "+" : "-") + topic);
        }

        if (changes.Count == 0)
        {
            _settings.Topics.Remove(key);
        }
        else
        {
            _settings.Topics[key] = changes;
        }

        Save();
    }

    public void ForgetTopics(string exercise)
    {
        if (_settings.Topics.Remove(GetTopicKey(exercise)))
        {
            Save();
        }
    }

    // ---- Dodatkowe opcje ćwiczeń ----

    /// <summary>Kod ostatnio wybranej opcji ćwiczenia, np. sposobu grania.</summary>
    public string? GetOption(string exercise) => _settings.Options.GetValueOrDefault(exercise);

    public void RememberOption(string exercise, string code)
    {
        _settings.Options[exercise] = code;
        Save();
    }
}
