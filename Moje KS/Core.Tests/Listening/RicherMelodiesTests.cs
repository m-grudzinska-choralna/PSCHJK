using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.Rhythm;
using KsztalcenieSluchu.Tests.ViewModels;
using KsztalcenieSluchu.Tests.Views;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Listening;

[DisplayName("15. Bogatsze melodie")]
public sealed class RicherMelodiesTests
{
    private static readonly DictationKind[] Kinds = { DictationKind.Melody, DictationKind.MelodyRhythm, DictationKind.Memory };

    private static Tonality GetTonality(string name) => Tonality.All.First(tonality => tonality.Name == name);

    private static IReadOnlyList<Dictation> Create(
        StudyLevel level, DictationKind kind, bool isMajor, int count = 40, MinorVariant? variant = null, int bars = 4, bool isRhythmOnly = false)
    {
        var generator = new DictationGenerator(new Random(level.Number + (int)kind));
        var tonalities = level.Tonalities.Where(tonality => tonality.IsMajor == isMajor).ToList();
        return Enumerable.Range(0, count)
            .Select(index => generator.Create(new DictationRequest(
                kind, level, tonalities[index % tonalities.Count], Metre: null, bars, Bass: index % 3 == 0, isRhythmOnly, HasFeatures: true, Variant: variant)))
            .ToList();
    }

    private static IReadOnlyList<MusicNote> GetNotes(Dictation dictation) =>
        dictation.Bars.SelectMany(bar => bar).Where(note => !note.IsRest).Select(note => note.Note).ToList();

    private static HashSet<int> GetKeys(Tonality tonality, ScaleVariant variant) =>
        tonality.CreateScale(variant, bass: false).Take(7).Select(note => note.MidiKey % 12).ToHashSet();

    private static bool HasOnly(Dictation dictation, ScaleVariant variant) =>
        GetNotes(dictation).All(note => GetKeys(dictation.Tonality, variant).Contains(note.MidiKey % 12));

    [Theory]
    [InlineData(3, false, false)]
    [InlineData(4, true, false)]
    [InlineData(5, true, true)]
    [InlineData(6, true, true)]
    public void Classes_learn_them_in_turn(int classNumber, bool hasVariants, bool hasAlterations)
    {
        var titles = Ask.Class(classNumber).Features.Select(feature => feature.Title).ToList();
        Assert.Equal(hasVariants, titles.Contains("odmiany moll"));
        Assert.Equal(hasAlterations, titles.Contains("dźwięki zmienione"));
    }

    // ---- Odmiany moll ----

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void Minor_melodies_have_three_variants(int classNumber)
    {
        foreach (var kind in Kinds)
        {
            var melodies = Create(Ask.Class(classNumber), kind, isMajor: false);
            var named = melodies.Where(melody => melody.Variant is not null).ToList();
            Assert.True(named.Count > melodies.Count * 9 / 10, $"{kind}: {named.Count} z {melodies.Count}");
            foreach (var variant in MinorVariant.All)
            {
                var found = named.Where(melody => melody.Variant == variant).ToList();
                Assert.True(found.Count >= melodies.Count / 8, $"{kind}, {variant}: {found.Count}");
                Assert.All(found, melody =>
                {
                    // Tylko ta odmiana pasuje do melodii, więc nazwa po odpowiedzi jest jednoznaczna
                    Assert.True(HasOnly(melody, variant.Scale));
                    Assert.All(MinorVariant.All.Where(other => other != variant), other => Assert.False(HasOnly(melody, other.Scale)));
                });
            }
        }
    }

    [Fact]
    public void Steps_of_a_natural_and_dorian_melody_are_plain()
    {
        foreach (var variant in new[] { MinorVariant.Natural, MinorVariant.Dorian })
        {
            Assert.All(Create(Ask.Class(6), DictationKind.MelodyRhythm, isMajor: false, variant: variant), melody =>
            {
                var notes = GetNotes(melody);
                Assert.All(notes.Zip(notes.Skip(1)), pair => Assert.DoesNotContain(
                    (Math.Abs(pair.First.Number - pair.Second.Number), Math.Abs(pair.First.MidiKey - pair.Second.MidiKey)),
                    new[] { (1, 3), (3, 6), (4, 6), (4, 8), (3, 4), (2, 2), (5, 7) }));
            });
        }
    }

