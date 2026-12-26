using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.ViewModels;

/// <summary>Zadania z działu „Teoria” od polecenia do końca serii.</summary>
[DisplayName("7. Zbuduj na pięciolinii: seria zadań")]
public sealed class ConstructionTests
{
    public static TheoryData<DictationKind> Kinds =>
        new(DictationKindInfo.All.Where(info => info.Mode == DictationMode.Construction).Select(info => info.Kind));

    private static IReadOnlyList<StudyAnswer> GetAnswers(Student student) => student.Results.Get(StudyExercise.Get(student.Screen.Kind.Kind, false));

    /// <summary>Wszystkie nuty o stopień za wysoko, więc każda jest zła, także w innej oktawie.</summary>
    private static IReadOnlyList<MusicNote> MoveUp(int slot, IReadOnlyList<MusicNote> notes) =>
        notes.Select(note => new MusicNote(note.Number + 1)).ToList();

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Whole_series_without_mistakes(DictationKind kind)
    {
        var student = new Student(6, kind);
        var screen = student.Screen;
        var length = kind is DictationKind.BuildInterval or DictationKind.BuildChord ? 10 : 5;
        var expected = new List<string>();
        for (var number = 1; number <= length; number++)
        {
            var task = screen.Assignment!;
            Assert.Equal($"Przykład {number} z {length}{(number == 1 ? "" : $" · dobrze: {number - 1} z {number - 1}")}", screen.Details);
            Assert.Equal((task.Text, task.Hint), (screen.Message, screen.Comment));
            Assert.Equal((false, true, false), (screen.IsFinished, screen.IsTaskPaletteVisible, screen.HasSolution));
            student.Build();
            screen.CheckCommand.Execute(null);

            // Polecenie zostaje na ekranie, a sowa mówi pod nim
            Assert.Equal(task.Text, screen.Message);
            Assert.StartsWith($"Brawo! {task.Explanation}", screen.Comment);
            Assert.Equal((true, false, false), (screen.IsFinished, screen.IsTaskPaletteVisible, screen.HasSolution));
            Assert.Equal(MascotMood.Happy, screen.Mood);
            expected.AddRange(task.CreateResults(screen.Work!.Check()).Select(result => result.Asked!));
            if (number < length)
            {
                Assert.Equal("Dalej", screen.NextButtonText);
                screen.NextCommand.Execute(null);
            }
        }

        Assert.EndsWith($" Koniec serii: {length} z {length}. Gwiazdki: +3.", screen.Comment);
        Assert.Equal(3, student.Review.Stars);
        Assert.Equal(expected, GetAnswers(student).Select(answer => answer.Asked!));
        Assert.All(GetAnswers(student), answer => Assert.Equal((1, 1), (answer.Right, answer.Total)));
        Assert.Equal("Nowa seria", screen.NextButtonText);
        screen.NextCommand.Execute(null);
        Assert.Equal($"Przykład 1 z {length}", screen.Details);
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Mistake_is_explained_and_can_be_corrected(DictationKind kind)
    {
        var student = new Student(6, kind);
        var screen = student.Screen;
        var task = screen.Assignment!;
        student.Build(MoveUp);
        screen.CheckCommand.Execute(null);
        Assert.Equal((false, true, false), (screen.IsFinished, screen.IsTaskPaletteVisible, screen.HasSolution));
        Assert.Equal(MascotMood.Comforting, screen.Mood);
        var explanation = screen.Comment;
        Assert.Equal(task.Explain(screen.Work!.Check()), explanation);
        Assert.NotEqual(task.Hint, explanation);

        // Znaki przy kluczu są dobre, a w transpozycji liczą się osobno
        Assert.All(GetAnswers(student).Where(answer => answer.Asked != "znaki nowej tonacji"), answer => Assert.Equal(0, answer.Right));
        var recorded = GetAnswers(student).Count;
        Assert.Equal(task.CreateResults(screen.Work.Check()).Count, recorded);
        Assert.False(screen.NextCommand.CanExecute(null));

        // Wyjaśnienie zostaje podczas poprawiania
        screen.ClearCommand.Execute(null);
        Assert.Equal((explanation, MascotMood.Asking), (screen.Comment, screen.Mood));
        student.Build();
        Assert.Equal(explanation, screen.Comment);
        screen.CheckCommand.Execute(null);
        Assert.StartsWith($"Teraz jest dobrze! {task.Explanation}", screen.Comment);
        Assert.True(screen.IsFinished);

        // Do wyniku i do serii liczy się pierwsze sprawdzenie
        Assert.Equal(recorded, GetAnswers(student).Count);
        Assert.Contains("· dobrze: 0 z 1", screen.Details);
    }

    [Theory]
    [InlineData(5, 3)]
    [InlineData(4, 2)]
    [InlineData(3, 2)]
    [InlineData(2, 1)]
    [InlineData(1, 0)]
    public void Short_series_gives_as_many_stars_as_a_long_one(int right, int stars)
    {
        var student = new Student(6, DictationKind.WriteScale);
        for (var number = 1; number <= 5; number++)
        {
            student.Build(number <= right ? null : MoveUp);
            student.Screen.CheckCommand.Execute(null);
            if (number > right)
            {
                student.Screen.ShowSolutionCommand.Execute(null);
            }

            if (number < 5)
            {
                student.Screen.NextCommand.Execute(null);
            }
        }

        Assert.Contains($"Koniec serii: {right} z 5.", student.Screen.Comment);
        Assert.Equal(stars, student.Review.Stars);
    }

    [Fact]
    public void Incomplete_answer_is_not_checked()
    {
        var student = new Student(6, DictationKind.WriteNotes);
        var screen = student.Screen;
        var notes = screen.Assignment!.Slots.Select(slot => slot.Notes[0]).ToList();
        Assert.False(screen.CheckCommand.CanExecute(null));
        student.Put(0, notes[0]);
        Assert.True(screen.CheckCommand.CanExecute(null));
        screen.CheckCommand.Execute(null);
        Assert.Equal("Brakuje jeszcze 3 nut.", screen.Comment);
        student.Put(1, notes[1]);
        student.Put(2, notes[2]);

        // Po następnej nucie wraca wskazówka
        Assert.Equal(screen.Assignment.Hint, screen.Comment);
        screen.Confirm();
        Assert.Equal("Brakuje jeszcze 1 nuty.", screen.Comment);
        Assert.Empty(GetAnswers(student));
        Assert.All(screen.Rows!.Cast<SheetSlotsRow>().SelectMany(row => row.Slots).SelectMany(slot => slot.Notes), note => Assert.Equal("#1257A8", note.Color));

        student.Put(3, notes[3]);
        screen.Confirm();
        Assert.StartsWith("Brawo!", screen.Comment);
        Assert.Equal(4, GetAnswers(student).Sum(answer => answer.Right));
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void Solution_is_shown_next_to_the_written_notes(DictationKind kind)
    {
        var student = new Student(6, kind);
        var screen = student.Screen;
        Assert.Equal("▶  Mój zapis", screen.PlayButtonText);
        student.Build(MoveUp);
        Assert.True(screen.TogglePlaybackCommand.CanExecute(null));
        Assert.False(screen.HasOwnPlayback);
        screen.CheckCommand.Execute(null);
        var recorded = GetAnswers(student).Count;
        screen.ShowSolutionCommand.Execute(null);
        Assert.StartsWith(screen.Assignment!.Explanation, screen.Comment);
        Assert.Equal((true, true, false), (screen.IsFinished, screen.HasSolution, screen.IsSolutionBelow));
        Assert.Equal(recorded, GetAnswers(student).Count);

        // Można porównać oba zapisy
        Assert.Equal(("▶  Posłuchaj", true), (screen.PlayButtonText, screen.HasOwnPlayback));
        var written = screen.Rows!.Cast<SheetSlotsRow>().SelectMany(row => row.Slots).ToList();
        Assert.All(written, slot => Assert.Null(slot.Index));
        Assert.Contains(written.SelectMany(slot => slot.Notes), note => note.Color == EarSheet.Wrong);

        // Po zakończeniu nic się już nie zmienia
        var rows = screen.Rows;
        screen.PlaceNoteCommand.Execute(new SheetPlace(0, 30));
        screen.SetSignCommand.Execute("sharp");
        screen.AddKeyFlatCommand.Execute(null);
        screen.MoveNote(1, changeSign: false);
        screen.EnterLetter('c');
        Assert.Equal(rows, screen.Rows);
        Assert.False(screen.RemoveCommand.CanExecute(null) || screen.ClearCommand.CanExecute(null) || screen.CheckCommand.CanExecute(null));
    }

    // Kto od razu ogląda rozwiązanie, ten jeszcze nie odpowiadał. Niepełny zapis liczy się jako pomyłka
    [Theory]
    [MemberData(nameof(Kinds))]
    public void Solution_without_an_answer_is_not_a_mistake(DictationKind kind)
    {
        var student = new Student(6, kind);
        student.Screen.ShowSolutionCommand.Execute(null);
        Assert.Empty(GetAnswers(student));
        Assert.Contains("· dobrze: 0 z 1", student.Screen.Details);

        student.Screen.NextCommand.Execute(null);
        var slot = student.Screen.Assignment!.Slots.ToList().FindIndex(item => item.IsEditable);
        student.Put(slot, new MusicNote(student.Screen.Assignment.Range.To));
        student.Screen.ShowSolutionCommand.Execute(null);
        Assert.NotEmpty(GetAnswers(student));
        Assert.All(GetAnswers(student), answer => Assert.Equal((0, 1), (answer.Right, answer.Total)));
    }

    // Wpisane i wymazane to to samo co nic
    [Fact]
    public void Cleared_answer_is_not_recorded()
    {
        var student = new Student(6, DictationKind.BuildInterval);
        student.Put(1, new MusicNote(30));
        student.Screen.ClearCommand.Execute(null);
        student.Screen.ShowSolutionCommand.Execute(null);
        Assert.Empty(GetAnswers(student));
    }

    [Fact]
    public void Hint_about_an_impossible_change_is_temporary()
    {
        var student = new Student(6, DictationKind.BuildInterval);
        var screen = student.Screen;

        // Znak przy podanej nucie obowiązywałby też dla nut stawianych na tej samej linii
        while (screen.Assignment!.Slots[0].Given.Any(note => note.Number is 29 or 30))
        {
            screen.NextCommand.Execute(null);
        }

        screen.SetSignCommand.Execute("flat");
        Assert.Equal(("Najpierw postaw nutę, a potem dodaj przy niej znak.", MascotMood.Comforting), (screen.Comment, screen.Mood));
        Assert.False(screen.CheckCommand.CanExecute(null));
        student.Put(1, new MusicNote(30));
        Assert.Equal((screen.Assignment!.Hint, MascotMood.Asking), (screen.Comment, screen.Mood));
        Assert.Equal("none", screen.SelectedSign);
        screen.SetSignCommand.Execute("flat");
        Assert.Equal("flat", screen.SelectedSign);

        // Przesuwanie strzałkami i usuwanie
        screen.MoveNoteDownCommand.Execute(null);
        Assert.Equal(29, screen.Work!.SelectedNote!.Number);
        screen.MoveNote(1, changeSign: true);
        Assert.Equal("sharp", screen.SelectedSign);
        Assert.True(screen.HasSelection);
        screen.SelectNoteCommand.Execute(null);
        Assert.Equal((false, ""), (screen.HasSelection, screen.SelectedSign));
        screen.MoveSelection(1);
        Assert.True(screen.HasSelection);
        screen.RemoveCommand.Execute(null);
        Assert.False(screen.Work.HasNotes);
    }

    [Fact]
    public void Buttons_depend_on_the_task()
    {
        var student = new Student(6, DictationKind.WriteScale);
        Assert.Equal((true, false, "piszę przy kluczu"), (student.Screen.AreKeySignsVisible, student.Screen.AreDoubleSignsVisible, student.Screen.SelectedSetting!.Name));
        student.Choose("są przy kluczu");
        Assert.False(student.Screen.AreKeySignsVisible);

        student.Open(DictationKind.WriteNotes);
        Assert.Equal((false, false), (student.Screen.AreKeySignsVisible, student.Screen.AreDoubleSignsVisible));
        student.Select("podwójne");
        Assert.True(student.Screen.AreDoubleSignsVisible);
        Assert.Contains(student.Screen.Assignment!.Slots, slot => slot.Notes[0].ChromaticSign is "double-sharp" or "double-flat");

        // Litery z polecenia nie mogą wpisywać nut
        student.Screen.EnterLetter('c');
        Assert.False(student.Screen.Work!.HasNotes);
        Assert.Equal("Tu litery nie pomogą. Kliknij miejsce nuty na pięciolinii.", student.Screen.Comment);
    }

    [Theory]
    [InlineData(1, DictationKind.WriteNotes, "bez znaków, z krzyżykiem, z bemolem", "Nazwy nut", false)]
    [InlineData(1, DictationKind.WriteScale, "dur", null, false)]
    [InlineData(2, DictationKind.WriteScale, "dur", "Znaki tonacji", true)]
    [InlineData(2, DictationKind.KeyChords, "triada", "Znaki tonacji", true)]
    [InlineData(6, DictationKind.BuildInterval, "1, 2>, 2, 3>, 3, 4, 4<, 5>, 5, 6>, 6, 7, 7<, 8, 1<, 2<, 4>, 5<, 7>", "Od podanej nuty", false)]
    [InlineData(5, DictationKind.ResolvedIntervals, "4<, 5>, 2<, 7>, 4>, 5<", "Znaki tonacji", true)]
    public void Options_fit_the_exercise(int classNumber, DictationKind kind, string topics, string? setting, bool hasTonality)
    {
        var screen = new Student(classNumber, kind).Screen;
        Assert.Equal(topics, string.Join(", ", screen.Topics.Select(topic => topic.Topic.Title)));
        Assert.Equal((setting, hasTonality), (screen.Setting?.Title, screen.IsTonalityVisible));
        Assert.Equal(("Ćwiczę", true, true), (screen.TopicsTitle, screen.HasTopics, screen.IsClefVisible));

        // Opcje dyktand tu nie pasują
        Assert.False(screen.IsScored || screen.IsMetreVisible || screen.IsSlowerVisible || screen.IsTonicVisible || screen.IsFirstNoteVisible
            || screen.IsMaterialVisible || screen.IsSongVisible || screen.IsVoiceVisible);
    }

    [Fact]
    public void Chosen_key_and_clef_are_used()
    {
        var student = new Student(5, DictationKind.KeyChords);
        var screen = student.Screen;
        screen.SelectedTonality = screen.Tonalities.Single(option => option.Name == "c-moll");
        screen.IsBass = true;
        for (var number = 0; number < 5; number++)
        {
            Assert.Equal(("c-moll", true), (screen.Assignment!.Tonality.Name, screen.Assignment.Bass));
            screen.ShowSolutionCommand.Execute(null);
            screen.NextCommand.Execute(null);
        }
    }

    [Fact]
    public void Class_changes_the_material_at_once()
    {
        var student = new Student(2, DictationKind.BuildInterval);
        Assert.Equal(8, student.Screen.Topics.Count);
        student.Put(1, new MusicNote(30));
        student.Screen.SelectedLevel = Ask.Class(4);
        Assert.Equal(14, student.Screen.Topics.Count);
        Assert.False(student.Screen.Work!.HasNotes);
        Assert.Equal("raz w górę, raz w dół", student.Screen.SelectedSetting!.Name);
    }

    [Fact]
    public void Nothing_chosen_is_explained()
    {
        var student = new Student(6, DictationKind.WriteNotes);
        student.Select();
        Assert.Equal("Wybierz w panelu „Opcje” co najmniej jedną pozycję.", student.Screen.Message);
        Assert.Equal((false, null, false), (student.Screen.HasComment, student.Screen.Rows, student.Screen.IsTaskPaletteVisible));
        Assert.False(student.Screen.ShowSolutionCommand.CanExecute(null));
        student.Select("z bemolem");
        Assert.All(student.Screen.Assignment!.Slots, slot => Assert.Equal("flat", slot.Notes[0].ChromaticSign));

        // Same interwały gamy molowej w tonacji durowej
        student.Open(DictationKind.ResolvedIntervals);
        student.Screen.SelectedTonality = student.Screen.Tonalities.Single(option => option.Name == "C-dur");
        student.Select("2<", "7>");
        Assert.Equal(DictationViewModel.NoMaterial, student.Screen.Message);
        Assert.Null(student.Screen.Assignment);
        student.Screen.SelectedTonality = student.Screen.Tonalities.Single(option => option.Name == "a-moll");
        Assert.Contains("a-moll", student.Screen.Message);
    }

    // Z jednego ćwiczenia do drugiego nie przechodzą ani nuty, ani podpowiedzi
    [Fact]
    public void Other_exercise_starts_clean()
    {
        var student = new Student(6, DictationKind.WriteScale);
        student.Build(MoveUp);
        student.Screen.CheckCommand.Execute(null);
        student.Open(DictationKind.Intervals);
        Assert.Equal((false, null, null, false), (student.Screen.HasComment, student.Screen.Assignment, student.Screen.Rows, student.Screen.IsTaskPaletteVisible));
        Assert.Equal("▶  Posłuchaj", student.Screen.PlayButtonText);
        student.Open(DictationKind.Rhythm);
        Assert.Equal("▶  Całość", student.Screen.PlayButtonText);
        Assert.True(student.Screen.IsPaletteVisible);
        student.Open(DictationKind.WriteNotes);
        Assert.False(student.Screen.IsPaletteVisible);
        Assert.IsType<SheetSlotsRow>(Assert.Single(student.Screen.Rows!));
    }
}
