using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.Rhythm;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.ViewModels;

/// <summary>Nauczyciel wczytuje dyktanda, a uczniowie robią je w zwykłych ćwiczeniach.</summary>
[DisplayName("22. Własne dyktanda: przebieg")]
public sealed class OwnDictationsScreenTests : IDisposable
{
    private readonly Storage _storage = new();
    private readonly Files _files = new();
    private readonly Func<string, Task>? _copier = TextCopier.Write;
    private readonly List<string> _copied = new();
    private MainViewModel _main;

    public OwnDictationsScreenTests()
    {
        WorksheetLink.PageAddress = null;
        TextCopier.Write = text =>
        {
            _copied.Add(text);
            return Task.CompletedTask;
        };
        _main = CreateMain();
    }

    public void Dispose()
    {
        Lesson.StopPlayback();
        WorksheetLink.PageAddress = null;
        TextCopier.Write = _copier;
        _files.Dispose();
        _storage.Dispose();
    }

    private static MainViewModel CreateMain() => new() { IsSoundEnabled = false };

    private DictationViewModel Lesson => _main.Dictation;
    private OwnDictationsViewModel Teacher => _main.OwnDictations;
    private OwnDictationRow First => Teacher.Rows[0];

    private async Task Load(string name, params string[] measures)
    {
        _files.ChosenBytes = (name, MusicXml.ToBytes(MusicXml.Create(measures)));
        await Teacher.LoadCommand.ExecuteAsync(null);
    }

    private Task LoadMelody(string title = "Dyktando 1", int fifths = 0, string first = "C4")
    {
        _files.ChosenBytes = ($"{title}.musicxml", MusicXml.ToBytes(MusicXml.Create(
            MusicXml.Attributes(fifths) + "<sound tempo=\"72\"/>" + MusicXml.Notes($"{first} 1, E4 1, G4 2"), MusicXml.Notes("A4 1, G4 1, F4 1, E4 1"),
            MusicXml.Notes("D4 1, D4 1, E4 1, F4 1"), MusicXml.Notes("G4 1, D4 1, C4 2")).Replace("<work-title>Dyktando 1", $"<work-title>{title}")));
        return Teacher.LoadCommand.ExecuteAsync(null);
    }

    private void Start(string exercise, int row = 0) => Teacher.Rows[row].Buttons.Single(button => button.Title == exercise).Command.Execute(null);

    [Fact]
    public async Task Loaded_dictation_is_written_and_checked()
    {
        Teacher.OpenCommand.Execute(null);
        Assert.Equal((true, true, false), (Teacher.IsOpen, _main.HasDialog, Teacher.HasRows));
        await LoadMelody();
        Assert.Equal(MusicXmlReader.Extensions, _files.Extensions);
        Assert.Equal(("Wczytano: Dyktando 1. Wybierz ćwiczenie.", false, "Dyktando 1", "C-dur · 4/4 · 4 takty"), (Teacher.Message, Teacher.HasProblems, First.Title, First.Details));

        Start("Zapis całości");
        Assert.Equal((false, true, DictationKind.MelodyRhythm), (Teacher.IsOpen, Lesson.IsExercise, Lesson.Kind.Kind));
        Assert.Equal(("C-dur · 4/4 · 4 takty", 72d, "Dyktando 1"), (Lesson.Details, Lesson.Tempo, Lesson.SelectedOwn!.Name));
        Assert.Equal(_main.OwnDictations.Rows[0].Dictation.Bars, Lesson.Dictation!.Bars);
        new Student(Lesson).Write();
        Lesson.CheckCommand.Execute(null);
        Assert.StartsWith("Brawo, bezbłędnie!", Lesson.Message);

        // Bez innego dyktanda „Następne” daje jeszcze raz to samo
        Lesson.NextCommand.Execute(null);
        Assert.Equal(("Dyktando 1", false), (Lesson.SelectedOwn!.Name, Lesson.IsFinished));
        Assert.Equal(First.Dictation.Bars, Lesson.Dictation!.Bars);
    }

