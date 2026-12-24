using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Theory;

/// <summary>Czy to, co widać w nutach, zgadza się z odpowiedzią i wyjaśnieniem. Wzorce są spisane ręcznie, a nie policzone przez program.</summary>
[DisplayName("8. Trójdźwięki, gamy i tonacje z zapisu: poprawność muzyczna")]
public sealed class ReadingExerciseTests
{
    // ---- Trójdźwięki ----

    /// <summary>Odległości kolejnych nut od najniższej w stopniach i półtonach, nazwa i interwały między sąsiednimi nutami.</summary>
    private static readonly (string Title, int[] Steps, int[] Semitones, string Name, string Intervals)[] ChordShapes =
    {
        ("dur", new[] { 2, 4 }, new[] { 4, 7 }, "trójdźwięk durowy", "tercja wielka i tercja mała"),
        ("moll", new[] { 2, 4 }, new[] { 3, 7 }, "trójdźwięk molowy", "tercja mała i tercja wielka"),
        ("zm", new[] { 2, 4 }, new[] { 3, 6 }, "trójdźwięk zmniejszony", "tercja mała i tercja mała"),
        ("zw", new[] { 2, 4 }, new[] { 4, 8 }, "trójdźwięk zwiększony", "tercja wielka i tercja wielka"),
        ("dur 6", new[] { 2, 5 }, new[] { 3, 8 }, "trójdźwięk durowy w I przewrocie", "tercja mała i kwarta czysta"),
        ("moll 6", new[] { 2, 5 }, new[] { 4, 9 }, "trójdźwięk molowy w I przewrocie", "tercja wielka i kwarta czysta"),
        ("dur 6/4", new[] { 3, 5 }, new[] { 5, 9 }, "trójdźwięk durowy w II przewrocie", "kwarta czysta i tercja wielka"),
        ("moll 6/4", new[] { 3, 5 }, new[] { 5, 8 }, "trójdźwięk molowy w II przewrocie", "kwarta czysta i tercja mała"),
        ("D7", new[] { 2, 4, 6 }, new[] { 4, 7, 10 }, "dominanta septymowa", "tercja wielka, tercja mała i tercja mała"),
        ("D6/5", new[] { 2, 4, 5 }, new[] { 3, 6, 8 }, "D7 w I przewrocie (D6/5)", "tercja mała, tercja mała i sekunda wielka"),
        ("D4/3", new[] { 2, 3, 5 }, new[] { 3, 5, 9 }, "D7 w II przewrocie (D4/3)", "tercja mała, sekunda wielka i tercja wielka"),
        ("D2", new[] { 1, 3, 5 }, new[] { 2, 6, 9 }, "D7 w III przewrocie (D2)", "sekunda wielka, tercja wielka i tercja mała")
    };

    /// <summary>Które z kolei jest prymą, licząc od najniższej nuty.</summary>
    private static int GetRootIndex(string title) => title switch { "dur 6" or "moll 6" => 2, "dur 6/4" or "moll 6/4" => 1, "D6/5" => 3, "D4/3" => 2, "D2" => 1, _ => 0 };

    private static SheetSlotsRow GetSheet(IReadOnlyList<SheetRow>? rows) => Assert.IsType<SheetSlotsRow>(Assert.Single(rows!));

    private static IReadOnlyList<MusicNote> GetNotes(SheetSlotsRow row) => row.Slots.SelectMany(slot => slot.Notes).Select(note => note.Note).ToList();

