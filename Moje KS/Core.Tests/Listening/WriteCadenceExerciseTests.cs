using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Listening;

/// <summary>Zadania, w których uczeń zapisuje usłyszaną kadencję.</summary>
[DisplayName("24. Zapisywanie kadencji")]
public sealed class WriteCadenceExerciseTests
{
    internal const string Functions = "same funkcje";
    internal const string BassLine = "bas";
    internal const string TopLine = "najwyższy głos";
    internal const string Chords = "brakujące akordy";

    private static readonly string[] AllTopics = { "mała", "wielka", "zawieszona", "plagalna", "zwodnicza" };

    private readonly WriteCadenceExercise _exercise = new(new Random(5));

    public static TheoryData<string> Settings => new(Functions, BassLine, TopLine, Chords);

    private BuildTask Create(string setting, string key, int classNumber = 6, params string[] topics) =>
        Ask.Tasks(_exercise, classNumber, 1, setting, topics.Length == 0 ? AllTopics : topics, Textbook.GetKey(key))[0];

    /// <summary>Zadanie, którego kolejne funkcje są takie jak podane, np. „T S D7 T”.</summary>
    private BuildTask Find(string setting, string key, string functions, int classNumber = 6) =>
        Enumerable.Range(0, 500).Select(_ => Create(setting, key, classNumber)).First(task => Listen(task) == functions);

    private static IReadOnlyList<IReadOnlyList<int>> GetHeard(BuildTask task) => Reader.GetChords(task.Heard!);

    /// <summary>Usłyszane funkcje, np. „T S D7 T”, rozpoznane po samych dźwiękach.</summary>
    private static string Listen(BuildTask task) => string.Join(" ", GetHeard(task).Select(chord => Textbook.RecognizeFunction(task.Tonality, chord) ?? "?"));

    private static string[] GetSymbols(BuildTask task) => Listen(task).Split(' ')
        .Select(name => (task.Tonality.IsMajor || name.StartsWith('D') ? string.Empty : "°") + name).ToArray();

    private static int GetKey(BuildSlot slot) => Assert.Single(slot.Notes).MidiKey;

    // ---- Materiał ----

    [Theory]
    [InlineData("mała", "doskonała mała", "T D D T, T D D7 T, T T D T, T T D7 T")]
    [InlineData("wielka", "doskonała wielka", "T S D T, T S D7 T")]
    [InlineData("zawieszona", "zawieszona", "T S S D, T S T D, T T S D")]
    [InlineData("plagalna", "plagalna", "T S S T, T T S T")]
    [InlineData("zwodnicza", "zwodnicza", "T S D TVI, T S D7 TVI, T T D TVI, T T D7 TVI")]
    public void Cadence_sounds_like_its_name(string topic, string name, string progressions)
    {
        var tasks = Ask.Tasks(_exercise, 6, 60, topics: new[] { topic });
        Assert.Equal(progressions, string.Join(", ", tasks.Select(Listen).Distinct().Order(StringComparer.Ordinal)));
        Assert.All(tasks, task => Assert.Equal(
            $"To kadencja {name} w {task.Tonality}: {string.Join(" – ", GetSymbols(task))}.", task.Explanation));
    }

    [Theory]
    [InlineData(5, "mała, wielka, zawieszona", "T S D D7")]
    [InlineData(6, "mała, wielka, zawieszona, plagalna, zwodnicza", "T S D D7 TVI")]
    public void Material_grows_with_the_class(int classNumber, string topics, string palette)
    {
        var selected = Ask.GetTopics(_exercise, classNumber).Where(topic => topic.IsSelected).Select(topic => topic.Title);
        Assert.Equal(topics, string.Join(", ", selected));
        Assert.Equal(Functions, _exercise.GetSetting(Ask.Class(classNumber)).Default.Name);
        var task = Ask.Tasks(_exercise, classNumber, 1, tonality: Textbook.GetKey("F-dur"))[0];
        Assert.Equal(palette, string.Join(" ", task.Symbols.Select(symbol => symbol.Text)));
    }

