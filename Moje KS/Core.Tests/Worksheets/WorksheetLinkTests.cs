using System;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Worksheets;

/// <summary>Zestaw w adresie strony.</summary>
[DisplayName("21. Zestawy dla uczniów: link")]
public sealed class WorksheetLinkTests : IDisposable
{
    private const string Page = "https://przyklad.pl/ks/index.html";

    public WorksheetLinkTests() => WorksheetLink.PageAddress = Page + "?a=1#zestaw=stary";

    public void Dispose() => WorksheetLink.PageAddress = null;

    private static Worksheet CreateSheet()
    {
        var sheet = Sheets.Create(4, (DictationKind.Intervals, 5), (DictationKind.Rhythm, 1));
        sheet.IsLimited = true;
        sheet.Tasks[0].Topics = new() { "3>", "3" };
        sheet.Tasks[0].Setting = "x";
        return sheet;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(25)]
    public void Link_carries_the_whole_sheet(int pupil)
    {
        var sheet = CreateSheet();
        var link = WorksheetLink.Create(sheet, pupil);
        Assert.StartsWith(Page + "#zestaw=", link);
        Assert.Matches("^[A-Za-z0-9_-]+$", link[(link.IndexOf('=') + 1)..]);
        Assert.True(link.Length < 400);

        var (state, read, number) = WorksheetLink.Read(link);
        Assert.Equal((WorksheetLinkState.Ready, pupil), (state, number));
        Assert.Equal((sheet.Number, sheet.Class, true, 25), (read!.Number, read.Class, read.IsLimited, read.Pupils));
        Assert.Equal(
            sheet.Tasks.Select(task => (task.Kind, task.Count, task.Setting, string.Join("|", task.Topics ?? new()))),
            read.Tasks.Select(task => (task.Kind, task.Count, task.Setting, string.Join("|", task.Topics ?? new()))));
        Assert.Null(read.Tasks[1].Topics);
        Assert.Equal(WorksheetLink.GetFingerprint(sheet), WorksheetLink.GetFingerprint(read));
    }

    [Fact]
    public void Own_level_keeps_its_material_but_not_its_name()
    {
        var sheet = Sheets.Create(5, (DictationKind.Melody, 2));
        sheet.Own = Ask.Own(5, own => own.Tonalities.RemoveRange(2, own.Tonalities.Count - 2)).ToOwn("w7", "Dla Kowalskiego");
        var link = WorksheetLink.Create(sheet, 3);
        var read = WorksheetLink.Read(link).Sheet!;
        Assert.DoesNotContain("Kowalski", read.Own!.Name);
        Assert.NotEqual("w7", read.Own.Code);
        Assert.Equal(sheet.Own.Tonalities, read.Own.Tonalities);
        Assert.Equal(Sheets.GetExamples(sheet, 3), Sheets.GetExamples(read, 3));

        // Przykłady są z tego zakresu, a nie z całej klasy
        for (var pupil = 1; pupil <= 25; pupil++)
        {
            Assert.Contains(((WritingExample)read.CreateSession(pupil).Get(0, 0)).Dictation.Tonality.Name, sheet.Own.Tonalities);
        }

        Assert.Equal(WorksheetLink.GetFingerprint(sheet), WorksheetLink.GetFingerprint(read));
        Assert.Equal("Dla Kowalskiego", sheet.Own.Name);
    }

    [Fact]
    public void Codes_do_not_depend_on_the_number_of_pupils()
    {
        var sheet = CreateSheet();
        var fingerprint = WorksheetLink.GetFingerprint(sheet);
        sheet.Pupils = 30;
        Assert.Equal(fingerprint, WorksheetLink.GetFingerprint(sheet));
        sheet.IsLimited = false;
        Assert.NotEqual(fingerprint, WorksheetLink.GetFingerprint(sheet));
    }

    [Fact]
    public void Usual_address_is_not_a_link()
    {
        foreach (var address in new[] { null, "", Page, Page + "#", Page + "#cos" })
        {
            Assert.Equal((WorksheetLinkState.None, null, 0), WorksheetLink.Read(address));
        }
    }

    /// <summary>Komunikator może uciąć adres w dowolnym miejscu, a uczeń przepisać go z błędem.</summary>
    [Fact]
    public void Cut_or_changed_link_is_damaged()
    {
        var link = WorksheetLink.Create(CreateSheet(), 1);
        for (var length = link.IndexOf('=') + 1; length < link.Length; length++)
        {
            Assert.Equal(WorksheetLinkState.Damaged, WorksheetLink.Read(link[..length]).State);
        }

        Assert.Equal(WorksheetLinkState.Ready, WorksheetLink.Read(link + " \n").State);
        Assert.Equal(WorksheetLinkState.Damaged, WorksheetLink.Read(Page + "#zestaw=!!!!K").State);
        Assert.Equal(WorksheetLinkState.Damaged, WorksheetLink.Read(Page + "#zestaw=AAAAAAAAK").State);
    }

    [Fact]
    public void Sheet_that_makes_no_sense_is_damaged()
    {
        AssertDamaged(sheet => sheet.Class = 0);
        AssertDamaged(sheet => sheet.Class = 7);
        AssertDamaged(sheet => sheet.Number = -1);
        AssertDamaged(sheet => sheet.Tasks.Clear());
        AssertDamaged(sheet => sheet.Tasks.AddRange(Enumerable.Repeat(sheet.Tasks[0], Worksheet.MaxTasks)));
        AssertDamaged(sheet => sheet.Tasks[0].Kind = "Memory");
        AssertDamaged(sheet => sheet.Tasks[0].Count = 0);
        AssertDamaged(sheet => sheet.Tasks[0].Count = Worksheet.MaxCount + 1);
        AssertDamaged(sheet => sheet.Tasks[0].Topics!.Clear());
        AssertDamaged(sheet => sheet.Pupils = 0);
        AssertDamaged(sheet => sheet.Pupils = Worksheet.MaxPupils + 1);
        AssertDamaged(_ => { }, pupil: 26);
        AssertDamaged(_ => { }, pupil: -1);

        static void AssertDamaged(Action<Worksheet> change, int pupil = 1)
        {
            var sheet = CreateSheet();
            change(sheet);
            Assert.Equal((WorksheetLinkState.Damaged, null, 0), WorksheetLink.Read(WorksheetLink.Create(sheet, pupil)));
        }
    }

    [Fact]
    public void Link_from_another_version_is_outdated()
    {
        var sheet = CreateSheet();
        sheet.Version = Worksheet.CurrentVersion + 1;
        Assert.Equal((WorksheetLinkState.Outdated, null, 0), WorksheetLink.Read(WorksheetLink.Create(sheet, 1)));
    }

    [Theory]
    [InlineData("http://localhost:8080/", true)]
    [InlineData("http://127.0.0.1:8140/index.html", true)]
    [InlineData("https://przyklad.pl/", false)]
    [InlineData(null, true)]
    public void Links_from_this_computer_are_recognized(string? address, bool isLocal)
    {
        WorksheetLink.PageAddress = address;
        Assert.Equal(isLocal, WorksheetLink.IsLocal);
    }
}
