using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Theory;

/// <summary>Czy polecenie i rozwiązanie zgadzają się z teorią muzyki. Wzorce są spisane ręcznie, a nie policzone przez program.</summary>
[DisplayName("7. Zbuduj na pięciolinii: poprawność muzyczna")]
public sealed class BuildExerciseTests
{
    // ---- Zapisz nuty ----

    [Theory]
    [InlineData(1, false)]
    [InlineData(1, true)]
    [InlineData(4, false)]
    [InlineData(4, true)]
    [InlineData(6, false)]
    [InlineData(6, true)]
    public void Written_notes_have_the_names_from_the_command(int classNumber, bool bass)
    {
        var level = Ask.Class(classNumber);
        var (from, to) = bass ? level.BassNotes : level.TrebleNotes;
        var exercise = new WriteNotesExercise(new Random(3));
        var all = Ask.GetTopics(exercise, classNumber).Select(topic => topic.Title).ToList();
        var signs = new HashSet<string>();
        foreach (var task in Ask.Tasks(exercise, classNumber, 60, topics: all, bass: bass))
        {
            Assert.Equal(4, task.Slots.Count);
            var notes = task.Slots.Select(slot => Assert.Single(slot.Notes)).ToList();
            Assert.Equal($"Zapisz nuty: {string.Join(", ", task.Slots.Select(slot => slot.Caption))}.", task.Text);
            Assert.Equal(notes.Select(Writer.GetName), task.Slots.Select(slot => Reader.ToPlainName(slot.Caption)));
            Assert.All(notes, note => Assert.InRange(note.Number, from, to));
            Assert.Equal(4, notes.Select(note => note.Number).Distinct().Count());
            Assert.Equal(BuildOctaves.Exact, task.Octaves);
            Assert.False(task.HasLetterKeys);
            signs.UnionWith(notes.Select(note => note.ChromaticSign));

            // Tak zapisanych nut nie ma w podręcznikach dla młodszych klas
            Assert.True(classNumber >= 5 || notes.All(note => note.LetterName is not ("eis" or "his" or "ces" or "fes")));
        }

        Assert.Equal(classNumber >= 5 ? 5 : 3, signs.Count);
    }

    [Theory]
    [InlineData("literowe (e¹)", "fis¹", "f¹", "Miejsce jest dobre, ale fis¹ to f z krzyżykiem.")]
    [InlineData("pełne (e razkreślne)", "fis razkreślne", "f razkreślne", "Miejsce jest dobre, ale fis razkreślne to f z krzyżykiem.")]
    [InlineData("solmizacyjne (mi)", "fa♯", "fa", "Miejsce jest dobre, ale fa♯ to f z krzyżykiem.")]
    public void Names_depend_on_the_setting(string setting, string name, string withoutSign, string explanation)
    {
        var task = Ask.Tasks(new WriteNotesExercise(new Random(5)), 6, 400, setting).First(item => item.Slots.Any(slot => slot.Caption == name));
        var index = task.Slots.ToList().FindIndex(slot => slot.Caption == name);
        var right = task.Slots[index].Notes[0];
        Assert.Equal(("f", "sharp"), (right.BaseLetterName, right.ChromaticSign));
        var check = Writer.Write(task, (slot, notes) => slot == index ? new[] { new MusicNote(right.Number) } : notes).Check();
        Assert.False(check.IsRight);
        Assert.Equal(explanation, task.Explain(check));
        var results = task.CreateResults(check);
        Assert.Equal(4, results.Count);
        Assert.Equal((0, name, withoutSign), (results[index].Right, results[index].Asked, results[index].Given));
    }

    // Nazwa solmizacyjna nie mówi, w której oktawie ma stać nuta
    [Fact]
    public void Solmization_names_allow_any_octave()
    {
        foreach (var task in Ask.Tasks(new WriteNotesExercise(new Random(5)), 6, 40, "solmizacyjne (mi)"))
        {
            foreach (var shift in new[] { -7, 7 })
            {
                var check = Writer.Write(task, (_, notes) => notes.Select(note =>
                    note.Number + shift is var number && number >= 18 && number <= 39 ? new MusicNote(number, note.ChromaticSign) : note).ToList()).Check();
                Assert.True(check.IsRight, task.Text);
            }
        }

        var letters = Ask.Tasks(new WriteNotesExercise(new Random(5)), 6, 40).First(item => item.Slots[0].Notes[0].Number + 7 <= 39);
        var wrong = Writer.Write(letters, (slot, notes) => slot == 0 ? new[] { new MusicNote(notes[0].Number + 7, notes[0].ChromaticSign) } : notes).Check();
        Assert.False(wrong.IsRight);
        Assert.Contains("dobra litera, ale inna oktawa", letters.Explain(wrong));
    }

    [Theory]
    [InlineData(25, false, "na pierwszej linii")]
    [InlineData(26, false, "w pierwszym polu")]
    [InlineData(32, false, "w czwartym polu")]
    [InlineData(33, false, "na piątej linii")]
    [InlineData(24, false, "pod pierwszą linią")]
    [InlineData(34, false, "nad piątą linią")]
    [InlineData(23, false, "na pierwszej linii dodanej dolnej")]
    [InlineData(22, false, "pod pierwszą linią dodaną dolną")]
    [InlineData(21, false, "na drugiej linii dodanej dolnej")]
    [InlineData(20, false, "pod drugą linią dodaną dolną")]
    [InlineData(35, false, "na pierwszej linii dodanej górnej")]
    [InlineData(36, false, "nad pierwszą linią dodaną górną")]
    [InlineData(37, false, "na drugiej linii dodanej górnej")]
    [InlineData(38, false, "nad drugą linią dodaną górną")]
    [InlineData(13, true, "na pierwszej linii")]
    [InlineData(19, true, "na czwartej linii")]
    [InlineData(23, true, "na pierwszej linii dodanej górnej")]
    [InlineData(9, true, "na drugiej linii dodanej dolnej")]
    public void Place_of_a_note_is_described_like_in_a_textbook(int number, bool bass, string expected) =>
        Assert.Equal(expected, TheoryText.DescribePlace(number, bass));