    // Kto w klasie 5 sam zaznaczy kadencję zwodniczą, musi mieć też jej odpowiedź
    [Fact]
    public void Sixth_degree_is_offered_whenever_it_can_sound()
    {
        var task = Create(Functions, "a-moll", 5, "zwodnicza");
        Assert.Equal("°T °S D D7 °TVI", string.Join(" ", task.Symbols.Select(symbol => symbol.Text)));
        Assert.Equal("tonika subdominanta dominanta dominanta septymowa tonika VI stopnia", string.Join(" ", task.Symbols.Select(symbol => symbol.Name)));
    }

    // Każda tonacja, ustawienie i kadencja: rozwiązanie da się wpisać i brzmi tak jak zadanie
    [Theory]
    [MemberData(nameof(Settings))]
    public void Solution_can_be_written_and_sounds_like_the_example(string setting)
    {
        foreach (var classNumber in new[] { 5, 6 })
        {
            foreach (var tonality in _exercise.GetTonalities(Ask.Class(classNumber)))
            {
                foreach (var topic in AllTopics)
                {
                    foreach (var task in Ask.Tasks(_exercise, classNumber, 2, setting, new[] { topic }, tonality))
                    {
                        var answer = Writer.Write(task);
                        Assert.Equal(0, answer.MissingCount);
                        var check = answer.Check();
                        Assert.True(check.IsRight, task.Explanation);
                        Assert.All(task.CreateResults(check), result => Assert.Equal((1, 1, null), (result.Right, result.Total, result.Given)));
                        Assert.Equal(GetHeard(task).Count, task.Slots.Count / (task.IsGrandStaff ? 2 : 1));
                        Assert.Equal(GetHeard(task), Reader.GetChords(Assert.IsType<SheetChordsRow>(Assert.Single(task.CreateSolution()))));
                        Assert.Equal(task.Heard, task.CreateScore());
                        var own = Reader.GetChords(task.CreateOwnScore!(answer));
                        Assert.Equal(setting is BassLine ? GetHeard(task).Select(chord => (IReadOnlyList<int>)new[] { chord[0] })
                            : setting is TopLine ? GetHeard(task).Select(chord => (IReadOnlyList<int>)new[] { chord[^1] })
                            : GetHeard(task), own);
                    }
                }
            }
        }
    }

    // ---- Same funkcje ----

    [Fact]
    public void Functions_are_written_under_the_chords() => Assert.All(Ask.Tasks(_exercise, 6, 40, Functions), task =>
    {
        var symbols = GetSymbols(task);
        Assert.Equal((8, true, true), (task.Slots.Count, task.IsGrandStaff, task.ShowsWhole));
        Assert.Equal(new[] { null, null, null, symbols[1], null, symbols[2], null, symbols[3] }, task.Slots.Select(slot => slot.Symbol));

        // Pierwszy akord jest podany razem z nutami, a reszta niczego nie zdradza
        Assert.Equal(symbols[0], task.Slots[1].Caption);
        Assert.Equal(GetHeard(task)[0], task.Slots[1].Notes.Concat(task.Slots[0].Notes).Select(note => note.MidiKey));
        Assert.All(task.Slots.Skip(2), slot => Assert.True(slot.Notes.Count == 0 && slot.Caption.Length == 0));
        Assert.Equal(3, new BuildAnswer(task).MissingCount);
        Assert.DoesNotContain(new BuildAnswer(task).CreateRows(true).Cast<SheetSlotsRow>().SelectMany(row => row.Slots), slot => slot.Caption is "D" or "D7");
    });

    [Fact]
    public void Wrong_function_is_explained_by_the_bass()
    {
        var task = Find(Functions, "C-dur", "T S D T");
        Assert.Equal("Akord 2 to nie TVI: TVI ma w basie VI stopień gamy. Posłuchaj samego basu.", Explain("TVI", "D", "T"));
        Assert.Equal("Akord 3 to nie S: S ma w basie IV stopień gamy. Posłuchaj samego basu.", Explain("S", "S", "T"));
        Assert.Equal("W akordzie 3 dominanta się zgadza. Posłuchaj jeszcze raz, czy ma septymę.", Explain("S", "D7", "T"));
        Assert.Equal("Akord 4 to nie D7: D7 ma w basie V stopień gamy. Posłuchaj samego basu.", Explain("S", "D", "D7"));
        task = Find(Functions, "a-moll", "T S D T");
        Assert.Equal("Akord 2 to nie °T: °T ma w basie I stopień gamy. Posłuchaj samego basu.", Explain("°T", "D", "°T"));

        string Explain(params string[] symbols) => task.Explain(Sign(task, symbols).Check());
    }

