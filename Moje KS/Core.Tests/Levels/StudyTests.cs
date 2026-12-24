using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.ViewModels;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.Levels;

/// <summary>Układanie, zapisywanie i wybieranie własnych zakresów.</summary>
[DisplayName("16. Własny zakres: układanie i zapis")]
public sealed class StudyTests : IDisposable
{
    private const string OldClassKey = "moje-ks-dyktanda-klasa";

    private readonly Storage _storage = new();

    public void Dispose() => _storage.Dispose();

    private static StudySection GetSection(StudyLevelEditor editor, string title) => editor.Sections.Single(section => section.Title == title);

    private static StudyToggle GetItem(StudyLevelEditor editor, string section, string code) =>
        GetSection(editor, section).Items.Single(item => item.Code == code);

    private static string[] GetSelected(StudyLevelEditor editor, string section) =>
        GetSection(editor, section).Items.Where(item => item.IsSelected).Select(item => item.Code).ToArray();

    /// <summary>Układa i zapisuje nowy zakres.</summary>
    private static StudyLevel Add(StudyViewModel study, int classNumber, string name, Action<StudyLevelEditor>? change = null)
    {
        study.SelectedLevel = Ask.Class(classNumber);
        study.EditCommand.Execute(null);
        study.Editor!.Name = name;
        change?.Invoke(study.Editor);
        study.SaveLevelCommand.Execute(null);
        return study.SelectedLevel;
    }

    [Fact]
    public void New_range_starts_from_the_class()
    {
        var study = new StudyViewModel { SelectedLevel = Ask.Class(3) };
        Assert.Equal("Ułóż własny zakres", study.EditButtonText);
        Assert.False(study.IsEditing);

        study.EditCommand.Execute(null);

        var editor = study.Editor!;
        Assert.True(study.IsEditing);
        Assert.Equal("Nowy zakres materiału", editor.Title);
        Assert.False(editor.CanDelete);
        Assert.Equal("Klasa 3, mój zakres", editor.Name);
        Assert.Equal(Ask.Class(3), editor.SelectedClass);
        Assert.Equal(new[] { "C-dur", "G-dur", "F-dur", "D-dur", "B-dur", "a-moll" }, GetSelected(editor, "Tonacje"));
        Assert.Equal(new[] { "2/4", "3/4", "4/4", "3/8", "6/8" }, GetSelected(editor, "Metra"));
        Assert.Equal(new[] { "4.", "8 8 8", "4 8" }, GetSelected(editor, "Rytmy w taktach 3/8 i 6/8"));
        Assert.Equal(new[] { "dur", "moll", "zm", "zw" }, GetSelected(editor, "Trójdźwięki i D7"));
        Assert.DoesNotContain("4<", GetSelected(editor, "Interwały"));
        Assert.Equal(("g małe", "c trzykreślne", "g wielkie", "e razkreślne"), (editor.TrebleFrom, editor.TrebleTo, editor.BassFrom, editor.BassTo));
        Assert.True(editor.CanSave);

        // Samo otwarcie niczego nie zmienia
        study.CancelEditingCommand.Execute(null);
        Assert.False(study.IsEditing);
        Assert.Equal(6, study.Levels.Count);
        Assert.Equal("Klasa 3", study.SelectedLevel.Name);
    }

    [Fact]
    public void Saved_range_is_chosen_and_comes_back_after_restart()
    {
        var study = new StudyViewModel();
        var changes = 0;
        study.LevelChanged += () => changes++;
        var level = Add(study, 5, "  5a, grudzień ", editor =>
        {
            foreach (var item in GetSection(editor, "Tonacje").Items)
            {
                item.IsSelected = item.Code is "E-dur" or "f-moll";
            }

            GetItem(editor, "Rytmy w taktach 2/4, 3/4 i 4/4", "8 4.").IsSelected = true;
            GetItem(editor, "Interwały", "7<").IsSelected = false;
            editor.BassTo = "c razkreślne";
        });

        Assert.False(study.IsEditing);
        Assert.Equal(2, changes);
        Assert.Equal("5a, grudzień", level.Name);
        Assert.Equal("Zmień ten zakres", study.EditButtonText);
        Assert.Equal("Klasa 6 5a, grudzień", string.Join(" ", study.Levels.TakeLast(2)));

        var restarted = new StudyViewModel();
        Assert.Equal("5a, grudzień", restarted.SelectedLevel.Name);
        Assert.Equal(new[] { "E-dur", "f-moll" }, restarted.SelectedLevel.Tonalities.Select(tonality => tonality.Name));
        Assert.Contains(restarted.SelectedLevel.Rhythms, cell => cell.Code == "8 4.");
        Assert.DoesNotContain(restarted.SelectedLevel.Intervals, interval => interval.Symbol == "7<");
        Assert.Equal((9, 23), restarted.SelectedLevel.BassNotes);
        Assert.Equal(5, restarted.SelectedLevel.Number);
    }

