using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Comparing;

/// <summary>Czy to, co słychać, zgadza się z nutami, odpowiedzią i wyjaśnieniem.</summary>
[DisplayName("25. Porównaj z zapisem: poprawność muzyczna")]
public sealed class ComparisonExerciseTests
{
    private const int Count = 60;

    /// <summary>Klasa, materiał i klucz basowy; gamy są od klasy 3.</summary>
    public static TheoryData<int, string, bool> Cases => CreateCases("interwały", "trójdźwięki", "gamy");

    /// <summary>W układaniu kolejności nie ma gam.</summary>
    public static TheoryData<int, string, bool> ShortCases => CreateCases("interwały", "trójdźwięki");

    private static TheoryData<int, string, bool> CreateCases(params string[] materials)
    {
        var cases = new TheoryData<int, string, bool>();
        foreach (var material in materials)
        {
            for (var classNumber = material == "gamy" ? 3 : 2; classNumber <= 6; classNumber++)
            {
                cases.Add(classNumber, material, false);
                cases.Add(classNumber, material, true);
            }
        }

        return cases;
    }

    public static TheoryData<int, bool> Classes
    {
        get
        {
            var cases = new TheoryData<int, bool>();
            for (var classNumber = 2; classNumber <= 6; classNumber++)
            {
                cases.Add(classNumber, false);
                cases.Add(classNumber, true);
            }

            return cases;
        }
    }

    /// <summary>Nazwy z listy „Pytaj o”, które są zaznaczone od razu.</summary>
    private static IReadOnlyList<string> GetTitles(EarExercise exercise, int classNumber, string setting) =>
        Ask.GetTopics(exercise, classNumber, setting).Where(topic => topic.IsSelected).Select(topic => topic.Title).ToList();

    /// <summary>Nuty stoją na pięciolinii z najwyżej dwiema liniami dodanymi, bez podwójnych znaków i w miejscu, które jest na nie zostawione.</summary>
    private static void AssertReadable(IReadOnlyList<SheetRow>? rows, bool bass)
    {
        var row = SheetReader.GetRow(rows);
        var (lowest, highest) = bass ? (9, 26) : (20, 37);
        Assert.Equal(bass, row.Bass);
        var notes = row.Slots.SelectMany(slot => slot.Notes).Select(note => note.Note).ToList();
        Assert.All(notes, note => Assert.InRange(note.Number, lowest, highest));
        Assert.All(notes, note => Assert.InRange(note.Number, row.Range.From, row.Range.To));
        Assert.All(notes, note => Assert.Contains(note.ChromaticSign, new[] { "none", "sharp", "flat" }));
    }

    /// <summary>Zaczynają się od tej samej wysokości: granej w dół albo w górę.</summary>
    private static bool HaveSameStart(IEnumerable<ReadExample> examples) => examples.Select(example => example.Keys[0]).Distinct().Count() == 1;

    private static double GetEnd(IReadOnlyList<NoteSound.ScoreTone> score) => score.Max(tone => tone.Start + tone.Seconds);

    /// <summary>Dzieli nagranie na części rozdzielone ciszą.</summary>
    private static IReadOnlyList<IReadOnlyList<NoteSound.ScoreTone>> Split(IReadOnlyList<NoteSound.ScoreTone> score)
    {
        var parts = new List<List<NoteSound.ScoreTone>>();
        foreach (var tone in score.OrderBy(tone => tone.Start))
        {
            if (parts.Count == 0 || tone.Start > GetEnd(parts[^1]) + 0.01)
            {
                parts.Add(new List<NoteSound.ScoreTone>());
            }

            parts[^1].Add(tone);
        }

        return parts;
    }

    // ---- Prawda czy fałsz? ----