    [Fact]
    public void Younger_classes_know_only_the_harmonic_variant() => Assert.All(
        Kinds.SelectMany(kind => Create(Ask.Class(3), kind, isMajor: false)), melody => Assert.True(melody.Variant is null && HasOnly(melody, ScaleVariant.Harmonic)));

    [Theory]
    [InlineData(2)]
    [InlineData(4)]
    public void Chosen_variant_is_kept(int bars)
    {
        foreach (var variant in MinorVariant.All)
        {
            var melodies = Create(Ask.Class(5), DictationKind.Melody, isMajor: false, variant: variant, bars: bars);
            Assert.All(melodies, melody =>
            {
                Assert.True(HasOnly(melody, variant.Scale));

                // W dwóch taktach czasem brakuje potrzebnych stopni. Program nie podaje wtedy nazwy
                Assert.True(melody.Variant == variant || (melody.Variant is null && bars == 2));
            });
            Assert.Contains(melodies, melody => melody.Variant == variant);
        }
    }

    [Fact]
    public void Chosen_variant_needs_a_minor_key()
    {
        var generator = new DictationGenerator(new Random(1));
        Assert.All(Enumerable.Range(0, 20), _ => Assert.False(generator.Create(new DictationRequest(
            DictationKind.Melody, Ask.Class(4), Tonality: null, Metre: null, 4, Bass: false, IsRhythmOnly: false, HasFeatures: true, Variant: MinorVariant.Dorian)).Tonality.IsMajor));
    }

    [Theory]
    [InlineData("a-moll", "none", "none", "naturalna")]
    [InlineData("a-moll", "none", "sharp", "harmoniczna")]
    [InlineData("a-moll", "sharp", "sharp", "dorycka")]
    [InlineData("c-moll", "flat", "none", "harmoniczna")]
    [InlineData("c-moll", "none", "none", "dorycka")]
    [InlineData("fis-moll", "none", "none", "naturalna")]
    [InlineData("fis-moll", "sharp", "sharp", "dorycka")]
    public void Raised_degrees(string name, string sixth, string seventh, string expected)
    {
        var tonality = GetTonality(name);
        var variant = MinorVariant.All.Single(item => item.Name == expected);
        string GetSign(int degree) => DictationGenerator.CreateScaleNote(
            tonality, Enumerable.Range(28, 7).Single(number => DictationGenerator.GetDegree(tonality, number) == degree), 48, variant).Note.ChromaticSign;
        Assert.Equal((sixth, seventh), (GetSign(5), GetSign(6)));
    }

    // ---- Dźwięki zmienione ----

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void One_note_is_sometimes_foreign(int classNumber)
    {
        foreach (var kind in Kinds)
        {
            var melodies = Create(Ask.Class(classNumber), kind, isMajor: true, count: 60);
            var altered = melodies.Where(melody => !HasOnly(melody, ScaleVariant.Natural)).ToList();
            if (classNumber == 4)
            {
                Assert.Empty(altered);
                continue;
            }

            Assert.True(altered.Count > melodies.Count / 10 && altered.Count < melodies.Count * 2 / 3, $"{kind}: {altered.Count} z {melodies.Count}");
            Assert.All(altered, melody =>
            {
                var notes = GetNotes(melody);
                var foreign = Enumerable.Range(0, notes.Count)
                    .Single(index => !GetKeys(melody.Tonality, ScaleVariant.Natural).Contains(notes[index].MidiKey % 12));

                // Prowadzi półtonem do następnego dźwięku i nie wymaga podwójnego znaku
                Assert.InRange(foreign, 1, notes.Count - 2);
                Assert.Equal(1, Math.Abs(notes[foreign + 1].MidiKey - notes[foreign].MidiKey));
                Assert.Equal(1, Math.Abs(notes[foreign + 1].Number - notes[foreign].Number));
                Assert.Contains(notes[foreign].ChromaticSign, new[] { "none", "sharp", "flat" });
                Assert.DoesNotContain(DictationSound.Find(melody, melody.Bars), sound => sound.IsBroken);
            });
        }
    }

