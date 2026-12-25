using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.Worksheets;

/// <summary>Ekran nauczyciela.</summary>
[DisplayName("21. Zestawy dla uczniów: ekran nauczyciela")]
public sealed class WorksheetsViewModelTests : IDisposable
{
    private static readonly DateOnly Day = new(2027, 3, 8);

    private readonly Storage _storage = new();
    private readonly Files _files = new();
    private readonly StudyViewModel _study = new();
    private readonly List<string> _copied = new();
    private readonly Func<string, Task>? _write = TextCopier.Write;

    public WorksheetsViewModelTests()
    {
        WorksheetLink.PageAddress = "https://przyklad.pl/";
        TextCopier.Write = text =>
        {
            _copied.Add(text);
            return Task.CompletedTask;
        };
        _study.SelectedLevel = Ask.Class(4);
        Teacher = Create();
    }

    public void Dispose()
    {
        _storage.Dispose();
        _files.Dispose();
        WorksheetLink.PageAddress = null;
        TextCopier.Write = _write;
    }

    private WorksheetsViewModel Teacher { get; set; }

    private WorksheetsViewModel Create()
    {
        var teacher = new WorksheetsViewModel(_study, WorksheetBook.Load(), () => Day) { NextNumber = 77 };
        teacher.OpenCommand.Execute(null);
        return teacher;
    }

    private static DictationKindInfo Info(DictationKind kind) => DictationKindInfo.All.First(info => info.Kind == kind);

    private async Task<Worksheet> CreateSheet(params DictationKind[] kinds)
    {
        foreach (var kind in kinds)
        {
            Teacher.AddTask(Info(kind));
        }

        await Teacher.CreateSheetCommand.ExecuteAsync(null);
        return Teacher.Sheet!;
    }

    [Fact]
    public void Exercises_match_the_class()
    {
        Assert.True(Teacher.IsOpen && !Teacher.IsForYoung);
        Assert.Equal("Materiał: klasa 4. Zmienisz go w opcjach programu.", Teacher.LevelText);
        Assert.Contains("Dyktando dwugłosowe", Teacher.Kinds.Select(kind => kind.ToString()));
        Assert.DoesNotContain(Teacher.Kinds, kind => kind.Info.FromClass > 4);
        Assert.False(Teacher.CreateSheetCommand.CanExecute(null));

        Teacher.AddTask(Info(DictationKind.Intervals));
        Teacher.Close();
        Teacher.OpenCommand.Execute(null);
        Assert.Single(Teacher.Tasks);

        // Po zmianie klasy zaczyna się od nowa, bo zaznaczone pozycje mogą być inne
        Teacher.Close();
        _study.SelectedLevel = Ask.Class(1);
        Teacher.OpenCommand.Execute(null);
        Assert.Empty(Teacher.Tasks);
        Assert.True(Teacher.IsForYoung);
        Assert.False(Teacher.CreateSheetCommand.CanExecute(null));
        Assert.DoesNotContain(Teacher.Kinds, kind => kind.Info.FromClass > 1);
    }

    [Fact]
    public void Tasks_are_added_counted_and_removed()
    {
        foreach (var (kind, count) in new[] { (DictationKind.Rhythm, 1), (DictationKind.SoundOrder, 2), (DictationKind.BuildChord, 3), (DictationKind.Intervals, 5) })
        {
            Teacher.AddTask(Info(kind));
            Assert.Equal(count, Teacher.Tasks[^1].Count);
        }

        var row = Teacher.Tasks[0];
        Assert.False(row.LessCommand.CanExecute(null));
        while (row.MoreCommand.CanExecute(null))
        {
            row.MoreCommand.Execute(null);
        }

        Assert.Equal(Worksheet.MaxCount, row.Count);
        row.LessCommand.Execute(null);
        Assert.Equal((Worksheet.MaxCount - 1, true), (row.Count, row.MoreCommand.CanExecute(null)));
        row.RemoveCommand.Execute(null);
        Assert.Equal(new[] { "Jaka kolejność?", "Zbuduj trójdźwięk", "Interwały" }, Teacher.Tasks.Select(task => task.Title));

        for (var more = 0; more < 5; more++)
        {
            Teacher.AddTask(Info(DictationKind.Chords));
        }

        Assert.Empty(Teacher.Message);
        Teacher.AddTask(Info(DictationKind.Chords));
        Assert.Equal((8, "W zestawie może być najwyżej 8 ćwiczeń."), (Teacher.Tasks.Count, Teacher.Message));
    }