    [Theory]
    [MemberData(nameof(Cases))]
    public void Statement_is_true_when_notes_match_the_sound(int classNumber, string material, bool bass)
    {
        var exercise = new TrueOrFalseExercise(new Random(classNumber));
        var titles = GetTitles(exercise, classNumber, material);
        var questions = Ask.Questions(exercise, classNumber, Count, material, bass: bass);
        foreach (var question in questions)
        {
            Assert.Equal(new[] { "Prawda", "Fałsz" }, question.Answers.Select(answer => answer.Title));
            Assert.Equal(material == "gamy", question.IsWide);
            AssertReadable(question.Sheet, bass);
            AssertReadable(question.Solution, bass);

            // Przed odpowiedzią widać tylko nuty z pytania, bez nazwy i bez kolorów
            var before = SheetReader.Read(question.Sheet);
            Assert.Equal(2, before.Count);
            var written = before[0];
            Assert.Equal(("w nutach", "słychać: ?"), (written.Caption, before[1].Caption));
            Assert.Empty(before[1].Notes);
            Assert.All(written.Notes, note => Assert.Null(note.Color));

            var after = SheetReader.Read(question.Solution);
            var heard = after[1];
            Assert.Equal(written.Keys, after[0].Keys);
            Assert.True(heard.Matches(question.Score), $"{question.Explanation} {string.Join(" ", heard.Keys)}");
            Assert.Contains(SheetReader.ToTopic(written.Title), titles);
            Assert.Contains(SheetReader.ToTopic(heard.Title), titles);
            Assert.StartsWith("w nutach: ", after[0].Caption);
            Assert.StartsWith("słychać: ", heard.Caption);
            if (material != "gamy")
            {
                Assert.Equal(($"w nutach: {written.Title}", $"słychać: {heard.Title}"), (after[0].Caption, heard.Caption));
            }

            var isTrue = written.Keys.SequenceEqual(heard.Keys);
            Assert.Equal(isTrue ? "Prawda" : "Fałsz", question.Correct.Title);
            Assert.Equal(isTrue, SheetReader.ToTopic(written.Title) == SheetReader.ToTopic(heard.Title));
            Assert.True(HaveSameStart(new[] { written, heard }));

            // Kolor mają dokładnie te nuty, których w zapisie nie ma. Pryma ma obie takie same, więc inna jest druga
            var expected = heard.Title == "1" && !isTrue ? new[] { false, true } : heard.Keys.Select(key => !written.Keys.Contains(key));
            Assert.Equal(expected, heard.Notes.Select(note => note.Color is not null));
            if (isTrue)
            {
                Assert.Empty(question.SolutionParts);
                Assert.Contains(GetSpokenName(heard, material), question.Explanation);
            }
            else
            {
                Assert.True(written.Matches(Reader.GetPart(question, "To, co w nutach")));
                Assert.Matches($"^W nutach: .+\\. Słychać: .+\\.$", question.Explanation);
                Assert.True(
                    question.Explanation.IndexOf(GetSpokenName(written, material), StringComparison.Ordinal)
                    < question.Explanation.LastIndexOf(GetSpokenName(heard, material), StringComparison.Ordinal));
            }
        }

        // W każdej dziesiątce jest pięć prawd, ale nie na przemian
        Assert.All(questions.Chunk(10), ten => Assert.Equal(5, ten.Count(question => question.Correct.Title == "Prawda")));
        Assert.Contains(questions.Zip(questions.Skip(1)), pair => pair.First.Correct.Title == pair.Second.Correct.Title);
        Assert.Equal(titles.ToHashSet(), questions.Select(question => SheetReader.ToTopic(SheetReader.Read(question.Sheet)[0].Title)).ToHashSet());
    }

    private static string GetSpokenName(ReadExample example, string material) => material != "gamy" ? SheetReader.GetName(example.Title)
        : example.Title == "dur" ? "-dur"
        : $"-moll {example.Title}";

    // ---- Który zapis? ----

    [Theory]
    [MemberData(nameof(Cases))]
    public void Only_one_card_shows_what_is_heard(int classNumber, string material, bool bass)
    {
        var exercise = new WhichNotationExercise(new Random(classNumber));
        var titles = GetTitles(exercise, classNumber, material);
        var questions = Ask.Questions(exercise, classNumber, Count, material, bass: bass);
        foreach (var question in questions)
        {
            var count = Math.Min(4, titles.Count);
            Assert.Equal("ABCD"[..count].Select(letter => letter.ToString()), question.Answers.Select(answer => answer.Title));
            Assert.Null(question.Sheet);
            var cards = question.Answers.Select(answer => Assert.Single(SheetReader.Read(answer.Sheet))).ToList();
            Assert.All(question.Answers, answer => AssertReadable(answer.Sheet, bass));
            Assert.All(cards, card => Assert.Empty(card.Caption));
            Assert.Equal(count, cards.Select(card => SheetReader.ToTopic(card.Title)).Distinct().Count());
            Assert.All(cards, card => Assert.Contains(SheetReader.ToTopic(card.Title), titles));

            var right = Assert.Single(question.Answers.Zip(cards), pair => pair.Second.Matches(question.Score));
            Assert.Same(question.Correct, right.First);
            Assert.StartsWith($"To nuty {right.First.Title}: ", question.Explanation);
            Assert.Contains(GetSpokenName(right.Second, material), question.Explanation);

            // Wszystkie karty są zapisane w ten sam sposób, więc sposób grania nie zdradza odpowiedzi
            Assert.Single(cards.Select(card => card.IsTogether).Distinct());

            // Po odpowiedzi nuty są te same, tylko z podpisem, i każdych można posłuchać
            foreach (var (answer, card) in question.Answers.Zip(cards))
            {
                var solution = Assert.Single(SheetReader.Read(answer.Solution));
                Assert.Equal(card.Keys, solution.Keys);
                Assert.Contains(material == "gamy" ? GetSpokenName(card, material) : card.Title, solution.Caption);
                Assert.True(card.Matches(Reader.GetPart(question, answer.Title)));
            }

            // Pięciolinie na kartach są jednakowe, żeby położenie nut można było porównać
            Assert.Single(question.Answers.Select(answer => SheetReader.GetRow(answer.Sheet).Range).Distinct());
            if (classNumber <= 3 && material != "gamy")
            {
                Assert.True(HaveSameStart(cards));
            }
        }

        // Każda pozycja trafia się w pytaniach, a dobra odpowiedź nie stoi zawsze w tym samym miejscu
        Assert.Equal(titles.Count, questions.Select(question => question.Correct.Name).Distinct().Count());
        Assert.Equal(Math.Min(4, titles.Count), questions.Select(question => question.Correct.Title).Distinct().Count());
        if (classNumber >= 4 && material != "gamy")
        {
            Assert.Equal(2, questions.Select(question => HaveSameStart(question.Answers.Select(answer => SheetReader.Read(answer.Sheet)[0]))).Distinct().Count());
        }
    }