    private static BuildAnswer Sign(BuildTask task, params string?[] symbols)
    {
        var answer = new BuildAnswer(task);
        for (var index = 0; index < symbols.Length; index++)
        {
            if (symbols[index] is { } symbol)
            {
                Writer.Sign(answer, 2 * index + 3, symbol);
            }
        }

        return answer;
    }

    [Fact]
    public void Results_say_what_was_confused_with_what()
    {
        var task = Find(Functions, "a-moll", "T S D7 T");
        var results = task.CreateResults(Sign(task, "°S", "D", "°TVI").Check());
        Assert.Equal(
            new[] { ("subdominanta", null, 1), ("dominanta septymowa", "dominanta", 0), ("tonika", "tonika VI stopnia", 0) },
            results.Select(result => (result.Asked, result.Given, result.Right)));

        // Bez podpisu wiadomo tylko, że odpowiedzi nie było
        Assert.Equal(new[] { (1, 1), (0, 1), (0, 1) }, task.CreateResults(Sign(task, "°S").Check()).Select(result => (result.Right, result.Total)));
    }

    [Fact]
    public void Own_version_plays_the_written_functions()
    {
        var task = Find(Functions, "e-moll", "T S D7 T");
        var heard = GetHeard(task);
        var own = Reader.GetChords(task.CreateOwnScore!(Sign(task, "D", "D7", "°TVI")));
        Assert.Equal("T D D7 TVI", string.Join(" ", own.Select(chord => Textbook.RecognizeFunction(task.Tonality, chord))));

        // Dobry akord brzmi dokładnie tak samo
        Assert.Equal(new[] { heard[0], heard[2] }, new[] { own[0], own[2] });

        // Niepodpisany akord to przerwa, a następny brzmi o swoim czasie
        var starts = task.Heard!.Select(tone => tone.Start).Distinct().ToList();
        Assert.Equal(
            new[] { starts[0], starts[2] }, task.CreateOwnScore!(Sign(task, null, "D7")).Select(tone => tone.Start).Distinct());
    }

    // ---- Jeden głos ----

    [Fact]
    public void Bass_is_the_lowest_voice() => Assert.All(Ask.Tasks(_exercise, 6, 40, BassLine), task =>
    {
        Assert.Equal(GetHeard(task).Select(chord => chord[0]), task.Slots.Select(GetKey));
        Assert.Equal((true, false, 4, 3), (task.Bass, task.IsGrandStaff, task.Slots.Count, new BuildAnswer(task).MissingCount));
        Assert.Equal(task.Slots[0].Notes, task.Slots[0].Given);

        // Funkcje następnych akordów podałyby bas
        Assert.Equal(new[] { GetSymbols(task)[0], "", "", "" }, task.Slots.Select(slot => slot.Caption));
        Assert.Equal(task.Slots.Select(GetKey), Reader.GetKeys(Assert.Single(task.Aids).Score));
        Assert.Equal("Sam bas", task.Aids[0].Label);
        Assert.All(task.Slots, slot => Assert.InRange(slot.Notes[0].Number, task.Range.From, task.Range.To));
    });

    [Fact]
    public void Top_line_is_the_highest_voice_over_the_functions() => Assert.All(Ask.Tasks(_exercise, 6, 40, TopLine), task =>
    {
        Assert.Equal(GetHeard(task).Select(chord => chord[^1]), task.Slots.Select(GetKey));
        Assert.Equal((false, false, 3), (task.Bass, task.IsGrandStaff, new BuildAnswer(task).MissingCount));
        Assert.Equal(GetSymbols(task), task.Slots.Select(slot => slot.Caption));
        Assert.Equal(task.Slots.Select(GetKey), Reader.GetKeys(Assert.Single(task.Aids).Score));
        Assert.Equal("Sam górny głos", task.Aids[0].Label);
        Assert.All(task.Slots, slot => Assert.InRange(slot.Notes[0].Number, task.Range.From, task.Range.To));
    });