    // ---- Zapisz gamę ----

    private static readonly Dictionary<string, string> NaturalScales = new()
    {
        ["C-dur"] = "c d e f g a h", ["G-dur"] = "g a h c d e fis", ["D-dur"] = "d e fis g a h cis", ["A-dur"] = "a h cis d e fis gis",
        ["E-dur"] = "e fis gis a h cis dis", ["F-dur"] = "f g a b c d e", ["B-dur"] = "b c d es f g a", ["Es-dur"] = "es f g as b c d",
        ["As-dur"] = "as b c des es f g",
        ["a-moll"] = "a h c d e f g", ["e-moll"] = "e fis g a h c d", ["h-moll"] = "h cis d e fis g a", ["fis-moll"] = "fis gis a h cis d e",
        ["cis-moll"] = "cis dis e fis gis a h", ["d-moll"] = "d e f g a b c", ["g-moll"] = "g a b c d es f", ["c-moll"] = "c d es f g as b",
        ["f-moll"] = "f g as b c des es"
    };

    // Podwyższony VI i VII stopień
    private static readonly Dictionary<string, (string Sixth, string Seventh)> Raised = new()
    {
        ["a-moll"] = ("fis", "gis"), ["e-moll"] = ("cis", "dis"), ["h-moll"] = ("gis", "ais"), ["fis-moll"] = ("dis", "eis"),
        ["cis-moll"] = ("ais", "his"), ["d-moll"] = ("h", "cis"), ["g-moll"] = ("e", "fis"), ["c-moll"] = ("a", "h"), ["f-moll"] = ("d", "e")
    };

    private static string[] GetScale(string key) => NaturalScales[key].Split(' ');

    /// <summary>Gama durowa albo molowa harmoniczna, w której mieszczą się wszystkie akordy ćwiczenia.</summary>
    private static string[] GetHarmonicScale(string key)
    {
        var scale = GetScale(key);
        if (Raised.TryGetValue(key, out var raised))
        {
            scale[6] = raised.Seventh;
        }

        return scale;
    }

    public static TheoryData<string> Keys => new(NaturalScales.Keys);

    [Theory]
    [MemberData(nameof(Keys))]
    public void Scales_are_spelled_like_in_a_textbook(string key)
    {
        var tonality = Textbook.GetKey(key);
        var exercise = new WriteScaleExercise(new Random(9));
        var names = tonality.IsMajor ? new[] { "dur" } : new[] { "naturalna", "harmoniczna", "dorycka", "melodyczna" };
        foreach (var (name, bass) in names.SelectMany(name => new[] { (name, false), (name, true) }))
        {
            var task = Assert.Single(Ask.Tasks(exercise, 6, 1, topics: new[] { name }, tonality: tonality, bass: bass));
            var (scale, raised) = (GetScale(key), Raised.GetValueOrDefault(key));
            var up = scale.Select((note, degree) => (name, degree) switch
            {
                ("harmoniczna", 6) or ("dorycka", 6) or ("melodyczna", 6) => raised.Seventh,
                ("dorycka", 5) or ("melodyczna", 5) => raised.Sixth,
                _ => note
            }).Append(scale[0]).ToList();
            var expected = name == "melodyczna" ? up.Concat(scale.Reverse()).ToList() : up;
            Assert.Equal(string.Join(" ", expected), Writer.GetLetters(task.Slots.Select(slot => slot.Notes[0])));

            var command = name switch
            {
                "dur" => $"Zapisz gamę {key}.",
                "melodyczna" => $"Zapisz gamę {key} melodyczną w górę i w dół.",
                _ => $"Zapisz gamę {key} {name[..^1]}ą."
            };
            Assert.Equal(command, task.Text);

            // Kolejne nuty stoją na kolejnych liniach i polach, a pierwsza jest podana
            var numbers = task.Slots.Select(slot => slot.Notes[0].Number).ToList();
            Assert.All(numbers.Zip(numbers.Skip(1)).Take(7), pair => Assert.Equal(1, pair.Second - pair.First));
            Assert.All(numbers.Zip(numbers.Skip(1)).Skip(7), pair => Assert.Equal(-1, pair.Second - pair.First));
            Assert.Equal(numbers.Count - 1, new BuildAnswer(task).MissingCount);
            Assert.Single(task.Slots[0].Given);
            Assert.All(task.Slots.Skip(1), slot => Assert.Empty(slot.Given));
        }
    }

    [Fact]
    public void Scale_starts_with_material_of_the_class()
    {
        AssertKeys(1, "C-dur");
        AssertKeys(2, "C-dur G-dur F-dur");
        AssertKeys(3, "C-dur G-dur D-dur F-dur B-dur a-moll e-moll d-moll");

        // Wybór tonacji nic by nie dawał, gdy jest tylko jedna
        Assert.Empty(new WriteScaleExercise().GetTonalities(Ask.Class(1)));
        Assert.Equal(3, new WriteScaleExercise().GetTonalities(Ask.Class(2)).Count);

        static void AssertKeys(int classNumber, string expected)
        {
            var tasks = Ask.Tasks(new WriteScaleExercise(new Random(1)), classNumber, 120);
            Assert.Equal(expected.Split(' ').Order(), tasks.Select(task => task.Tonality.Name).Distinct().Order());
        }
    }

