using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Theory;

/// <summary>Wpisywanie i poprawianie nut na pięciolinii.</summary>
[DisplayName("7. Zbuduj na pięciolinii: pisanie")]
public sealed class BuildAnswerTests
{
    private static readonly Tonality CMajor = Textbook.GetKey("C-dur");

    // Miejsca bez kresek między nimi, każde na jedną nutę; w pierwszym stoi podane c razkreślne
    private static BuildTask CreateMelody(string key = "C-dur", BuildSigns signs = BuildSigns.Given, bool hasDoubleSigns = false, params int[] numbers)
    {
        var tonality = Textbook.GetKey(key);
        var notes = numbers.Select(number => new MusicNote(number, tonality.KeySignFor(new MusicNote(number)))).ToList();
        return new BuildTask("Zadanie.", "Wskazówka.", "Rozwiązanie.", tonality, Bass: false, notes.Select((note, index) => new BuildSlot(new[] { note })
        {
            Given = index == 0 ? new[] { note } : Array.Empty<MusicNote>()
        }).ToList())
        {
            Signs = signs, HasDoubleSigns = hasDoubleSigns, Explain = _ => "Wyjaśnienie.", CreateResults = _ => Array.Empty<StudyAnswer>()
        };
    }

    private static BuildTask CreateChords(params string[] chords) => new(
        "Zadanie.", "Wskazówka.", "Rozwiązanie.", CMajor, Bass: false,
        chords.Select(chord => new BuildSlot(chord.Split(' ').Select(int.Parse).Select(number => new MusicNote(number)).ToList()) { EndLine = SheetBarLine.Single }).ToList())
    {
        Explain = _ => "Wyjaśnienie.", CreateResults = _ => Array.Empty<StudyAnswer>()
    };

    private static string Describe(BuildAnswer answer) => string.Join(" | ", answer.Notes.Select(Writer.GetNames));

    // ---- Stawianie nut ----

    [Fact]
    public void Clicked_place_gets_a_note()
    {
        var answer = new BuildAnswer(CreateMelody(numbers: new[] { 23, 24, 25 }));
        Assert.Equal((2, 1, false, false), (answer.MissingCount, answer.ActiveSlot, answer.IsStarted, answer.HasNotes));
        Assert.Null(answer.Place(1, 24));
        Assert.Equal((1, 2, true, true), (answer.MissingCount, answer.ActiveSlot, answer.IsStarted, answer.HasNotes));
        Assert.Equal("d1", Writer.GetName(answer.SelectedNote!));

        // Miejsca można wypełniać w dowolnej kolejności
        Assert.Null(answer.Place(2, 26));
        Assert.Equal(("c1 | d1 | f1", 0, (int?)null), (Describe(answer), answer.MissingCount, answer.ActiveSlot));

        // W miejscu na jedną nutę kliknięcie ją przestawia
        Assert.Null(answer.Place(2, 25));
        Assert.Equal("c1 | d1 | e1", Describe(answer));
        Assert.True(answer.Check().IsRight);
    }

    [Fact]
    public void Given_note_cannot_be_changed()
    {
        var answer = new BuildAnswer(CreateMelody(numbers: new[] { 23, 24 }));
        Assert.Equal("Tu wszystko jest już podane.", answer.Place(0, 25));
        var chord = new BuildAnswer(Ask.Tasks(new BuildChordExercise(new Random(1)), 3, 1)[0]);
        var given = chord.Notes[0][0].Number;
        Assert.Equal("Ta nuta jest podana, więc zostaje na swoim miejscu.", chord.Place(0, given));
        Assert.False(chord.IsStarted);
        chord.Remove();
        chord.Clear();
        Assert.Equal(given, Assert.Single(chord.Notes[0]).Number);
    }

    [Fact]
    public void Full_chord_moves_the_selected_note()
    {
        var answer = new BuildAnswer(CreateChords("23 25 27"));
        foreach (var number in new[] { 27, 23, 26 })
        {
            Assert.Null(answer.Place(0, number));
        }

        // Nuty stoją od najniższej, bez względu na kolejność klikania
        Assert.Equal("c1 f1 g1", Describe(answer));
        Assert.Null(answer.Place(0, 25));
        Assert.Equal("c1 e1 g1", Describe(answer));

        answer.Deselect();
        Assert.Equal("Wszystkie nuty już tu są. Kliknij tę, którą chcesz przestawić.", answer.Place(0, 28));
        Assert.Null(answer.Place(0, 27));
        Assert.Equal("g1", Writer.GetName(answer.SelectedNote!));
        Assert.Null(answer.Place(0, 29));
        Assert.Equal("c1 e1 h1", Describe(answer));
        Assert.False(answer.Check().IsRight);
    }