    // Niski dźwięk basu słychać razem z alikwotami, więc oktawę łatwo pomylić
    [Fact]
    public void Octave_matters_only_in_the_top_line()
    {
        const int octave = 7;
        var bass = Find(BassLine, "C-dur", "T S D T");
        Assert.True(Shift(bass).IsRight);
        var top = Find(TopLine, "C-dur", "T S D T");
        Assert.Equal(new[] { true, false, true, true }, Shift(top).Slots.Select(slot => slot.IsRight));

        BuildCheck Shift(BuildTask task) => Writer.Write(task, (slot, notes) => slot != 1 ? notes : notes
            .Select(note => note.Number + octave <= task.Range.To ? note.Number + octave : note.Number - octave)
            .Select(number => new MusicNote(number, notes[0].ChromaticSign)).ToList()).Check();
    }

    [Fact]
    public void Wrong_voice_is_explained()
    {
        var bass = Find(BassLine, "C-dur", "T S D T");
        Assert.Equal("W akordzie 2 bas jest inny. Bas w T to I stopień gamy, w S – IV, w D i D7 – V, a w TVI – VI.", Explain(bass, 1, 1));
        bass = Create(BassLine, "C-dur", 5, "wielka");
        Assert.Equal("W akordzie 3 bas jest inny. Bas w T to I stopień gamy, w S – IV, a w D i D7 – V.", Explain(bass, 2, 1));

        var top = Find(TopLine, "a-moll", "T S D7 T");
        Assert.Equal("W akordzie 2 najwyższy głos jest inny. °S składa się z IV, VI i I stopnia gamy.", Explain(top, 1, 1));
        Assert.Equal("W akordzie 3 najwyższy głos jest inny. D7 składa się z V, VII, II i IV stopnia gamy.", Explain(top, 2, 1));

        // Podwyższony VII stopień bez krzyżyka
        var leading = Enumerable.Range(0, 200).Select(_ => Create(TopLine, "a-moll", 6, "wielka")).First(task => task.Slots[2].Notes[0].ChromaticSign == "sharp");
        var answer = Writer.Write(leading, (slot, notes) => slot == 2 ? new[] { new MusicNote(notes[0].Number) } : notes);
        Assert.StartsWith("W akordzie 3 miejsce jest dobre, a znak nie. Gama a-moll nie ma znaków, a w odmianie harmonicznej", leading.Explain(answer.Check()));

        string Explain(BuildTask task, int wrong, int step) =>
            task.Explain(Writer.Write(task, (slot, notes) => slot == wrong ? new[] { new MusicNote(notes[0].Number + step) } : notes).Check());
    }

    [Theory]
    [InlineData(BassLine, "bas kadencji")]
    [InlineData(TopLine, "najwyższy głos kadencji")]
    public void Every_note_of_the_voice_counts(string setting, string name)
    {
        var task = Find(setting, "C-dur", "T S D T");
        var check = Writer.Write(task, (slot, notes) => slot == 2 ? new[] { new MusicNote(notes[0].Number + 1) } : notes).Check();
        Assert.Equal(new[] { (name, 1), (name, 0), (name, 1) }, task.CreateResults(check).Select(result => (result.Asked!, result.Right)));
    }

    // ---- Brakujące akordy ----