    // Bez krzyżyków i bemoli nie ma czego dopisywać
    [Fact]
    public void Place_for_signs_can_be_chosen_when_there_are_signs()
    {
        Assert.Null(new WriteScaleExercise().GetSetting(Ask.Class(1)));
        Assert.Equal("piszę przy kluczu", new WriteScaleExercise().GetSetting(Ask.Class(2))!.Default.Name);
        Assert.Equal("są przy kluczu", new KeyChordsExercise().GetSetting(Ask.Class(2))!.Default.Name);
        Assert.Equal("są przy kluczu", new ResolvedIntervalsExercise().GetSetting(Ask.Class(5))!.Default.Name);

        var tonality = Textbook.GetKey("D-dur");
        foreach (var (setting, key, signs) in new[] { ("są przy kluczu", "D-dur", BuildSigns.Given), ("piszę przy kluczu", "D-dur", BuildSigns.AtClef), ("piszę przy nutach", "C-dur", BuildSigns.AtNotes) })
        {
            var task = Assert.Single(Ask.Tasks(new WriteScaleExercise(new Random(1)), 6, 1, setting, tonality: tonality));
            Assert.Equal((signs, key), (task.Signs, task.SolutionKey.Name));
            Assert.Equal(signs == BuildSigns.Given ? "D-dur" : "C-dur", new BuildAnswer(task).Key.Name);
        }
    }

    [Theory]
    [InlineData("dur", "G-dur", "Popraw znaki przy kluczu. Ostatni krzyżyk to VII stopień gamy durowej.")]
    [InlineData("dur", "F-dur", "Popraw znaki przy kluczu. Tonacja F-dur ma jeden bemol.")]
    [InlineData("dur", "B-dur", "Popraw znaki przy kluczu. Przedostatni bemol to tonika gamy durowej.")]
    [InlineData("naturalna", "e-moll", "Popraw znaki przy kluczu. Tonacja e-moll ma takie same jak G-dur.")]
    [InlineData("naturalna", "d-moll", "Popraw znaki przy kluczu. Tonacja d-moll ma takie same jak F-dur.")]
    public void Wrong_key_signature_is_explained_first(string kind, string key, string expected)
    {
        var task = Assert.Single(Ask.Tasks(new WriteScaleExercise(new Random(1)), 6, 1, topics: new[] { kind }, tonality: Textbook.GetKey(key)));
        var answer = new BuildAnswer(task);
        for (var slot = 1; slot < task.Slots.Count; slot++)
        {
            Assert.Null(answer.Place(slot, task.Slots[slot].Notes[0].Number));
        }

        var check = answer.Check();
        Assert.False(check.IsKeyRight);
        Assert.False(check.IsRight);
        Assert.Equal(expected, task.Explain(check));

        // Po poprawieniu znaków przy kluczu nuty słuchają się nowej tonacji
        Writer.SetKey(answer, task.Tonality);
        Assert.True(answer.Check().IsRight);
    }

    [Theory]
    [InlineData("dur", "C-dur", 3, 1, "Gama idzie po kolei: raz linia, raz pole, bez przeskakiwania.")]
    [InlineData("dur", "C-dur", 3, 0, "Miejsca są dobre, a znaki nie. W gamie durowej półtony są między 3. i 4. oraz 7. i 8. dźwiękiem.")]
    [InlineData("naturalna", "a-moll", 3, 0, "Miejsca są dobre, a znaki nie. W odmianie naturalnej półtony są między 2. i 3. oraz 5. i 6. dźwiękiem.")]
    [InlineData("harmoniczna", "a-moll", 3, 0, "Miejsca są dobre, a znaki nie. W odmianie harmonicznej podwyższa się tylko VII stopień.")]
    [InlineData("dorycka", "a-moll", 3, 0, "Miejsca są dobre, a znaki nie. W odmianie doryckiej podwyższa się VI i VII stopień.")]
    [InlineData("melodyczna", "a-moll", 3, 0,
        "Miejsca są dobre, a znaki nie. W górę podwyższa się VI i VII stopień, a w dół gama wraca do naturalnej.")]
    public void Mistake_in_a_scale_is_explained(string kind, string key, int slot, int steps, string expected)
    {
        var task = Assert.Single(Ask.Tasks(new WriteScaleExercise(new Random(1)), 6, 1, topics: new[] { kind }, tonality: Textbook.GetKey(key)));
        var check = Writer.Write(task, (index, notes) => index != slot ? notes
            : new[] { new MusicNote(notes[0].Number + steps, steps == 0 ? "sharp" : "none") }).Check();
        Assert.False(check.IsRight);
        Assert.Equal(expected, task.Explain(check));
        Assert.Equal(0, Assert.Single(task.CreateResults(check)).Right);
    }

    // ---- Zbuduj interwał ----

    // Liczba stopni i półtonów każdego interwału
    private static readonly Dictionary<string, (int Degrees, int Semitones, string Name)> IntervalSizes = new()
    {
        ["1"] = (1, 0, "prymę czystą"), ["1<"] = (1, 1, "prymę zwiększoną"), ["2>"] = (2, 1, "sekundę małą"), ["2"] = (2, 2, "sekundę wielką"),
        ["2<"] = (2, 3, "sekundę zwiększoną"), ["3>"] = (3, 3, "tercję małą"), ["3"] = (3, 4, "tercję wielką"), ["4>"] = (4, 4, "kwartę zmniejszoną"),
        ["4"] = (4, 5, "kwartę czystą"), ["4<"] = (4, 6, "kwartę zwiększoną"), ["5>"] = (5, 6, "kwintę zmniejszoną"), ["5"] = (5, 7, "kwintę czystą"),
        ["5<"] = (5, 8, "kwintę zwiększoną"), ["6>"] = (6, 8, "sekstę małą"), ["6"] = (6, 9, "sekstę wielką"), ["7>"] = (7, 9, "septymę zmniejszoną"),
        ["7"] = (7, 10, "septymę małą"), ["7<"] = (7, 11, "septymę wielką"), ["8"] = (8, 12, "oktawę czystą")
    };