    [Fact]
    public void Click_far_from_the_staff_stays_within_the_range()
    {
        var task = CreateMelody(numbers: new[] { 23, 24, 25 });
        var answer = new BuildAnswer(task);
        Assert.Null(answer.Place(1, 60));
        Assert.Null(answer.Place(2, 2));
        Assert.Equal(new[] { task.Range.To, task.Range.From }, answer.Notes.Skip(1).Select(notes => notes[0].Number));
    }

    [Fact]
    public void Removing_and_clearing()
    {
        var answer = new BuildAnswer(CreateMelody("D-dur", BuildSigns.AtClef, numbers: new[] { 24, 25, 26, 27 }));
        Writer.SetKey(answer, Textbook.GetKey("D-dur"));
        foreach (var slot in new[] { 1, 2, 3 })
        {
            Assert.Null(answer.Place(slot, 24 + slot));
        }

        Assert.Null(answer.Place(2, 26));
        answer.Remove();
        Assert.Equal(("d1 | e1 |  | g1", (int?)2), (Describe(answer), answer.ActiveSlot));

        // Bez zaznaczenia znika ostatnia
        answer.Remove();
        Assert.Equal("d1 | e1 |  | ", Describe(answer));
        answer.Clear();
        Assert.Equal(("d1 |  |  | ", "C-dur", false), (Describe(answer), answer.Key.Name, answer.IsStarted));
        answer.Remove();
        Assert.Equal("d1 |  |  | ", Describe(answer));
    }

    // ---- Znaki ----

    [Fact]
    public void Second_click_removes_the_sign()
    {
        var answer = new BuildAnswer(CreateMelody(numbers: new[] { 23, 24 }));
        Assert.Equal("Najpierw postaw nutę, a potem dodaj przy niej znak.", answer.SetSign("sharp"));
        Assert.Null(answer.Place(1, 24));
        Assert.Null(answer.SetSign("sharp"));
        Assert.Equal("dis1", Writer.GetName(answer.SelectedNote!));
        Assert.Null(answer.SetSign("flat"));
        Assert.Equal("des1", Writer.GetName(answer.SelectedNote!));
        Assert.Null(answer.SetSign("flat"));
        Assert.Equal("d1", Writer.GetName(answer.SelectedNote!));
        Assert.Equal("Ta nuta nie ma znaku, więc kasownik nic tu nie zmieni.", answer.SetSign("none"));
    }

    [Fact]
    public void Sign_needs_a_chosen_note()
    {
        var answer = new BuildAnswer(CreateMelody(numbers: new[] { 23, 24, 25 }));
        Assert.Null(answer.Place(1, 24));

        // Jedyna nuta nie musi być zaznaczona
        answer.Deselect();
        Assert.Null(answer.SetSign("sharp"));
        Assert.Null(answer.Place(2, 25));
        answer.Deselect();
        Assert.Equal("Najpierw kliknij nutę, a potem znak.", answer.SetSign("sharp"));
        Assert.Equal("Najpierw kliknij nutę, którą chcesz zmienić.", answer.Move(1));
        Assert.Equal("c1 | dis1 | e1", Describe(answer));
    }

    [Fact]
    public void New_note_gets_the_sign_in_force()
    {
        var answer = new BuildAnswer(CreateMelody("D-dur", numbers: new[] { 24, 26, 27, 26, 30 }));

        // Z klucza: fis i cis
        Assert.Null(answer.Place(1, 26));
        Assert.Equal("fis1", Writer.GetName(answer.SelectedNote!));
        Assert.Equal("Ten znak stoi już przy kluczu.", answer.SetSign("sharp"));

        // Kasownik obowiązuje do końca taktu, a w innej oktawie nie
        Assert.Null(answer.SetSign("none"));
        Assert.Null(answer.Place(3, 26));
        Assert.Equal("f1", Writer.GetName(answer.SelectedNote!));
        Assert.Equal("Ten znak obowiązuje już od poprzedniej nuty.", answer.SetSign("none"));
        Assert.Null(answer.Place(4, 33));
        Assert.Equal("fis2", Writer.GetName(answer.SelectedNote!));
        Assert.Null(answer.Place(3, 26));
        Assert.Null(answer.SetSign("sharp"));
        Assert.Equal("fis1", Writer.GetName(answer.SelectedNote!));
    }