    [Theory]
    [InlineData(5, "1")]
    [InlineData(6, "1, 2")]
    public void Missing_chords_can_be_worked_out(int classNumber, string expectedCounts)
    {
        var counts = new List<int>();
        var places = new HashSet<int>();
        Assert.All(Ask.Tasks(_exercise, classNumber, 300, Chords, AllTopics), task =>
        {
            var count = task.Slots.Count(slot => slot is { Bass: false, IsEditable: true });
            counts.Add(count);
            var text = $"Posłuchaj kadencji i zapisz {(count == 1 ? "brakujący akord" : "dwa brakujące akordy")}.";
            Assert.Equal((text, false, true), (task.Text, task.ShowsWhole, task.IsGrandStaff));
            var (heard, symbols) = (GetHeard(task), GetSymbols(task));
            for (var index = 0; index < 4; index++)
            {
                var (upper, bass) = (task.Slots[2 * index], task.Slots[2 * index + 1]);
                Assert.Equal((false, true, "", symbols[index]), (upper.Bass, bass.Bass, upper.Caption, bass.Caption));
                Assert.Equal(heard[index], bass.Notes.Concat(upper.Notes).Select(note => note.MidiKey));
                Assert.Equal(upper.NeededCount > 0, bass.NeededCount > 0);
                if (upper.NeededCount > 0)
                {
                    places.Add(index);

                    // Trzy różne dźwięki na górze i wszystkie składniki razem z basem
                    Assert.Equal(3, heard[index].Skip(1).Select(key => key % 12).Distinct().Count());
                    Assert.Equal(symbols[index] == "D7" ? 4 : 3, heard[index].Select(key => key % 12).Distinct().Count());
                    Assert.Equal((3, 1), (upper.NeededCount, bass.NeededCount));
                }
            }
        });
        Assert.Equal(expectedCounts, string.Join(", ", counts.Distinct().Order()));

        // Jeden akord zamiast dwóch zdarza się w klasie 6 rzadko
        Assert.True(classNumber == 5 || counts.Count(count => count == 1) < 40);
        Assert.Equal(new[] { 1, 2, 3 }, places.Order());
    }

    [Fact]
    public void Wrong_chord_is_explained()
    {
        var task = Enumerable.Range(0, 500).Select(_ => Create(Chords, "a-moll", 6, "wielka"))
            .First(item => Listen(item) == "T S D T" && item.Slots[2].IsEditable && item.Slots[4].IsEditable);
        Assert.Equal("°S składa się z IV, VI i I stopnia gamy.", Explain((slot, notes) => slot == 2 ? notes.Select(note => new MusicNote(note.Number + 1)).ToList() : notes));
        Assert.Equal("°S ma w basie IV stopień gamy.", Explain((slot, notes) => slot == 3 ? new[] { new MusicNote(notes[0].Number + 1) } : notes));
        Assert.StartsWith(
            "W akordzie D miejsca są dobre, a znaki nie. Gama a-moll nie ma znaków", Explain((slot, notes) => slot == 4 ? notes.Select(note => new MusicNote(note.Number)).ToList() : notes));

        // Najniższa nuta oktawę wyżej: te same dźwięki, ale na górze jest inny
        Assert.Equal("°S ma dobre dźwięki, ale w innej kolejności. Posłuchaj, który jest na górze.", Explain((slot, notes) => slot != 2 ? notes
            : notes[0].Number + 7 <= 34 ? notes.Skip(1).Append(new MusicNote(notes[0].Number + 7)).ToList()
            : notes.SkipLast(1).Prepend(new MusicNote(notes[2].Number - 7)).ToList()));

        string Explain(Func<int, IReadOnlyList<MusicNote>, IReadOnlyList<MusicNote>> change) => task.Explain(Writer.Write(task, change).Check());
    }

    [Fact]
    public void Each_missing_chord_is_one_answer()
    {
        var task = Create(Chords, "C-dur");
        var first = task.Slots.ToList().FindIndex(slot => slot.IsEditable);

        // Zły bas to też zły akord
        var check = Writer.Write(task, (slot, notes) => slot == first + 1 ? new[] { new MusicNote(notes[0].Number == 9 ? 10 : notes[0].Number - 1) } : notes).Check();
        Assert.Equal(new[] { ("akord w kadencji", 0), ("akord w kadencji", 1) }, task.CreateResults(check).Select(result => (result.Asked!, result.Right)));
    }

    [Fact]
    public void Only_the_bass_of_a_missing_chord_can_be_in_another_octave()
    {
        var task = Enumerable.Range(0, 300).Select(_ => Create(Chords, "C-dur"))
            .First(item => item.Slots.Any(slot => slot is { Bass: true, IsEditable: true } && slot.Notes[0].Number is >= 16 or <= 13 && slot.IsEditable));
        var index = task.Slots.ToList().FindIndex(slot => slot is { Bass: true, IsEditable: true } && slot.Notes[0].Number is >= 16 or <= 13 && slot.IsEditable);
        Assert.True(Writer.Write(task, (slot, notes) => slot != index ? notes
            : new[] { new MusicNote(notes[0].Number + (notes[0].Number > 14 ? -7 : 7)) }).Check().IsRight);
        Assert.All(task.Slots.Where(slot => slot.IsEditable), slot => Assert.Equal(slot.Bass == true ? BuildOctaves.Any : BuildOctaves.Exact, slot.Octaves));
    }