    [Fact]
    public void Range_can_be_changed_copied_and_deleted()
    {
        var study = new StudyViewModel();
        Add(study, 2, "Grupa A");
        Add(study, 4, "Grupa B");

        // Zmiana nazwy i materiału zostawia zakres na swoim miejscu
        study.SelectedLevel = study.Levels.Single(level => level.Name == "Grupa A");
        study.EditCommand.Execute(null);
        Assert.Equal("Zakres materiału", study.Editor!.Title);
        Assert.True(study.Editor.CanDelete);
        study.Editor.Name = "Grupa C";
        GetItem(study.Editor, "Metra", "4/4").IsSelected = false;
        study.SaveLevelCommand.Execute(null);
        Assert.Equal(new[] { "Grupa C", "Grupa B" }, study.Levels.Skip(6).Select(level => level.Name));
        Assert.Equal("2/4 3/4", string.Join(" ", study.SelectedLevel.Metres));

        // Kopia ma to, co jest zaznaczone, a pierwowzór zostaje bez zmian
        study.EditCommand.Execute(null);
        GetItem(study.Editor!, "Metra", "3/4").IsSelected = false;
        study.CopyCommand.Execute(null);
        Assert.Equal("Nowy zakres materiału", study.Editor!.Title);
        Assert.Equal("Grupa C 2", study.Editor.Name);
        Assert.Equal(new[] { "2/4" }, GetSelected(study.Editor, "Metra"));
        study.SaveLevelCommand.Execute(null);
        Assert.Equal(new[] { "Grupa C", "Grupa B", "Grupa C 2" }, study.Levels.Skip(6).Select(level => level.Name));
        Assert.Equal("2/4 3/4", string.Join(" ", study.Levels[6].Metres));

        // Usuwanie pyta i wraca do klasy, od której zakres wychodził
        study.EditCommand.Execute(null);
        Assert.False(study.Editor.IsDeleting);
        study.Editor.AskDeleteCommand.Execute(null);
        Assert.True(study.Editor.IsDeleting);
        study.Editor.KeepCommand.Execute(null);
        Assert.False(study.Editor.IsDeleting);
        study.DeleteLevelCommand.Execute(null);
        Assert.False(study.IsEditing);
        Assert.Equal("Klasa 2", study.SelectedLevel.Name);
        Assert.Equal(new[] { "Grupa C", "Grupa B" }, new StudyViewModel().Levels.Skip(6).Select(level => level.Name));
        Assert.Equal("Klasa 2", new StudyViewModel().SelectedLevel.Name);
    }

    [Fact]
    public void Codes_of_deleted_ranges_are_not_mixed_up()
    {
        var study = new StudyViewModel();
        var codes = new[] { "A", "B", "C" }.Select(name => Add(study, 3, name).Code).ToList();
        Assert.Equal(3, codes.Distinct().Count());
        study.SelectedLevel = study.Levels.Single(level => level.Name == "B");
        study.EditCommand.Execute(null);
        study.DeleteLevelCommand.Execute(null);
        Assert.DoesNotContain(Add(study, 3, "D").Code, new[] { codes[0], codes[2] });
    }