    [Fact]
    public void Barline_cancels_the_sign()
    {
        var answer = new BuildAnswer(CreateChords("26", "26"));
        Assert.Null(answer.Place(0, 26));
        Assert.Null(answer.SetSign("sharp"));
        Assert.Null(answer.Place(1, 26));
        Assert.Equal("fis1 | f1", Describe(answer));
    }

    [Fact]
    public void Arrows_move_the_note_and_change_the_sign()
    {
        var answer = new BuildAnswer(CreateMelody("D-dur", numbers: new[] { 24, 25 }));
        Assert.Equal("Najpierw postaw nutę na pięciolinii.", answer.Move(1));
        Assert.Null(answer.Place(1, 25));
        Assert.Null(answer.Move(1));
        Assert.Equal("fis1", Writer.GetName(answer.SelectedNote!));
        Assert.Equal("Podwójne znaki nie są tu potrzebne.", answer.ChangeSign(1));
        Assert.Null(answer.ChangeSign(-1));
        Assert.Null(answer.ChangeSign(-1));
        Assert.Equal("fes1", Writer.GetName(answer.SelectedNote!));
        while (answer.Move(1) is null)
        {
        }

        Assert.Equal("Dalej nie ma już miejsca na nutę.", answer.Move(1));
        Assert.Equal("d1 | e3", Describe(answer));

        var withDoubles = new BuildAnswer(CreateMelody(hasDoubleSigns: true, numbers: new[] { 23, 25 }));
        Assert.Null(withDoubles.Place(1, 26));
        Assert.Null(withDoubles.ChangeSign(1));
        Assert.Null(withDoubles.ChangeSign(1));
        Assert.Equal("fisis1", Writer.GetName(withDoubles.SelectedNote!));
        Assert.Equal("Dalej nie ma już znaków.", withDoubles.ChangeSign(1));
    }

    // Nuta akordu przeskakuje te, które już stoją
    [Fact]
    public void Moved_note_jumps_over_the_others()
    {
        var answer = new BuildAnswer(CreateChords("23 25 27"));
        foreach (var number in new[] { 24, 25, 23 })
        {
            Assert.Null(answer.Place(0, number));
        }

        Assert.Null(answer.Move(1));
        Assert.Equal("d1 e1 f1", Describe(answer));
        Assert.Equal("f1", Writer.GetName(answer.SelectedNote!));
    }

    // ---- Znaki przy kluczu ----

    [Fact]
    public void Signs_at_the_clef_appear_in_the_right_order()
    {
        var answer = new BuildAnswer(CreateMelody("A-dur", BuildSigns.AtClef, numbers: new[] { 28, 29 }));
        Assert.Equal("C-dur", answer.Key.Name);
        var keys = new List<string>();
        while (answer.ChangeKey(1) is null)
        {
            keys.Add(answer.Key.Name);
        }

        Assert.Equal("G-dur D-dur A-dur E-dur H-dur Fis-dur Cis-dur", string.Join(" ", keys));
        Assert.Equal("Przy kluczu nie ma więcej niż siedmiu znaków.", answer.ChangeKey(1));

        // Bemol usuwa najpierw krzyżyki
        for (var press = 0; press < 9; press++)
        {
            Assert.Null(answer.ChangeKey(-1));
        }

        Assert.Equal("B-dur", answer.Key.Name);
        Assert.True(answer.IsStarted);
    }

    [Fact]
    public void Notes_without_own_signs_follow_the_clef()
    {
        var answer = new BuildAnswer(CreateMelody("G-dur", BuildSigns.AtClef, numbers: new[] { 27, 28, 33, 26 }));
        Assert.Null(answer.Place(1, 28));
        Assert.Null(answer.Place(2, 33));
        Assert.Null(answer.Place(3, 26));
        Assert.Null(answer.SetSign("flat"));
        Assert.Equal("g1 | a1 | f2 | fes1", Describe(answer));
        Assert.Null(answer.ChangeKey(1));
        Assert.Equal("g1 | a1 | fis2 | fes1", Describe(answer));
        Assert.Null(answer.ChangeKey(-1));
        Assert.Equal("g1 | a1 | f2 | fes1", Describe(answer));
    }