    [Theory]
    [InlineData(1, false, "dur moll")]
    [InlineData(1, true, "dur moll")]
    [InlineData(2, false, "dur moll")]
    [InlineData(3, false, "dur moll zm zw")]
    [InlineData(4, false, "dur moll zm zw dur_6 moll_6 dur_6/4 moll_6/4")]
    [InlineData(4, true, "dur moll zm zw dur_6 moll_6 dur_6/4 moll_6/4")]
    [InlineData(5, false, "dur moll zm zw dur_6 moll_6 dur_6/4 moll_6/4 D7")]
    [InlineData(6, false, "dur moll zm zw dur_6 moll_6 dur_6/4 moll_6/4 D7")]
    [InlineData(6, true, "dur moll zm zw dur_6 moll_6 dur_6/4 moll_6/4 D7")]
    public void Chord_on_the_staff_is_the_right_answer(int classNumber, bool bass, string material)
    {
        var titles = material.Split(' ').Select(title => title.Replace('_', ' ')).ToList();
        var level = Ask.Class(classNumber);
        var (from, to) = bass ? level.BassNotes : level.TrebleNotes;
        var questions = Ask.Questions(new ReadChordsExercise(new Random(classNumber)), classNumber, 12 * titles.Count, bass: bass);
        foreach (var question in questions)
        {
            Assert.Equal("Jaki to akord?", question.Text);
            Assert.False(question.IsWide);
            Assert.Equal(titles, question.Answers.Select(answer => answer.Title));

            var sheet = GetSheet(question.Sheet);
            var notes = GetNotes(sheet);
            Assert.Equal(("C-dur", bass, 1), (sheet.Tonality.Name, sheet.Bass, sheet.Slots.Count));
            var shape = ChordShapes.Single(item =>
                item.Steps.SequenceEqual(notes.Skip(1).Select(note => note.Number - notes[0].Number))
                && item.Semitones.SequenceEqual(notes.Skip(1).Select(note => note.MidiKey - notes[0].MidiKey)));
            Assert.Equal(shape.Title, question.Correct.Title);

            // Przed odpowiedzią nic nie podpowiada, a nuty uczeń umie przeczytać
            Assert.Equal(string.Empty, sheet.Slots[0].Caption);
            Assert.All(sheet.Slots[0].Notes, note => Assert.Null(note.Color));
            Assert.All(notes, note => Assert.InRange(note.Number, from, to));
            Assert.All(notes, note => Assert.Contains(note.ChromaticSign, new[] { "none", "sharp", "flat" }));
            Assert.True(classNumber >= 5 || notes.All(note => note.LetterName is not ("eis" or "his" or "ces" or "fes")));
            Assert.True(classNumber > 3 || notes.Count(note => note.ChromaticSign != "none") <= 1);

            var letters = string.Join("–", notes.Select(note => note.LetterName));
            var isInverted = GetRootIndex(shape.Title) > 0;
            Assert.Equal(
                $"To {shape.Name}: {letters}. Od dołu: {shape.Intervals}." + (isInverted ? " Pomarańczowa nuta to pryma." : string.Empty), question.Explanation);

            var solution = GetSheet(question.Solution);
            Assert.Equal(notes, GetNotes(solution));
            Assert.Equal(shape.Title, solution.Slots[0].Caption);
            Assert.Equal(
                isInverted ? new[] { GetRootIndex(shape.Title) } : Array.Empty<int>(),
                solution.Slots[0].Notes.Select((note, index) => (note, index)).Where(item => item.note.Color is not null).Select(item => item.index));

            // Akord słychać po kolei od dołu, a potem razem
            var keys = notes.Select(note => note.MidiKey).ToList();
            Assert.Equal(keys, Reader.GetChords(question.Score)[^1]);
            Assert.Equal(keys, Reader.GetKeys(question.Score).Take(keys.Count));
        }

        // Każda pozycja trafia się tak samo często
        Assert.All(questions.GroupBy(question => question.Correct.Title), group => Assert.Equal(12, group.Count()));
        Assert.Equal(titles.Count, questions.Select(question => question.Correct.Title).Distinct().Count());
    }

    // Przewroty D7 są tylko dla chętnych
    [Fact]
    public void Inversions_of_the_seventh_chord_can_be_added()
    {
        var topics = Ask.GetTopics(new ReadChordsExercise(), 6);
        Assert.Equal("D6/5 D4/3 D2", string.Join(" ", topics.Where(topic => !topic.IsSelected).Select(topic => topic.Title)));
        Assert.All(Ask.GetTopics(new ReadChordsExercise(), 5), topic => Assert.True(topic.IsSelected));
        foreach (var question in Ask.Questions(new ReadChordsExercise(new Random(4)), 6, 60, topics: new[] { "D7", "D6/5", "D4/3", "D2" }))
        {
            var notes = GetNotes(GetSheet(question.Sheet));
            var shape = ChordShapes.Single(item => item.Semitones.SequenceEqual(notes.Skip(1).Select(note => note.MidiKey - notes[0].MidiKey)));
            Assert.Equal(shape.Title, question.Correct.Title);
            Assert.Contains($"To {shape.Name}: ", question.Explanation);
            Assert.Contains($"Od dołu: {shape.Intervals}.", question.Explanation);
        }
    }

    // ---- Tonacje ----

    private static readonly Dictionary<string, (string Signs, string Minor)> KeyTable = new()
    {
        ["C-dur"] = ("", "a-moll"),
        ["G-dur"] = ("fis", "e-moll"), ["D-dur"] = ("fis cis", "h-moll"), ["A-dur"] = ("fis cis gis", "fis-moll"),
        ["E-dur"] = ("fis cis gis dis", "cis-moll"), ["H-dur"] = ("fis cis gis dis ais", "gis-moll"),
        ["Fis-dur"] = ("fis cis gis dis ais eis", "dis-moll"), ["Cis-dur"] = ("fis cis gis dis ais eis his", "ais-moll"),
        ["F-dur"] = ("b", "d-moll"), ["B-dur"] = ("b es", "g-moll"), ["Es-dur"] = ("b es as", "c-moll"),
        ["As-dur"] = ("b es as des", "f-moll"), ["Des-dur"] = ("b es as des ges", "b-moll"),
        ["Ges-dur"] = ("b es as des ges ces", "es-moll"), ["Ces-dur"] = ("b es as des ges ces fes", "as-moll")
    };