    // ---- Jaka kolejność? ----

    [Theory]
    [MemberData(nameof(ShortCases))]
    public void Order_of_cards_is_the_order_of_sounds(int classNumber, string material, bool bass)
    {
        var exercise = new SoundOrderExercise(new Random(classNumber));
        Assert.Equal(5, exercise.SeriesLength);
        Assert.Equal(new[] { "interwały", "trójdźwięki" }, exercise.GetSetting(Ask.Class(classNumber))!.Items.Select(item => item.Name));
        var titles = GetTitles(exercise, classNumber, material);
        var questions = Ask.Questions(exercise, classNumber, Count, material, bass: bass);
        foreach (var question in questions)
        {
            Assert.Equal(new[] { "A", "B", "C", "D" }, question.Answers.Select(answer => answer.Title));
            Assert.All(question.Answers, answer => AssertReadable(answer.Sheet, bass));
            var cards = question.Answers.Select(answer => Assert.Single(SheetReader.Read(answer.Sheet))).ToList();
            Assert.Equal(Math.Min(4, titles.Count), cards.Select(card => SheetReader.ToTopic(card.Title)).Distinct().Count());

            // Karty nie mogą brzmieć jednakowo, bo wtedy dobrych kolejności byłoby więcej
            Assert.Equal(4, cards.Select(card => string.Join(" ", card.Keys)).Distinct().Count());

            var parts = Split(question.Score);
            var order = parts.Select(part => question.Answers[Enumerable.Range(0, 4).Single(index => cards[index].Matches(part))]).ToList();
            Assert.Equal(order, question.Order);
            Assert.Same(order[0], question.Correct);
            Assert.NotEqual("ABCD", string.Concat(order.Select(answer => answer.Title)));
            Assert.Equal($"Kolejność: {string.Join(", ", order.Select(answer => answer.Title))}.", question.Explanation);
            for (var place = 0; place < 4; place++)
            {
                Assert.Equal(Reader.GetKeys(parts[place]), Reader.GetKeys(Reader.GetPart(question, $"{place + 1}.")));
            }

            foreach (var (answer, card) in question.Answers.Zip(cards))
            {
                var solution = Assert.Single(SheetReader.Read(answer.Solution));
                Assert.Equal((string.Empty, card.Title), (card.Caption, solution.Caption));
                Assert.Equal(card.Keys, solution.Keys);
            }
        }

        // Kolejności są różne, więc nie da się ich nauczyć
        Assert.True(questions.Select(question => question.Explanation).Distinct().Count() > 10);
    }

    // ---- Takie same czy różne? ----