    [Fact]
    public async Task Options_the_teacher_has_set_are_hidden()
    {
        Assert.False(Lesson.IsOwnListVisible);
        await LoadMelody();
        Start("Zapis całości");
        Assert.True(Lesson.IsOwnListVisible && Lesson.IsOwn && Lesson.IsFirstNoteVisible && Lesson.IsPulseVisible);
        Assert.False(Lesson.IsTonalityVisible || Lesson.IsMetreVisible || Lesson.IsBarCountVisible || Lesson.IsClefVisible || Lesson.IsVariantVisible);
        Lesson.SelectedOwn = Lesson.OwnDictations[0];
        Assert.False(Lesson.IsOwn);
        Assert.True(Lesson.IsTonalityVisible && Lesson.IsMetreVisible && Lesson.IsBarCountVisible && Lesson.IsClefVisible);

        // Z menu zaczyna się od losowanych, a ćwiczenia bez zapisu melodii nie mają listy
        Lesson.Kinds.Single(tile => tile.Info.Kind == DictationKind.Memory).SelectCommand.Execute(null);
        Assert.Equal((true, false), (Lesson.IsOwnListVisible, Lesson.IsOwn));
        Lesson.Kinds.Single(tile => tile.Info.Kind == DictationKind.Intervals).SelectCommand.Execute(null);
        Assert.False(Lesson.IsOwnListVisible);
    }

    [Fact]
    public async Task Next_goes_through_all_dictations()
    {
        await LoadMelody("A");
        await LoadMelody("B", first: "D4");
        await LoadMelody("C", first: "E4");
        Start("Uzupełnianka", row: 1);
        var names = new List<string>();
        for (var index = 0; index < 4; index++)
        {
            names.Add(Lesson.SelectedOwn!.Name);
            Assert.Equal(Lesson.SelectedOwn.Value!.Bars, Lesson.Dictation!.Bars);
            Lesson.NextCommand.Execute(null);
        }

        Assert.Equal(new[] { "B", "A", "C", "B" }, names);
    }

    [Fact]
    public async Task Every_exercise_can_be_done()
    {
        await LoadMelody();
        foreach (var title in First.Buttons.Select(button => button.Title).ToList())
        {
            Start(title);
            Assert.True(Lesson.IsOwn && Lesson.Dictation is not null, title);
            Assert.Equal(title == "Sam rytm", Lesson.Dictation!.IsRhythmOnly);
            if (Lesson.IsWriting && title != "Znajdź błędy")
            {
                new Student(Lesson).Write();
                Lesson.CheckCommand.Execute(null);
                Assert.True(Lesson.IsFinished, $"{title}: {Lesson.Message}");
            }
        }
    }

    // Uczeń musi mieć przyciski do wszystkiego, co wpisał nauczyciel, także w klasie 1
    [Fact]
    public void Class_does_not_limit_the_teacher()
    {
        var book = OwnDictationBook.Load();
        foreach (var dictation in new[] { OwnDictationTests.Melody, OwnDictationTests.Tied, OwnDictationTests.RhythmOnly, OwnDictationTests.Longest })
        {
            book.Add(dictation);
        }

        _main = CreateMain();
        _main.Study.SelectedLevel = Ask.Class(1);
        foreach (var row in Teacher.Rows.Select((_, index) => index))
        {
            Start("Zapis całości", row);
            new Student(Lesson).Write();
            Lesson.CheckCommand.Execute(null);
            Assert.StartsWith("Brawo, bezbłędnie!", Lesson.Message);
        }

        Start("Zapis całości");
        Assert.Equal(new[] { "Takty 1–4", "Takty 5–8", "Takty 9–12", "Takty 13–16" }, Lesson.Fragments.Select(fragment => fragment.Label));

        // Zmiana klasy nie zmienia dyktanda
        var chosen = Lesson.SelectedOwn!.Name;
        _main.Study.SelectedLevel = Ask.Class(5);
        Assert.Equal(chosen, Lesson.SelectedOwn!.Name);
    }