    [Fact]
    public void Number_of_pupils_has_limits()
    {
        for (var press = 0; press < 50; press++)
        {
            Teacher.MorePupilsCommand.Execute(null);
        }

        Assert.Equal(40, Teacher.Pupils);
        for (var press = 0; press < 50; press++)
        {
            Teacher.LessPupilsCommand.Execute(null);
        }

        Assert.Equal(1, Teacher.Pupils);
    }

    [Fact]
    public async Task Sheet_asks_about_what_is_selected_in_the_options()
    {
        var exercise = TopicExercise.Create(DictationKind.Intervals);
        var setting = exercise.GetSetting(Ask.Class(4))!;
        var other = setting.Items.First(item => item != setting.Default);
        _study.RememberOption("Intervals", other.Code);
        var topics = exercise.GetTopics(Ask.Class(4), other.Code);
        foreach (var topic in topics.Skip(2).Where(topic => topic.IsSelected))
        {
            _study.RememberTopic("Intervals", topic.Code, isSelected: false, isDefault: true);
        }

        var sheet = await CreateSheet(DictationKind.Intervals, DictationKind.Chords, DictationKind.Rhythm);
        Assert.Equal(other.Code, sheet.Tasks[0].Setting);
        Assert.Equal(topics.Take(2).Select(topic => topic.Code), sheet.Tasks[0].Topics);
        Assert.Equal((null, null), (sheet.Tasks[1].Setting, sheet.Tasks[1].Topics));
        Assert.Equal((null, null), (sheet.Tasks[2].Setting, sheet.Tasks[2].Topics));

        Teacher.CloseSheetCommand.Execute(null);
        Teacher.AddTask(Info(DictationKind.Intervals));
        Assert.Equal($"{topics[0].Title}, {topics[1].Title} · {other.Name}", Teacher.Tasks[0].Details);
        Teacher.AddTask(Info(DictationKind.Chords));
        Assert.Equal("Wszystko, co przewiduje klasa", Teacher.Tasks[1].Details);

        _study.RememberTopic("Intervals", topics[0].Code, isSelected: false, isDefault: true);
        Teacher.AddTask(Info(DictationKind.Intervals));
        Assert.Equal(2, Teacher.Tasks.Count);
        Assert.StartsWith("„Interwały”: zaznaczono za mało pozycji.", Teacher.Message);
    }

    [Fact]
    public async Task Created_sheet_is_saved_and_opened()
    {
        Teacher.Pupils = 3;
        Teacher.IsLimited = true;
        var sheet = await CreateSheet(DictationKind.Intervals, DictationKind.Rhythm);
        Assert.Equal((77, 4, 3, true, Day), (sheet.Number, sheet.Class, sheet.Pupils, sheet.IsLimited, sheet.Day));
        Assert.Null(sheet.Own);
        Assert.True(Teacher.IsSheetOpen && Teacher.PupilRows.Count == 3 && !Teacher.IsLocal && !Teacher.IsBusy);
        Assert.Equal(("Zestaw jest gotowy.", "Zestaw: Klasa 4, 8 marca", "Nie ma jeszcze wyników."), (Teacher.Message, Teacher.SheetTitle, Teacher.Summary));
        Assert.Equal("Interwały (5), Dyktando rytmiczne (1). Słuchać można kilka razy.", Teacher.SheetDetails);
        Assert.Empty(Teacher.Tasks);

        Teacher = Create();
        var row = Assert.Single(Teacher.Sheets);
        Assert.Equal("Interwały (5), Dyktando rytmiczne (1). 3 uczniów, wyniki: 0", row.Details);
        row.OpenCommand.Execute(null);
        Assert.Equal(WorksheetLink.GetFingerprint(sheet), WorksheetLink.GetFingerprint(Teacher.Sheet!));

        Teacher.CloseSheetCommand.Execute(null);
        row = Teacher.Sheets[0];
        row.DeleteCommand.Execute(null);
        Assert.Equal((1, "Na pewno?"), (Teacher.Sheets.Count, row.DeleteText));
        row.DeleteCommand.Execute(null);
        Assert.False(Teacher.HasSheets);
        Assert.Empty(WorksheetBook.Load().Sheets);
    }