    [Theory]
    [InlineData("", "Wpisz nazwę zakresu.")]
    [InlineData("   ", "Wpisz nazwę zakresu.")]
    [InlineData("grupa a", "Taka nazwa już jest. Wpisz inną.")]
    [InlineData("Klasa 4", "Taka nazwa już jest. Wpisz inną.")]
    [InlineData("Bardzo długa nazwa, która nie zmieści się na liście", "Nazwa może mieć najwyżej 40 znaków.")]
    public void Bad_name_is_not_saved(string name, string problem)
    {
        var study = new StudyViewModel();
        Add(study, 2, "Grupa A");
        study.SelectedLevel = Ask.Class(2);
        study.EditCommand.Execute(null);
        study.Editor!.Name = name;
        Assert.Equal(problem, study.Editor.Problem);
        Assert.False(study.Editor.CanSave);
        study.SaveLevelCommand.Execute(null);
        Assert.True(study.IsEditing);
        Assert.Equal(7, study.Levels.Count);
    }

    [Fact]
    public void Range_needs_a_key_a_metre_and_two_notes()
    {
        var study = new StudyViewModel();
        study.EditCommand.Execute(null);
        var editor = study.Editor!;
        GetItem(editor, "Tonacje", "C-dur").IsSelected = false;
        Assert.Equal("Zaznacz co najmniej jedną tonację.", editor.Problem);
        GetItem(editor, "Tonacje", "As-dur").IsSelected = true;
        Assert.True(editor.CanSave);

        GetItem(editor, "Metra", "2/4").IsSelected = false;
        GetItem(editor, "Metra", "3/4").IsSelected = false;
        Assert.Equal("Zaznacz co najmniej jedno metrum.", editor.Problem);
        GetItem(editor, "Metra", "6/8").IsSelected = true;
        Assert.True(editor.CanSave);

        (editor.TrebleFrom, editor.TrebleTo) = ("c dwukreślne", "c dwukreślne");
        Assert.Equal("Najniższa nuta musi leżeć pod najwyższą.", editor.Problem);
        editor.TrebleTo = "d dwukreślne";
        Assert.True(editor.CanSave);

        // Bez interwałów i akordów nadal można pisać dyktanda
        foreach (var item in GetSection(editor, "Interwały").Items.Concat(GetSection(editor, "Trójdźwięki i D7").Items))
        {
            item.IsSelected = false;
        }

        Assert.True(editor.CanSave);
    }

    [Fact]
    public void Beat_is_always_in_the_range()
    {
        var study = new StudyViewModel();
        var level = Add(study, 1, "Same ósemki", editor =>
        {
            var beats = editor.Sections.SelectMany(section => section.Items).Where(item => item.IsLocked).ToList();
            Assert.Equal(new[] { "4", "4." }, beats.Select(item => item.Code));
            Assert.All(beats, item => Assert.False(item.CanChange));
            Assert.All(beats, item => Assert.EndsWith("(jest w każdym zakresie)", item.Description));
            foreach (var item in GetSection(editor, "Rytmy w taktach 2/4, 3/4 i 4/4").Items.Where(item => item.CanChange))
            {
                item.IsSelected = item.Code == "8 8";
            }
        });
        Assert.Equal("4 | 8 8 | 4.", string.Join(" | ", level.Rhythms));
    }

    [Fact]
    public void Choosing_a_class_marks_its_material()
    {
        var study = new StudyViewModel();
        study.EditCommand.Execute(null);
        var editor = study.Editor!;
        editor.Name = "Moja nazwa";
        editor.SelectedClass = Ask.Class(5);
        Assert.Equal("Moja nazwa", editor.Name);
        Assert.Equal(14, GetSelected(editor, "Tonacje").Length);
        Assert.Equal(9, GetSelected(editor, "Trójdźwięki i D7").Length);

        GetItem(editor, "Tonacje", "C-dur").IsSelected = false;
        editor.ResetCommand.Execute(null);
        Assert.Equal(14, GetSelected(editor, "Tonacje").Length);
        study.SaveLevelCommand.Execute(null);
        Assert.Equal(5, study.SelectedLevel.Number);
    }

    // Tonacje stoją parami: pod durową jej molowa równoległa
    [Fact]
    public void Relative_keys_stand_in_the_same_column()
    {
        const int columns = 9;
        Assert.Equal(2 * columns, StudyLevel.AllTonalities.Count);
        for (var column = 0; column < columns; column++)
        {
            Assert.Same(StudyLevel.AllTonalities[column + columns], StudyLevel.AllTonalities[column].Relative);
            Assert.Same(StudyLevel.AllTonalities[column], StudyLevel.AllTonalities[column + columns].Relative);
        }
    }