    [Fact]
    public async Task Exercise_that_cannot_be_made_is_explained()
    {
        // Cała nuta nie ma innego rytmu, więc nie ma czego zepsuć
        await Load("Bębny.mxl", MusicXml.Attributes(clef: MusicXml.Percussion) + MusicXml.Notes("x 4"), MusicXml.Notes("x 4"));
        Start("Znajdź błędy");
        Assert.Null(Lesson.Dictation);
        Assert.Equal("Z tej melodii nie da się ułożyć takiego ćwiczenia. Wybierz inne ćwiczenie albo dyktando.", Lesson.Message);
    }

    [Fact]
    public async Task Practice_test_does_not_use_them()
    {
        await LoadMelody();
        Start("Zapis całości");
        Lesson.OpenExamCommand.Execute(null);
        Lesson.Exam.StartCommand.Execute(null);
        Assert.True(Lesson.Exam.IsRunning);
        Assert.False(Lesson.IsOwn);
        Lesson.StopPlayback();
        Lesson.Exam.StopCommand.Execute(null);
        Lesson.Exam.StopCommand.Execute(null);
    }

    [Fact]
    public async Task Rhythm_only_changes_the_list()
    {
        await LoadMelody();
        await Load("Bębny.mxl", MusicXml.Attributes(clef: MusicXml.Percussion) + MusicXml.Notes("x 1, x 1, x 2"), MusicXml.Notes("x 2, x 1, x 1"));
        Start("Uzupełnianka", row: 1);
        Assert.Equal(new[] { "losowe", "Dyktando 1" }, Lesson.OwnDictations.Select(option => option.Name));
        Lesson.IsRhythmOnly = true;
        Assert.Equal((3, "Dyktando 1", true), (Lesson.OwnDictations.Count, Lesson.SelectedOwn!.Name, Lesson.Dictation!.IsRhythmOnly));

        // Sam rytm nie ma wysokości, więc po powrocie do melodii program losuje swoją
        Lesson.SelectedOwn = Lesson.OwnDictations.Single(option => option.Value is { IsRhythmOnly: true });
        Lesson.IsRhythmOnly = false;
        Assert.Equal((false, false), (Lesson.IsOwn, Lesson.Dictation!.IsRhythmOnly));
        Start("Uzupełnianka");
        Assert.True(Lesson.IsRhythmOnly && Lesson.IsOwn);
    }

    // ---- Ekran nauczyciela ----

    [Fact]
    public async Task Problems_are_explained()
    {
        await Load("Zła.musicxml", MusicXml.Attributes() + MusicXml.Notes("C4 4"), MusicXml.Notes("C4 3"), MusicXml.Notes("C2 4"));
        Assert.Equal("Nie wczytano pliku „Zła.musicxml”. Popraw go w MuseScore i zapisz jeszcze raz.", Teacher.Message);
        Assert.Equal("• Takt 3: nuta za nisko albo za wysoko dla tego klucza.", Teacher.Problems);
        Assert.False(Teacher.HasRows);

        await Load("Zła.musicxml", Enumerable.Repeat(MusicXml.Notes("C2 4"), 7).Prepend(MusicXml.Attributes() + MusicXml.Notes("C4 4")).ToArray());
        Assert.Equal((6, "• i jeszcze 2"), (Teacher.Problems.Split('\n').Length, Teacher.Problems.Split('\n')[^1]));

        // Zamknięte okno wyboru niczego nie zmienia, a za duży plik jest wyjaśniony
        _files.ChosenBytes = null;
        await Teacher.LoadCommand.ExecuteAsync(null);
        Assert.Equal((string.Empty, false), (Teacher.Message, Teacher.HasProblems));
        _files.CanOpen = false;
        await Teacher.LoadCommand.ExecuteAsync(null);
        Assert.Equal("Nie udało się otworzyć pliku. Może być za duży.", Teacher.Message);
        Teacher.OpenCommand.Execute(null);
        Assert.Equal(string.Empty, Teacher.Message);
    }