    [Theory]
    [InlineData(2, null)]
    [InlineData(3, null)]
    [InlineData(4, null)]
    [InlineData(5, null)]
    [InlineData(6, null)]
    [InlineData(3, "od innej nuty")]
    [InlineData(6, "od tej samej nuty")]
    public void Chords_are_compared_by_kind(int classNumber, string? setting)
    {
        var isSameStart = setting is null ? classNumber <= 3 : setting == "od tej samej nuty";
        foreach (var bass in new[] { false, true })
        {
            var exercise = new SameOrDifferentExercise(new Random(classNumber));
            var questions = Ask.Questions(exercise, classNumber, Count, setting, bass: bass);
            foreach (var question in questions)
            {
                Assert.Equal(new[] { "takie same", "różne" }, question.Answers.Select(answer => answer.Title));
                Assert.Null(question.Sheet);
                AssertReadable(question.Solution, bass);
                var chords = SheetReader.Read(question.Solution);
                Assert.Equal(2, chords.Count);
                Assert.All(chords, chord => Assert.Equal(chord.Title, chord.Caption));
                Assert.True(chords[0].Matches(Reader.GetPart(question, "Pierwszy")));
                Assert.True(chords[1].Matches(Reader.GetPart(question, "Drugi")));
                var parts = Split(question.Score);
                Assert.Equal(chords.SelectMany(chord => chord.Keys), parts.SelectMany(part => part.OrderBy(tone => tone.Start).Select(tone => tone.MidiKey)));

                Assert.DoesNotContain(chords, chord => chord.Title.Contains('6'));
                var isSame = chords[0].Title == chords[1].Title;
                Assert.Equal(isSame ? "takie same" : "różne", question.Correct.Title);
                var (first, second) = (SheetReader.GetName(chords[0].Title), SheetReader.GetName(chords[1].Title));
                Assert.Equal(isSame ? $"Oba to {first}." : $"Pierwszy to {first}, a drugi to {second}.", question.Explanation);
                Assert.Equal(isSameStart, HaveSameStart(chords));
            }

            Assert.All(questions.Chunk(10), ten => Assert.Equal(5, ten.Count(question => question.Correct.Title == "takie same")));
        }
    }

    // ---- Ile razy? ----

    [Theory]
    [MemberData(nameof(Classes))]
    public void Interval_is_counted_in_the_whole_melody(int classNumber, bool bass)
    {
        var exercise = new HowManyExercise(new Random(classNumber));
        var most = classNumber <= 3 ? 3 : 4;
        var (from, to) = Ask.Class(classNumber).GetRange(bass);
        var questions = Ask.Questions(exercise, classNumber, 2 * Count, bass: bass);
        foreach (var question in questions)
        {
            var symbol = question.Text.Split('(', ')')[1];
            var keys = Reader.GetKeys(question.Score);
            Assert.Equal(2 * most + 1, keys.Count);
            var semitones = symbol switch
            {
                "2>" => 1, "2" => 2, "3>" => 3, "3" => 4, "4" => 5, "4< 5>" => 6, "5" => 7, "6>" => 8, "6" => 9, "7" => 10, "7<" => 11, "8" => 12,
                _ => throw new InvalidOperationException(symbol)
            };
            var places = Enumerable.Range(0, keys.Count - 1).Where(index => Math.Abs(keys[index + 1] - keys[index]) == semitones).ToList();
            Assert.InRange(places.Count, 1, most);
            Assert.Equal($"{places.Count}", question.Correct.Title);
            Assert.Equal(Enumerable.Range(1, most).Select(number => $"{number}"), question.Answers.Select(answer => answer.Title));
            Assert.EndsWith($"({symbol}) jest tu {places.Count} {(places.Count == 1 ? "raz" : "razy")}.", question.Explanation);
            Assert.DoesNotContain(keys.Zip(keys.Skip(1)), pair => pair.First == pair.Second);

            // W rozwiązaniu podpisane i pokolorowane są dokładnie te miejsca
            var row = Reader.GetRow(question);
            var notes = Reader.GetNotes(row);
            Assert.Equal(keys, Reader.GetKeys(notes));
            Assert.Equal(places, Enumerable.Range(0, notes.Count).Where(index => notes[index].Caption!.Length > 0));
            Assert.All(places, index => Assert.EndsWith(keys[index + 1] > keys[index] ? "↑" : "↓", notes[index].Caption));
            Assert.Equal(places.Concat(places.Select(index => index + 1)).Distinct().Order(), Enumerable.Range(0, notes.Count).Where(index => notes[index].Color is not null));

            // Melodia jest z gamy naturalnej i mieści się w głosie
            Assert.All(notes, note => Assert.InRange(note.Note.Number, from, to));
            Assert.All(keys, key => Assert.Contains(Textbook.AboveTonic(row.Tonality, key), Textbook.GetNaturalScale(row.Tonality)));
        }

        // Każda liczba jest tak samo częsta
        Assert.All(questions.GroupBy(question => question.Correct.Title), group => Assert.Equal(2 * Count / most, group.Count()));
        Assert.Equal(Ask.GetTopics(exercise, classNumber).Count(topic => topic.IsSelected), questions.Select(question => question.Asked).Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(Classes))]
    public void Chord_is_counted_among_others(int classNumber, bool bass)
    {
        var exercise = new HowManyExercise(new Random(classNumber));
        var most = classNumber <= 3 ? 3 : 4;
        foreach (var question in Ask.Questions(exercise, classNumber, Count, "akordy", bass: bass))
        {
            AssertReadable(question.Solution, bass);
            var chords = SheetReader.Read(question.Solution);
            Assert.Equal(most + 1, chords.Count);
            Assert.All(chords, chord => Assert.Equal((true, chord.Title), (chord.IsTogether, chord.Caption)));
            Assert.Equal(chords.Select(chord => chord.Keys), Reader.GetChords(question.Score));

            var asked = Assert.Single(chords.Select(chord => chord.Title).Distinct(), title => question.Text.EndsWith($" {SheetReader.GetName(title)}?"));
            var count = chords.Count(chord => chord.Title == asked);
            Assert.Equal($"{count}", question.Correct.Title);
            Assert.Contains($" jest tu {count} raz", question.Explanation);
            Assert.All(chords, chord => Assert.All(chord.Notes, note => Assert.Equal(chord.Title == asked, note.Color is not null)));
            Assert.Equal(chords.Count, chords.Select(chord => chord.Keys[0]).Distinct().Count());
        }
    }