    [Fact]
    public void Rhythm_alone_has_no_pitches_to_change() => Assert.All(
        Create(Ask.Class(6), DictationKind.Memory, isMajor: false, isRhythmOnly: true)
            .Concat(Create(Ask.Class(6), DictationKind.Memory, isMajor: true, isRhythmOnly: true)),
        dictation => Assert.True(dictation.Variant is null && HasOnly(dictation, dictation.Tonality.IsMajor ? ScaleVariant.Natural : ScaleVariant.Harmonic)));

    [Fact]
    public void Tied_notes_are_not_altered()
    {
        Assert.Equal("gis", Assert.Single(MelodyAlterations.Find(ToMelody("4 4 4a"))).Note.Note.LetterName);
        Assert.Empty(MelodyAlterations.Find(ToMelody("4 4~ 4 4a")));

        // Dźwięki g i a, bo między h i c jest już półton
        static IReadOnlyList<IReadOnlyList<DictationNote>> ToMelody(string text) => Score.Read(text)
            .Select(bar => (IReadOnlyList<DictationNote>)bar
                .Select(note => DictationNote.Create(note.Note.Number - 2, "none", note.Duration) with { IsTied = note.IsTied }).ToList())
            .ToList();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Own_range_chooses_each_of_them(bool hasVariants, bool hasAlterations)
    {
        var level = Ask.Own(6, own => own.Features = new[] { hasVariants ? "minor" : "?", hasAlterations ? "altered" : "?" }.ToList());
        Assert.Equal(hasVariants, Create(level, DictationKind.MelodyRhythm, isMajor: false).Any(melody => !HasOnly(melody, ScaleVariant.Harmonic)));
        Assert.Equal(hasAlterations, Create(level, DictationKind.MelodyRhythm, isMajor: true).Any(melody => !HasOnly(melody, ScaleVariant.Natural)));
    }

    // ---- Pisanie ----

    private static Student CreateStudent(DictationKind kind, Func<Dictation, bool> isNeeded, int classNumber = 5)
    {
        var student = new Student(classNumber, kind);
        while (!isNeeded(student.Screen.Dictation!))
        {
            student.Screen.NextCommand.Execute(null);
        }

        return student;
    }

    [Theory]
    [InlineData(DictationKind.Melody)]
    [InlineData(DictationKind.MelodyRhythm)]
    [InlineData(DictationKind.Memory)]
    public void All_of_them_can_be_written(DictationKind kind)
    {
        var needed = MinorVariant.All.Select(variant => (Func<Dictation, bool>)(dictation => dictation.Variant == variant))
            .Append(dictation => dictation.Tonality.IsMajor && !HasOnly(dictation, ScaleVariant.Natural));
        foreach (var isNeeded in needed)
        {
            var student = CreateStudent(kind, isNeeded);
            var dictation = student.Screen.Dictation!;
            Assert.StartsWith($"{dictation.Tonality} · ", student.Screen.Details);
            student.Write();
            student.Screen.CheckCommand.Execute(null);
            Assert.True(student.Screen.IsFinished, student.Screen.Message);
            Assert.StartsWith(dictation.Variant is { } variant ? $"{dictation.Tonality} {variant.Name} · " : $"{dictation.Tonality} · ", student.Screen.Details);
        }
    }

    [Fact]
    public void Solution_names_the_variant()
    {
        var student = CreateStudent(DictationKind.MelodyRhythm, dictation => dictation.Variant == MinorVariant.Dorian);
        student.Screen.ShowSolutionCommand.Execute(null);
        Assert.Contains("-moll dorycka · ", student.Screen.Details);
    }

    // Znaki są pod ręką w każdej melodii, więc nie zdradzają, że któryś dźwięk jest zmieniony
    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    public void Signs_do_not_give_it_away(int classNumber, bool expected)
    {
        var student = CreateStudent(DictationKind.MelodyRhythm, dictation => dictation.Tonality.IsMajor && HasOnly(dictation, ScaleVariant.Natural), classNumber);
        Assert.Equal(expected, student.Screen.AreSignsVisible);
        Assert.Equal(student.Screen.Pitches.Count + (expected ? 2 : 0), student.Screen.PitchKeys.Count);
    }

    [Fact]
    public void Both_forms_of_the_sixth_and_seventh_degree_have_keys()
    {
        var student = CreateStudent(DictationKind.MelodyRhythm, dictation => dictation.Tonality.Name == "a-moll");
        var names = student.Screen.Pitches.Select(pitch => pitch.Note.LetterName).ToHashSet();
        Assert.Superset(new HashSet<string> { "f", "fis", "g", "gis" }, names);

        var younger = CreateStudent(DictationKind.MelodyRhythm, dictation => dictation.Tonality.Name == "a-moll", classNumber: 3);
        Assert.DoesNotContain("fis", younger.Screen.Pitches.Select(pitch => pitch.Note.LetterName));
    }

    [Fact]
    public void Variant_can_be_chosen()
    {
        var student = new Student(5, DictationKind.Melody);
        var screen = student.Screen;
        Assert.True(screen.IsVariantVisible);
        Assert.Equal(new[] { "losowa", "naturalna", "harmoniczna", "dorycka" }, screen.Variants.Select(variant => variant.Name));
        var before = screen.Dictation;
        screen.SelectedVariant = screen.Variants[1];
        Assert.NotSame(before, screen.Dictation);
        for (var index = 0; index < 10; index++)
        {
            Assert.True(!screen.Dictation!.Tonality.IsMajor && HasOnly(screen.Dictation, ScaleVariant.Natural));
            screen.NextCommand.Execute(null);
        }

        screen.SelectedTonality = screen.Tonalities.Single(tonality => tonality.Name == "C-dur");
        Assert.False(screen.IsVariantVisible);
        Assert.True(screen.Dictation!.Tonality.IsMajor);
        screen.SelectedTonality = screen.Tonalities.Single(tonality => tonality.Name == "a-moll");
        Assert.True(screen.IsVariantVisible);
        Assert.False(new Student(3, DictationKind.Melody).Screen.IsVariantVisible);
        Assert.False(new Student(5, DictationKind.Rhythm).Screen.IsVariantVisible);
        Assert.False(new Student(5, DictationKind.Gaps).Screen.IsVariantVisible);
    }
}

[DisplayName("15. Powtarzany rytm")]
public sealed class RhythmPatternTests
{
    private static Student CreateStudent(string metre)
    {
        var student = new Student(5, DictationKind.RhythmPattern);
        while (student.Screen.Pattern!.Metre.ToString() != metre)
        {
            student.Screen.NextCommand.Execute(null);
        }

        return student;
    }

