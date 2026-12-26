using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.Worksheets;
using Xunit;

namespace KsztalcenieSluchu.Tests.Theory;

[DisplayName("12. Transpozycja")]
public sealed class TranspositionTests
{
    /// <summary>Spisane z tabeli interwałów: biernik, stopnie i półtony.</summary>
    private static readonly Dictionary<string, (string Name, int Steps, int Semitones)> Intervals = new()
    {
        ["oktawa"] = ("oktawę", 7, 12), ["sekunda wielka"] = ("sekundę wielką", 1, 2), ["sekunda mała"] = ("sekundę małą", 1, 1),
        ["tercja wielka"] = ("tercję wielką", 2, 4), ["tercja mała"] = ("tercję małą", 2, 3)
    };

    private readonly TranspositionExercise _exercise = new(new Random(5));

    public static TheoryData<int, bool> Classes
    {
        get
        {
            var cases = new TheoryData<int, bool>();
            foreach (var number in new[] { 4, 5, 6 })
            {
                cases.Add(number, false);
                cases.Add(number, true);
            }

            return cases;
        }
    }

    private static IReadOnlyList<MusicNote> GetWritten(BuildTask task) => task.Slots.Select(slot => Assert.Single(slot.Notes)).ToList();

    private static IReadOnlyList<int> GetSteps(BuildTask task) =>
        GetWritten(task).Zip(task.Pattern!.Notes, (written, note) => written.Number - note.Number).Distinct().ToList();

    private static IReadOnlyList<int> GetSemitones(BuildTask task) =>
        GetWritten(task).Zip(task.Pattern!.Notes, (written, note) => written.MidiKey - note.MidiKey).Distinct().ToList();

    [Theory]
    [InlineData(4, "do tonacji, oktawa, sekunda wielka", "są przy kluczu")]
    [InlineData(5, "do tonacji, oktawa, sekunda wielka, sekunda mała", "piszę przy kluczu")]
    [InlineData(6, "do tonacji, oktawa, sekunda wielka, sekunda mała, tercja wielka, tercja mała", "piszę przy kluczu")]
    public void Material_grows_with_the_class(int classNumber, string topics, string signs)
    {
        var all = Ask.GetTopics(_exercise, classNumber);
        Assert.Equal(topics, string.Join(", ", all.Select(topic => topic.Title)));
        Assert.All(all, topic => Assert.True(topic.IsSelected));
        Assert.Equal(signs, _exercise.GetSetting(Ask.Class(classNumber))!.Default.Name);
    }

    // Każda nuta przesuwa się o tyle samo stopni i półtonów, w stronę podaną w poleceniu
    [Theory]
    [MemberData(nameof(Classes))]
    public void Every_note_moves_by_the_interval(int classNumber, bool bass)
    {
        foreach (var topic in Ask.GetTopics(_exercise, classNumber).Select(item => item.Title).Where(Intervals.ContainsKey))
        {
            var (name, steps, semitones) = Intervals[topic];
            var directions = Ask.Tasks(_exercise, classNumber, 30, topics: new[] { topic }, bass: bass).Select(task =>
            {
                var direction = task.Text == $"Przetransponuj melodię o {name} w górę." ? 1 : -1;
                Assert.Equal($"Przetransponuj melodię o {name} {(direction > 0 ? "w górę" : "w dół")}.", task.Text);
                Assert.Equal((steps * direction, semitones * direction), (Assert.Single(GetSteps(task)), Assert.Single(GetSemitones(task))));
                Assert.Equal(BuildOctaves.Exact, task.Octaves);
                Assert.StartsWith($"Melodia jest w {task.Pattern!.Tonality}. ", task.Hint);
                return direction;
            }).ToList();
            Assert.InRange(directions.Count(direction => direction > 0), 3, 27);
        }
    }

    [Theory]
    [MemberData(nameof(Classes))]
    public void New_key_has_the_same_degrees(int classNumber, bool bass)
    {
        var tasks = Ask.Tasks(_exercise, classNumber, 40, topics: new[] { "do tonacji" }, bass: bass);
        Assert.All(tasks, task =>
        {
            var source = task.Pattern!.Tonality;
            Assert.NotEqual(source, task.Tonality);
            Assert.Equal($"Przetransponuj melodię z {source} do {task.Tonality}.", task.Text);
            Assert.Equal($"Melodia jest teraz w {task.Tonality}, a kroki i skoki ma takie same.", task.Explanation);
            Assert.Equal(BuildOctaves.AnyTogether, task.Octaves);
            Assert.Contains(task.Tonality, Ask.Class(classNumber).Tonalities);

            // Najkrótszą drogą: najwyżej o kwartę
            Assert.InRange(Math.Abs(Assert.Single(GetSteps(task))), 0, 3);
        });
        Assert.True(tasks.Select(task => task.Text).Distinct().Count() > (classNumber == 4 ? 5 : 10));
    }