    [Fact]
    public void Class_from_the_old_version_is_kept()
    {
        _storage.Saved[OldClassKey] = "4";
        Assert.Equal("Klasa 4", new StudyViewModel().SelectedLevel.Name);

        // Nowy zapis jest ważniejszy od starego
        _ = new StudyViewModel { SelectedLevel = Ask.Class(2) };
        Assert.Equal("Klasa 2", new StudyViewModel().SelectedLevel.Name);
    }

    [Theory]
    [InlineData("{zepsute")]
    [InlineData("null")]
    [InlineData("""{"Selected":"3","Own":null,"Topics":{},"Options":{}}""")]
    [InlineData("""{"Selected":null,"Own":[],"Topics":{},"Options":{}}""")]
    public void Damaged_settings_do_not_stop_the_program(string text)
    {
        _storage.Saved[StudySettings.Key] = text;
        var study = new StudyViewModel();
        Assert.Equal("Klasa 1", study.SelectedLevel.Name);
        Assert.Equal(text, _storage.Saved[StudySettings.Key + "-uszkodzone"]);
        study.SelectedLevel = Ask.Class(6);
        Assert.Equal("Klasa 6", new StudyViewModel().SelectedLevel.Name);
    }

    [Fact]
    public void Range_works_without_saving_until_the_program_closes()
    {
        _storage.CanWrite = false;
        var study = new StudyViewModel();
        Assert.False(study.IsSaveFailing);
        var level = Add(study, 3, "Tylko teraz");
        Assert.True(study.IsSaveFailing);
        Assert.Same(level, study.SelectedLevel);

        _storage.CanWrite = true;
        study.SelectedLevel = Ask.Class(1);
        Assert.False(study.IsSaveFailing);
        Assert.Contains(new StudyViewModel().Levels, item => item.Name == "Tylko teraz");
    }

    // ---- Lista „Pytaj o” ----

    private static string[] GetTopics(Student student) =>
        student.Screen.Topics.Where(topic => topic.IsSelected).Select(topic => topic.Topic.Title).ToArray();

    private static TopicToggle GetTopic(Student student, string title) => student.Screen.Topics.Single(topic => topic.Topic.Title == title);

    [Fact]
    public void Chosen_topics_come_back_after_restart()
    {
        var student = new Student(2, DictationKind.Intervals);
        Assert.False(student.Screen.HasTopicChanges);
        GetTopic(student, "4").IsSelected = false;
        Assert.True(student.Screen.HasTopicChanges);

        // Inna klasa i inne ćwiczenie mają swoje listy
        var restarted = new Student(3, DictationKind.Intervals);
        Assert.False(restarted.Screen.HasTopicChanges);
        restarted.Screen.SelectedLevel = Ask.Class(2);
        Assert.Equal(new[] { "1", "2>", "2", "3>", "3", "5", "8" }, GetTopics(restarted));
        restarted.Open(DictationKind.IntervalSearch);
        Assert.False(restarted.Screen.HasTopicChanges);

        restarted.Open(DictationKind.Intervals);
        restarted.Screen.ResetTopicsCommand.Execute(null);
        Assert.False(restarted.Screen.HasTopicChanges);
        Assert.Contains("4", GetTopics(restarted));
        Assert.Contains("4", GetTopics(new Student(2, DictationKind.Intervals)));
    }

    // Zapamiętana jest tylko różnica, więc cofnięcie zmiany niczego nie zostawia
    [Fact]
    public void Undone_change_of_topics_is_forgotten()
    {
        var student = new Student(2, DictationKind.Intervals);
        GetTopic(student, "4").IsSelected = false;
        Assert.Contains("\"-", _storage.Saved[StudySettings.Key]);
        GetTopic(student, "4").IsSelected = true;
        Assert.False(student.Screen.HasTopicChanges);
        Assert.DoesNotContain("\"-", _storage.Saved[StudySettings.Key]);
    }