    [Fact]
    public async Task Links_open_the_right_pupil()
    {
        var sheet = await CreateSheet(DictationKind.Intervals);
        await Teacher.PupilRows[6].CopyLinkCommand.ExecuteAsync(null);
        await Teacher.CopyClassLinkCommand.ExecuteAsync(null);
        Assert.Equal(new[] { 7, 0 }, _copied.Select(link => WorksheetLink.Read(link).Pupil));
        Assert.All(_copied, link => Assert.Equal(WorksheetLink.GetFingerprint(sheet), WorksheetLink.GetFingerprint(WorksheetLink.Read(link).Sheet!)));
        Assert.Equal(("Skopiowany!", "Skopiowany!"), (Teacher.PupilRows[6].CopyText, Teacher.ClassLinkText));
        TextCopier.Write = null;
        await Teacher.PupilRows[5].CopyLinkCommand.ExecuteAsync(null);
        Assert.Equal("Nie da się", Teacher.PupilRows[5].CopyText);
    }

    [Fact]
    public async Task Codes_become_results()
    {
        var sheet = await CreateSheet(DictationKind.Intervals, DictationKind.BuildChord);
        Teacher.CodesText = $"Dzień dobry, nr 2: {WorksheetCode.Create(sheet, 2, new[] { 5, 6 })}\n{WorksheetCode.Create(sheet, 9, new[] { 3, 0 }).Replace('-', ' ')}\nABCD-EFGH";
        Teacher.AddCodesCommand.Execute(null);
        Assert.Equal(new[] { 2, 9 }, sheet.Results.Keys.Order());
        Assert.Equal("Odczytane kody: 2 (nr 2, 9). Kody, które nie pasują, zostały w polu. Sprawdź, czy są dobrze przepisane.", Teacher.Message);
        Assert.Equal("ABCD-EFGH", Teacher.CodesText);
        Assert.Equal((true, "11 z 11 (100%)", "Zadania: 5/5, 6/6", ResultMark.Good), Describe(Teacher.PupilRows[1]));
        Assert.Equal((true, "3 z 11 (27%)", "Zadania: 3/5, 0/6", ResultMark.Weak), Describe(Teacher.PupilRows[8]));
        Assert.False(Teacher.PupilRows[0].HasResult);
        Assert.Equal("Wyniki: 2 z 25. Średnio 63%. Najsłabiej: Zbuduj trójdźwięk (50%).", Teacher.Summary);

        Teacher.CodesText = WorksheetCode.Create(sheet, 9, new[] { 5, 0 });
        Teacher.AddCodesCommand.Execute(null);
        Assert.Equal(("Odczytane kody: 1 (nr 9). Był już inny wynik: nr 9.", string.Empty), (Teacher.Message, Teacher.CodesText));
        Teacher.CodesText = WorksheetCode.Create(sheet, 9, new[] { 5, 0 });
        Teacher.AddCodesCommand.Execute(null);
        Assert.Equal("Odczytane kody: 1 (nr 9).", Teacher.Message);
        Teacher.CodesText = "cześć";
        Teacher.AddCodesCommand.Execute(null);
        Assert.Equal("Nie ma tu żadnego kodu z tego zestawu.", Teacher.Message);

        // Wyniki zostają w przeglądarce
        Teacher = Create();
        Teacher.Sheets[0].OpenCommand.Execute(null);
        Assert.Equal((true, "5 z 11 (45%)", "Zadania: 5/5, 0/6", ResultMark.Weak), Describe(Teacher.PupilRows[8]));
    }

    private static (bool, string, string, ResultMark) Describe(WorksheetPupil row) => (row.HasResult, row.Score, row.Details, row.Mark);