    [Theory]
    [MemberData(nameof(Classes))]
    public void Melody_and_answer_are_in_their_keys(int classNumber, bool bass)
    {
        var raised = 0;
        foreach (var task in Ask.Tasks(_exercise, classNumber, 150, bass: bass))
        {
            var (source, target) = (task.Pattern!.Tonality, task.Tonality);
            Assert.Contains(source, Ask.Class(classNumber).Tonalities);
            Assert.Equal(source.IsMajor, target.IsMajor);
            Assert.True(target.KeySignLetters.Count <= 4, task.Text);
            Assert.True(classNumber > 4 || Ask.Class(4).Tonalities.Contains(target), $"{task.Text} {target}");

            // Ten sam stopień gamy przed transpozycją i po niej, a obce nuty to tylko podwyższony VII stopień
            var degrees = task.Pattern.Notes.Select(note => (note.MidiKey - GetTonic(source) + 120) % 12).ToList();
            Assert.Equal(degrees, GetWritten(task).Select(note => (note.MidiKey - GetTonic(target) + 120) % 12));
            Assert.Equal(0, degrees[^1]);
            var scale = Textbook.GetNaturalScale(source);
            Assert.All(degrees, degree => Assert.True(scale.Contains(degree) || (!source.IsMajor && degree == 11 && classNumber > 4)));
            raised += degrees.Count(degree => !scale.Contains(degree));

            // Po przesunięciu nuty mają te znaki, które stoją przy nowym kluczu
            Assert.Equal(degrees.Select(scale.Contains), GetWritten(task).Select(note => note.IsSame(new MusicNote(note.Number, target.KeySignFor(note)))));
        }

        Assert.Equal(classNumber > 4, raised > 0);

        static int GetTonic(Tonality tonality) => tonality.CreateScale(ScaleVariant.Natural, bass: false)[0].MidiKey;
    }

    [Theory]
    [MemberData(nameof(Classes))]
    public void Melody_has_seven_notes_in_full_bars(int classNumber, bool bass)
    {
        var tasks = Ask.Tasks(_exercise, classNumber, 80, bass: bass);
        Assert.All(tasks, task =>
        {
            Assert.Equal((7, 7), (task.Slots.Count, task.Pattern!.Notes.Count));
            Assert.True(task.Pattern.Notes.Select(note => note.Number).Distinct().Count() >= 4);
            var bar = 0;
            var ends = new List<SheetBarLine>();
            foreach (var slot in task.Slots)
            {
                bar += slot.Duration;
                if (slot.EndLine != SheetBarLine.None)
                {
                    Assert.Equal(task.Metre!.Length, bar);
                    ends.Add(slot.EndLine);
                    bar = 0;
                }
            }

            Assert.Equal(SheetBarLine.Final, ends[^1]);
            Assert.All(ends.SkipLast(1), end => Assert.Equal(SheetBarLine.Single, end));
        });
        Assert.All(tasks.Select(task => task.Metre!.ToString()), metre => Assert.Contains(metre, new[] { "2/4", "3/4", "4/4" }));
        Assert.True(tasks.Select(task => task.Metre).Distinct().Count() >= 2);
    }

    // ---- Sprawdzanie ----

    /// <summary>Zadanie z melodią w C-dur, a w innych tonacjach pierwsze, które się trafi.</summary>
    private BuildTask Find(string topic, Func<BuildTask, bool>? isGood = null, string? signs = null, string key = "C-dur") =>
        Enumerable.Range(0, 40).SelectMany(_ => Ask.Tasks(_exercise, 6, 5, signs, new[] { topic }, Textbook.GetKey(key))).First(isGood ?? (_ => true));

    private static BuildAnswer Move(BuildTask task, int steps, int onlySlot = -1) => Writer.Write(task, (slot, notes) =>
        onlySlot >= 0 && slot != onlySlot ? notes : notes.Select(note => new MusicNote(note.Number + steps, note.ChromaticSign)).ToList());

