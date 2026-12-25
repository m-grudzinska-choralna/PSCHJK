using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.ViewModels;
using KsztalcenieSluchu.Tests.Views;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Rhythm;

[DisplayName("14b. Przedtakt i łuk: pisanie")]
public sealed class UpbeatAndTieWritingTests
{
    private static bool HasTie(Dictation dictation) => dictation.Bars.SelectMany(bar => bar).Any(note => note.IsTied);

    /// <summary>Uczeń, któremu trafiło się dyktando z tym, czego dotyczy sprawdzenie.</summary>
    private static Student CreateStudent(DictationKind kind, Func<Dictation, bool> isNeeded, StudyLevel? level = null)
    {
        var student = new Student(level ?? Ask.Class(3), kind);
        while (!isNeeded(student.Screen.Dictation!))
        {
            student.Screen.NextCommand.Execute(null);
        }

        return student;
    }

    private static StudyAnswer GetAnswer(Student student, DictationKind kind) =>
        Assert.Single(student.Results.Get(StudyExercise.Get(kind, isRhythmOnly: false)));

    [Theory]
    [InlineData(DictationKind.Rhythm)]
    [InlineData(DictationKind.MelodyRhythm)]
    [InlineData(DictationKind.Memory)]
    public void Both_can_be_written(DictationKind kind)
    {
        var student = CreateStudent(kind, dictation => dictation.Upbeat > 0 && HasTie(dictation));
        student.Write();
        student.Screen.CheckCommand.Execute(null);
        Assert.True(student.Screen.IsFinished);
        Assert.StartsWith("Brawo", student.Screen.Message);
        var answer = GetAnswer(student, kind);
        Assert.Equal(answer.Total, answer.Right);
        var dictation = student.Screen.Dictation!;
        var given = kind == DictationKind.Rhythm ? 0 : 1;
        Assert.Equal(DictationSound.Find(dictation, dictation.Bars).Count - given, answer.Total);
    }

    [Fact]
    public void Upbeat_can_be_written_with_a_given_rhythm()
    {
        var student = CreateStudent(DictationKind.Melody, dictation => dictation.Upbeat > 0);
        Assert.False(student.Screen.IsTieVisible);
        student.Write();
        student.Screen.CheckCommand.Execute(null);
        Assert.True(student.Screen.IsFinished);
    }

    [Fact]
    public void Missing_tie_is_a_mistake_in_the_rhythm()
    {
        var student = CreateStudent(DictationKind.Rhythm, HasTie);
        student.Write((_, notes) => notes.Select(note => note with { IsTied = false }).ToList());
        student.Screen.CheckCommand.Execute(null);
        Assert.False(student.Screen.IsFinished);
        var answer = GetAnswer(student, DictationKind.Rhythm);
        Assert.Equal(answer.Total - 1, answer.Right);
        Assert.Equal(new[] { "nuta przedłużona łukiem" }, answer.MissedRhythms!);

        // Wystarczy dopisać łuk
        var tied = student.Screen.Dictation!.Bars.SelectMany(bar => bar).ToList().FindIndex(note => note.IsTied);
        student.Screen.SelectNoteCommand.Execute(tied);
        Assert.False(student.Screen.IsTied);
        student.Screen.ToggleTieCommand.Execute(null);
        Assert.True(student.Screen.IsTied);
        student.Screen.CheckCommand.Execute(null);
        Assert.True(student.Screen.IsFinished);
    }

    [Fact]
    public void Needless_tie_is_not_counted_as_an_attempt()
    {
        var student = CreateStudent(DictationKind.Rhythm, dictation => dictation.Upbeat == 0 && !HasTie(dictation) && dictation.Bars[^1].All(note => !note.IsRest));
        student.Write((bar, notes) => bar == student.Screen.Dictation!.Bars.Count - 1
            ? notes.SkipLast(1).Append(notes[^1] with { IsTied = true }).ToList()
            : notes);
        student.Screen.CheckCommand.Execute(null);
        Assert.Equal("Łuk musi prowadzić do następnej nuty. Popraw go albo usuń.", student.Screen.Message);
        Assert.Empty(student.Results.Get(StudyExercise.Get(DictationKind.Rhythm, isRhythmOnly: false)));

        student.Screen.ToggleTieCommand.Execute(null);
        student.Screen.CheckCommand.Execute(null);
        Assert.True(student.Screen.IsFinished);
        Assert.StartsWith("Brawo, bezbłędnie!", student.Screen.Message);
    }