    private static IReadOnlyList<StudyAnswer> GetAnswers(Student student) =>
        student.Results.Get(StudyExercise.Get(DictationKind.RhythmPattern, isRhythmOnly: false));

    public static TheoryData<int, string> Metres
    {
        get
        {
            var cases = new TheoryData<int, string>();
            foreach (var number in new[] { 1, 3, 5, 6 })
            {
                foreach (var metre in DictationGenerator.GetMetres(DictationKind.RhythmPattern, Ask.Class(number)))
                {
                    cases.Add(number, metre.ToString());
                }
            }

            return cases;
        }
    }

    [Theory]
    [MemberData(nameof(Metres))]
    public void Same_rhythm_in_every_bar(int classNumber, string metre)
    {
        var generator = new DictationGenerator(new Random(classNumber));
        var level = Ask.Class(classNumber);
        var melodies = Enumerable.Range(0, 40).Select(_ => generator.Create(new DictationRequest(
            DictationKind.RhythmPattern, level, Tonality: null, Score.GetMetre(metre), 4, Bass: false, IsRhythmOnly: false, HasFeatures: true))).ToList();
        Assert.All(melodies, melody =>
        {
            Assert.Equal(4, melody.Bars.Count);
            var rhythms = melody.Bars.Select(bar => bar.Select(note => note.IsRest ? -note.Duration : note.Duration).ToList()).ToList();
            Assert.All(rhythms, rhythm => Assert.Equal(rhythms[0], rhythm));
            Assert.Equal(melody.Metre.Length, rhythms[0].Sum(Math.Abs));
            Assert.True(rhythms[0][0] > 0, "pauza");
            Assert.True(rhythms[0].Select(Math.Abs).Distinct().Count() > 1);
            Assert.DoesNotContain(melody.Bars[0], note => note.Note.IsTriplet);

            // Z dwóch równych połówek wyszłyby dwa krótsze takty
            var starts = new List<int> { 0 };
            rhythms[0].ForEach(duration => starts.Add(starts[^1] + Math.Abs(duration)));
            var half = starts.IndexOf(melody.Metre.Length / 2);
            Assert.True(half < 0 || !rhythms[0].Take(half).SequenceEqual(rhythms[0].Skip(half)));

            // Melodia nie stoi w miejscu i kończy się toniką
            Assert.True(melody.Bars.SelectMany(bar => bar).Select(note => note.Note.Number).Distinct().Count() > 2, string.Join(" ", melody.Bars.SelectMany(bar => bar).Select(note => $"{note.Note.Number}/{note.Duration}")));
            Assert.Equal(0, DictationGenerator.GetDegree(melody.Tonality, melody.Bars[^1].Last(note => !note.IsRest).Note.Number));
        });
        if (classNumber > 1)
        {
            Assert.True(melodies.Select(melody => string.Join(" ", melody.Bars[0].Select(note => note.Duration))).Distinct().Count() > 3);
        }
    }