    [Fact]
    public void Octave_is_free_only_in_a_new_key()
    {
        var toKey = Find("do tonacji", task => CanMove(task, 7) || CanMove(task, -7));
        Assert.True(Move(toKey, CanMove(toKey, 7) ? 7 : -7).Check().IsRight);

        // Jedna nuta w innej oktawie zmienia skok
        Assert.False(Move(toKey, CanMove(toKey, 7) ? 7 : -7, onlySlot: 3).Check().IsRight);

        var byInterval = Find("sekunda wielka", task => CanMove(task, 7) || CanMove(task, -7));
        Assert.False(Move(byInterval, CanMove(byInterval, 7) ? 7 : -7).Check().IsRight);

        static bool CanMove(BuildTask task, int steps) =>
            GetWritten(task).All(note => note.Number + steps >= task.Range.From && note.Number + steps <= task.Range.To);
    }

    [Fact]
    public void Every_bar_and_the_key_count_separately()
    {
        var task = Find("tercja wielka", item => item.Metre!.ToString() == "2/4");
        var answer = Move(task, 1, onlySlot: 0);
        Assert.Equal(new[] { 0, 1, 1, 1, 1 }, GetRight(answer));
        Assert.Equal(
            Enumerable.Repeat("transpozycja o tercję wielką", 4).Append("znaki nowej tonacji"), task.CreateResults(answer.Check()).Select(result => result.Asked));

        Assert.Null(answer.ChangeKey(1));
        Assert.Equal(0, GetRight(answer)[^1]);
        var given = Find("oktawa", item => item.Metre!.ToString() == "4/4", "są przy kluczu");
        Assert.Equal(new[] { "transpozycja o oktawę", "transpozycja o oktawę" }, given.CreateResults(Writer.Write(given).Check()).Select(result => result.Asked!));

        IReadOnlyList<int> GetRight(BuildAnswer work) => task.CreateResults(work.Check()).Select(result => result.Right).ToList();
    }

    [Fact]
    public void Mistakes_are_explained()
    {
        var up = Find("sekunda wielka", task => task.Text.EndsWith("w górę."));
        Assert.Equal("D-dur", up.Tonality.Name);
        var first = up.Pattern!.Notes[0];
        var (from, to) = (first.BaseLetterName, GetWritten(up)[0].BaseLetterName);
        var rule = $"Sekunda w górę od {Reader.ToMarkedName(first)} to: {from}, {to}.";
        Assert.Equal("Melodia ma iść w drugą stronę. " + rule, up.Explain(Move(up, -2).Check()));
        Assert.Equal("Kroki i skoki są dobre, ale cała melodia ma być gdzie indziej. " + rule, up.Explain(Move(up, 1).Check()));
        Assert.Equal("Sprawdź nutę 1. " + rule, up.Explain(Move(up, 1, onlySlot: 0).Check()));
        Assert.StartsWith("Sprawdź nutę 5. ", up.Explain(Move(up, 1, onlySlot: 4).Check()));

        // Zły znak: fis wpisane jako f
        var key = new BuildAnswer(up);
        Writer.SetKey(key, Textbook.GetKey("G-dur"));
        foreach (var (slot, index) in up.Slots.Select((slot, index) => (slot, index)))
        {
            key.Place(index, slot.Notes[0].Number);
        }

        Assert.Equal(
            "Nowa tonacja to D-dur. Popraw znaki przy kluczu. Ostatni krzyżyk to VII stopień gamy durowej.", up.Explain(key.Check()));

        // O oktawę: ta sama tonacja, a brakuje jej znaków
        var octave = Find("oktawa", key: "D-dur");
        Assert.Equal("Melodia jest w D-dur. Tonacja i jej znaki się nie zmieniają. Każdą nutę przesuń tak samo.", octave.Hint);
        var noSigns = Writer.Write(octave);
        noSigns.ChangeKey(-1);
        Assert.Equal(
            "Melodia nadal jest w D-dur. Popraw znaki przy kluczu. Ostatni krzyżyk to VII stopień gamy durowej.", octave.Explain(noSigns.Check()));

        var flat = Writer.Write(up, (slot, notes) => slot == 6 ? notes.Select(note => new MusicNote(note.Number, "flat")).ToList() : notes);
        Assert.Equal("Nuta 7 jest na dobrym miejscu, ale ma zły znak. Tu wystarczą znaki przy kluczu.", up.Explain(flat.Check()));

        var atNotes = Find("sekunda wielka", task => task.Text.EndsWith("w górę.") && GetWritten(task).Any(note => note.LetterName == "fis"), "piszę przy nutach");
        var natural = Writer.Write(atNotes, (_, notes) => notes.Select(note => new MusicNote(note.Number)).ToList());
        Assert.EndsWith("ale ma zły znak. Gama D-dur ma dwa krzyżyki: fis i cis.", atNotes.Explain(natural.Check()));
    }