    [Fact]
    public async Task Printed_links_and_key_have_every_pupil()
    {
        Teacher.Pupils = 3;
        var sheet = await CreateSheet(DictationKind.Intervals, DictationKind.Melody, DictationKind.BuildInterval);
        Teacher.SaveLinksCommand.Execute(null);
        var (name, links) = _files.Saved[^1];
        Assert.Equal("Moje KS zestaw 2027-03-08 linki.html", name);
        Assert.StartsWith("Plik „Moje KS zestaw 2027-03-08 linki.html” jest w pobranych.", Teacher.Message);
        for (var pupil = 0; pupil <= 3; pupil++)
        {
            Assert.Contains($"<a href=\"{WorksheetLink.Create(sheet, pupil)}\">", links);
        }

        await Teacher.SaveKeyCommand.ExecuteAsync(null);
        (name, var key) = _files.Saved[^1];
        Assert.Equal("Moje KS zestaw 2027-03-08 klucz.html", name);
        Assert.StartsWith("<!DOCTYPE html>", key);
        Assert.Contains("Uczeń nr 3", key);
        Assert.DoesNotContain("Uczeń nr 4", key);
        for (var pupil = 1; pupil <= 3; pupil++)
        {
            foreach (var example in Sheets.GetExamples(sheet, pupil))
            {
                Assert.Contains(System.Net.WebUtility.HtmlEncode(example.Split('|')[0]), key);
            }
        }

        _files.CanSave = false;
        Teacher.SaveLinksCommand.Execute(null);
        Assert.Equal("Nie udało się zapisać pliku.", Teacher.Message);
    }

    // Same funkcje nie wystarczą do sprawdzenia nut
    [Theory]
    [InlineData("functions", "")]
    [InlineData("bass", " Nuty: akord 2: {1}; akord 3: {2}; akord 4: {3}.")]
    [InlineData("top", " Nuty: akord 2: {1}; akord 3: {2}; akord 4: {3}.")]
    public void Key_describes_the_voice_of_a_cadence(string setting, string notes)
    {
        var example = CreateCadence(setting);
        var names = example.Assignment.Slots.Select(slot => slot.Notes.Count == 0 ? string.Empty : GetName(slot.Notes[0])).ToArray();
        Assert.Equal(
            $"{example.Assignment.Text} {example.Assignment.Explanation}" + string.Format(notes, names), WorksheetPage.GetSolution(example));
    }

    [Fact]
    public void Key_describes_missing_chords_from_the_bass()
    {
        var example = CreateCadence("chords");
        var slots = example.Assignment.Slots;
        var chords = Enumerable.Range(0, 4).Where(index => slots[2 * index].IsEditable)
            .Select(index => $"akord {index + 1}: {string.Join(", ", slots[2 * index + 1].Notes.Concat(slots[2 * index].Notes).Select(GetName))}");
        Assert.EndsWith($" Nuty: {string.Join("; ", chords)}.", WorksheetPage.GetSolution(example));
    }

    private static BuildExample CreateCadence(string setting)
    {
        var sheet = Sheets.Create(6, (DictationKind.WriteCadence, 1));
        sheet.Tasks[0].Setting = setting;
        return Assert.IsType<BuildExample>(sheet.CreateSession(1).Get(0, 0));
    }

    private static string GetName(MusicNote note) => NoteRangeSettings.ToDisplayName(NoteRangeSettings.Notes[note.Number], note.ChromaticSign);

    /// <summary>Nuty dyktanda w kluczu: litera z oktawą i wartość.</summary>
    [Fact]
    public void Key_describes_dictations_in_words()
    {
        var bars = new IReadOnlyList<DictationNote>[]
        {
            new[] { Note(29, "none", 48), Note(30, "sharp", 24), DictationNote.CreateRest(24, bass: false), Note(22, "flat", 72) with { IsTied = true }, Note(22, "flat", 24) },
            new[] { Note(24, "none", 192) }
        };
        var sample = Assert.IsType<WritingExample>(Sheets.Create(1, (DictationKind.Melody, 1)).CreateSession(1).Get(0, 0)).Dictation;
        var dictation = sample with { Bars = bars };
        var example = new WritingExample(new ExamTask(DictationKind.Melody, 1, 4), dictation, DictationAnswer.Create(dictation, giveFirstNote: true, new Random(1)));
        Assert.Equal($"{sample.Tonality.Name}, {sample.Metre}: h¹ 1/4, cis² 1/8, p 1/8, b 1/4. ~, b 1/8 | d¹ 1".Replace("b 1", GetFlat() + " 1"), WorksheetPage.GetSolution(example));

        static DictationNote Note(int number, string sign, int duration) => DictationNote.Create(number, sign, duration);
        static string GetFlat() => NoteRangeSettings.ToDisplayName(NoteRangeSettings.Notes[22], "flat");
    }

