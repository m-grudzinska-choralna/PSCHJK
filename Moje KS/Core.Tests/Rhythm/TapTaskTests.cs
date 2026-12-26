using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Rhythm;

/// <summary>Rytmy do wystukania: trudność, dźwięk i zapis.</summary>
[DisplayName("17. Wystukaj rytm: rytmy")]
public sealed class TapTaskTests
{
    private static IReadOnlyList<TapTask> Create(StudyLevel level, string way, int count = 60, Metre? metre = null, int bars = 4)
    {
        var generator = new DictationGenerator(new Random(5));
        return Enumerable.Range(0, count).Select(_ => TapTask.Create(
            generator, new DictationRequest(DictationKind.Tapping, level, Tonality: null, metre, bars, Bass: false, IsRhythmOnly: true, HasFeatures: true), way)).ToList();
    }

    private static TapTask CreateHands(string metre, string right, string left) => new(
        Score.CreateDictation(metre, right) with { GivenVoice = new DictationVoice(Bass: false, IsUpper: false, Score.Read(left)) }, TapTask.BothHands);

    private static IEnumerable<RhythmCell> GetCells(IReadOnlyList<IReadOnlyList<DictationNote>> bars, Metre metre) =>
        bars.SkipLast(1).SelectMany(bar => RhythmCell.Split(bar, metre)).Select(item => item.Cell).OfType<RhythmCell>();

    private static IEnumerable<SheetNote> GetNotes(SheetRow row) => ((SheetBarsRow)row).Bars.SelectMany(bar => bar.Notes);

    [Fact]
    public void Ways_depend_on_the_class()
    {
        string Describe(int number) => string.Join(", ", TapTask.GetSetting(Ask.Class(number)).Items.Select(item => item.Name));
        Assert.Equal("z nut, ze słuchu", Describe(1));
        Assert.Equal("z nut, ze słuchu", Describe(3));
        Assert.Equal("z nut, ze słuchu, z pamięci", Describe(4));
        Assert.Equal("z nut, ze słuchu, z pamięci", Describe(5));
        Assert.Equal("z nut, ze słuchu, z pamięci, na dwie ręce", Describe(6));
        Assert.Equal(("Stukam", "z nut"), (TapTask.GetSetting(Ask.Class(6)).Title, TapTask.GetSetting(Ask.Class(6)).Default.Name));
        Assert.Equal(new[] { 8, 4, 8, 4 }, new[] { TapTask.FromNotes, TapTask.ByEar, TapTask.FromMemory, TapTask.BothHands }.Select(TapTask.GetLongest));
        Assert.Equal((2, 4), (TapTask.GetDefaultBars(TapTask.ByEar, Ask.Class(6)), TapTask.GetDefaultBars(TapTask.FromNotes, Ask.Class(6))));
    }

    [Fact]
    public void Read_rhythms_come_from_the_class()
    {
        var advanced = Create(Ask.Class(6), TapTask.FromNotes).SelectMany(task => GetCells(task.Rhythm.Bars, task.Rhythm.Metre)).ToList();
        Assert.Contains(advanced, cell => cell.FromClass == 6);
        Assert.Contains(Create(Ask.Class(6), TapTask.FromNotes), task => task.Rhythm.Upbeat > 0);
        Assert.Contains(Create(Ask.Class(6), TapTask.FromNotes), task => task.Rhythm.Bars.SelectMany(bar => bar).Any(note => note.IsTied));
        Assert.All(Create(Ask.Class(1), TapTask.FromNotes).SelectMany(task => GetCells(task.Rhythm.Bars, task.Rhythm.Metre)), cell => Assert.Equal(1, cell.FromClass));
    }

    // Rytm, którego nie widać, musi dać się zapamiętać
    [Theory]
    [InlineData(TapTask.ByEar)]
    [InlineData(TapTask.FromMemory)]
    public void Hidden_rhythms_are_easier(string way) => Assert.All(
        Create(Ask.Class(6), way).SelectMany(task => GetCells(task.Rhythm.Bars, task.Rhythm.Metre)), cell => Assert.True(cell.FromClass <= 4, cell.Name));