    private static string GetSigns(string key) =>
        KeyTable.TryGetValue(key, out var major) ? major.Signs : KeyTable.Values.Single(item => item.Minor == key).Signs;

    private static string GetRelative(string key) =>
        KeyTable.TryGetValue(key, out var major) ? major.Minor : KeyTable.Single(item => item.Value.Minor == key).Key;

    /// <summary>Nazwy dźwięków przy kluczu, które widać w nutach.</summary>
    private static string ReadSigns(Tonality tonality) => string.Join(" ", tonality.KeySignLetters.Select(letter =>
        new MusicNote(23 + "cdefgah".IndexOf(letter[0]), tonality.KeySign == "krzyzyk" ? "sharp" : "flat").LetterName));

    public static TheoryData<string> AllKeys => new(KeyTable.Keys.Concat(KeyTable.Values.Select(item => item.Minor)));

    [Theory]
    [MemberData(nameof(AllKeys))]
    public void Key_is_named_after_its_signature(string key)
    {
        var isMajor = key.EndsWith("dur");
        foreach (var bass in new[] { false, true })
        {
            // Jedna z pary to pytana tonacja, a druga ma przeciwny tryb, więc nie może być na karcie
            var question = Ask.Questions(
                new ReadKeysExercise(new Random(2)), 6, 8, "znakach przy kluczu", new[] { key, GetRelative(key) }, bass: bass).First(item => item.Correct.Title == key);
            Assert.Equal($"Jaka tonacja {(isMajor ? "durowa" : "molowa")} ma takie znaki przy kluczu?", question.Text);
            Assert.Equal(3, question.Answers.Count);
            Assert.All(question.Answers, answer => Assert.Equal(isMajor, answer.Title.EndsWith("dur")));

            var sheet = GetSheet(question.Sheet);
            Assert.Equal(GetSigns(key), ReadSigns(sheet.Tonality));
            Assert.Equal((bass, 7), (sheet.Bass, sheet.KeySignSpace));
            Assert.Empty(GetNotes(sheet));
            Assert.Equal(string.Empty, Assert.Single(sheet.Slots).Caption);

            // Po odpowiedzi stoi tam trójdźwięk toniczny
            var solution = GetSheet(question.Solution);
            var tonic = GetNotes(solution);
            Assert.Equal((GetSigns(key), key), (ReadSigns(solution.Tonality), solution.Slots[0].Caption));
            Assert.Equal(key.Split('-')[0].ToLowerInvariant(), tonic[0].LetterName);
            Assert.Equal(isMajor ? new[] { 4, 7 } : new[] { 3, 7 }, tonic.Skip(1).Select(note => note.MidiKey - tonic[0].MidiKey));
            Assert.Equal(new[] { 2, 4 }, tonic.Skip(1).Select(note => note.Number - tonic[0].Number));
            Assert.Equal(tonic.Select(note => note.MidiKey), Reader.GetChords(question.Score)[^1]);
            Assert.StartsWith($"To {key}. ", question.Explanation);
        }
    }

    [Theory]
    [InlineData("C-dur", "Nie ma znaków przy kluczu.")]
    [InlineData("G-dur", "Ostatni krzyżyk (fis) to VII stopień, więc tonika jest tuż nad nim.")]
    [InlineData("A-dur", "Ostatni krzyżyk (gis) to VII stopień, więc tonika jest tuż nad nim.")]
    [InlineData("F-dur", "Wśród durowych tylko ona ma jeden bemol.")]
    [InlineData("B-dur", "Przedostatni bemol (b) to tonika.")]
    [InlineData("Es-dur", "Przedostatni bemol (es) to tonika.")]
    [InlineData("a-moll", "Ma takie same znaki jak C-dur, a jej tonika leży tercję małą niżej.")]
    [InlineData("h-moll", "Ma takie same znaki jak D-dur, a jej tonika leży tercję małą niżej.")]
    [InlineData("c-moll", "Ma takie same znaki jak Es-dur, a jej tonika leży tercję małą niżej.")]
    public void Rule_for_the_signature_is_explained(string key, string rule)
    {
        var question = Ask.Questions(new ReadKeysExercise(new Random(2)), 6, 8, "znakach przy kluczu", new[] { key, GetRelative(key) }).First(item => item.Correct.Title == key);
        Assert.Equal($"To {key}. {rule}", question.Explanation);
    }