    // Po poprawce środkowego taktu miejsca na nowe nuty już nie ma, a przyciski mają działać na nucie, którą uczeń właśnie wpisał
    [Fact]
    public void Keys_change_the_note_just_written()
    {
        var dictation = Score.CreateDictation("2/4", "4 4 | 4 4 | 4 4");
        var answer = Score.Write(dictation, "4 4 | 4 4a | 4 4");
        void Correct()
        {
            answer.Select(3);
            answer.Remove();
            Assert.True(answer.Add(Score.Read("4")[0][0]));
        }

        Correct();
        Assert.True(answer.ToggleTie());
        Assert.Equal(new[] { 3 }, GetTied());

        // Strzałka w lewo zaznacza tę samą nutę, a zmiana jej wysokości niczego nie przestawia
        answer.MoveSelection(-1);
        Assert.Equal(3, answer.Selected);
        answer.ReplaceSelected(Score.Read("4a")[0][0]);
        answer.Select(null);
        Assert.True(answer.ToggleTie());
        Assert.Empty(GetTied());

        // Cofanie też usuwa tę nutę, a następne poprzednią
        answer.Remove();
        Assert.Equal(new[] { 2, 1, 2 }, answer.Notes.Select(bar => bar.Count));
        answer.Remove();
        Assert.Equal(new[] { 2, 0, 2 }, answer.Notes.Select(bar => bar.Count));

        // Zaznaczenie innej nuty kończy poprawianie i przyciski działają znowu na końcu
        Assert.True(answer.Add(Score.Read("4")[0][0]) && answer.Add(Score.Read("4")[0][0]));
        answer.Select(0);
        answer.Select(null);
        Assert.True(answer.ToggleTie());
        Assert.Equal(new[] { 5 }, GetTied());

        // Wybór innego taktu też
        Correct();
        answer.ChooseBar(0);
        Assert.True(answer.ToggleTie());
        Assert.Empty(GetTied());

        IEnumerable<int> GetTied() => answer.Notes.SelectMany(bar => bar).Select((note, index) => note.IsTied ? index : -1).Where(index => index >= 0);
    }

    [Fact]
    public void Tie_to_another_pitch_is_explained()
    {
        // Przedostatnia nuta jest wyższa od ostatniej, więc po przesunięciu w górę nadal ma inną wysokość
        var student = CreateStudent(DictationKind.MelodyRhythm, dictation =>
            dictation.Bars.SelectMany(bar => bar).TakeLast(2).ToList() is var last && last.All(note => !note.IsRest) && last[0].Note.Number > last[1].Note.Number);
        student.Write();
        Assert.DoesNotContain("łuk", student.Screen.Message);
        student.Screen.MoveSelection(-1);
        student.Screen.MoveSelection(-1);
        if (!student.Screen.IsTied)
        {
            student.Screen.ToggleTieCommand.Execute(null);
        }

        student.Screen.MoveNote(1, changeSign: false);
        student.Screen.CheckCommand.Execute(null);
        Assert.StartsWith("Łuk przedłuża nutę tylko wtedy, gdy następna ma tę samą wysokość.", student.Screen.Message);
        Assert.False(student.Screen.IsFinished);
    }

    [Fact]
    public void Owl_explains_where_a_tie_cannot_start()
    {
        var student = new Student(Ask.Own(3, own => own.Metres = new() { "2/4" }), DictationKind.Rhythm);
        student.Screen.ToggleTieCommand.Execute(null);
        Assert.Equal("Najpierw wpisz nutę, od której poprowadzisz łuk.", student.Screen.Message);

        while (student.Screen.Dictation!.Upbeat > 0)
        {
            student.Screen.NextCommand.Execute(null);
        }

        student.Screen.Values.Single(value => value.Name == "pauza ćwierćnutowa").SelectCommand.Execute(null);
        student.Screen.ToggleTieCommand.Execute(null);
        Assert.Equal("Pauzy nie łączy się łukiem.", student.Screen.Message);
        Assert.False(student.Screen.IsTied);
    }