    [Theory]
    [InlineData(2, "w górę")]
    [InlineData(4, "raz w górę, raz w dół")]
    [InlineData(6, "w dół")]
    public void Intervals_have_the_right_size(int classNumber, string setting)
    {
        var exercise = new BuildIntervalExercise(new Random(11));
        var topics = Ask.GetTopics(exercise, classNumber).Select(topic => topic.Title).ToList();
        var seen = new HashSet<(string, int)>();
        foreach (var bass in new[] { false, true })
        {
            foreach (var task in Ask.Tasks(exercise, classNumber, 300, setting, topics, bass: bass))
            {
                var symbol = task.Text[(task.Text.IndexOf('(') + 1)..task.Text.IndexOf(')')];
                var (degrees, semitones, name) = IntervalSizes[symbol];
                var (first, second) = (task.Slots[0].Notes[0], task.Slots[1].Notes[0]);
                var direction = task.Text.EndsWith("w dół.", StringComparison.Ordinal) ? -1 : 1;
                Assert.Equal((degrees - 1, semitones), (direction * (second.Number - first.Number), direction * (second.MidiKey - first.MidiKey)));
                Assert.Equal(
                    $"Zbuduj od {Reader.ToMarkedName(first)} {name} ({symbol}){(symbol == "1" ? "." : direction > 0 ? " w górę." : " w dół.")}", task.Text);
                Assert.True(first.IsSame(Assert.Single(task.Slots[0].Given)));
                Assert.Empty(task.Slots[1].Given);
                Assert.True(setting == "raz w górę, raz w dół" || symbol == "1" || direction == (setting == "w górę" ? 1 : -1));
                seen.Add((symbol, direction));
            }
        }

        Assert.Equal(topics.Order(), seen.Select(item => item.Item1).Distinct().Order());
        Assert.True(setting != "raz w górę, raz w dół" || seen.Count == 2 * topics.Count - 1, string.Join(", ", seen));
    }

    // Klasa 4: „interwały od podanych dźwięków w górę i w dół”; wcześniej program przewiduje tylko w górę
    [Theory]
    [InlineData(2, "w górę")]
    [InlineData(3, "w górę")]
    [InlineData(4, "raz w górę, raz w dół")]
    [InlineData(6, "raz w górę, raz w dół")]
    public void Direction_follows_the_programme(int classNumber, string expected) =>
        Assert.Equal(expected, new BuildIntervalExercise().GetSetting(Ask.Class(classNumber))!.Default.Name);

    [Theory]
    [InlineData("6>", 1, 0, "sharp", "Miejsce jest dobre, ale to jest seksta wielka. Seksta mała ma 8 półtonów.")]
    [InlineData("6>", 1, -1, "none", "To jest kwinta czysta. Seksta obejmuje 6 stopni: e, f, g, a, h, c.")]
    [InlineData("6>", 1, -1, "sharp", "Brzmi tak samo, ale to jest kwinta zwiększona. Policz stopnie w górę: e, f, g, a, h, c.")]
    [InlineData("3", 1, 0, "none", "Miejsce jest dobre, ale to jest tercja mała. Tercja wielka ma 4 półtony.")]
    [InlineData("2>", 1, 1, "none", "To jest tercja mała. Sekunda obejmuje 2 stopnie: e, f.")]
    public void Mistake_in_an_interval_is_explained(string symbol, int direction, int steps, string sign, string expected)
    {
        var task = CreateInterval(symbol, "e¹", direction);
        var right = task.Slots[1].Notes[0];
        var check = Writer.Write(task, (_, _) => new[] { new MusicNote(right.Number + steps, sign) }).Check();
        Assert.False(check.IsRight);
        Assert.Equal(expected, task.Explain(check));
    }

    [Fact]
    public void Interval_built_in_the_wrong_direction_is_explained()
    {
        var up = CreateInterval("3", "g¹", 1);
        Assert.Equal(
            "Nuta stoi niżej od podanej, a miało być w górę. Policz stopnie w górę: g, a, h.",
            up.Explain(Writer.Write(up, (_, _) => new[] { new MusicNote(25) }).Check()));
        var down = CreateInterval("3", "h¹", -1);
        Assert.Equal(
            "Nuta stoi wyżej od podanej, a miało być w dół. Policz stopnie w dół: h, a, g.",
            down.Explain(Writer.Write(down, (_, _) => new[] { new MusicNote(31, "sharp") }).Check()));
    }

    // Do „Co już umiem”: które interwały uczeń myli
    [Fact]
    public void Confused_intervals_are_recorded()
    {
        var task = CreateInterval("6>", "e¹", 1);
        var result = Assert.Single(task.CreateResults(Writer.Write(task, (_, _) => new[] { new MusicNote(30, "sharp") }).Check()));
        Assert.Equal(("seksta mała", "seksta wielka", 0, 1), (result.Asked, result.Given, result.Right, result.Total));

        // Kwarta podwójnie zwiększona nie ma nazwy na liście
        task = CreateInterval("4", "f¹", 1);
        result = Assert.Single(task.CreateResults(Writer.Write(task, (_, _) => new[] { new MusicNote(29, "sharp") }).Check()));
        Assert.Equal(("kwarta czysta", null, 0, 1), (result.Asked, result.Given, result.Right, result.Total));
    }

    private static BuildTask CreateInterval(string symbol, string from, int direction) => Ask
        .Tasks(new BuildIntervalExercise(new Random(2)), 6, 900, direction > 0 ? "w górę" : "w dół", new[] { symbol })
        .First(task => Reader.ToMarkedName(task.Slots[0].Notes[0]) == from);

    // ---- Zbuduj trójdźwięk ----

