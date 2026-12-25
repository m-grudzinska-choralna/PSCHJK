using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Theory;

/// <summary>Porządek w takcie: zasady zapisu. Przykłady są przepisane z zasad grupowania, a nie policzone przez program.</summary>
[DisplayName("11. Porządek w takcie: poprawność muzyczna")]
public sealed class BarTaskTests
{
    private readonly BarExercise _exercise = new(new Random(11));

    private static Metre GetMetre(string name) => Metre.All.Single(metre => metre.ToString() == name);

    /// <summary>Takt z zapisu wartości, np. „8+8 4 | 2”. Plus to belka, a kreska koniec taktu.</summary>
    private static (IReadOnlyList<IReadOnlyList<DictationNote>> Bars, IReadOnlySet<int> Joined) Read(string code)
    {
        var bars = new List<IReadOnlyList<DictationNote>>();
        var joined = new HashSet<int>();
        var count = 0;
        foreach (var bar in code.Split(" | "))
        {
            var notes = new List<DictationNote>();
            foreach (var group in bar.Split(' '))
            {
                foreach (var duration in RhythmicValue.Parse(group.Replace('+', ' ')))
                {
                    notes.Add(duration < 0 ? DictationNote.CreateRest(-duration, bass: false) : DictationNote.Create(DictationNote.MiddleTreble, "none", duration));
                    joined.Add(count++);
                }

                joined.Remove(count - 1);
            }

            bars.Add(notes);
        }

        return (bars, joined);
    }

    // Belki według miar, a po „albo” te, które też są dobre
    [Theory]
    [InlineData("2/4", "8+8 8+8")]
    [InlineData("2/4", "8+8+8+8")]
    [InlineData("3/4", "8+8 8+8 8+8")]
    [InlineData("3/4", "8+8+8+8+8+8")]
    [InlineData("3/4", "8+8+8+8 4")]
    [InlineData("4/4", "8+8 8+8 8+8 8+8")]
    [InlineData("4/4", "8+8+8+8 8+8+8+8")]
    [InlineData("4/4", "4 8+8 8+8 4")]
    [InlineData("2/4", "16+16+16+16 8+16+16")]
    [InlineData("2/4", "8 4 8")]
    [InlineData("4/4", "8 4 8 8+8 4")]
    [InlineData("2/4", "8.+16 8+8")]
    [InlineData("2/4", "8 p8 8+8")]
    [InlineData("2/4", "8t+8t+8t 8+8")]
    [InlineData("3/8", "8+8+8")]
    [InlineData("3/8", "8+16+16+8")]
    [InlineData("6/8", "8+8+8 8+8+8")]
    [InlineData("6/8", "4 8 8+8+8")]
    [InlineData("6/8", "8+8+8 4 8")]
    public void Good_beams_are_accepted(string metre, string code)
    {
        var (bars, joined) = Read(code);
        Assert.Equal(GetMetre(metre).Length, bars[0].Sum(note => note.Duration));
        Assert.All(BarRules.CheckBeams(bars[0], GetMetre(metre), joined.Contains), mistake => Assert.Equal(BeamMistake.None, mistake));
    }

    // Wzór podaje pomyłkę w każdym miejscu między nutami: „-” to dobrze, R rozdzielone, M przez miary, S przez środek
    [Theory]
    [InlineData("2/4", "8 8 8+8", "R--")]
    [InlineData("2/4", "8 8+8 8", "RMR")]
    [InlineData("2/4", "4 8 8", "-R")]
    [InlineData("2/4", "16+16 16+16 8+8", "-R---")]
    [InlineData("2/4", "8+8 8+16+16", "----")]
    [InlineData("2/4", "8+8+8+16+16", "-M--")]
    [InlineData("2/4", "8+16+16+8+8", "--M-")]
    [InlineData("4/4", "4 8+8+8+8 4", "--S--")]
    [InlineData("4/4", "8+8+8+8+8+8+8+8", "-S-S-S-")]
    [InlineData("4/4", "8 4 8+8+8 4", "--M--")]
    [InlineData("3/4", "8 4 8+8+8", "--M-")]
    [InlineData("3/4", "8+8+8 8 4", "-MR-")]
    [InlineData("3/8", "8+8 8", "-R")]
    [InlineData("6/8", "8+8+8+8+8+8", "--M--")]
    [InlineData("6/8", "8+8 8+8 8+8", "-RMR-")]
    [InlineData("6/8", "4 8+8+8+8", "-M--")]
    public void Mistakes_are_found(string metre, string code, string expected)
    {
        var (bars, joined) = Read(code);
        var found = BarRules.CheckBeams(bars[0], GetMetre(metre), joined.Contains).Select(mistake => mistake switch
        {
            BeamMistake.None => '-',
            BeamMistake.Separated => 'R',
            BeamMistake.Across => 'M',
            _ => 'S'
        });
        Assert.Equal(expected, string.Concat(found));
    }