    [Theory]
    [InlineData(2, "C-dur G-dur F-dur", "")]
    [InlineData(3, "C-dur G-dur F-dur D-dur B-dur", "a-moll e-moll d-moll")]
    [InlineData(4, "C-dur G-dur F-dur D-dur B-dur", "a-moll e-moll d-moll h-moll g-moll")]
    [InlineData(5, "C-dur G-dur F-dur D-dur B-dur A-dur Es-dur", "a-moll e-moll d-moll h-moll g-moll fis-moll c-moll")]
    [InlineData(6, "C-dur G-dur F-dur D-dur B-dur A-dur Es-dur", "a-moll e-moll d-moll h-moll g-moll fis-moll c-moll")]
    public void Keys_belong_to_the_class(int classNumber, string major, string minor)
    {
        var expected = $"{major} {minor}".Trim().Split(' ').Order().ToList();
        var topics = Ask.GetTopics(new ReadKeysExercise(), classNumber);
        Assert.Equal(expected, topics.Where(topic => topic.IsSelected).Select(topic => topic.Title).Order());
        Assert.Equal(classNumber < 6 ? expected.Count : 30, topics.Count);
        Assert.Equal(classNumber >= 4 ? "znakach albo melodii" : "znakach przy kluczu", new ReadKeysExercise().GetSetting(Ask.Class(classNumber)).Default.Name);

        foreach (var question in Ask.Questions(new ReadKeysExercise(new Random(8)), classNumber, 80, "znakach przy kluczu"))
        {
            // Kart jest najwyżej sześć, a wśród nich tonacje o najbliższej liczbie znaków
            var same = expected.Where(key => key.EndsWith("dur") == question.Correct.Title.EndsWith("dur")).ToList();
            Assert.Equal(Math.Min(6, same.Count), question.Answers.Count);
            Assert.Contains(question.Correct, question.Answers);
            Assert.All(question.Answers, answer => Assert.Contains(answer.Title, same));
            Assert.Equal(question.Answers.Count, question.Answers.Distinct().Count());
        }
    }

    [Theory]
    [MemberData(nameof(AllKeys))]
    public void Melody_shows_its_key(string key)
    {
        var isMajor = key.EndsWith("dur");
        var signs = GetSigns(key).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var tonic = key.Split('-')[0].ToLowerInvariant();
        var (melodies, withRaised) = (0, 0);
        foreach (var bass in new[] { false, true })
        {
            foreach (var question in Ask.Questions(
                new ReadKeysExercise(new Random(5)), 6, 24, "melodii", new[] { key, GetRelative(key) }, bass: bass).Where(item => item.Correct.Title == key))
            {
                Assert.Equal("W jakiej tonacji jest ta melodia?", question.Text);
                Assert.True(question.IsWide);

                // Tonacja o tych samych znakach zawsze jest na karcie, bo to ją najłatwiej pomylić
                Assert.Contains(GetRelative(key), question.Answers.Select(answer => answer.Title));
                Assert.InRange(question.Answers.Count, 3, 6);

                var row = Assert.IsType<SheetBarsRow>(Assert.Single(question.Sheet!));
                Assert.Equal(GetSigns(key), ReadSigns(row.Tonality));
                Assert.Equal(4, row.Bars.Count);
                var notes = Reader.GetNotes(row).Where(note => !note.IsRest).ToList();
                Assert.All(notes, note => Assert.Null(note.Color));
                Assert.Equal(tonic, notes[^1].Note.LetterName);
                Assert.Equal(Reader.GetKeys(notes), Reader.GetKeys(question.Score));

                // Obcy znak może mieć tylko podwyższony VII stopień w moll. Bemol przy h to b
                var foreign = notes.Where(note => note.Note.ChromaticSign == "none"
                    ? signs.Any(sign => (sign == "b" ? 'h' : sign[0]) == note.Note.BaseLetterName[0])
                    : !signs.Contains(note.Note.LetterName)).Select(note => note.Note.LetterName).Distinct().ToList();
                (melodies, withRaised) = (melodies + 1, withRaised + foreign.Count);
                Assert.True(foreign.Count <= (isMajor ? 0 : 1), $"{key}: {string.Join(", ", foreign)}");

                Assert.StartsWith($"To {key}: przy kluczu ", question.Explanation);
                Assert.Contains($"a melodia kończy się na {tonic}.", question.Explanation);
                Assert.Equal(foreign.Count > 0, question.Explanation.Contains("to podwyższony VII stopień."));

                var solution = Reader.GetNotes(Reader.GetRow(question));
                Assert.Equal(notes.Select(note => note.Note), solution.Where(note => !note.IsRest).Select(note => note.Note));
                Assert.NotNull(solution.Last(note => !note.IsRest).Color);
                Assert.Equal(
                    notes.Take(notes.Count - 1).Select(note => foreign.Contains(note.Note.LetterName)),
                    solution.Where(note => !note.IsRest).Take(notes.Count - 1).Select(note => note.Color is not null));
            }
        }

        // W moll prawie zawsze jest podwyższony VII stopień, bo to on odróżnia ją od równoległej
        Assert.True(isMajor ? withRaised == 0 : withRaised >= 0.9 * melodies, $"{key}: {withRaised} z {melodies}");
    }