    // Odległości od najniższej nuty: w stopniach i w półtonach
    private static readonly Dictionary<string, (int[] Steps, int[] Semitones, string Name)> ChordShapes = new()
    {
        ["dur"] = (new[] { 0, 2, 4 }, new[] { 0, 4, 7 }, "trójdźwięk durowy"),
        ["moll"] = (new[] { 0, 2, 4 }, new[] { 0, 3, 7 }, "trójdźwięk molowy"),
        ["zm"] = (new[] { 0, 2, 4 }, new[] { 0, 3, 6 }, "trójdźwięk zmniejszony"),
        ["zw"] = (new[] { 0, 2, 4 }, new[] { 0, 4, 8 }, "trójdźwięk zwiększony"),
        ["dur 6"] = (new[] { 0, 2, 5 }, new[] { 0, 3, 8 }, "trójdźwięk durowy w I przewrocie (6)"),
        ["moll 6"] = (new[] { 0, 2, 5 }, new[] { 0, 4, 9 }, "trójdźwięk molowy w I przewrocie (6)"),
        ["dur 6/4"] = (new[] { 0, 3, 5 }, new[] { 0, 5, 9 }, "trójdźwięk durowy w II przewrocie (6/4)"),
        ["moll 6/4"] = (new[] { 0, 3, 5 }, new[] { 0, 5, 8 }, "trójdźwięk molowy w II przewrocie (6/4)"),
        ["D7"] = (new[] { 0, 2, 4, 6 }, new[] { 0, 4, 7, 10 }, "dominantę septymową (D7)"),
        ["D6/5"] = (new[] { 0, 2, 4, 5 }, new[] { 0, 3, 6, 8 }, "D7 w I przewrocie (D6/5)"),
        ["D4/3"] = (new[] { 0, 2, 3, 5 }, new[] { 0, 3, 5, 9 }, "D7 w II przewrocie (D4/3)"),
        ["D2"] = (new[] { 0, 1, 3, 5 }, new[] { 0, 2, 6, 9 }, "D7 w III przewrocie (D2)")
    };

    [Theory]
    [InlineData(3, "w górę")]
    [InlineData(4, "raz w górę, raz w dół")]
    [InlineData(6, "w dół")]
    [InlineData(6, "w górę")]
    public void Chords_have_the_right_structure(int classNumber, string setting)
    {
        var exercise = new BuildChordExercise(new Random(13));
        var topics = Ask.GetTopics(exercise, classNumber).Select(topic => topic.Title).ToList();
        var seen = new HashSet<string>();
        foreach (var (task, bass) in new[] { false, true }.SelectMany(bass => Ask.Tasks(exercise, classNumber, 200, setting, topics, bass: bass).Select(task => (task, bass))))
        {
            var notes = Assert.Single(task.Slots).Notes;
            var (title, shape) = ChordShapes.Single(item => task.Text.EndsWith($" {item.Value.Name}.", StringComparison.Ordinal));
            Assert.Equal(shape.Steps, notes.Select(note => note.Number - notes[0].Number));
            Assert.Equal(shape.Semitones, notes.Select(note => note.MidiKey - notes[0].MidiKey));
            var isUp = task.Text.Contains(" w górę ");
            var given = Assert.Single(task.Slots[0].Given);
            Assert.True(given.IsSame(isUp ? notes[0] : notes[^1]));
            Assert.Equal($"Zbuduj od {Reader.ToMarkedName(given)} {(isUp ? "w górę" : "w dół")} {shape.Name}.", task.Text);
            seen.Add(title);
        }

        Assert.Equal(topics.Count, seen.Count);
    }

    [Fact]
    public void Chords_follow_the_programme()
    {
        Assert.Equal("dur moll zm zw", GetTitles(3));
        Assert.Equal(4, Ask.Tasks(new BuildChordExercise(new Random(1)), 3, 60).Select(task => task.Text.Split(' ')[^1]).Distinct().Count());
        Assert.DoesNotContain("D6/5", GetTitles(5));
        Assert.EndsWith("D6/5 D4/3 D2", GetTitles(6));
        Assert.All(new BuildChordExercise().GetTopics(Ask.Class(6), null).TakeLast(3), topic => Assert.False(topic.IsSelected));

        static string GetTitles(int classNumber) => string.Join(" ", Ask.GetTopics(new BuildChordExercise(), classNumber).Select(topic => topic.Title));
    }

    [Fact]
    public void Mistake_in_a_chord_is_explained()
    {
        // Zamiast molowego e–g–h wychodzi durowy e–gis–h
        var minor = CreateChord("moll", "e¹");
        var check = Writer.Write(minor, (_, notes) => notes.Select(note => note.LetterName == "g" ? new MusicNote(note.Number, "sharp") : note).ToList()).Check();
        Assert.Equal("To jest trójdźwięk durowy. Od dołu ma być: tercja mała i tercja wielka.", minor.Explain(check));
        var result = Assert.Single(minor.CreateResults(check));
        Assert.Equal((0, 1), (result.Right, result.Total));
        Assert.NotNull(result.Given);
        Assert.NotEqual(result.Asked, result.Given);

        // Kwarta zamiast tercji nie daje znanego akordu
        check = Writer.Write(minor, (_, notes) => new[] { new MusicNote(notes[0].Number + 1), notes[1] }).Check();
        Assert.Equal("Od dołu ma być: tercja mała i tercja wielka.", minor.Explain(check));
        Assert.Null(Assert.Single(minor.CreateResults(check)).Given);

        // As zamiast gis
        var major = CreateChord("dur", "e¹");
        check = Writer.Write(major, (_, notes) => new[] { new MusicNote(notes[0].Number + 1, "flat"), notes[1] }).Check();
        Assert.Equal("Brzmi tak samo, ale zapis jest inny. Od dołu ma być: tercja wielka i tercja mała.", major.Explain(check));
    }

