using System;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.Views;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Worksheets;

/// <summary>Ekran nauczyciela i zestaw ucznia w całym programie.</summary>
[DisplayName("21. Zestawy dla uczniów: ekran")]
public sealed class WorksheetViewTests : ScreenTests
{
    public WorksheetViewTests()
    {
        Recordings.Load();
        Main.Study.SelectedLevel = Ask.Class(6);
    }

    public override void Dispose()
    {
        Main.Dictation.Exam.StopCommand.Execute(null);
        Main.Dictation.Exam.StopCommand.Execute(null);
        Main.Dictation.Exam.CloseSheetCommand.Execute(null);
        base.Dispose();
    }

    private WorksheetsViewModel Teacher => Main.Worksheets;
    private WorksheetsView Dialog => GetView<WorksheetsView>();
    private ExamViewModel Exam => Main.Dictation.Exam;

    private Button FindButton(string text) =>
        View.GetVisualDescendants().OfType<Button>().FirstOrDefault(button => button.IsEffectivelyVisible && button.Content is string content && content == text)
        ?? throw new Xunit.Sdk.XunitException($"Nie ma przycisku „{text}”: " + string.Join(", ", View.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible).Select(button => button.Content)));

    private static Worksheet CreateLongSheet()
    {
        var kinds = new[]
        {
            DictationKind.MelodyRhythm, DictationKind.TwoVoices, DictationKind.Intervals, DictationKind.MelodyEnds, DictationKind.ResolvedIntervals, DictationKind.WorkElements,
            DictationKind.SoundOrder, DictationKind.ReadFunctions
        };
        return Sheets.Create(6, kinds.Select(kind => (kind, 10)).ToArray());
    }

    [Fact]
    public async Task Teacher_screen_fits_in_every_window()
    {
        await InEveryWindow(async () =>
        {
            Click(FindButton("Zestawy dla uczniów"));
            foreach (var info in WorksheetTask.Kinds.Take(8))
            {
                Teacher.AddTask(info);
            }

            await Settle();
            Assert.True(Main.HasDialog);
            AssertDialog();
            var remove = Dialog.GetVisualDescendants().OfType<Button>().Where(button => button.Content is "Usuń").ToList();
            Assert.Equal(8 + Teacher.Sheets.Count, remove.Count);
            Find<ScrollViewer>(Dialog, "Scroll").ScrollToEnd();
            await Settle();
            await Teacher.CreateSheetCommand.ExecuteAsync(null);
            await Settle();
            Assert.False(Find<Control>(Dialog, "Draft").IsVisible);
            AssertDialog();
            Assert.Equal(0, Find<ScrollViewer>(Dialog, "Scroll").Offset.Y);

            Teacher.Sheet!.Results[1] = Teacher.Sheet.CreatePlan().Tasks.Select(task => task.MaxPoints).ToList();
            Teacher.CodesText = WorksheetCode.Create(Teacher.Sheet, 2, Teacher.Sheet.Results[1]);
            Teacher.AddCodesCommand.Execute(null);
            await Settle();
            AssertDialog();
            Teacher.CloseSheetCommand.Execute(null);
            Press(Key.Escape, Find<Control>(Dialog, "Card"));
            await Settle();
            Assert.False(Main.HasDialog);
        });
    }

    private void AssertDialog()
    {
        AssertTextsFit(Dialog);
        AssertFits(FindButton("Zamknij"), Dialog, "Zamknij");
        AssertFits(Find<Control>(Dialog, "Card"), View, "Okienko");
        var card = Find<Control>(Dialog, "Scroll");
        foreach (var button in card.GetVisualDescendants().OfType<Button>().Where(button => button.IsEffectivelyVisible))
        {
            var right = button.TranslatePoint(new Point(button.Bounds.Width, 0), card)!.Value.X;
            Assert.True(right <= card.Bounds.Width, $"Przycisk {button.Content} wystaje z prawej: {right}");
        }
    }

    [Fact]
    public async Task Rules_and_code_fit_in_every_window()
    {
        var sheet = CreateLongSheet();
        await InEveryWindow(async () =>
        {
            Main.SelectExerciseCommand.Execute("Dyktanda");
            Main.Dictation.OpenSheet(sheet, 0, isKey: false);
            await Settle();
            var exam = GetView<ExamView>();
            AssertTextsFit(exam);
            Assert.False(FindButton("Zaczynam").IsEffectivelyEnabled);
            var numbers = Find<Control>(exam, "NumberPanel").GetVisualDescendants().OfType<ComboBox>().Single();
            numbers.SelectedItem = 12;
            await Settle();
            foreach (var text in new[] { "Zaczynam", "Zamknij zestaw" })
            {
                AssertFits(FindButton(Exam.HasCode && text == "Zaczynam" ? "Rozwiąż jeszcze raz" : text), exam, text);
            }

            AssertTextsFit(exam);
            Exam.StartCommand.Execute(null);
            await Settle();
            var tasks = GetView<ExamSheetView>();
            AssertTextsFit(tasks);
            Assert.DoesNotContain(tasks.GetVisualDescendants().OfType<TextBlock>(), text => text.IsEffectivelyVisible && text.Classes.Contains("time"));
            Exam.Session!.GoTo(7, 9);
            Press(Key.Enter);
            Press(Key.Enter);
            await Settle();
            Assert.True(Exam.IsFinished);
            exam = GetView<ExamView>();
            var code = Find<Control>(exam, "CodePanel");
            AssertFits(code, exam, "Kod");
            Assert.Contains(code.GetVisualDescendants().OfType<SelectableTextBlock>(), text => text.Text == Exam.Code && text.Text!.Length > 8);
            AssertTextsFit(exam);
            AssertFits(FindButton("Zamknij zestaw"), exam, "Zamknij zestaw");
            Assert.DoesNotContain(exam.GetVisualDescendants().OfType<Button>(), button => button.IsEffectivelyVisible && button.Content is "Nowy test" or "Wróć do ćwiczeń");
            Click(FindButton("Zamknij zestaw"));
            await Settle();
        });
    }

    [Fact]
    public async Task Key_opens_from_the_list_and_returns_to_it()
    {
        await Show(1366, 633);
        Teacher.OpenCommand.Execute(null);
        Teacher.AddTask(DictationKindInfo.All.First(info => info.Kind == DictationKind.Intervals));
        await Teacher.CreateSheetCommand.ExecuteAsync(null);
        await Settle();
        Click(FindButton("Rozwiązania"));
        await Settle();
        Assert.True(!Teacher.IsOpen && Main.IsExamSheetVisible && Exam.IsKey);
        Click(FindButton("Zamknij rozwiązania"));
        await Settle();
        Assert.True(Teacher.IsOpen && Teacher.IsSheetOpen && !Main.IsExamSheetVisible);

        // Zaczętego testu klucz nie przerywa
        Teacher.Close();
        Main.SelectExerciseCommand.Execute("Dyktanda");
        Main.Dictation.OpenExamCommand.Execute(null);
        Exam.StartCommand.Execute(null);
        Teacher.Reopen();
        Teacher.PupilRows[0].ShowKeyCommand.Execute(null);
        Assert.True(Teacher.IsOpen && Exam.IsRunning && !Exam.IsKey);
        Assert.Equal("Najpierw skończ albo przerwij zaczęty test.", Teacher.Message);
        Teacher.Close();
    }
}