    // Przedtakt należy do pierwszego fragmentu, a odliczanie jest o niego krótsze
    [Fact]
    public void Upbeat_is_played_with_the_first_bars()
    {
        var student = CreateStudent(DictationKind.Rhythm, dictation => dictation is { Upbeat: 48, NumberedBars: 4 } && !HasTie(dictation));
        var screen = student.Screen;
        var bars = screen.Dictation!.Bars;
        screen.Tempo = 60;
        screen.HasCountIn = true;
        var countIn = 2 * screen.Dictation.Metre.Length / 48;
        screen.TogglePlaybackCommand.Execute(null);
        AssertPlayed(countIn - 1, bars);
        screen.Fragments[0].PlayCommand.Execute(null);
        AssertPlayed(countIn - 1, bars.Take(3));
        screen.Fragments[1].PlayCommand.Execute(null);
        AssertPlayed(countIn, bars.Skip(3));

        void AssertPlayed(double start, IEnumerable<IReadOnlyList<DictationNote>> played)
        {
            var expected = new List<double>();
            foreach (var note in played.SelectMany(bar => bar))
            {
                if (!note.IsRest)
                {
                    expected.Add(Math.Round(start, 6));
                }

                start += note.Duration / 48.0;
            }

            // Odliczanie to osobne, krótkie stuknięcia
            Assert.Equal(expected, screen.LastScore!.Where(tone => tone.MidiKey == 71).Select(tone => Math.Round(tone.Start, 6)));
        }
    }

    [Fact]
    public void Upbeat_has_a_name_instead_of_a_number()
    {
        var student = CreateStudent(DictationKind.Rhythm, dictation => dictation is { Upbeat: 48, NumberedBars: 4 } && !HasTie(dictation) && dictation.Bars[0].Count == 1);
        var screen = student.Screen;
        Assert.EndsWith($"{screen.Dictation!.Metre} · 4 takty z przedtaktem", screen.Details);
        Assert.Equal(new[] { "Takty 1–2", "Takty 3–4" }, screen.Fragments.Select(fragment => fragment.Label));

        Choose("półnuta");
        Assert.Equal("Ta wartość nie zmieści się już w przedtakcie.", screen.Message);
        Choose("ćwierćnuta");
        screen.PlaceNoteCommand.Execute(new SheetPlace(0, DictationNote.MiddleTreble));
        Assert.StartsWith("Przedtakt jest już pełny.", screen.Message);

        // Zły tylko przedtakt, potem przedtakt i takt 1
        screen.ClearCommand.Execute(null);
        var eighths = Score.Read("8 8")[0];
        student.Write((bar, notes) => bar == 0 ? eighths : notes);
        screen.CheckCommand.Execute(null);
        Assert.EndsWith("Popraw przedtakt.", screen.Message);
        student.Rewrite(0);
        screen.CheckCommand.Execute(null);
        Assert.True(screen.IsFinished);

        void Choose(string name) => screen.Values.Single(value => value.Name == name).SelectCommand.Execute(null);
    }

    [Theory]
    [InlineData(2, DictationKind.Rhythm, false)]
    [InlineData(3, DictationKind.Rhythm, true)]
    [InlineData(6, DictationKind.MelodyRhythm, true)]
    [InlineData(6, DictationKind.Memory, true)]
    [InlineData(6, DictationKind.Melody, false)]
    [InlineData(6, DictationKind.Gaps, false)]
    [InlineData(6, DictationKind.TwoVoices, false)]
    public void Button_is_there_when_a_tie_is_possible(int classNumber, DictationKind kind, bool expected)
    {
        var student = new Student(classNumber, kind);
        Assert.Equal(expected, student.Screen.IsTieVisible);
        student.Screen.ToggleTieCommand.Execute(null);
        Assert.Equal(expected, student.Screen.Message.StartsWith("Najpierw wpisz nutę") || student.Screen.IsTied);
    }