    private static BuildTask CreateChord(string title, string from) => Ask.Tasks(new BuildChordExercise(new Random(2)), 6, 900, "w górę", new[] { title })
        .First(task => Reader.ToMarkedName(task.Slots[0].Notes[0]) == from);

    // ---- Akordy w tonacji ----

    [Theory]
    [MemberData(nameof(Keys))]
    public void Triad_is_built_on_the_main_degrees(string key)
    {
        var scale = GetHarmonicScale(key);
        var tonality = Textbook.GetKey(key);
        foreach (var bass in new[] { false, true })
        {
            var task = Assert.Single(Ask.Tasks(new KeyChordsExercise(new Random(4)), 6, 1, topics: new[] { "triada" }, tonality: tonality, bass: bass));
            Assert.Equal(tonality.IsMajor ? $"Zapisz triadę w {key}: T, S i D." : $"Zapisz triadę w {key}: °T, °S i D.", task.Text);
            Assert.Equal(tonality.IsMajor ? new[] { "T", "S", "D" } : new[] { "°T", "°S", "D" }, task.Slots.Select(slot => slot.Caption));
            Assert.Equal(new[] { 0, 3, 4 }.Select(root => GetTriad(scale, root)), task.Slots.Select(slot => Writer.GetLetters(slot.Notes)));
            Assert.All(task.Slots, AssertRootPosition);
        }
    }

    private static string GetTriad(string[] scale, int root) => string.Join(" ", new[] { root, root + 2, root + 4 }.Select(degree => scale[degree % 7]));

    private static void AssertRootPosition(BuildSlot slot) =>
        Assert.Equal(new[] { 0, 2, 4 }, slot.Notes.Select(note => note.Number - slot.Notes[0].Number));

    [Fact]
    public void Triads_on_degrees_belong_to_the_key()
    {
        var numerals = new[] { "I", "II", "III", "IV", "V", "VI", "VII" };
        var seen = new HashSet<string>();
        foreach (var task in Ask.Tasks(new KeyChordsExercise(new Random(4)), 6, 80, topics: new[] { "stopnie" }))
        {
            var scale = GetHarmonicScale(task.Tonality.Name);
            Assert.Equal(3, task.Slots.Count);
            Assert.Equal(3, task.Slots.Select(slot => slot.Caption).Distinct().Count());
            foreach (var slot in task.Slots)
            {
                Assert.Equal(GetTriad(scale, Array.IndexOf(numerals, slot.Caption)), Writer.GetLetters(slot.Notes));
                AssertRootPosition(slot);
                seen.Add(slot.Caption);
            }

            var captions = task.Slots.Select(slot => slot.Caption).ToList();
            Assert.Equal(
                $"Zapisz w {task.Tonality}{(task.Tonality.IsMajor ? "" : " harmonicznej")} trójdźwięki na {captions[0]}, {captions[1]} i {captions[2]} stopniu.", task.Text);
            Assert.Equal(captions.Select(caption => $"trójdźwięk na {caption} stopniu"), task.CreateResults(Writer.Write(task).Check()).Select(result => result.Asked));
        }

        Assert.Equal(numerals.Length, seen.Count);
    }

    // Przykłady z podręcznika: C-dur i a-moll harmoniczna
    [Theory]
    [InlineData("D7 i T", "D7", "C-dur", "g h d f", "c e")]
    [InlineData("D7 i T", "D7", "a-moll", "e gis h d", "a c")]
    [InlineData("przewroty D7", "D6/5", "C-dur", "h d f g", "c e g")]
    [InlineData("przewroty D7", "D4/3", "C-dur", "d f g h", "c e g c")]
    [InlineData("przewroty D7", "D2", "C-dur", "f g h d", "e g c")]
    [InlineData("przewroty D7", "D6/5", "a-moll", "gis h d e", "a c e")]
    [InlineData("przewroty D7", "D4/3", "a-moll", "h d e gis", "a c e a")]
    [InlineData("przewroty D7", "D2", "a-moll", "d e gis h", "c e a")]
    public void Dominant_seventh_resolves_to_the_tonic(string topic, string symbol, string key, string dominant, string tonic)
    {
        foreach (var bass in new[] { false, true })
        {
            var task = Ask.Tasks(new KeyChordsExercise(new Random(4)), 6, 60, topics: new[] { topic }, tonality: Textbook.GetKey(key), bass: bass)
                .First(item => item.Slots[0].Caption == symbol);
            Assert.Equal((dominant, tonic), (Writer.GetLetters(task.Slots[0].Notes), Writer.GetLetters(task.Slots[1].Notes)));
            Assert.Equal((symbol, Textbook.GetKey(key).IsMajor ? "T" : "°T"), (task.Slots[0].Caption, task.Slots[1].Caption));
        }
    }

    // Zasady rozwiązania w każdej tonacji: VII idzie w górę o sekundę, II i IV schodzą o sekundę, a w przewrotach V zostaje
    [Theory]
    [MemberData(nameof(Keys))]
    public void Voices_move_according_to_the_rules(string key)
    {
        var tonality = Textbook.GetKey(key);
        var scale = GetHarmonicScale(key);
        var tasks = Ask.Tasks(new KeyChordsExercise(new Random(4)), 6, 40, topics: new[] { "D7 i T", "przewroty D7" }, tonality: tonality);
        Assert.Equal(4, tasks.Select(task => task.Slots[0].Caption).Distinct().Count());
        foreach (var task in tasks)
        {
            var (dominant, tonic) = (task.Slots[0].Notes, task.Slots[1].Notes);
            Assert.Equal(new[] { 4, 6, 1, 3 }.Select(degree => scale[degree]).Order(), dominant.Select(note => note.LetterName).Order());
            foreach (var note in dominant)
            {
                var degree = Array.IndexOf(scale, note.LetterName);
                var target = note.Number + degree switch { 6 => 1, 4 => 0, _ => -1 };
                if (degree != 4 || task.Slots[0].Caption != "D7")
                {
                    Assert.Contains(tonic, other => other.Number == target);
                }
            }

            Assert.All(tonic, note => Assert.Contains(note.LetterName, new[] { scale[0], scale[2], scale[4] }));

            // Po D7 w postaci zasadniczej tonika jest bez kwinty; niską prymę można dopisać
            Assert.Equal(task.Slots[0].Caption == "D7", tonic.All(note => note.LetterName != scale[4]));
            Assert.Equal(task.Slots[0].Caption == "D7" ? 1 : 0, task.Slots[1].Optional.Count);
        }
    }