    [Theory]
    [InlineData("8 8 4 8 16 16", "0 3 4")]
    [InlineData("8 p8 8 8", "2")]
    [InlineData("8t 8t 8t 8 8", "3")]
    [InlineData("8 8 | 8 8", "0 2")]
    [InlineData("4 4", "")]
    public void Only_short_neighbours_can_be_joined(string code, string expected) =>
        Assert.Equal(expected, string.Join(" ", BarRules.FindJoinable(Read(code).Bars)));

    [Theory]
    [InlineData("2/4", "4 4 8", "tyle co 5 ósemek, a w metrum 2/4 powinien trwać tyle co 4")]
    [InlineData("3/4", "4 4", "tyle co 2 ćwierćnuty, a w metrum 3/4 powinien trwać tyle co 3")]
    [InlineData("2/4", "4", "tyle co 1 ćwierćnuta, a w metrum 2/4 powinien trwać tyle co 2")]
    [InlineData("6/8", "4. 4", "tyle co 5 ósemek, a w metrum 6/8 powinien trwać tyle co 6")]
    [InlineData("6/8", "4 4", "tyle co 4 ósemki, a w metrum 6/8 powinien trwać tyle co 6")]
    [InlineData("3/8", "4.  4.", "tyle co 6 ósemek, a w metrum 3/8 powinien trwać tyle co 3")]
    [InlineData("2/4", "4 8 16", "tyle co 7 szesnastek, a w metrum 2/4 powinien trwać tyle co 8")]
    public void Length_is_counted_in_the_same_values(string metre, string code, string expected) => Assert.Equal(
        expected, BarRules.Compare(Read(code.Replace("  ", " ")).Bars[0].Sum(note => note.Duration), GetMetre(metre)));

    // ---- Układanie zadań ----

    private IEnumerable<BarTask> Create(string topic, int classNumber, int count)
    {
        var request = Ask.CreateRequest(_exercise, classNumber, null, new[] { topic }, null, bass: false);
        return Enumerable.Range(0, count).Select(_ => _exercise.Create(request)).ToList();
    }

    [Theory]
    [InlineData(2, "kreski taktowe, brak nuty, brak pauzy")]
    [InlineData(3, "kreski taktowe, belki, brak nuty, brak pauzy")]
    [InlineData(6, "kreski taktowe, belki, brak nuty, brak pauzy")]
    public void Beams_come_in_class_three(int classNumber, string selected)
    {
        Assert.Equal(selected, string.Join(", ", Ask.GetTopics(_exercise, classNumber).Where(topic => topic.IsSelected).Select(topic => topic.Title)));
        Assert.Equal(4, Ask.GetTopics(_exercise, classNumber).Count);
    }

    public static IEnumerable<object[]> Everything =>
        from topic in new[] { "kreski taktowe", "belki", "brak nuty", "brak pauzy" }
        from classNumber in new[] { 2, 3, 4, 5, 6 }
        select new object[] { topic, classNumber };

    [Theory]
    [MemberData(nameof(Everything))]
    public void Every_task_has_full_bars_and_is_solvable(string topic, int classNumber)
    {
        var tasks = Create(topic, classNumber, 60);
        Assert.Equal(Ask.Class(classNumber).Metres.Select(metre => metre.ToString()).Order(), tasks.Select(task => task.Metre.ToString()).Distinct().Order());
        Assert.All(tasks, task =>
        {
            Assert.All(task.Bars, bar => Assert.Equal(task.Metre.Length, bar.Sum(note => note.Duration)));
            Assert.StartsWith($"Metrum {task.Metre}. ", task.Text);

            var work = new BarAnswer(task);
            Assert.False(work.IsStarted);
            Assert.False(work.Check().IsRight);
            work.Solve();
            Assert.True(work.IsStarted);
            var check = work.Check();
            Assert.Equal((true, string.Empty, 0), (check.IsRight, check.Advice, work.MissingCount));
            Assert.True(check.Total >= 2);
        });
    }