    [Fact]
    public void Exercise_setting_comes_back_after_restart()
    {
        const string melody = "melodia w tej gamie";
        new Student(6, DictationKind.Scales).Choose(melody);
        var restarted = new Student(6, DictationKind.Scales);
        Assert.Equal(melody, restarted.Screen.SelectedSetting!.Name);
        Assert.Equal("W jakiej gamie jest ta melodia?", restarted.Screen.Message);
    }

    [Fact]
    public void Topics_of_a_range_survive_renaming_and_disappear_with_the_range()
    {
        var study = new StudyViewModel();
        var screen = new DictationViewModel(new ReviewViewModel(), study) { IsSoundEnabled = false };
        void Open() => screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.Intervals).SelectCommand.Execute(null);

        var code = Add(study, 2, "Stara nazwa").Code;
        Open();
        screen.Topics.Single(topic => topic.Topic.Title == "8").IsSelected = false;
        study.EditCommand.Execute(null);
        study.Editor!.Name = "Nowa nazwa";
        study.SaveLevelCommand.Execute(null);
        Assert.Equal(code, study.SelectedLevel.Code);
        Assert.False(screen.Topics.Single(topic => topic.Topic.Title == "8").IsSelected);

        study.EditCommand.Execute(null);
        study.DeleteLevelCommand.Execute(null);
        Assert.DoesNotContain($"\"{code}|", _storage.Saved[StudySettings.Key]);
        Assert.True(screen.Topics.Single(topic => topic.Topic.Title == "8").IsSelected);
    }

    // ---- Jeden zakres w całym programie ----

    [Fact]
    public void One_class_works_in_the_whole_program()
    {
        var main = new MainViewModel { IsSoundEnabled = false };
        Assert.True(main.IsLevelVisible);
        main.Study.SelectedLevel = Ask.Class(2);
        Assert.Equal("Klasa 2", main.Dictation.SelectedLevel.Name);
        Assert.Equal(("g małe", "g dwukreślne", "c małe", "c razkreślne"), (main.TrebleFrom, main.TrebleTo, main.BassFrom, main.BassTo));
        Assert.Equal("1 2> 2 3> 3 4 5 8", GetIntervals(main));

        // Tryton z klasy 4 to w nutach dwa różne interwały
        main.Dictation.SelectedLevel = Ask.Class(4);
        Assert.Equal("Klasa 4", main.Study.SelectedLevel.Name);
        Assert.Equal(("g małe", "c trzykreślne", "c wielkie", "f razkreślne"), (main.TrebleFrom, main.TrebleTo, main.BassFrom, main.BassTo));
        Assert.Equal("1 2> 2 3> 3 4 4< 5> 5 6> 6 7 7< 8", GetIntervals(main));
        Assert.Equal("Klasa 4", new MainViewModel().Study.SelectedLevel.Name);
    }

    private static string GetIntervals(MainViewModel main) =>
        string.Join(" ", main.Intervals.Where(option => option.IsSelected).OrderBy(option => option.Row).ThenBy(option => option.Column)
            .Select(option => option.Interval.Symbol));

    [Fact]
    public void Symbols_and_materials_do_not_depend_on_the_class()
    {
        var main = new MainViewModel { IsSoundEnabled = false };
        var visible = new[]
            {
                "Rozpoznawanie nut", "Rozpoznawanie symboli", "Rozpoznawanie klawiszy", "Rozpoznawanie interwałów", "Dyktanda", "Teoria", "Tonacje",
                "Losowe nuty"
            }
            .Where(exercise =>
            {
                main.SelectExerciseCommand.Execute(exercise);
                return main.IsLevelVisible;
            });
        Assert.Equal(new[] { "Rozpoznawanie nut", "Rozpoznawanie klawiszy", "Rozpoznawanie interwałów", "Dyktanda", "Teoria", "Losowe nuty" }, visible);
    }

    [Fact]
    public void Notes_chosen_by_hand_stay_when_the_class_changes()
    {
        var main = new MainViewModel { IsSoundEnabled = false };
        main.SelectedRangePreset = main.RangePresets.Single(preset => preset.Name == "Pełny zakres");
        Assert.Equal(("g małe", "c czterokreślne", "a subkontra", "f razkreślne"), (main.TrebleFrom, main.TrebleTo, main.BassFrom, main.BassTo));
        main.Study.SelectedLevel = Ask.Class(3);
        Assert.Equal("c czterokreślne", main.TrebleTo);

        main.SelectedRangePreset = main.RangePresets.Single(preset => preset.IsCustom);
        main.TrebleTo = "e dwukreślne";
        main.Study.SelectedLevel = Ask.Class(1);
        Assert.Equal("e dwukreślne", main.TrebleTo);

        main.SelectedRangePreset = main.RangePresets.Single(preset => preset.Name == "Według klasy");
        Assert.Equal(("h małe", "e dwukreślne", "f małe", "c razkreślne"), (main.TrebleFrom, main.TrebleTo, main.BassFrom, main.BassTo));
    }

    [Fact]
    public void Recognised_notes_come_from_the_range()
    {
        var main = new MainViewModel { IsSoundEnabled = false };
        Add(main.Study, 1, "Trzy nuty", editor => (editor.TrebleFrom, editor.TrebleTo) = ("g razkreślne", "h razkreślne"));
        main.SelectExerciseCommand.Execute("Rozpoznawanie nut");
        var notes = new HashSet<string>();
        for (var question = 0; question < 40; question++)
        {
            notes.Add(main.CurrentQuestion!.Note);
            main.GenerateNewNoteCommand.Execute(null);
        }

        Assert.Equal(new[] { "a razkreślne", "g razkreślne", "h razkreślne" }, notes.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Chosen_intervals_are_remembered_for_the_class()
    {
        var main = new MainViewModel { IsSoundEnabled = false };
        main.SelectExerciseCommand.Execute("Rozpoznawanie interwałów");
        main.Study.SelectedLevel = Ask.Class(2);
        Assert.False(main.HasIntervalChanges);
        Assert.NotNull(main.CurrentIntervalQuestion);
        main.Intervals.Single(option => option.Interval.Symbol == "6").IsSelected = true;
        main.Intervals.Single(option => option.Interval.Symbol == "1").IsSelected = false;
        Assert.True(main.HasIntervalChanges);

        var restarted = new MainViewModel { IsSoundEnabled = false };
        Assert.Equal("2> 2 3> 3 4 5 6 8", GetIntervals(restarted));
        restarted.Study.SelectedLevel = Ask.Class(1);
        Assert.Equal("1 3> 3 5 8", GetIntervals(restarted));
        restarted.Study.SelectedLevel = Ask.Class(2);
        restarted.ResetIntervalsCommand.Execute(null);
        Assert.Equal("1 2> 2 3> 3 4 5 8", GetIntervals(restarted));
        Assert.False(restarted.HasIntervalChanges);
    }

    // W kluczu basowym klasa 1 zna pięć nut, więc oktawy nie ma i przycisk się nie pokazuje. Czerwony jest tylko wybór użytkownika
    [Fact]
    public void Interval_of_the_class_without_notes_is_hidden()
    {
        var main = new MainViewModel { IsSoundEnabled = false };
        main.SelectExerciseCommand.Execute("Rozpoznawanie interwałów");
        main.IsBassClefSelected = true;
        var octave = main.Intervals.Single(option => option.Interval.Symbol == "8");
        Assert.Equal((0, true, false, false), (octave.Count, octave.IsSelected, octave.IsVisible, octave.IsUnavailable));
        var sixth = main.Intervals.Single(option => option.Interval.Symbol == "6");
        Assert.False(sixth.IsVisible);
        sixth.IsSelected = true;
        Assert.Equal((true, true), (sixth.IsVisible, sixth.IsUnavailable));
    }

    [Fact]
    public void Editor_keeps_the_notes_when_the_class_changes()
    {
        var main = new MainViewModel { IsSoundEnabled = false };
        main.SelectExerciseCommand.Execute("Edytor nut");
        main.Editor.EnterNote('g');
        main.Editor.EnterNote('a');
        string GetNotes() => string.Join(" ", main.Editor.Rows!.OfType<SheetBarsRow>().SelectMany(Reader.GetNotes).Select(note => note.Note.FullName));
        var before = GetNotes();
        Assert.NotEmpty(before);
        main.Study.SelectedLevel = Ask.Class(5);
        Assert.Equal(before, GetNotes());
    }
}