    [Fact]
    public void Low_root_of_the_tonic_may_be_written_or_omitted()
    {
        var task = Assert.Single(Ask.Tasks(new KeyChordsExercise(new Random(4)), 5, 1, topics: new[] { "D7 i T" }, tonality: Textbook.GetKey("G-dur")));
        var root = Assert.Single(task.Slots[1].Optional);
        Assert.Equal("g", root.LetterName);
        Assert.True(Writer.Write(task).Check().IsRight);
        Assert.True(Writer.Write(task, (slot, notes) => slot == 1 ? notes.Append(root).ToList() : notes).Check().IsRight);

        // Kwinta w tonice byłaby błędem w prowadzeniu głosów
        var fifth = new MusicNote(root.Number + 4);
        var check = Writer.Write(task, (slot, notes) => slot == 1 ? notes.Append(fifth).ToList() : notes).Check();
        Assert.False(check.IsRight);
        Assert.Contains("tonika nie ma kwinty", task.Explain(check));
    }

    [Fact]
    public void Mistake_in_a_triad_is_explained()
    {
        var major = Assert.Single(Ask.Tasks(new KeyChordsExercise(new Random(4)), 4, 1, topics: new[] { "triada" }, tonality: Textbook.GetKey("G-dur")));

        // Subdominanta zbudowana na V stopniu
        var check = Writer.Write(major, (slot, notes) => slot == 1 ? Shift(notes, 1) : notes).Check();
        Assert.Equal("Subdominanta to trójdźwięk na IV stopniu gamy.", major.Explain(check));

        // Tonika w przewrocie: g–h–d zamienione na h–d–g
        check = Writer.Write(major, (slot, notes) => slot == 0 ? new[] { notes[1], notes[2], new MusicNote(notes[0].Number + 7) } : notes).Check();
        Assert.Equal(
            "T ma dobre dźwięki, ale to nie jest postać zasadnicza. Tonika to trójdźwięk na I stopniu gamy. Od niego dopisz nuty co tercję w górę.",
            major.Explain(check));

        // W moll dominanta musi mieć podwyższony VII stopień
        var minor = Assert.Single(Ask.Tasks(new KeyChordsExercise(new Random(4)), 4, 1, topics: new[] { "triada" }, tonality: Textbook.GetKey("a-moll")));
        check = Writer.Write(minor, (slot, notes) => slot == 2 ? notes.Select(note => new MusicNote(note.Number)).ToList() : notes).Check();
        Assert.Equal(
            "W akordzie D miejsca są dobre, a znaki nie. Gama a-moll nie ma znaków, a w odmianie harmonicznej podwyższa się VII stopień.", minor.Explain(check));
        Assert.Equal("triada w a-moll", Assert.Single(minor.CreateResults(check)).Asked);

        static IReadOnlyList<MusicNote> Shift(IEnumerable<MusicNote> notes, int steps) => notes.Select(note => new MusicNote(note.Number + steps)).ToList();
    }

    // Każdy akord triady można zapisać w dowolnej oktawie, a rozwiązanie D7 musi stać obok niego
    [Fact]
    public void Octave_can_be_chosen()
    {
        var triad = Assert.Single(Ask.Tasks(new KeyChordsExercise(new Random(4)), 4, 1, topics: new[] { "triada" }, tonality: Textbook.GetKey("C-dur")));
        for (var moved = 0; moved < 3; moved++)
        {
            var place = moved;
            var shift = triad.Slots[moved].Notes[0].Number >= 28 ? -7 : 7;
            Assert.True(Writer.Write(triad, (slot, notes) => slot == place ? MoveOctave(notes, shift) : notes).Check().IsRight);
        }

        var seventh = Assert.Single(Ask.Tasks(new KeyChordsExercise(new Random(4)), 5, 1, topics: new[] { "D7 i T" }, tonality: Textbook.GetKey("D-dur")));
        var direction = seventh.Slots.Min(slot => slot.Notes[0].Number) - 7 >= seventh.Range.From ? -7 : 7;
        Assert.True(Writer.Write(seventh, (_, notes) => MoveOctave(notes, direction)).Check().IsRight);
        Assert.False(Writer.Write(seventh, (slot, notes) => slot == 1 ? MoveOctave(notes, direction) : notes).Check().IsRight);

        static IReadOnlyList<MusicNote> MoveOctave(IEnumerable<MusicNote> notes, int steps) =>
            notes.Select(note => new MusicNote(note.Number + steps, note.ChromaticSign)).ToList();
    }

    // ---- Rozwiąż interwał ----