    [Fact]
    public void Metre_comes_first()
    {
        var student = CreateStudent("3/4");
        var screen = student.Screen;
        Assert.Equal(new[] { "2/4", "3/4", "4/4", "6/8" }, screen.PatternMetres.Select(option => option.Name));
        Assert.True(screen.ArePatternMetresVisible);
        Assert.False(screen.IsPaletteVisible || screen.CheckCommand.CanExecute(null) || screen.RemoveCommand.CanExecute(null));
        Assert.Null(screen.Rows);
        Assert.Equal("4 takty", screen.Details);
        Assert.StartsWith("Posłuchaj. W każdym takcie jest ten sam rytm.", screen.Message);
        Assert.Empty(screen.Fragments);
        Assert.True(screen.TogglePlaybackCommand.CanExecute(null));

        // Cyfra wybiera metrum, a dopiero potem wartości
        screen.SelectByDigit(2);
        Assert.Equal(new[] { "3/4" }, screen.PatternMetres.Where(option => option.IsSelected).Select(option => option.Name));
        Assert.True(screen.IsPaletteVisible && screen.ArePatternMetresVisible);
        Assert.Single(screen.Rows!.OfType<SheetBarsRow>().Single().Bars);
        Assert.Equal("4 takty", screen.Details);
    }

    [Theory]
    [InlineData("2/4")]
    [InlineData("3/4")]
    [InlineData("4/4")]
    [InlineData("6/8")]
    public void Right_metre_and_rhythm(string metre)
    {
        var student = CreateStudent(metre);
        student.Write();
        student.Screen.CheckCommand.Execute(null);
        Assert.True(student.Screen.IsFinished);
        Assert.StartsWith("Brawo, bezbłędnie!", student.Screen.Message);
        var answer = Assert.Single(GetAnswers(student));
        Assert.Equal((student.Screen.Pattern!.Bars[0].Count + 1, student.Screen.Pattern.Bars[0].Count + 1), (answer.Right, answer.Total));

        // Rozwiązanie to cała melodia
        var solution = Assert.Single(student.Screen.SolutionRows!.OfType<SheetBarsRow>());
        Assert.Equal((4, metre), (solution.Bars.Count, solution.Metre!.ToString()));
        Assert.EndsWith($" · {metre} · 4 takty", student.Screen.Details);
        Assert.False(student.Screen.ArePatternMetresVisible || student.Screen.IsPaletteVisible);
    }

    // Takty na 3/4 i na 6/8 są równie długie, więc ten sam rytm mieści się w obu
    [Fact]
    public void Wrong_metre_is_a_mistake_even_when_the_rhythm_fits()
    {
        var student = CreateStudent("6/8");
        var screen = student.Screen;
        while (screen.Pattern!.Metre.ToString() != "6/8" || screen.Pattern.Bars[0].Any(note => note.IsRest || note.Duration == 72))
        {
            screen.NextCommand.Execute(null);
        }

        student.ChooseMetre("6/8");
        student.Write();
        student.ChooseMetre("3/4");
        var written = screen.Rows!.OfType<SheetBarsRow>().Single();
        Assert.Equal(screen.Pattern.Bars[0].Select(note => note.Duration), written.Bars[0].Notes.Select(note => note.Note.Duration));
        Assert.Equal("3/4", written.Metre!.ToString());
        screen.CheckCommand.Execute(null);
        Assert.False(screen.IsFinished);
        Assert.StartsWith("Metrum jest inne.", screen.Message);
        var count = screen.Pattern.Bars[0].Count;
        var answer = Assert.Single(GetAnswers(student));
        Assert.Equal((count, count + 1, null), (answer.Right, answer.Total, answer.MissedRhythms));

        // Po zmianie metrum nuty zostają i wszystko jest dobrze. Do wyników liczy się tylko pierwsza próba
        student.ChooseMetre("6/8");
        screen.CheckCommand.Execute(null);
        Assert.True(screen.IsFinished);
        Assert.StartsWith("Brawo, wszystko poprawione!", screen.Message);
        Assert.Single(GetAnswers(student));
    }