    // ---- Litery ----

    [Fact]
    public void Letter_enters_the_nearest_note()
    {
        var answer = new BuildAnswer(CreateMelody(numbers: new[] { 29, 30, 31, 32 }));
        Assert.Null(answer.Enter('c'));
        Assert.Null(answer.Enter('g'));
        Assert.Null(answer.Enter('a'));
        Assert.Equal("h1 | c2 | g1 | a1", Describe(answer));

        // Bez pustych miejsc litera zmienia zaznaczoną nutę, a ta sama litera prowadzi przez wszystkie oktawy
        foreach (var name in new[] { "d2", "d1", "d3", "d2" })
        {
            Assert.Null(answer.Enter('d'));
            Assert.Equal($"h1 | c2 | g1 | {name}", Describe(answer));
        }

        answer.Deselect();
        Assert.Equal("Wszystkie nuty już są. Kliknij „Sprawdź” albo popraw wybraną nutę.", answer.Enter('e'));
    }

    // Od podanej nuty buduje się w stronę z polecenia, więc litera nie może trafić po drugiej stronie
    [Theory]
    [InlineData("w górę", 1)]
    [InlineData("w dół", -1)]
    public void Letters_go_in_the_direction_of_the_command(string setting, int direction)
    {
        foreach (var exercise in new BuildExercise[] { new BuildIntervalExercise(new Random(8)), new BuildChordExercise(new Random(8)) })
        {
            foreach (var task in Ask.Tasks(exercise, 6, 60, setting))
            {
                var answer = new BuildAnswer(task);
                var given = task.Slots[0].Given[0].Number;
                var needed = Enumerable.Range(0, task.Slots.Count).SelectMany(slot => Writer.GetNeeded(task, slot)).ToList();
                foreach (var note in direction > 0 ? needed : needed.AsEnumerable().Reverse())
                {
                    // W prymie i w oktawie litera jest ta sama, co w podanej nucie, więc oktawa to drugie naciśnięcie
                    Assert.Null(answer.Enter(note.BaseLetterName[0]));
                    if (answer.SelectedNote!.Number == given && note.Number != given)
                    {
                        Assert.Null(answer.Enter(note.BaseLetterName[0]));
                    }

                    Assert.True(Math.Sign(answer.SelectedNote.Number - given) != -direction, task.Text);
                    if (!note.IsSame(answer.SelectedNote))
                    {
                        Assert.Null(answer.SetSign(note.ChromaticSign));
                    }
                }

                Assert.True(answer.Check().IsRight, $"{task.Text}: {Describe(answer)}");
            }
        }
    }

    // ---- Zaznaczanie ----

    [Fact]
    public void Selection_moves_between_the_notes_of_the_pupil()
    {
        var answer = new BuildAnswer(CreateMelody(numbers: new[] { 23, 24, 25, 26 }));
        answer.MoveSelection(1);
        Assert.Null(answer.SelectedNote);
        for (var slot = 1; slot < 4; slot++)
        {
            Assert.Null(answer.Place(slot, 23 + slot));
        }

        answer.Deselect();
        Assert.Equal("d1", Move(1));
        Assert.Equal("e1", Move(1));
        Assert.Equal("d1", Move(-1));
        Assert.Equal("d1", Move(-1));
        answer.Deselect();
        Assert.Equal("f1", Move(-1));

        string Move(int step)
        {
            answer.MoveSelection(step);
            return Writer.GetName(answer.SelectedNote!);
        }
    }

    // ---- Sprawdzanie ----

    [Fact]
    public void Marks_show_right_and_wrong_notes_until_they_are_changed()
    {
        var task = CreateMelody(numbers: new[] { 23, 24, 25, 26 });
        var answer = Writer.Write(task, (slot, notes) => slot == 2 ? new[] { new MusicNote(27) } : notes);
        Assert.Equal(new[] { null, "#1257A8", "#1257A8", "#1257A8" }, GetColors());
        var check = answer.Check();
        Assert.Equal("g1", Writer.GetNames(check.Slots[2].Wrong));
        Assert.Equal(new[] { true, true, false, true }, check.Slots.Select(slot => slot.IsRight));
        Assert.Equal(2, check.FirstMistake!.Value.Index);
        Assert.Null(answer.SelectedNote);
        Assert.Equal(new[] { null, "#1F7A3D", "#D32F2F", "#1F7A3D" }, GetColors());

        // Poprawiona nuta traci kolor, a pozostałe oceny zostają
        Assert.Null(answer.Place(2, 25));
        Assert.Equal(new[] { null, "#1F7A3D", "#1257A8", "#1F7A3D" }, GetColors());
        Assert.True(answer.Check().IsRight);

        IEnumerable<string?> GetColors() => GetSlots(answer).Select(slot => slot.Notes.Single().Color);
    }