    [Fact]
    public void Hands_have_two_simple_different_rhythms()
    {
        Assert.All(Create(Ask.Class(6), TapTask.BothHands), task =>
        {
            var left = task.Rhythm.GivenVoice!;
            Assert.True(task.HasTwoHands);
            Assert.Equal(0, task.Rhythm.Upbeat);
            Assert.Equal(task.Rhythm.Bars.Count, left.Bars.Count);
            Assert.False(task.Rhythm.IsSame(left.Bars));
            Assert.All(left.Bars, bar => Assert.Equal(task.Rhythm.Metre.Length, bar.Sum(note => note.Duration)));
            Assert.All(GetCells(task.Rhythm.Bars, task.Rhythm.Metre), cell => Assert.True(cell.FromClass <= 3 && !cell.IsTriplet, cell.Name));
            Assert.All(GetCells(left.Bars, task.Rhythm.Metre), cell => Assert.True(cell.FromClass <= (cell.IsCompound ? 3 : 1), cell.Name));
        });
        Assert.All(Create(Ask.Class(6), TapTask.FromNotes, count: 5), task => Assert.False(task.HasTwoHands));
        Assert.Contains(Create(Ask.Class(6), TapTask.BothHands), task => GetCells(task.Rhythm.Bars, task.Rhythm.Metre).Any(cell => cell.Code.Contains("16")));
    }

    [Fact]
    public void Own_range_without_a_second_rhythm_is_reported()
    {
        // W samych ćwierćnutach na 3/8 obie ręce miałyby to samo
        var level = Ask.Own(6, own =>
        {
            own.Metres = new List<string> { "3/8" };
            own.Rhythms = new List<string> { "4." };
        });
        Assert.Throws<NoMaterialException>(() => Create(level, TapTask.BothHands, count: 1));
    }

    // ---- Czas ----

    [Theory]
    [InlineData("4/4", "4 8 8 p4 4 | 1", 60, "8 9 9.5 11 12", 16)]
    [InlineData("4/4", "4 8 8 p4 4 | 1", 120, "4 4.5 4.75 5.5 6", 8)]
    [InlineData("3/4", "4 | 2~ 8 8 | 2", 60, "5 6 8.5 9", 11)]
    [InlineData("6/8", "4 8 4. | 4. 4.", 60, "6 7 7.5 9 10.5", 12)]
    public void Notes_start_after_two_bars(string metre, string text, double tempo, string onsets, double seconds)
    {
        var task = new TapTask(Score.CreateDictation(metre, text), TapTask.FromNotes);
        Assert.Equal(onsets.Split(' ').Select(time => double.Parse(time, System.Globalization.CultureInfo.InvariantCulture)), task.GetOnsets(tempo).Single().Select(time => Math.Round(time, 6)));
        Assert.Equal(seconds, DictationPlayback.GetSeconds(task.Rhythm, tempo), 6);

        // Wzór brzmi w tych samych chwilach
        Assert.Equal(task.GetOnsets(tempo)[0], task.CreateModel(tempo).Where(tone => tone.Timbre is null).Select(tone => tone.Start));
    }

    [Fact]
    public void Hands_sound_at_different_heights()
    {
        var task = CreateHands("2/4", "8 8 4 | 2", "4 4 | 4 4");
        var onsets = task.GetOnsets(60);
        var model = task.CreateModel(60).Where(tone => tone.Timbre is null).ToList();
        Assert.Equal(onsets[0], model.Where(tone => tone.MidiKey == 71).Select(tone => tone.Start));
        Assert.Equal(onsets[1], model.Where(tone => tone.MidiKey == 60).Select(tone => tone.Start));
        Assert.Equal(8, task.CreateModel(60).Count(tone => tone.Timbre == NoteTimbre.Xylophone));

        var own = task.CreateOwn(new[] { new[] { -0.1, 4.05 }, new[] { 4.5 } }, 60).Where(tone => tone.Timbre is null).ToList();
        Assert.Equal(new[] { (4.05, 71), (4.5, 60) }, own.Select(tone => (tone.Start, tone.MidiKey)));
        Assert.Equal(8, task.CreateOwn(new[] { Array.Empty<double>(), Array.Empty<double>() }, 60).Count);
    }