    [Fact]
    public async Task Key_can_be_corrected()
    {
        await LoadMelody();
        Start("Zapis całości");
        Assert.Equal(("To jest a-moll", true), (First.OtherKeyText, First.HasOtherKey));
        First.ChangeKeyCommand.Execute(null);
        Assert.Equal(("a-moll · 4/4 · 4 takty", "To jest C-dur"), (First.Details, First.OtherKeyText));
        Assert.Equal("a-moll", OwnDictationBook.Load().Items[0].Tonality.Name);
    }

    [Fact]
    public async Task Deleting_needs_two_clicks()
    {
        await LoadMelody();
        Start("Zapis całości");
        First.DeleteCommand.Execute(null);
        Assert.Equal(("Na pewno?", 1), (First.DeleteText, Teacher.Rows.Count));
        var deleted = Lesson.Dictation!.Bars;
        First.DeleteCommand.Execute(null);
        Assert.NotSame(deleted, Lesson.Dictation?.Bars);
        Assert.False(Teacher.HasRows || Lesson.IsOwn || Lesson.IsOwnListVisible);
        Assert.NotNull(Lesson.Dictation);
        Assert.Empty(OwnDictationBook.Load().Items);
    }

    [Fact]
    public async Task Failed_saving_is_shown()
    {
        _storage.CanWrite = false;
        await LoadMelody();
        Assert.True(Teacher.IsSaveFailing && Teacher.HasRows);
        _storage.CanWrite = true;
        First.ChangeKeyCommand.Execute(null);
        Assert.False(Teacher.IsSaveFailing);
    }

    // ---- Linki dla uczniów ----

    [Fact]
    public async Task Pupil_opens_the_link()
    {
        const string page = "https://szkola.pl/ks/";
        WorksheetLink.PageAddress = page;
        await LoadMelody();
        Start("Uzupełnianka");
        Assert.Equal("Kopiuj link dla uczniów", Lesson.OwnLinkText);
        await Lesson.CopyOwnLinkCommand.ExecuteAsync(null);
        Assert.Equal(("Skopiowany!", false), (Lesson.OwnLinkText, Lesson.IsOwnLinkLocal));
        Lesson.NextCommand.Execute(null);

        // Inny komputer
        _storage.Saved.Clear();
        WorksheetLink.PageAddress = Assert.Single(_copied);
        _main = CreateMain();
        Assert.Equal((DictationKind.Gaps, "Dyktando 1", "C-dur · 4/4 · 4 takty", false), (Lesson.Kind.Kind, Lesson.SelectedOwn!.Name, Lesson.Details, _main.HasLinkMessage));
        Assert.True(Lesson.IsExercise);
        Assert.Single(OwnDictationBook.Load().Items);

        // Drugie otwarcie nie dodaje go jeszcze raz
        _main = CreateMain();
        Assert.Single(Teacher.Rows);

        WorksheetLink.PageAddress = _copied[0][..^3];
        _main = CreateMain();
        Assert.Equal("Link do dyktanda jest niepełny. Skopiuj go jeszcze raz, od początku do końca, albo poproś nauczyciela o nowy.", _main.LinkMessage);
        Assert.False(Lesson.IsExercise);
    }

    [Fact]
    public async Task Local_link_has_a_warning()
    {
        WorksheetLink.PageAddress = "http://localhost:8080/";
        await LoadMelody();
        await LoadMelody("Druga");
        Start("Zapis całości");
        await Lesson.CopyOwnLinkCommand.ExecuteAsync(null);
        Assert.True(Lesson.IsOwnLinkLocal);
        Lesson.NextCommand.Execute(null);
        Assert.Equal((false, "Kopiuj link dla uczniów"), (Lesson.IsOwnLinkLocal, Lesson.OwnLinkText));
        TextCopier.Write = _ => Task.FromException(new InvalidOperationException());
        await Lesson.CopyOwnLinkCommand.ExecuteAsync(null);
        Assert.Equal("Nie da się skopiować", Lesson.OwnLinkText);
    }
}