    [Fact]
    public void Both_outer_voices_can_be_heard_alone()
    {
        var task = Create(Chords, "D-dur");
        Assert.Equal(new[] { "Sam górny głos", "Sam bas" }, task.Aids.Select(part => part.Label));
        Assert.Equal(GetHeard(task).Select(chord => chord[^1]), Reader.GetKeys(task.Aids[0].Score));
        Assert.Equal(GetHeard(task).Select(chord => chord[0]), Reader.GetKeys(task.Aids[1].Score));

        // Tak samo szybko jak całość
        Assert.All(task.Aids, part => Assert.Equal(task.Heard!.Select(tone => tone.Start).Distinct(), part.Score.Select(tone => tone.Start)));
    }

    // ---- Zapis ----

    [Fact]
    public void Two_staves_stand_one_above_the_other()
    {
        var task = Create(Chords, "Es-dur");
        var rows = new BuildAnswer(task).CreateRows(isEditable: true).Cast<SheetSlotsRow>().ToList();
        Assert.Equal(new[] { (SheetGrandStaff.Upper, false), (SheetGrandStaff.Lower, true) }, rows.Select(row => (row.Staff, row.Bass)));
        Assert.All(rows, row => Assert.Equal((4, "Es-dur", SheetBarLine.Final), (row.Slots.Count, row.Tonality.Name, row.Slots[^1].EndLine)));
        for (var index = 0; index < 8; index++)
        {
            Assert.Equal(task.Slots[index].IsEditable ? index : null, rows[index % 2].Slots[index / 2].Index);
        }
    }

    [Fact]
    public void Notes_stay_within_their_staff()
    {
        var task = Create(Chords, "C-dur");
        var slot = task.Slots.ToList().FindIndex(item => item.IsEditable);
        var answer = new BuildAnswer(task);
        Assert.Null(answer.Place(slot, 50));
        Assert.Null(answer.Place(slot, 2));
        Assert.Null(answer.Place(slot + 1, 50));
        Assert.Equal(new[] { 20, 34 }, answer.Notes[slot].Select(note => note.Number));
        Assert.Equal(20, Assert.Single(answer.Notes[slot + 1]).Number);
        Assert.Equal("Dalej nie ma już miejsca na nutę.", answer.Move(1));
    }

    [Fact]
    public void Functions_are_entered_one_after_another()
    {
        var task = Find(Functions, "C-dur", "T S D T");
        var answer = new BuildAnswer(task);
        Assert.Equal((3, 3, false), (answer.ActiveSlot, answer.MissingCount, answer.IsStarted));
        Assert.Null(answer.SetSymbol("S"));
        Assert.Equal((5, 2, true, true, false), (answer.ActiveSlot, answer.MissingCount, answer.IsStarted, answer.HasEntries, answer.HasNotes));

        // Akord wybiera kliknięcie w dowolną z dwóch pięciolinii
        Assert.Null(answer.Place(6, 30));
        Assert.Equal(7, answer.ActiveSlot);
        Assert.Null(answer.SetSymbol("T"));
        Assert.Equal(5, answer.ActiveSlot);
        Assert.Null(answer.SetSymbol("D"));
        Assert.Equal((null, 0), (answer.ActiveSlot, answer.MissingCount));
        Assert.StartsWith("Wszystkie akordy są podpisane.", answer.SetSymbol("D"));
        Assert.Equal("Ten akord jest już podpisany.", answer.Place(0, 30));
        Assert.True(answer.Check().IsRight);
        Assert.All(answer.Notes.Skip(2), Assert.Empty);
    }