/// <summary>Program otwarty linkiem.</summary>
[DisplayName("21. Zestawy dla uczniów: start z linku")]
public sealed class WorksheetStartTests : IDisposable
{
    public void Dispose() => WorksheetLink.PageAddress = null;

    private static MainViewModel Open(string address)
    {
        WorksheetLink.PageAddress = address;
        return new MainViewModel { IsSoundEnabled = false };
    }

    [Fact]
    public void Link_opens_the_sheet()
    {
        WorksheetLink.PageAddress = "https://przyklad.pl/";
        var main = Open(WorksheetLink.Create(Sheets.Create(3, (DictationKind.Intervals, 2)), 6));
        Assert.True(main.Dictation.IsExamPage && main.Dictation.Exam.IsPupilSheet && !main.HasDialog);
        Assert.Equal((6, "3", "Dyktanda"), (main.Dictation.Exam.Pupil, main.Dictation.Exam.Level.Code, main.SelectedExercise));
    }

    [Fact]
    public void Wrong_link_is_explained()
    {
        WorksheetLink.PageAddress = "https://przyklad.pl/";
        var sheet = Sheets.Create(3, (DictationKind.Intervals, 2));
        var main = Open(WorksheetLink.Create(sheet, 6)[..^4]);
        Assert.True(main.HasLinkMessage && main.HasDialog && !main.Dictation.IsExamPage);
        Assert.StartsWith("Link do zestawu jest niepełny.", main.LinkMessage);
        main.HideLinkMessageCommand.Execute(null);
        Assert.False(main.HasDialog);

        WorksheetLink.PageAddress = "https://przyklad.pl/";
        sheet.Version++;
        Assert.StartsWith("Ten zestaw powstał w innej wersji programu", Open(WorksheetLink.Create(sheet, 6)).LinkMessage);
        Assert.False(Open("https://przyklad.pl/").HasLinkMessage);
    }
}