    // Łuk jest pod nutami, a numeru nad przedtaktem nie ma
    [Fact]
    public void Tie_and_numbers_are_drawn()
    {
        Assert.True(Count("2 4~ | 4 2") > Count("2 4 | 4 2") + 30);

        // Na samej górze zwartego zapisu są numery: pierwszy takt od lewej, a po przedtakcie dalej
        static int Count(string text) => Draw(Score.CreateDictation("3/4", text)).Count;
        var full = GetFirstNumber(Score.CreateDictation("3/4", "2 4 | 2 4 | 2."));
        var afterUpbeat = GetFirstNumber(Score.CreateDictation("3/4", "4 | 2 4 | 2"));
        Assert.True(afterUpbeat > full + 15, $"{full}, {afterUpbeat}");

        static int GetFirstNumber(Dictation dictation)
        {
            var drawing = Draw(dictation);
            var top = Enumerable.Range(0, 200).First(row => drawing.GetPixels(row).Any());
            return Enumerable.Range(top, 4).SelectMany(drawing.GetPixels).Min();
        }

        static Drawing Draw(Dictation dictation) => new(
            new SheetCanvas
            {
                FixedSpacing = 12,
                Rows = new SheetRow[]
                {
                    DictationSheet.CreateRow(
                        dictation.Tonality, dictation.Metre, dictation.Bass, dictation.IsRhythmOnly, dictation.Bars, offset: 0, dictation.Upbeat)
                }
            }, 700, 200);
    }
}

[DisplayName("14b. Przedtakt i łuk: ekran")]
public sealed class UpbeatAndTieViewTests : ScreenTests
{
    public UpbeatAndTieViewTests()
    {
        Recordings.Load();
        Main.SelectExerciseCommand.Execute("Dyktanda");
    }

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;

    // W klasie 6 jest najwięcej przycisków, a w tonacji molowej dochodzą znaki. Pięciolinia musi się mimo to zmieścić
    [Theory]
    [InlineData(DictationKind.Rhythm)]
    [InlineData(DictationKind.Melody)]
    [InlineData(DictationKind.MelodyRhythm)]
    [InlineData(DictationKind.Memory)]
    public async Task Staff_and_keys_fit_in_every_window(DictationKind kind)
    {
        Screen.SelectedLevel = Ask.Class(6);
        Screen.Kinds.Single(tile => tile.Info.Kind == kind).SelectCommand.Execute(null);
        Screen.SelectedMetre = Screen.Metres.Single(metre => metre.Name == "4/4");
        if (Screen.ArePitchesVisible)
        {
            Screen.SelectedTonality = Screen.Tonalities.Single(tonality => tonality.Name == "c-moll");
        }

        while (Screen.Dictation!.Upbeat == 0)
        {
            Screen.NextCommand.Execute(null);
        }

        await InEveryWindow(() =>
        {
            var work = Find<ScrollViewer>(GetView<DictationView>(), "Work");

            // Na najmniejszym tablecie, gdy nuty zajmują dwie linie, brakuje tylko miejsca pod ostatnią
            var margin = View.Width < 1100 && View.Height < 750 ? 30 : 1;
            Assert.True(work.Extent.Height <= work.Viewport.Height + margin, $"Nuty mają {work.Extent.Height}, a widać {work.Viewport.Height}");
            var button = Find<Button>(GetView<DictationView>(), "TieKey");
            if (Screen.IsTieVisible)
            {
                AssertFits(button, View, "Łuk");
                AssertTextsFit(button);
            }

            Assert.All(
                View.GetVisualDescendants().OfType<Button>().Where(item => item.IsEffectivelyVisible && item.DataContext is DictationValueOption or DictationPitchOption),
                item => AssertFits(item, View, "Przycisk palety"));
            return Task.CompletedTask;
        });
    }