    // Bez tej karty wystarczyłoby policzyć znaki przy kluczu. Jest więc także wtedy, gdy nikt nie zaznaczył jej na liście
    [Fact]
    public void Relative_key_is_always_among_the_answers_about_a_melody()
    {
        foreach (var question in Ask.Questions(new ReadKeysExercise(new Random(7)), 4, 12, "melodii", new[] { "C-dur", "G-dur", "F-dur" }))
        {
            Assert.Contains(GetRelative(question.Correct.Title), question.Answers.Select(answer => answer.Title));
        }
    }

    // ---- Funkcje ----

    private static string GetFunction(Tonality tonality, IReadOnlyList<MusicNote> notes)
    {
        var minor = !tonality.IsMajor;
        var chords = new (string Symbol, int[] Tones)[]
        {
            (minor ? "°T" : "T", new[] { 0, minor ? 3 : 4, 7 }),
            ("II", new[] { 2, 5, minor ? 8 : 9 }),
            ("III", new[] { minor ? 3 : 4, 7, 11 }),
            (minor ? "°S" : "S", new[] { 5, minor ? 8 : 9, 0 }),
            ("D", new[] { 7, 11, 2 }),
            ("D7", new[] { 7, 11, 2, 5 }),
            ("VI", new[] { minor ? 8 : 9, 0, minor ? 3 : 4 }),
            ("VII", new[] { 11, 2, 5 })
        };
        var tones = notes.Select(note => Textbook.AboveTonic(tonality, note.MidiKey)).Order().ToList();
        return chords.Single(chord => chord.Tones.Order().SequenceEqual(tones)).Symbol;
    }

    private static readonly Dictionary<string, (string Name, string Degree)> FunctionNames = new()
    {
        ["T"] = ("tonika", "I"), ["S"] = ("subdominanta", "IV"), ["D"] = ("dominanta", "V"), ["D7"] = ("dominanta septymowa", "V"),
        ["II"] = ("trójdźwięk na II stopniu", "II"), ["III"] = ("trójdźwięk na III stopniu", "III"),
        ["VI"] = ("trójdźwięk na VI stopniu", "VI"), ["VII"] = ("trójdźwięk na VII stopniu", "VII")
    };