    [Theory]
    [InlineData(2, 3)]
    [InlineData(4, 4)]
    public void Lines_split_the_rhythm(int classNumber, int bars) => Assert.All(Create("kreski taktowe", classNumber, 40), task =>
    {
        Assert.Equal((bars, bars - 1), (task.Bars.Count, task.BarEnds.Count));
        Assert.Subset(task.Gaps.ToHashSet(), task.BarEnds.ToHashSet());

        // Miejsce na kreskę nie może przecinać belki ani zdradzać odpowiedzi
        Assert.Empty(task.Gaps.Intersect(BarRules.FindBeams(task.Bars, task.Metre)));
        Assert.True(task.Gaps.Count > task.BarEnds.Count);
        Assert.DoesNotContain(task.Notes.Count - 1, task.Gaps);
    });

    [Fact]
    public void Beams_start_separate_or_wrong()
    {
        var tasks = Create("belki", 6, 120);
        Assert.InRange(tasks.Count(task => task.Joined.Count == 0), 30, 90);
        Assert.All(tasks, task =>
        {
            Assert.Equal(2, task.Bars.Count);
            Assert.Subset(task.Gaps.ToHashSet(), task.Joined.ToHashSet());
            Assert.Equal(task.Joined.Count > 0, task.Text.EndsWith("Belki są w złych miejscach. Popraw je.", StringComparison.Ordinal));
        });
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(6)]
    public void Missing_note_fills_the_bar(int classNumber) => Assert.All(Create("brak nuty", classNumber, 60), task =>
    {
        Assert.Equal(3, task.Blanks.Count);
        Assert.All(task.Values, value => Assert.True(value > 0));
        Assert.Equal(task.Values.OrderDescending(), task.Values);
        Assert.InRange(task.Values.Count, 3, 9);

        // W każdym takcie brakuje jednej nuty
        var ends = task.BarEnds.Append(task.Notes.Count - 1).ToList();
        Assert.Equal(new[] { 0, 1, 2 }, task.Blanks.Select(blank => ends.FindIndex(end => blank <= end)));
        Assert.All(task.Blanks, blank => Assert.Contains(task.Notes[blank].Duration, task.Values));
        Assert.All(task.Blanks, blank => Assert.False(task.Notes[blank].IsRest || task.Notes[blank].Note.IsTriplet));
    });