    // Osiem taktów nie mieści się w małym oknie, więc widać zawsze ten, który uczeń zapisuje
    [Theory]
    [InlineData(1280, 593)]
    [InlineData(1024, 640)]
    public async Task Sheet_follows_the_writing(int width, int height)
    {
        Screen.SelectedLevel = Ask.Class(6);
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.Melody).SelectCommand.Execute(null);
        Screen.SelectedMetre = Screen.Metres.Single(metre => metre.Name == "4/4");
        Screen.SelectedTonality = Screen.Tonalities.Single(tonality => tonality.Name == "c-moll");
        Screen.SelectedBarCount = 8;
        await Show(width, height);
        var work = Find<ScrollViewer>(GetView<DictationView>(), "Work");
        var sheet = Find<SheetCanvas>(GetView<DictationView>(), "Written");
        Assert.True(work.Extent.Height > work.Viewport.Height);
        Assert.Equal(0, work.Offset.Y);
        while (Screen.ActiveBar is { } bar)
        {
            await Settle();
            var area = sheet.FindBarArea(bar)!.Value.TransformToAABB(sheet.TransformToVisual(work)!.Value);
            Assert.True(area.Top >= -1 && area.Bottom <= work.Viewport.Height + 1, $"Takt {bar + 1}: {area} w {work.Viewport}");
            Screen.Pitches[^1].SelectCommand.Execute(null);
        }

        Assert.True(work.Offset.Y > 0);
        Screen.SelectNoteCommand.Execute(1);
        await Settle();
        Assert.True(work.Offset.Y < 20, $"{work.Offset.Y}");
    }

    // Na zajętym komputerze przewijanie wyprzedza rysowanie
    [Fact]
    public void Bar_is_found_before_it_is_drawn()
    {
        var melody = Ask.Class(5);
        var generator = new DictationGenerator(new Random(3));
        SheetRow Create(int bars) => EarSheet.CreateRow(
            Tonality.All[0], Score.GetMetre("4/4"), bass: false,
            generator.Create(new DictationRequest(DictationKind.Melody, melody, Tonality.All[0], Score.GetMetre("4/4"), bars, Bass: false, IsRhythmOnly: false)).Bars);
        var sheet = new SheetCanvas { FixedSpacing = 11, Rows = Number(Create(2)) };
        Arrange();
        Assert.NotNull(sheet.FindBarArea(1));
        Assert.Null(sheet.FindBarArea(7));

        sheet.Rows = Number(Create(8));
        Arrange();
        Assert.True(sheet.FindBarArea(7)!.Value.Top > sheet.FindBarArea(0)!.Value.Bottom - 30);

        void Arrange()
        {
            sheet.Measure(new Size(670, double.PositiveInfinity));
            sheet.Arrange(new Rect(sheet.DesiredSize));
        }

        static IReadOnlyList<SheetRow> Number(SheetRow row) =>
            new SheetRow[] { (SheetBarsRow)row with { Bars = ((SheetBarsRow)row).Bars.Select((bar, index) => bar with { Index = index }).ToList() } };
    }

    [Fact]
    public async Task Key_T_draws_and_removes_a_tie()
    {
        Screen.SelectedLevel = Ask.Class(3);
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.Rhythm).SelectCommand.Execute(null);
        while (Screen.Dictation!.Upbeat == 0 || Screen.Dictation.Metre.Unit == 8)
        {
            Screen.NextCommand.Execute(null);
        }

        await Show(1400, 900);
        var button = Find<Button>(GetView<DictationView>(), "TieKey");
        Press(Key.D1 + Screen.Values.ToList().FindIndex(value => value.Name == "ćwierćnuta"));
        Press(Key.T);
        await Settle();
        Assert.True(Screen.IsTied && button.Classes.Contains("selected"));
        Assert.True(Screen.Rows!.OfType<SheetBarsRow>().Single().Bars[0].Notes[0].IsTiedToNext);
        Press(Key.T);
        await Settle();
        Assert.False(Screen.IsTied || button.Classes.Contains("selected"));
    }
}