    [Fact]
    public void Shorter_metre_keeps_what_fits()
    {
        var student = CreateStudent("3/4");
        student.ChooseMetre("3/4");
        var quarter = student.Screen.Values.Single(value => value.Name == "ćwierćnuta");
        for (var index = 0; index < 3; index++)
        {
            quarter.SelectCommand.Execute(null);
        }

        student.ChooseMetre("2/4");
        Assert.Equal(2, student.Screen.Rows!.OfType<SheetBarsRow>().Single().Bars[0].Notes.Count);
    }

    [Fact]
    public void Mistake_in_the_rhythm()
    {
        var student = CreateStudent("2/4");
        student.ChooseMetre("2/4");
        student.Screen.Values.Single(value => value.Name == "półnuta").SelectCommand.Execute(null);
        student.Screen.CheckCommand.Execute(null);
        var count = student.Screen.Pattern!.Bars[0].Count;
        Assert.Equal($"Metrum się zgadza. W rytmie dobrze: 0 z {count}.", student.Screen.Message);
        var answer = Assert.Single(GetAnswers(student));
        Assert.Equal((1, count + 1), (answer.Right, answer.Total));
        Assert.False(student.Screen.IsFinished);
    }

    // Przy złym metrum nie wiadomo, które rytmy są naprawdę trudne
    [Fact]
    public void Wrong_metre_does_not_count_as_missed_rhythms()
    {
        var student = new Student(5, DictationKind.RhythmPattern);
        for (var number = 0; number < 40; number++)
        {
            var metre = student.Screen.Pattern!.Metre.ToString() == "2/4" ? "4/4" : "2/4";
            student.ChooseMetre(metre);
            var value = student.Screen.Values.Single(value => value.Name == (metre == "2/4" ? "półnuta" : "cała nuta"));
            value.SelectCommand.Execute(null);
            student.Screen.CheckCommand.Execute(null);
            Assert.StartsWith("Metrum jest inne.", student.Screen.Message);
            student.Screen.NextCommand.Execute(null);
        }

        // Dopiero po dobrym metrum nazwy trudnych rytmów trafiają do wyników
        Assert.Equal(40, GetAnswers(student).Count);
        Assert.All(GetAnswers(student), answer => Assert.Null(answer.MissedRhythms));
    }

    // Klasa 1 pisze dyktanda dwutaktowe, a schemat powtarza się zawsze cztery razy
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(6)]
    public void Pattern_is_always_heard_four_times(int classNumber)
    {
        var screen = new Student(classNumber, DictationKind.RhythmPattern).Screen;
        Assert.Equal(4, screen.Pattern!.Bars.Count);
    }