    [Theory]
    [InlineData(2, false, null, "T S D")]
    [InlineData(2, true, null, "T S D")]
    [InlineData(4, false, "zasadnicza", "T S D")]
    [InlineData(4, true, "także przewroty", "T S D")]
    [InlineData(5, false, "zasadnicza", "T S D D7")]
    [InlineData(6, false, "zasadnicza", "T S D D7 II III VI VII")]
    [InlineData(6, false, "także przewroty", "T S D D7 II III VI VII")]
    [InlineData(6, true, "także przewroty", "T S D D7 II III VI VII")]
    public void Function_of_the_chord_is_the_right_answer(int classNumber, bool bass, string? setting, string material)
    {
        var symbols = material.Split(' ');
        var keys = new HashSet<string>();
        var inversions = new HashSet<int>();
        foreach (var question in Ask.Questions(new ReadFunctionsExercise(new Random(7)), classNumber, 200, setting, bass: bass))
        {
            var sheet = GetSheet(question.Sheet);
            var (key, notes) = (sheet.Tonality, GetNotes(sheet));
            keys.Add(key.Name);
            Assert.Equal(classNumber < 6 ? $"Jaką funkcję ma ten akord w {key}?" : $"Jaki to akord w {key}?", question.Text);
            Assert.Equal(symbols.Select(symbol => !key.IsMajor && symbol is "T" or "S" ? $"°{symbol}" : symbol), question.Answers.Select(answer => answer.Title));
            Assert.Equal(GetFunction(key, notes), question.Correct.Title);

            // Zapis pasuje do tonacji, a w moll podwyższony jest tylko VII stopień
            var scale = Textbook.GetHarmonicScale(key);
            Assert.All(notes, note => Assert.Contains(Textbook.AboveTonic(key, note.MidiKey), scale));
            var (name, degree) = FunctionNames[question.Correct.Title.TrimStart('°')];
            Assert.Equal(name, question.Correct.Name);
            Assert.Equal((bass, 3), (sheet.Bass, sheet.KeySignSpace));
            Assert.True(sheet.Slots[0].Caption.Length == 0 && sheet.Slots[0].Notes.All(note => note.Color is null));

            // Pryma to nuta, od której reszta układa się tercjami
            var root = Enumerable.Range(0, notes.Count).Single(index =>
                Enumerable.Range(0, notes.Count).Select(tone => (notes[tone].Number - notes[index].Number + 14) % 7).Order()
                    .SequenceEqual(Enumerable.Range(0, notes.Count).Select(tone => 2 * tone % 7).Order()));
            var inversion = (notes.Count - root) % notes.Count;
            inversions.Add(inversion);
            Assert.True(notes[^1].Number - notes[0].Number < 7);
            var solution = GetSheet(question.Solution);
            Assert.Equal(question.Correct.Title, solution.Slots[0].Caption);
            Assert.Equal(root, solution.Slots[0].Notes.ToList().FindIndex(note => note.Color is not null));
            Assert.Single(solution.Slots[0].Notes, note => note.Color is not null);

            var symbolText = question.Correct.Title.Contains('I') ? string.Empty : $" ({question.Correct.Title})";
            var form = inversion == 0 ? string.Empty : $" w {new[] { "I", "II", "III" }[inversion - 1]} przewrocie";
            Assert.Equal(
                $"To {name}{symbolText}{form} w {key}: {string.Join("–", notes.Select(note => note.LetterName))}. Pryma {notes[root].LetterName} to {degree} stopień gamy.",
                question.Explanation);
        }

        Assert.Equal(EarKeys.Get(Ask.Class(classNumber)).Select(key => key.Name).Order(), keys.Order());
        Assert.Equal(setting != "także przewroty" ? 1 : classNumber < 5 ? 3 : 4, inversions.Count);
    }

    // Przewroty poznaje się w klasie 4, a oczekuje się ich dopiero w 6
    [Fact]
    public void Inversions_depend_on_the_class()
    {
        Assert.Null(new ReadFunctionsExercise().GetSetting(Ask.Class(3)));
        Assert.Equal("zasadnicza", new ReadFunctionsExercise().GetSetting(Ask.Class(4))!.Default.Name);
        Assert.Equal("zasadnicza", new ReadFunctionsExercise().GetSetting(Ask.Class(5))!.Default.Name);
        Assert.Equal("także przewroty", new ReadFunctionsExercise().GetSetting(Ask.Class(6))!.Default.Name);
        var key = Textbook.GetKey("Es-dur");
        Assert.All(Ask.Questions(new ReadFunctionsExercise(new Random(1)), 6, 20, tonality: key), question => Assert.Equal(key, GetSheet(question.Sheet).Tonality));
    }

    // ---- Gamy ----

    private static readonly Dictionary<string, (string Up, string Raised)> MinorScales = new()
    {
        ["a-moll"] = ("a h c d e f g", "fis gis"), ["e-moll"] = ("e fis g a h c d", "cis dis"), ["d-moll"] = ("d e f g a b c", "h cis"),
        ["h-moll"] = ("h cis d e fis g a", "gis ais"), ["g-moll"] = ("g a b c d es f", "e fis"),
        ["fis-moll"] = ("fis gis a h cis d e", "dis eis"), ["c-moll"] = ("c d es f g as b", "a h")
    };

    private static readonly Dictionary<string, string> MajorScales = new()
    {
        ["C-dur"] = "c d e f g a h", ["G-dur"] = "g a h c d e fis", ["D-dur"] = "d e fis g a h cis", ["A-dur"] = "a h cis d e fis gis",
        ["F-dur"] = "f g a b c d e", ["B-dur"] = "b c d es f g a", ["Es-dur"] = "es f g as b c d"
    };

    /// <summary>Kolejne dźwięki gamy w górę, od toniki do VII stopnia.</summary>
    private static string[] GetScale(string key, string title)
    {
        if (title == "dur")
        {
            return MajorScales[key].Split(' ');
        }

        var scale = MinorScales[key].Up.Split(' ');
        var raised = MinorScales[key].Raised.Split(' ');
        if (title is "moll dorycka" or "moll melodyczna")
        {
            scale[5] = raised[0];
        }

        if (title != "moll naturalna")
        {
            scale[6] = raised[1];
        }

        return scale;
    }

    private static int CountRaised(string title) => title switch { "moll harmoniczna" => 1, "moll dorycka" or "moll melodyczna" => 2, _ => 0 };