    [Fact]
    public void Functions_can_be_removed_and_corrected()
    {
        var task = Find(Functions, "C-dur", "T S D T");
        var answer = Sign(task, "S", "D", null);
        answer.Remove();
        Assert.Equal(("S", null, 5), (answer.GetSymbol(3), answer.GetSymbol(5), answer.ActiveSlot));
        Assert.Null(answer.Place(3, 0));
        answer.Remove();
        answer.Remove();
        Assert.Equal((false, 3), (answer.HasEntries, answer.ActiveSlot));

        answer = Sign(task, "S", "D", "T");
        Assert.Null(answer.Place(5, 0));
        answer.Remove();
        Assert.Equal(("S", null, "T"), (answer.GetSymbol(3), answer.GetSymbol(5), answer.GetSymbol(7)));

        // Nic nie zostało przed wybranym miejscem, więc znika to, co jest dalej
        answer = Sign(task, null, "D");
        Assert.Null(answer.Place(3, 0));
        answer.Remove();
        Assert.False(answer.HasEntries);

        answer = Sign(task, "S", "D", "T");
        answer.Clear();
        Assert.Equal((false, 3, 3), (answer.IsStarted, answer.ActiveSlot, answer.MissingCount));
    }

    [Fact]
    public void Arrows_move_between_the_chords()
    {
        var answer = new BuildAnswer(Find(Functions, "C-dur", "T S D T"));
        var visited = new List<int?>();
        foreach (var step in new[] { 1, 1, 1, -1, -1, -1 })
        {
            answer.MoveSelection(step);
            visited.Add(answer.ActiveSlot);
        }

        Assert.Equal(new int?[] { 5, 7, 7, 5, 3, 3 }, visited);
        answer = Sign(Find(Functions, "C-dur", "T S D T"), "S", "D", "T");
        answer.MoveSelection(-1);
        Assert.Equal(7, answer.ActiveSlot);
    }

    [Fact]
    public void Note_buttons_explain_that_there_are_no_notes()
    {
        var answer = new BuildAnswer(Find(Functions, "C-dur", "T S D T"));
        foreach (var hint in new[] { answer.Enter('c'), answer.SetSign("sharp"), answer.Move(1), answer.ChangeSign(1) })
        {
            Assert.StartsWith("Tu nie piszesz nut.", hint);
        }

        Assert.False(answer.IsStarted);
    }

    [Fact]
    public void Functions_have_the_colour_of_the_answer()
    {
        var task = Find(Functions, "C-dur", "T S D T");
        var answer = Sign(task, "S", "S", null);
        Assert.Equal(new[] { ("T", null), ("S", "#1257A8"), ("S", "#1257A8"), ("?", null) }, GetCaptions(isEditable: true));
        Assert.Equal(("", null), GetCaptions(isEditable: false)[3]);
        answer.Check();
        Assert.Equal(new[] { null, EarSheet.Right, EarSheet.Wrong, null }, GetCaptions(isEditable: true).Select(caption => caption.Color));

        // Poprawia się od pierwszej pomyłki, a poprawiona funkcja nie ma jeszcze oceny
        Assert.Equal(5, answer.ActiveSlot);
        answer.SetSymbol("D");
        Assert.Equal(("D", "#1257A8"), GetCaptions(isEditable: true)[2]);

        IReadOnlyList<(string Text, string? Color)> GetCaptions(bool isEditable) => ((SheetSlotsRow)answer.CreateRows(isEditable)[1])
            .Slots.Select(slot => (slot.Caption, slot.CaptionColor)).ToList();
    }

    [Fact]
    public void Chosen_chord_is_marked_on_both_staves()
    {
        var answer = new BuildAnswer(Find(Functions, "C-dur", "T S D T"));
        var rows = answer.CreateRows(isEditable: true).Cast<SheetSlotsRow>().ToList();
        Assert.All(rows, row =>
        {
            Assert.Null(row.Slots[0].Background);
            Assert.NotEqual(row.Slots[1].Background, row.Slots[2].Background);
            Assert.Equal(row.Slots[2].Background, row.Slots[3].Background);
        });
        Assert.Equal(rows[0].Slots.Select(slot => slot.Background), rows[1].Slots.Select(slot => slot.Background));
        Assert.All(answer.CreateRows(isEditable: false).Cast<SheetSlotsRow>().SelectMany(row => row.Slots), slot => Assert.Equal((null, null), (slot.Index, slot.Background)));
    }
}