    private static IReadOnlyList<SheetSlot> GetSlots(BuildAnswer answer, bool isEditable = true) =>
        answer.CreateRows(isEditable).Cast<SheetSlotsRow>().SelectMany(row => row.Slots).ToList();

    [Fact]
    public void Places_to_fill_are_highlighted()
    {
        var answer = new BuildAnswer(CreateMelody(numbers: new[] { 23, 24, 25 }));
        Assert.Equal(new (int?, string?)[] { (null, null), (1, "#FFF4D1"), (2, "#F1F6FF") }, GetSlots(answer).Select(slot => (slot.Index, slot.Background)));
        Assert.Null(answer.Place(1, 24));
        var slots = GetSlots(answer);
        Assert.Equal(new[] { null, "#F1F6FF", "#FFF4D1" }, slots.Select(slot => slot.Background));
        Assert.True(slots[1].Notes.Single().IsActive);

        // Po skończonym zadaniu nic się już nie zmienia
        slots = GetSlots(answer, isEditable: false);
        Assert.All(slots, slot => Assert.Equal((null, null), (slot.Index, slot.Background)));
        Assert.All(slots.SelectMany(slot => slot.Notes), note => Assert.False(note.IsActive));
    }

    [Fact]
    public void Wrong_signs_at_the_clef_are_marked()
    {
        var answer = new BuildAnswer(CreateMelody("G-dur", BuildSigns.AtClef, numbers: new[] { 27, 28 }));
        Assert.Null(answer.Place(1, 28));
        Assert.Null(answer.ChangeKey(-1));
        Assert.Equal("#1257A8", GetColor());
        var check = answer.Check();
        Assert.False(check.IsKeyRight);
        Assert.Null(check.FirstMistake);
        Assert.False(check.IsRight);
        Assert.Equal("#D32F2F", GetColor());
        Assert.Null(answer.ChangeKey(1));
        Assert.Null(answer.ChangeKey(1));
        Assert.Equal("#1257A8", GetColor());
        Assert.True(answer.Check().IsRight);
        Assert.Equal("#1F7A3D", GetColor());

        // Znaki, które podaje program, są czarne
        Assert.Null(new BuildAnswer(CreateMelody("G-dur", numbers: new[] { 27, 28 })).CreateRows(true).Cast<SheetSlotsRow>().Single().KeySignColor);

        string? GetColor() => answer.CreateRows(true).Cast<SheetSlotsRow>().Single().KeySignColor;
    }

    [Fact]
    public void Missing_notes_are_a_mistake()
    {
        var task = CreateChords("23 25 27", "24 26 28");
        var answer = new BuildAnswer(task);
        Assert.Null(answer.Place(0, 23));
        var check = answer.Check();
        Assert.False(check.IsRight);
        Assert.All(check.Slots, slot => Assert.False(slot.IsRight));
        Assert.All(check.Slots, slot => Assert.Empty(slot.Wrong));
        Assert.Equal(5, answer.MissingCount);
    }

    // Miejsce na siedem znaków jest od początku, żeby nuty nie przesuwały się przy dopisywaniu
    [Fact]
    public void Space_for_signs_is_reserved()
    {
        var atClef = CreateMelody("G-dur", BuildSigns.AtClef, numbers: new[] { 27, 28 });
        Assert.True(new BuildAnswer(atClef).CreateRows(true).Cast<SheetSlotsRow>().All(row => row.KeySignSpace == 7));
        Assert.True(atClef.CreateSolution().Cast<SheetSlotsRow>().All(row => row.KeySignSpace == 7));
        var given = CreateMelody("G-dur", numbers: new[] { 27, 28 });
        Assert.True(new BuildAnswer(given).CreateRows(true).Cast<SheetSlotsRow>().All(row => row.KeySignSpace == 0));
    }
}