    [Fact]
    public void Mistakes_in_a_new_key_are_explained_by_degrees()
    {
        var task = Find("do tonacji", item => item.Tonality.Name == "F-dur");
        var numerals = new Dictionary<string, string> { ["c"] = "I", ["d"] = "II", ["e"] = "III", ["f"] = "IV", ["g"] = "V", ["a"] = "VI", ["h"] = "VII" };
        var notes = task.Pattern!.Notes;
        Assert.Equal(
            $"Sprawdź nutę 3. W melodii to {numerals[notes[2].LetterName]} stopień gamy, więc tutaj też ma nim być.", task.Explain(Move(task, 1, onlySlot: 2).Check()));
        Assert.Equal(
            $"Kroki i skoki są dobre, ale cała melodia ma być gdzie indziej. Pierwsza nuta to {numerals[notes[0].LetterName]} stopień gamy, więc tutaj też ma nim być.",
            task.Explain(Move(task, 1).Check()));
    }

    [Fact]
    public void Raised_degree_stays_raised()
    {
        var a = Textbook.GetKey("a-moll");
        var task = Find("sekunda wielka", item => item.Pattern!.Notes.Any(note => note.LetterName == "gis"), key: "a-moll");
        var place = task.Pattern!.Notes.ToList().FindIndex(note => note.LetterName == "gis");
        Assert.Equal(task.Tonality.Name == "h-moll" ? "ais" : "fis", GetWritten(task)[place].LetterName);
        Assert.Equal(a, task.Pattern.Tonality);
        var work = Writer.Write(task, (_, notes) => notes.Select(note => new MusicNote(note.Number, task.Tonality.KeySignFor(note))).ToList());
        Assert.Equal(
            $"Nuta {place + 1} jest na dobrym miejscu, ale ma zły znak. W melodii podwyższony jest tu VII stopień, więc po transpozycji też.", task.Explain(work.Check()));
    }

    // ---- Zapis i dźwięk ----

    [Theory]
    [InlineData("są przy kluczu")]
    [InlineData("piszę przy kluczu")]
    [InlineData("piszę przy nutach")]
    public void Melody_stands_above_the_answer(string signs) => Assert.All(Ask.Tasks(_exercise, 6, 40, signs), task =>
    {
        var rows = new BuildAnswer(task).CreateRows(isEditable: true).Cast<SheetSlotsRow>().ToList();
        Assert.Equal(2, rows.Count);
        Assert.Equal(task.Pattern!.Tonality, rows[0].Tonality);
        Assert.Equal(signs == "są przy kluczu" ? task.Tonality : Textbook.GetKey("C-dur"), rows[1].Tonality);

        // Tyle samo miejsca na znaki przy kluczu i takie same miejsca, więc nuty stoją jedna pod drugą
        Assert.Equal(rows[0].KeySignSpace, rows[1].KeySignSpace);
        Assert.True(rows[0].KeySignSpace >= Math.Max(task.Tonality.KeySignLetters.Count, task.Pattern.Tonality.KeySignLetters.Count));
        Assert.Equal(rows[0].Slots.Select(slot => (slot.Width, slot.EndLine, slot.Duration)), rows[1].Slots.Select(slot => (slot.Width, slot.EndLine, slot.Duration)));
        Assert.All(rows, row => Assert.Equal((task.Metre, false, task.Range), (row.Metre, row.HasCaptions, row.Range)));

        // Klika się tylko w dolną
        Assert.All(rows[0].Slots, slot => Assert.Null(slot.Index));
        Assert.Equal(Enumerable.Range(0, 7), rows[1].Slots.Select(slot => slot.Index!.Value));
        Assert.Equal(task.Pattern.Notes, rows[0].Slots.Select(slot => Assert.Single(slot.Notes).Note));
        Assert.All(rows[1].Slots, slot => Assert.Empty(slot.Notes));
        Assert.Single(task.CreateSolution());
    });