    // ---- Zapis ----

    [Fact]
    public void Marks_stand_under_the_notes()
    {
        var task = new TapTask(Score.CreateDictation("4/4", "4 p4 4 4~ | 4 4 2"), TapTask.FromNotes);
        var before = GetNotes(task.CreateRows(check: null).Single()).ToList();
        Assert.All(before, note => Assert.Equal((" ", null), (note.Caption, note.Color)));

        var check = new TapCheck(new[] { new[] { TapMark.Good, TapMark.Early, TapMark.Late, TapMark.Missed, TapMark.Good } }, Extra: 0, Shift: 0, Drift: 0);
        var notes = GetNotes(task.CreateRows(check).Single()).ToList();

        // Pauza jest bez znaku, a druga nuta pod łukiem tylko w kolorze pierwszej
        Assert.Equal(new[] { " ", " ", "←", "→", " ", "×", " " }, notes.Select(note => note.Caption));
        const string right = "#1F7A3D";
        const string wrong = "#D32F2F";
        Assert.Equal(new[] { right, null, wrong, wrong, wrong, wrong, right }, notes.Select(note => note.Color));
        Assert.True(((SheetBarsRow)task.CreateRows(check).Single()).IsRhythmOnly);
        Assert.Equal(new int?[] { 1, 2 }, ((SheetBarsRow)task.CreateRows(check).Single()).Bars.Select(bar => bar.Number));
    }

    [Fact]
    public void Simultaneous_notes_of_both_hands_stand_one_under_the_other()
    {
        var tasks = Create(Ask.Class(6), TapTask.BothHands, count: 40).Append(CreateHands("4/4", "16 16 16 16 4 8 8 4 | 1", "2 4 4 | 4 4 2"));
        foreach (var task in tasks)
        {
            var canvas = new SheetCanvas { Rows = task.CreateRows(check: null), FixedSpacing = 10 };
            var places = canvas.NotePlaces;
            var voices = new[] { task.Rhythm.Bars, task.Rhythm.GivenVoice!.Bars }.Select((bars, hand) =>
            {
                var time = 0;
                return bars.SelectMany(bar => bar).Select((note, index) =>
                {
                    var start = time;
                    time += note.Duration;
                    return (Time: start, X: places[hand][index]);
                }).ToList();
            }).ToList();
            var all = voices.SelectMany(voice => voice).OrderBy(note => note.Time).ThenBy(note => note.X).ToList();
            Assert.All(all.GroupBy(note => note.Time), group => Assert.True(group.Max(note => note.X) - group.Min(note => note.X) < 0.01));
            Assert.Equal(all.Select(note => note.X).Order(), all.Select(note => note.X));

            // Nic na siebie nie zachodzi
            Assert.All(voices, voice => Assert.All(voice.Zip(voice.Skip(1)), pair => Assert.True(pair.Second.X - pair.First.X > 1.2)));
        }
    }

    // ---- Wynik ----

    [Fact]
    public void Result_names_the_hard_rhythm()
    {
        var task = new TapTask(Score.CreateDictation("4/4", "8. 16 4 4 4 | 4 4 4 4~ | 4 4 2"), TapTask.FromNotes);
        var marks = Enumerable.Repeat(TapMark.Good, 11).ToArray();
        (marks[1], marks[2], marks[8]) = (TapMark.Early, TapMark.Late, TapMark.Missed);
        var result = task.CreateResult(new TapCheck(new[] { marks }, Extra: 2, Shift: 0, Drift: 0));
        Assert.Equal((8, 13), (result.Right, result.Total));
        Assert.Equal(new[] { "ósemka z kropką i szesnastka", "nuta przedłużona łukiem" }, result.MissedRhythms!);
        Assert.Null(task.CreateResult(new TapCheck(new[] { Enumerable.Repeat(TapMark.Good, 11).ToArray() }, 0, 0, 0)).MissedRhythms);
    }
}