    [Theory]
    [InlineData(3, "gamę w górę", false, "dur|moll naturalna|moll harmoniczna")]
    [InlineData(3, "gamę w górę i w dół", true, "dur|moll naturalna|moll harmoniczna")]
    [InlineData(4, "gamę w górę", false, "dur|moll naturalna|moll harmoniczna|moll dorycka")]
    [InlineData(5, "gamę w górę i w dół", false, "dur|moll naturalna|moll harmoniczna|moll dorycka|moll melodyczna")]
    [InlineData(6, "gamę w górę", true, "dur|moll naturalna|moll harmoniczna|moll dorycka")]
    [InlineData(6, "gamę w górę i w dół", true, "dur|moll naturalna|moll harmoniczna|moll dorycka|moll melodyczna")]
    public void Scale_on_the_staff_is_the_right_answer(int classNumber, string setting, bool bass, string material)
    {
        var titles = material.Split('|');
        var questions = Ask.Questions(new ReadScalesExercise(new Random(3)), classNumber, 30 * titles.Length, setting, bass: bass);
        foreach (var question in questions)
        {
            Assert.Equal("Jaka to gama?", question.Text);
            Assert.True(question.IsWide);
            Assert.Equal(titles, question.Answers.Select(answer => answer.Title));
            var sheet = GetSheet(question.Sheet);
            var key = sheet.Tonality.Name;
            Assert.Equal((bass, 3, GetSigns(key)), (sheet.Bass, sheet.KeySignSpace, ReadSigns(sheet.Tonality)));

            var up = GetScale(key, question.Correct.Title);
            var down = question.Correct.Title == "moll melodyczna" ? GetScale(key, "moll naturalna") : up;
            var expected = up.Append(up[0]).ToList();
            if (setting != "gamę w górę")
            {
                expected.AddRange(down.Reverse());
            }

            Assert.Equal(string.Join(" ", expected), Writer.GetLetters(GetNotes(sheet)));
            Assert.All(sheet.Slots, slot => Assert.Equal((1, string.Empty, null), (slot.Notes.Count, slot.Caption, slot.Notes[0].Color)));
            Assert.Equal(GetNotes(sheet).Select(note => note.MidiKey), Reader.GetKeys(question.Score));

            // Po odpowiedzi podwyższone stopnie mają kolor i numer
            var solution = GetSheet(question.Solution);
            Assert.Equal(GetNotes(sheet), GetNotes(solution));
            var marked = solution.Slots.Where(slot => slot.Notes[0].Color is not null).ToList();
            var count = CountRaised(question.Correct.Title);
            Assert.Equal(count * (setting == "gamę w górę" || question.Correct.Title == "moll melodyczna" ? 1 : 2), marked.Count);
            Assert.All(solution.Slots, slot => Assert.Equal(slot.Notes[0].Color is null, slot.Caption.Length == 0));
            Assert.Equal(count switch { 0 => "", 1 => "VII", _ => "VI VII" }, string.Join(" ", marked.Select(slot => slot.Caption).Distinct()));
            Assert.All(marked, slot => Assert.Equal(slot.Caption == "VII" ? up[6] : up[5], slot.Notes[0].Note.LetterName));
        }

        Assert.Equal(titles, titles.Where(title => questions.Any(question => question.Correct.Title == title)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Melody_shows_the_kind_of_the_scale(bool bass)
    {
        foreach (var question in Ask.Questions(new ReadScalesExercise(new Random(6)), 6, 240, "melodię w tej gamie", bass: bass))
        {
            Assert.Equal("W jakiej gamie jest ta melodia?", question.Text);
            Assert.DoesNotContain("moll melodyczna", question.Answers.Select(answer => answer.Title));
            var row = Assert.IsType<SheetBarsRow>(Assert.Single(question.Sheet!));
            var notes = Reader.GetNotes(row);
            var letters = notes.Select(note => note.Note.LetterName).Distinct().ToList();
            var scale = GetScale(row.Tonality.Name, question.Correct.Title);
            Assert.All(letters, letter => Assert.Contains(letter, scale));

            // Bez VI i VII stopnia nie byłoby wiadomo, jaka to odmiana
            Assert.All(new[] { scale[5], scale[6] }, letter => Assert.Contains(letter, letters));
            Assert.All(notes, note => Assert.Null(note.Color));
            Assert.Equal(CountRaised(question.Correct.Title), Reader.GetNotes(Reader.GetRow(question)).Where(note => note.Color is not null).Select(note => note.Note.LetterName).Distinct().Count());
        }
    }

    // ---- Nauka z sową ----

    // Pod tymi kodami zapisują się postępy, więc po zmianie uczniowie straciliby to, czego się już nauczyli
    [Fact]
    public void Codes_of_the_cards_stay_the_same()
    {
        Assert.Equal("akord|wiolinowy|dur akord|wiolinowy|moll", Join(new ReadChordsExercise(), 1));
        Assert.Equal(
            "akord|basowy|dur akord|basowy|moll akord|basowy|zm akord|basowy|zw akord|basowy|dur-1 akord|basowy|moll-1 akord|basowy|dur-2 akord|basowy|moll-2 akord|basowy|d7",
            Join(new ReadChordsExercise(), 6, bass: true));
        Assert.Equal("tonacja|wiolinowy|C-dur tonacja|wiolinowy|F-dur tonacja|wiolinowy|G-dur", Join(new ReadKeysExercise(), 2));
        Assert.Equal("gama|wiolinowy|dur gama|wiolinowy|moll-h gama|wiolinowy|moll-n", Join(new ReadScalesExercise(), 3));
        Assert.Equal(
            "funkcja|wiolinowy|C-dur|d funkcja|wiolinowy|C-dur|s funkcja|wiolinowy|C-dur|t funkcja|wiolinowy|F-dur|d funkcja|wiolinowy|F-dur|s funkcja|wiolinowy|F-dur|t "
            + "funkcja|wiolinowy|G-dur|d funkcja|wiolinowy|G-dur|s funkcja|wiolinowy|G-dur|t",
            Join(new ReadFunctionsExercise(), 2));
        var sixth = CreateCards(new ReadFunctionsExercise(), 6).Select(card => card.Key).ToList();
        Assert.Equal(14 * 8, sixth.Distinct().Count());
        Assert.Equal(new[] { "d", "d7", "ii", "iii", "s", "t", "vi", "vii" }, sixth.Where(key => key.Contains("|h-moll|")).Select(key => key.Split('|')[^1]).Order());

        static string Join(ReadingExercise exercise, int classNumber, bool bass = false) => string.Join(
            " ", CreateCards(exercise, classNumber, bass).Select(card => card.Key).OrderBy(key => exercise is ReadChordsExercise ? string.Empty : key, StringComparer.Ordinal));
    }

    private static IReadOnlyList<ReviewCard> CreateCards(ReadingExercise exercise, int classNumber, bool bass = false) =>
        exercise.CreateCards(Ask.CreateRequest(exercise, classNumber, setting: null, topics: null, tonality: null, bass));

    public static TheoryData<string, int> Decks => new()
    {
        { nameof(ReadChordsExercise), 1 }, { nameof(ReadChordsExercise), 3 }, { nameof(ReadChordsExercise), 6 },
        { nameof(ReadKeysExercise), 2 }, { nameof(ReadKeysExercise), 3 }, { nameof(ReadKeysExercise), 6 },
        { nameof(ReadFunctionsExercise), 2 }, { nameof(ReadFunctionsExercise), 5 }, { nameof(ReadFunctionsExercise), 6 },
        { nameof(ReadScalesExercise), 3 }, { nameof(ReadScalesExercise), 6 }
    };

    [Theory]
    [MemberData(nameof(Decks))]
    public void Cards_ask_about_the_same_things_as_the_series(string name, int classNumber)
    {
        var random = new Random(11);
        ReadingExercise exercise = name switch
        {
            nameof(ReadChordsExercise) => new ReadChordsExercise(random),
            nameof(ReadKeysExercise) => new ReadKeysExercise(random),
            nameof(ReadFunctionsExercise) => new ReadFunctionsExercise(random),
            _ => new ReadScalesExercise(random)
        };
        var cards = CreateCards(exercise, classNumber);
        Assert.Equal(cards.Count, cards.Select(card => card.Key).Distinct().Count());
        foreach (var card in cards)
        {
            Assert.StartsWith(ReviewDeck.GetKeyPrefix(exercise.Review), card.Key);
            var question = card.CreateQuestion();
            Assert.NotNull(question.Sheet);
            Assert.NotNull(question.Solution);
            Assert.EndsWith("?", question.Text);
            var correct = card.Answer(NoteNameMode.Full);
            Assert.NotNull(correct.Name);
            foreach (var count in new[] { 3, 4 })
            {
                var choices = card.CreateChoices(count, NoteNameMode.Full, random);
                Assert.Equal(count, choices.Count);
                Assert.Contains(correct, choices);

                // Na kafelkach nie może być dwóch takich samych odpowiedzi
                Assert.Equal(count, choices.Select(choice => choice.Title).Distinct().Count());
            }
        }

        // Łatwiejsze karty wchodzą wcześniej
        Assert.True(cards.Select(card => card.Level).Distinct().Count() > 1 || classNumber == 1);
    }
}