    // Jeden zaznaczony interwał albo akord wystarczy, bo wokół i tak są inne
    [Theory]
    [InlineData("interwały w melodii", "3")]
    [InlineData("akordy", "dur")]
    public void One_topic_is_enough_for_counting(string setting, string topic)
    {
        Assert.Equal(1, new HowManyExercise().MinTopics);
        var questions = Ask.Questions(new HowManyExercise(new Random(1)), 3, 12, setting, new[] { topic });
        Assert.Equal(new[] { "1", "2", "3" }, questions.Select(question => question.Correct.Title).Distinct().Order());
        Assert.Single(questions.Select(question => question.Asked).Distinct());
    }

    // ---- Lista „Pytaj o” i ustawienia ----

    [Theory]
    [InlineData(2, "interwały trójdźwięki")]
    [InlineData(3, "interwały trójdźwięki gamy")]
    [InlineData(6, "interwały trójdźwięki gamy")]
    public void Scales_come_in_class_three(int classNumber, string expected)
    {
        foreach (var exercise in new ComparisonExercise[] { new TrueOrFalseExercise(), new WhichNotationExercise() })
        {
            var setting = exercise.GetSetting(Ask.Class(classNumber));
            Assert.Equal(expected, string.Join(" ", setting!.Items.Select(item => item.Name)));
            Assert.Equal("interwały", setting.Default.Name);
        }
    }

    // Lista pamięta zaznaczenia według kodów, więc trójdźwięk durowy i gama durowa nie mogą mieć tego samego
    [Fact]
    public void Topics_of_every_material_have_their_own_codes()
    {
        var exercise = new TrueOrFalseExercise();
        var codes = new[] { "interwały", "trójdźwięki", "gamy" }.SelectMany(setting => Ask.GetTopics(exercise, 6, setting)).Select(topic => topic.Code).ToList();
        Assert.Equal(codes.Count, codes.Distinct().Count());
    }

    // Pryma brzmiąca razem to jeden dźwięk, więc nie słychać, że są dwa
    [Fact]
    public void Unison_is_never_played_together()
    {
        var examples = Ask.Questions(new SoundOrderExercise(new Random(8)), 3, 2 * Count, "interwały")
            .SelectMany(question => question.Answers)
            .Select(answer => Assert.Single(SheetReader.Read(answer.Sheet)))
            .ToList();
        Assert.Contains(examples, example => example.IsTogether);
        var unisons = examples.Where(example => example.Keys.Distinct().Count() == 1).ToList();
        Assert.NotEmpty(unisons);
        Assert.All(unisons, example => Assert.False(example.IsTogether));
    }

    // Uczeń klas 2 i 3 nie zna jeszcze grania w dół
    [Fact]
    public void Descending_examples_start_in_class_four()
    {
        Assert.Equal(new[] { false, true }, new[] { 3, 4 }.Select(classNumber => Ask.Questions(new WhichNotationExercise(new Random(5)), classNumber, Count, "trójdźwięki")
            .Select(question => SheetReader.Read(question.Correct.Sheet)[0])
            .Any(chord => !chord.IsTogether && chord.Keys[0] > chord.Keys[1])));
    }
}