    // Przykłady z podręcznika w C-dur i a-moll harmonicznej
    [Theory]
    [InlineData("4<", "C-dur", "f h", "e c", "sekstę małą")]
    [InlineData("5>", "C-dur", "h f", "c e", "tercję wielką")]
    [InlineData("4<", "a-moll", "d gis", "c a", "sekstę wielką")]
    [InlineData("5>", "a-moll", "gis d", "a c", "tercję małą")]
    [InlineData("2<", "a-moll", "f gis", "e a", "kwartę czystą")]
    [InlineData("7>", "a-moll", "gis f", "a e", "kwintę czystą")]
    [InlineData("4>", "a-moll", "gis c", "a c", "tercję małą")]
    [InlineData("5<", "a-moll", "c gis", "c a", "sekstę wielką")]
    public void Intervals_resolve_like_in_a_textbook(string symbol, string key, string interval, string resolution, string target)
    {
        foreach (var bass in new[] { false, true })
        {
            var task = Assert.Single(Ask.Tasks(
                new ResolvedIntervalsExercise(new Random(6)), 5, 1, topics: new[] { symbol }, tonality: Textbook.GetKey(key), bass: bass));
            Assert.Equal((interval, resolution), (Writer.GetLetters(task.Slots[0].Notes), Writer.GetLetters(task.Slots[1].Notes)));
            Assert.Contains($"rozwiązuje się na {target}: ", task.Explanation);
            Assert.StartsWith($"Zapisz w {key}{(key == "a-moll" ? " harmonicznej" : "")} {IntervalSizes[symbol].Name} ({symbol})", task.Text);

            // Podpis nie może zdradzać, na co się rozwiązuje
            Assert.Equal((symbol, "rozwiązanie"), (task.Slots[0].Caption, task.Slots[1].Caption));
            Assert.Equal(target, IntervalSizes[task.Slots[1].SolutionCaption!].Name);
        }
    }

    // W innych tonacjach układ jest taki sam, tylko przeniesiony
    [Theory]
    [MemberData(nameof(Keys))]
    public void Resolution_is_the_same_in_every_key(string key)
    {
        var tonality = Textbook.GetKey(key);
        var pattern = Textbook.GetKey(tonality.IsMajor ? "C-dur" : "a-moll");
        foreach (var symbol in tonality.IsMajor ? new[] { "4<", "5>" } : new[] { "4<", "5>", "2<", "7>", "4>", "5<" })
        {
            var (expected, actual) = (Create(pattern), Create(tonality));
            Assert.Equal(expected.Slots.Select(slot => Describe(pattern, slot)), actual.Slots.Select(slot => Describe(tonality, slot)));
            var scale = GetHarmonicScale(key);
            Assert.All(actual.Slots.SelectMany(slot => slot.Notes), note => Assert.Contains(note.LetterName, scale));

            BuildTask Create(Tonality other) =>
                Assert.Single(Ask.Tasks(new ResolvedIntervalsExercise(new Random(6)), 6, 1, topics: new[] { symbol }, tonality: other));
        }

        static string Describe(Tonality tonality, BuildSlot slot) =>
            $"{string.Join(" ", slot.Notes.Select(note => Textbook.AboveTonic(tonality, note.MidiKey)))} | {slot.Notes[1].Number - slot.Notes[0].Number}";
    }

    [Fact]
    public void Major_keys_have_only_tritones()
    {
        var exercise = new ResolvedIntervalsExercise(new Random(6));
        Assert.Throws<NoMaterialException>(() => Ask.Tasks(exercise, 5, 1, topics: new[] { "2<", "5<" }, tonality: Textbook.GetKey("G-dur")));
        var tasks = Ask.Tasks(exercise, 5, 30, tonality: Textbook.GetKey("G-dur"));
        Assert.Equal(new[] { "4<", "5>" }, tasks.Select(task => task.Slots[0].Caption).Distinct().Order());

        // Bez wybranej tonacji interwały gamy molowej trafiają się tylko w tonacjach molowych
        Assert.All(Ask.Tasks(exercise, 5, 60).Where(task => task.Slots[0].Caption is not ("4<" or "5>")), task => Assert.False(task.Tonality.IsMajor));
    }

    [Fact]
    public void Mistake_in_a_resolution_is_explained()
    {
        var task = Assert.Single(Ask.Tasks(new ResolvedIntervalsExercise(new Random(6)), 5, 1, topics: new[] { "2<" }, tonality: Textbook.GetKey("a-moll")));

        // Bez podwyższonego VII stopnia
        var check = Writer.Write(task, (slot, notes) => slot == 0 ? notes.Select(note => new MusicNote(note.Number)).ToList() : notes).Check();
        Assert.Equal("Miejsca są dobre, a znaki nie. Gama a-moll nie ma znaków, a w odmianie harmonicznej podwyższa się VII stopień.", task.Explain(check));

        // Sekunda na innych stopniach
        check = Writer.Write(task, (slot, notes) => slot == 0 ? notes.Select(note => new MusicNote(note.Number - 1)).ToList() : notes).Check();
        Assert.Equal("Ten interwał leży między VI a VII stopniem gamy.", task.Explain(check));

        // Rozwiązanie bez zejścia VI stopnia
        check = Writer.Write(task, (slot, notes) => slot == 1 ? new[] { new MusicNote(notes[0].Number + 1), notes[1] } : notes).Check();
        Assert.Equal("Interwał jest dobry, a rozwiązanie nie. VII stopień idzie w górę na I, a VI schodzi w dół na V.", task.Explain(check));
        var result = Assert.Single(task.CreateResults(check));
        Assert.Equal(("sekunda zwiększona z rozwiązaniem", 0), (result.Asked, result.Right));

        var third = Assert.Single(Ask.Tasks(new ResolvedIntervalsExercise(new Random(6)), 5, 1, topics: new[] { "4>" }, tonality: Textbook.GetKey("a-moll")));
        check = Writer.Write(third, (slot, notes) => slot == 1 ? new[] { notes[0], new MusicNote(notes[1].Number + 1) } : notes).Check();
        Assert.Equal("Interwał jest dobry, a rozwiązanie nie. VII stopień idzie w górę na I, a III zostaje na miejscu.", third.Explain(check));
    }
}