    // Po powrocie do innego ćwiczenia cyfry znów wybierają odpowiedź, a nie metrum
    [Fact]
    public void Other_exercise_forgets_the_pattern()
    {
        var student = new Student(5, DictationKind.RhythmPattern);
        student.Open(DictationKind.HowMany);
        Assert.Null(student.Screen.Pattern);
        student.Screen.SelectByDigit(1);
        Assert.True(student.Screen.IsFinished);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Solution_without_an_answer_is_not_recorded(bool choosesMetre)
    {
        var student = CreateStudent("4/4");
        if (choosesMetre)
        {
            student.ChooseMetre("3/4");
        }

        student.Screen.ShowSolutionCommand.Execute(null);
        Assert.True(student.Screen.IsFinished);
        Assert.Empty(GetAnswers(student));
        Assert.Equal(4, student.Screen.SolutionRows!.OfType<SheetBarsRow>().Single().Bars.Count);
        student.Screen.NextCommand.Execute(null);
        Assert.False(student.Screen.IsFinished);
        Assert.True(student.Screen.ArePatternMetresVisible);
        Assert.Null(student.Screen.Rows);
        Assert.DoesNotContain(student.Screen.PatternMetres, option => option.IsSelected);
    }

    // Odliczanie, puls i lista metrów zdradzałyby odpowiedź
    [Fact]
    public void Options_do_not_give_the_metre_away()
    {
        var screen = new Student(5, DictationKind.RhythmPattern).Screen;
        Assert.False(screen.IsMetreVisible || screen.IsBarCountVisible || screen.IsPulseVisible || screen.IsTonalityVisible || screen.IsClefVisible
            || screen.IsRhythmAsMelodyVisible || screen.IsTonicVisible || screen.IsVariantVisible || screen.IsTieVisible);
        Assert.True(screen.IsScored);
        Assert.True(new Student(5, DictationKind.Rhythm).Screen.IsPulseVisible);
    }

    // Bas gra na początku każdego taktu, więc słychać, co ile uderzeń zaczyna się nowy
    [Theory]
    [InlineData("2/4", 2)]
    [InlineData("3/4", 3)]
    [InlineData("4/4", 4)]
    [InlineData("6/8", 3)]
    public void Bass_marks_the_bars(string metre, double bar)
    {
        var screen = CreateStudent(metre).Screen;
        screen.Tempo = 60;
        screen.TogglePlaybackCommand.Execute(null);
        var score = screen.LastScore!;
        var bass = score.Where(tone => tone.MidiKey < 53 && tone.Gain >= 0.8).Select(tone => Math.Round(tone.Start, 6)).ToList();
        Assert.Equal(new[] { 0, bar, 2 * bar, 3 * bar }, bass);

        // Rytm może kończyć się pauzą, a akord trwa trochę krócej niż jego miara
        Assert.InRange(score.Max(tone => tone.Start + tone.Seconds), 4 * bar - 0.25, 4 * bar + 0.01);
    }
}

[DisplayName("15. Bogatsze melodie: ekran")]
public sealed class RicherMelodiesViewTests : ScreenTests
{
    public RicherMelodiesViewTests()
    {
        Recordings.Load();
        Main.SelectExerciseCommand.Execute("Dyktanda");
        Screen.SelectedLevel = Ask.Class(6);
    }

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;

    [Fact]
    public async Task Repeated_rhythm_fits_in_every_window()
    {
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.RhythmPattern).SelectCommand.Execute(null);
        await InEveryWindow(async () =>
        {
            var exercise = GetView<DictationView>();
            var metres = Find<WrapPanel>(exercise, "MetreKeys");
            var work = Find<ScrollViewer>(exercise, "Work");
            AssertFits(metres, View, "Metra");
            AssertTextsFit(metres);
            Press(Key.D3);
            await Settle();
            Assert.Equal("4/4", Screen.PatternMetres.Single(option => option.IsSelected).Name);
            AssertFits(metres, View, "Metra po wyborze");
            Assert.True(work.Extent.Height <= work.Viewport.Height + 1);

            // Po odpowiedzi widać też całą melodię. Gęsty rytm w małym oknie zajmuje dwie linie i drugą trzeba przewinąć
            Screen.ShowSolutionCommand.Execute(null);
            await Settle();
            var solution = Find<StackPanel>(exercise, "Solution");
            var sheet = Find<SheetCanvas>(exercise, "SolutionSheet");
            var firstLine = sheet.TransformToVisual(work)!.Value.Transform(default).Y + Math.Min(120, sheet.Bounds.Height);
            Assert.InRange(firstLine, 0, work.Viewport.Height + 1);
            if (View.Bounds.Width > 1300)
            {
                AssertFits(solution, View, "Rozwiązanie");
            }

            Screen.NextCommand.Execute(null);
            await Settle();
        });
    }

    [Fact]
    public async Task Variant_list_fits()
    {
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.MelodyRhythm).SelectCommand.Execute(null);
        await Show(1400, 900);
        AssertTextsFit(GetView<DictationOptionsView>());
    }
}