    [Fact]
    public void Melody_can_be_heard_with_its_rhythm() => Assert.All(Ask.Tasks(_exercise, 6, 30), task =>
    {
        var part = Assert.Single(task.Parts);
        Assert.Equal("Melodia", part.Label);
        Assert.Equal(task.Pattern!.Notes.Select(note => note.MidiKey), Reader.GetKeys(part.Score));
        foreach (var score in new[] { part.Score, task.CreateScore() })
        {
            var quarter = score[0].Seconds * 48 / task.Slots[0].Duration;
            Assert.InRange(quarter, 0.4, 0.8);
            var start = 0d;
            foreach (var (tone, slot) in score.Zip(task.Slots))
            {
                Assert.Equal(start, tone.Start, 5);
                Assert.Equal(slot.Duration / 48d * quarter, tone.Seconds, 5);
                start += tone.Seconds;
            }
        }

        // Zaczęty zapis: brzmi to, co jest, bez ciszy na początku
        var written = task.Slots.Select((slot, index) => index is 2 or 6 ? slot.Notes : Array.Empty<MusicNote>());
        var own = task.CreateScore(written);
        Assert.Equal((2, 0d, task.Slots[6].Duration / 48d), (own.Count, own[0].Start, Math.Round(own[1].Seconds / own[0].Seconds * task.Slots[2].Duration / 48, 5)));
    });

    [Fact]
    public void Staff_shows_the_metre_and_the_values()
    {
        var row = (SheetSlotsRow)Ask.Tasks(_exercise, 6, 1)[0].CreateSolution()[0];
        var (staff, plain) = (new SlotStaff(row), new SlotStaff(row with { Metre = null }));
        Assert.InRange(staff.Width - plain.Width, 1.5, 3);
        Assert.InRange(new SlotStaff(row with { HasCaptions = true }).Height - staff.Height, 1.5, 4);

        // Główka ćwierćnuty jest węższa od całej nuty
        var notes = new[] { (new SheetNote(new MusicNote(25)), "brak") };
        var (whole, quarter) = (new NoteStack(notes, bass: false), new NoteStack(notes, bass: false, RhythmicValue.Quarter));
        Assert.True(quarter.Right - quarter.Left < whole.Right - whole.Left - 0.2, $"{quarter.Right - quarter.Left} {whole.Right - whole.Left}");
    }

    // ---- Tonacja z opcji i własny zakres ----

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void Chosen_key_is_the_key_of_the_melody(int classNumber)
    {
        foreach (var tonality in _exercise.GetTonalities(Ask.Class(classNumber)))
        {
            Assert.All(Ask.Tasks(_exercise, classNumber, 6, topics: new[] { "do tonacji", "oktawa" }, tonality: tonality), task => Assert.Equal(tonality, task.Pattern!.Tonality));
        }
    }

    [Fact]
    public void Impossible_transposition_has_no_task()
    {
        // As-dur o sekundę małą wyżej byłoby w heses-dur, a niżej jest G-dur
        var level = Ask.Own(6, own => own.Tonalities = new List<string> { "As-dur" });
        Assert.All(Create("2>", 20), task => Assert.Equal(("As-dur", "G-dur"), (task.Pattern!.Tonality.Name, task.Tonality.Name)));

        // Z jedną tonacją nie ma dokąd transponować
        Assert.Throws<NoMaterialException>(() => Create("key", 1));

        // Es-dur i E-dur różnią się tylko znakami, a nie miejscem nut
        level = Ask.Own(6, own => own.Tonalities = new List<string> { "Es-dur", "E-dur" });
        Assert.All(Create("key", 20), task => Assert.Equal((0, 1), (Assert.Single(GetSteps(task)), Math.Abs(Assert.Single(GetSemitones(task))))));

        List<BuildTask> Create(string topic, int count) => Enumerable.Range(0, count)
            .Select(_ => _exercise.Create(new EarRequest(level, new[] { topic }, nameof(BuildSigns.AtClef), Tonality: null, Bass: false))).ToList();
    }

    [Fact]
    public void Metre_outside_the_exercise_is_replaced()
    {
        var level = Ask.Own(6, own => own.Metres = new List<string> { "6/8" });
        var task = _exercise.Create(new EarRequest(level, new[] { "8" }, nameof(BuildSigns.Given), Tonality: null, Bass: false));
        Assert.Contains(task.Metre!.ToString(), new[] { "2/4", "3/4", "4/4" });
    }

    [Fact]
    public void Key_for_the_teacher_has_the_notes()
    {
        var example = (BuildExample)Sheets.Create(5, (DictationKind.Transposition, 1)).CreateSession(3).Get(0, 0);
        var text = WorksheetPage.GetSolution(example);
        Assert.Contains($" Melodia: {Print(example.Assignment.Pattern!.Notes)}.", text);
        Assert.EndsWith($" Zapis: {Print(GetWritten(example.Assignment))}.", text);
        Assert.StartsWith(example.Assignment.Text, text);

        static string Print(IEnumerable<MusicNote> notes) => string.Join(", ", notes.Select(Reader.ToMarkedName));
    }
}