    [Fact]
    public async Task Link_from_another_computer_adds_the_sheet()
    {
        var sheet = await CreateSheet(DictationKind.Intervals);
        var link = WorksheetLink.Create(sheet, 4);
        _storage.Saved.Clear();
        Teacher = Create();
        Assert.False(Teacher.HasSheets);
        Teacher.LinkText = link;
        Teacher.AddLinkCommand.Execute(null);
        Assert.Equal((25, Day, string.Empty), (Teacher.Sheet!.Pupils, Teacher.Sheet.Day, Teacher.LinkText));
        Teacher.CloseSheetCommand.Execute(null);
        Teacher.LinkText = link;
        Teacher.AddLinkCommand.Execute(null);
        Assert.Single(WorksheetBook.Load().Sheets);

        Teacher.CloseSheetCommand.Execute(null);
        Teacher.LinkText = link[..^3];
        Teacher.AddLinkCommand.Execute(null);
        Assert.Equal(("To nie jest cały link do zestawu.", false), (Teacher.Message, Teacher.IsSheetOpen));
        sheet.Version++;
        Teacher.LinkText = WorksheetLink.Create(sheet, 4);
        Teacher.AddLinkCommand.Execute(null);
        Assert.Contains("już nie pasuje", Teacher.Message);
    }

    [Fact]
    public async Task Own_level_without_material_is_reported()
    {
        var own = Ask.Class(6).ToOwn("w1", "Bez tonacji moll");
        var major = own.Tonalities[0];
        own.Tonalities = new() { major };
        own.Rhythms = own.Rhythms.Take(1).ToList();
        own.Metres = own.Metres.Take(1).ToList();
        _storage.Saved["moje-ks-zakres"] = System.Text.Json.JsonSerializer.Serialize(new { Selected = "w1", Own = new[] { own } });
        var study = new StudyViewModel();
        Assert.True(study.SelectedLevel.IsOwn);
        var teacher = new WorksheetsViewModel(study, new WorksheetBook(), () => Day);
        teacher.OpenCommand.Execute(null);
        Assert.Equal("Materiał: zakres „Bez tonacji moll”. Zmienisz go w opcjach programu.", teacher.LevelText);
        teacher.AddTask(Info(DictationKind.Melody));
        await teacher.CreateSheetCommand.ExecuteAsync(null);
        if (teacher.IsSheetOpen)
        {
            Assert.Equal("Bez tonacji moll", teacher.Sheet!.Own!.Name);
            Assert.StartsWith("Zestaw: Bez tonacji moll", teacher.SheetTitle);
        }
        else
        {
            Assert.Contains("za mało materiału do ćwiczenia „Dyktando melodyczne”", teacher.Message);
            Assert.Single(teacher.Tasks);
        }
    }

    [Fact]
    public async Task Storage_problem_is_shown()
    {
        _storage.CanWrite = false;
        await CreateSheet(DictationKind.Intervals);
        Assert.True(Teacher.IsSaveFailing && Teacher.IsSheetOpen);
    }

    [Fact]
    public void Damaged_records_are_skipped_and_old_ones_disappear()
    {
        var book = new WorksheetBook();
        for (var number = 1; number <= 45; number++)
        {
            var sheet = Sheets.Create(4, (DictationKind.Intervals, 1));
            sheet.Number = number;
            book.Add(sheet);
        }

        for (var pupil = 1; pupil <= 130; pupil++)
        {
            book.AddSolved(book.Sheets[0], pupil, $"kod {pupil}");
        }

        book.Sheets[1].Pupils = 0;
        book.Sheets[2].Tasks[0].Kind = "Nieznane";
        book.Sheets[3].Results[1] = new() { 1, 2 };
        book.Save();
        var loaded = WorksheetBook.Load();
        Assert.Equal((37, 45, 6), (loaded.Sheets.Count, loaded.Sheets[0].Number, loaded.Sheets[^1].Number));
        Assert.Equal((100, "kod 130", null), (loaded.Solved.Count, loaded.FindCode(loaded.Sheets[0], 130), loaded.FindCode(loaded.Sheets[0], 30)));

        _storage.Saved[WorksheetBook.Key] = "{\"Sheets\":null}";
        Assert.Empty(WorksheetBook.Load().Sheets);
    }
}