    // Pauza zaczyna się tam, gdzie zaczyna się miara jej długości, i nie stoi obok drugiej pauzy, bo byłaby z nią jedną dłuższą
    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(6)]
    public void Missing_rest_is_written_by_the_rules(int classNumber) => Assert.All(Create("brak pauzy", classNumber, 80), task =>
    {
        Assert.All(task.Values, value => Assert.True(value < 0));
        Assert.Equal(classNumber >= 3, task.Values.Contains(-RhythmicValue.Quarter / 4));
        Assert.Equal(task.Metre.Unit == 4, task.Values.Contains(-2 * RhythmicValue.Quarter));
        var index = 0;
        foreach (var bar in task.Bars)
        {
            var position = 0;
            for (var note = 0; note < bar.Count; note++, index++)
            {
                if (task.Blanks.Contains(index))
                {
                    Assert.True(bar[note].IsRest);
                    Assert.False(note > 0 && bar[note - 1].IsRest);
                    Assert.False(note + 1 < bar.Count && bar[note + 1].IsRest);
                    var step = task.Metre.Unit == 8 && bar[note].Duration == RhythmicValue.Quarter ? RhythmicValue.Quarter * 3 / 2 : bar[note].Duration;
                    Assert.Equal(0, position % step);
                    Assert.True(bar[note].Duration < 2 * RhythmicValue.Quarter || task.Metre.ToString() == "4/4");
                }

                position += bar[note].Duration;
            }
        }
    });

    [Theory]
    [InlineData("2/4", "W metrum 2/4 belka łączy nuty, które razem trwają ćwierćnutę. Same ósemki można też łączyć dalej.")]
    [InlineData("4/4", "W metrum 4/4 belka łączy nuty, które razem trwają ćwierćnutę. Same ósemki można łączyć po cztery, ale nie przez środek taktu.")]
    [InlineData("6/8", "W metrum 6/8 belka łączy nuty, które razem trwają tyle co trzy ósemki.")]
    public void Rule_is_explained(string metre, string expected) =>
        Assert.Equal(expected, Create("belki", 4, 40).First(task => task.Metre.ToString() == metre).Explanation);

    [Fact]
    public void Rhythm_without_short_notes_has_no_beams()
    {
        var level = Ask.Own(3, own =>
        {
            own.Rhythms.Clear();
            own.Metres = new List<string> { "2/4" };
        });
        Assert.Throws<NoMaterialException>(() => _exercise.Create(new EarRequest(level, new[] { "beams" }, null, null, Bass: false)));
    }

    // ---- Odpowiedzi ----

    private static BarTask CreateTask(BarTaskKind kind, string metre, string code, string blanks = "", string values = "") =>
        new(kind, GetMetre(metre), Read(code).Bars, "Metrum", "Wskazówka", "Zasada")
        {
            Asked = "zadanie",
            Joined = kind == BarTaskKind.Beams ? Read(code).Joined.Order().ToList() : Array.Empty<int>(),
            Blanks = blanks.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToList(),
            Values = values.Length == 0 ? Array.Empty<int>() : RhythmicValue.Parse(values)
        };

    [Theory]
    [InlineData("1 4", 2, 2, "")]
    [InlineData("1", 1, 2, "Takt 2 trwa tyle co 4 ćwierćnuty, a w metrum 2/4 powinien trwać tyle co 2.")]
    [InlineData("0 1 4", 2, 3, "Takt 1 trwa tyle co 1 ćwierćnuta, a w metrum 2/4 powinien trwać tyle co 2.")]
    [InlineData("1 3", 1, 3, "Takt 2 trwa tyle co 1 ćwierćnuta, a w metrum 2/4 powinien trwać tyle co 2.")]
    public void Lines_are_checked(string lines, int right, int total, string advice)
    {
        var task = CreateTask(BarTaskKind.Lines, "2/4", "4 4 | 8+8 4 | 2");
        var work = new BarAnswer(task);
        foreach (var line in lines.Split(' ').Select(int.Parse))
        {
            work.Toggle(line);
        }

        Assert.Equal(new BarCheck(right, total, advice), work.Check());
    }

    [Fact]
    public void Line_can_be_removed_and_does_not_cut_a_beam()
    {
        var work = new BarAnswer(CreateTask(BarTaskKind.Lines, "2/4", "4 4 | 8+8 4 | 2"));
        work.Toggle(2);
        Assert.False(work.IsStarted);
        work.Toggle(1);
        Assert.True(work.IsStarted);
        work.Toggle(1);
        Assert.False(work.IsStarted);
        work.Toggle(3);
        work.Clear();
        Assert.False(work.IsStarted);
    }

    // To, co od początku było dobrze, nie daje punktów
    [Theory]
    [InlineData("1", 1, 3, "Takt 1: nuty jednej miary mają wspólną belkę. Połącz je.")]
    [InlineData("1 0 2", 3, 3, "")]
    [InlineData("0 2", 3, 3, "")]
    [InlineData("0 1 2 4", 3, 4, "Takt 2: nuty jednej miary mają wspólną belkę. Połącz je.")]
    [InlineData("", 0, 3, "Takt 1: nuty jednej miary mają wspólną belkę. Połącz je.")]
    [InlineData("0", 1, 3, "Takt 1: belka łączy nuty z dwóch różnych miar. Rozdziel je.")]
    public void Beams_are_checked(string toggled, int right, int total, string advice)
    {
        // Na początku druga i trzecia ósemka są połączone, a drugi takt jest dobry
        var work = new BarAnswer(CreateTask(BarTaskKind.Beams, "2/4", "8 8+8 8 | 8+8 4"));
        foreach (var gap in toggled.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse))
        {
            work.Toggle(gap);
        }

        Assert.Equal(new BarCheck(right, total, advice), work.Check());
    }

    [Fact]
    public void Clearing_brings_back_the_first_beams()
    {
        var work = new BarAnswer(CreateTask(BarTaskKind.Beams, "2/4", "8 8+8 8 | 8+8 4"));
        var before = work.Check();
        work.Toggle(0);
        work.Toggle(1);
        Assert.NotEqual(before, work.Check());
        work.Clear();
        Assert.Equal((false, before), (work.IsStarted, work.Check()));
    }

    [Fact]
    public void Beam_over_the_middle_has_its_own_explanation()
    {
        var work = new BarAnswer(CreateTask(BarTaskKind.Beams, "4/4", "4 8+8+8+8 4"));
        Assert.Equal("Takt 1: belka nie może przechodzić przez środek taktu. Rozdziel ją.", work.Check().Advice);
        work = new BarAnswer(CreateTask(BarTaskKind.Beams, "6/8", "8+8+8+8+8+8"));
        Assert.Equal("Takt 1: belka łączy nuty z dwóch różnych grup. Rozdziel je.", work.Check().Advice);
        work.Toggle(2);
        work.Toggle(1);
        Assert.Equal("Takt 1: nuty jednej grupy mają wspólną belkę. Połącz je.", work.Check().Advice);
    }

    [Fact]
    public void Values_are_checked_and_the_next_place_is_selected()
    {
        var task = CreateTask(BarTaskKind.Values, "2/4", "4 4 | 8+8 4 | 2", "1 3 5", "2 4 8");
        var work = new BarAnswer(task);
        Assert.Equal((1, 3), (work.Selected!.Value, work.MissingCount));
        work.SetValue(48);
        Assert.Equal((3, 2), (work.Selected!.Value, work.MissingCount));
        work.SetValue(48);
        work.SetValue(96);
        Assert.Equal((5, 0), (work.Selected!.Value, work.MissingCount));
        Assert.Equal(new BarCheck(2, 3, "Takt 2 trwa tyle co 5 ósemek, a w metrum 2/4 powinien trwać tyle co 4."), work.Check());

        // Poprawianie wybranych miejsc
        work.Select(3);
        work.SetValue(24);
        Assert.Equal(3, work.Selected);
        Assert.True(work.Check().IsRight);
        work.Select(2);
        work.Select(null);
        Assert.Equal(3, work.Selected);
        work.MoveSelection(1);
        Assert.Equal(5, work.Selected);
        work.MoveSelection(-1);
        Assert.Equal(3, work.Selected);
        work.MoveSelection(5);
        Assert.Equal(5, work.Selected);
        work.MoveSelection(-9);
        Assert.Equal(1, work.Selected);
        work.Clear();
        Assert.Equal((1, 3, false), (work.Selected!.Value, work.MissingCount, work.IsStarted));
    }

    [Theory]
    [InlineData(BarTaskKind.Lines, "3/4", "8+8 4 4 | p4 2", "", "3/4: 1/8, 1/8, 1/4, 1/4 | p 1/4, 1/2")]
    [InlineData(BarTaskKind.Beams, "2/4", "8 8 4 | 8t 8t 8t 4", "", "2/4: 1/8+1/8, 1/4 | 1/8t+1/8t+1/8t, 1/4")]
    [InlineData(BarTaskKind.Values, "3/8", "4. | 8 p4", "0 2", "3/8: [1/4.] | 1/8, [p 1/4]")]
    public void Solution_is_described_for_the_teacher(BarTaskKind kind, string metre, string code, string blanks, string expected) =>
        Assert.Equal(expected, CreateTask(kind, metre, code, blanks).Describe());

    // ---- Zapis ----

    private static IReadOnlyList<SheetBar> GetBars(IReadOnlyList<SheetRow> rows)
    {
        var row = Assert.IsType<SheetBarsRow>(Assert.Single(rows));
        Assert.True(row.IsRhythmOnly);
        return row.Bars;
    }

    [Fact]
    public void Lines_are_drawn_in_the_places_chosen_by_the_pupil()
    {
        var work = new BarAnswer(CreateTask(BarTaskKind.Lines, "2/4", "4 4 | 8+8 4 | 2"));
        work.Toggle(1);
        work.Toggle(3);
        var notes = Assert.Single(GetBars(work.CreateRows(isEditable: true, isMarked: false))).Notes;
        Assert.Equal(new int?[] { 0, 1, null, 3, 4, null }, notes.Select(note => note.Gap?.Index));
        Assert.Equal(new[] { 1, 3 }, notes.Where(note => note.Gap?.IsSet == true).Select(note => note.Gap!.Index!.Value));
        Assert.Equal(1, notes[2].BeamsToNext);

        // Po sprawdzeniu dobra kreska jest zielona, a zła czerwona; po zakończeniu nie ma czego klikać
        notes = Assert.Single(GetBars(work.CreateRows(isEditable: false, isMarked: true))).Notes;
        Assert.Equal(("#1F7A3D", "#D32F2F"), (notes[1].Gap!.Color, notes[3].Gap!.Color));
        Assert.All(notes, note => Assert.Null(note.Gap?.Index));
    }

    [Fact]
    public void Beams_are_drawn_as_the_pupil_joined_them()
    {
        var work = new BarAnswer(CreateTask(BarTaskKind.Beams, "2/4", "8 16+16+16 16 16 16"));
        Assert.Equal(new[] { 0, 2, 2, 0, 0, 0, 0 }, GetNotes(false).Select(note => note.BeamsToNext));
        work.Toggle(0);
        Assert.Equal(new[] { 1, 2, 2, 0, 0, 0, 0 }, GetNotes(false).Select(note => note.BeamsToNext));
        Assert.DoesNotContain(GetNotes(false), note => note.Gap is { IsWrong: true });
        Assert.Equal(new[] { 2, 3, 4, 5 }, GetNotes(true).Select((note, index) => (note, index)).Where(item => item.note.Gap is { IsWrong: true }).Select(item => item.index));

        IReadOnlyList<SheetNote> GetNotes(bool isMarked) => Assert.Single(GetBars(work.CreateRows(isEditable: true, isMarked))).Notes;
    }

    [Fact]
    public void Blanks_are_drawn_until_they_are_filled()
    {
        var work = new BarAnswer(CreateTask(BarTaskKind.Values, "2/4", "4 4 | 8+8 4", "1 3", "4 8"));
        var notes = GetBars(work.CreateRows(isEditable: true, isMarked: false)).SelectMany(bar => bar.Notes).ToList();
        Assert.Equal(new[] { false, true, false, true, false }, notes.Select(note => note.IsBlank));
        Assert.Equal(new[] { false, true, false, false, false }, notes.Select(note => note.IsActive));
        Assert.Equal(new int?[] { null, 1, null, 3, null }, notes.Select(note => note.Index));

        // Dopisana ósemka łączy się z sąsiednią, a po sprawdzeniu widać kolory
        work.SetValue(24);
        work.SetValue(24);
        notes = GetBars(work.CreateRows(isEditable: false, isMarked: true)).SelectMany(bar => bar.Notes).ToList();
        Assert.DoesNotContain(notes, note => note.IsBlank || note.IsActive || note.Index is not null);
        Assert.Equal(1, notes[2].BeamsToNext);
        Assert.Equal((null, "#D32F2F", null, "#1F7A3D", null), (notes[0].Color, notes[1].Color, notes[2].Color, notes[3].Color, notes[4].Color));
    }

    [Theory]
    [InlineData(BarTaskKind.Lines, "4 4 | 8 8 4", "")]
    [InlineData(BarTaskKind.Beams, "8 8+8 8", "")]
    [InlineData(BarTaskKind.Values, "4 4 | 8 8 4", "0 3")]
    public void Solution_is_the_right_answer(BarTaskKind kind, string code, string blanks)
    {
        var task = CreateTask(kind, "2/4", code, blanks, "4 8");
        var work = new BarAnswer(task);
        work.Solve();
        var expected = GetBars(work.CreateRows(isEditable: false, isMarked: kind == BarTaskKind.Values)).SelectMany(bar => bar.Notes).Select(note => (note.BeamsToNext, note.Color, note.Gap));
        Assert.Equal(expected, GetBars(task.CreateSolution()).SelectMany(bar => bar.Notes).Select(note => (note.BeamsToNext, note.Color, note.Gap)));
        Assert.True(work.Check().IsRight);
    }

    [Fact]
    public void Rhythm_is_played_with_a_pulse()
    {
        var score = CreateTask(BarTaskKind.Lines, "3/4", "4 p4 4 | 2.").CreateScore();
        Assert.Equal(3, score.Count(tone => tone.Timbre != NoteTimbre.Xylophone));
        Assert.Equal(6, score.Count(tone => tone.Timbre == NoteTimbre.Xylophone));
    }
}
