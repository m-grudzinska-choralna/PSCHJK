using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.ViewModels;

/// <summary>Uczeń śpiewa z nut, słucha wzoru i sam się ocenia.</summary>
[DisplayName("18a. Zaśpiewaj z nut")]
public sealed class SingingTests
{
    // Skala dziecięcego głosu, w której mają się mieścić melodie: od as małego do eis dwukreślnego
    private const int LowestKey = 56;
    private const int HighestKey = 77;

    private readonly Student _student = new(3, DictationKind.Singing);

    private DictationViewModel Screen => _student.Screen;

    private IReadOnlyList<StudyAnswer> Results => _student.Results.Get(StudyExercise.Get(DictationKind.Singing, isRhythmOnly: false));

    private IReadOnlyList<string> Fragments => Screen.Fragments.Select(fragment => fragment.Label).ToList();

    private void Move(string step)
    {
        Assert.Equal((true, step), (Screen.HasSingingStep, Screen.SingingStepText));
        Screen.MoveSingingCommand.Execute(null);
    }

    private void Rate(int number) => Screen.Ratings[number - 1].SelectCommand.Execute(null);

    private void Open(int classNumber, string way)
    {
        Screen.SelectedLevel = Ask.Class(classNumber);
        _student.Choose(way);
    }

    private void Play(string fragment) => Screen.Fragments.Single(item => item.Label == fragment).PlayCommand.Execute(null);

    private static IReadOnlyList<int> GetKeys(IEnumerable<IReadOnlyList<DictationNote>> bars) =>
        bars.SelectMany(bar => bar).Where(note => !note.IsRest).Select(note => note.Note.MidiKey).ToList();

    private static IReadOnlyList<int> GetMelody(IEnumerable<NoteSound.ScoreTone>? score) =>
        score!.Where(tone => tone.Timbre != NoteTimbre.Xylophone).Select(tone => tone.MidiKey).ToList();

    private IReadOnlyList<string?> GetNames(int row = 0) =>
        ((SheetBarsRow)Screen.Rows![row]).Bars.SelectMany(bar => bar.Notes).Where(note => !note.IsRest).Select(note => note.Caption).ToList();

    /// <summary>Melodie, takie jakie dostaje uczeń.</summary>
    private static IReadOnlyList<SingingTask> Create(StudyLevel level, string way, bool bass = false, int count = 60, Tonality? tonality = null)
    {
        var random = new Random(7);
        var generator = new DictationGenerator(random);
        return Enumerable.Range(0, count)
            .Select(index => SingingTask.Create(
                generator, new DictationRequest(
                    DictationKind.Singing, level, tonality, Metre: null, index % 2 == 0 ? 4 : 8, bass, IsRhythmOnly: false, HasFeatures: true), way, random))
            .ToList();
    }

    // ---- Melodie ----

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void Melodies_are_easy_to_sing(int classNumber)
    {
        var level = Ask.Class(classNumber);
        foreach (var bass in new[] { false, true })
        {
            foreach (var task in Create(level, SingingTask.FromNotes, bass))
            {
                var melody = task.Written;
                Assert.Same(melody, task.Sung);
                Assert.Contains(melody.Tonality, level.Tonalities);
                Assert.Contains(melody.Metre, level.Metres);

                // W kluczu basowym te same dźwięki są oktawę niżej
                var keys = GetKeys(melody.Bars).Select(key => key + (bass ? 12 : 0)).ToList();
                Assert.InRange(keys.Min(), LowestKey, HighestKey);
                Assert.InRange(keys.Max(), LowestKey, HighestKey);

                var tonic = melody.Tonality.CreateScale(ScaleVariant.Natural, bass: false)[0].MidiKey;
                Assert.Equal(0, (keys[^1] - tonic) % 12);
                var step = keys[^1] - keys[^2];
                Assert.True((keys[^2] - tonic + 24) % 12 == 11 ? step == 1 : Math.Abs(step) <= 7, $"Zakończenie: {step} półtonów");

                // Łuki i dźwięki spoza gamy byłyby za trudne od razu z nut
                Assert.DoesNotContain(melody.Bars.SelectMany(bar => bar), note => note.IsTied);
                Assert.All(melody.Bars.Skip(1).Take(melody.Bars.Count - 2), bar => Assert.Equal(melody.Metre.Length, bar.Sum(note => note.Duration)));
            }
        }
    }

    [Fact]
    public void Rhythms_and_leaps_come_from_earlier_classes()
    {
        Assert.Equal(new[] { 1, 2, 2, 2, 3, 4 }, StudyLevel.Classes.Select(level => SingingTask.Simplify(level).Number));
        var advanced = SingingTask.Simplify(Ask.Class(6));
        Assert.Contains(advanced.Rhythms, cell => cell.Code == "8 4 8");
        Assert.DoesNotContain(advanced.Rhythms, cell => cell.Code is "16 8 16" or "p16 16 8" or "8. 16 8");

        // Szesnastki dochodzą w klasie 3, a śpiewa się je od 5
        Assert.DoesNotContain(SingingTask.Simplify(Ask.Class(4)).Rhythms, cell => cell.Code.Contains("16"));
        Assert.Contains(SingingTask.Simplify(Ask.Class(5)).Rhythms, cell => cell.Code == "16 16 16 16");
        Assert.All(StudyLevel.Classes, level =>
        {
            var easy = SingingTask.Simplify(level);
            Assert.Equal(level.Tonalities.OrderBy(tonality => tonality.Name), easy.Tonalities.OrderBy(tonality => tonality.Name));
            Assert.Equal(level.Metres, easy.Metres);
        });

        var own = Ask.Own(6, level => level.Rhythms = new List<string> { "16 8 16" });
        Assert.Same(own, SingingTask.Simplify(own));
    }

    [Fact]
    public void Upbeat_and_minor_variants_happen()
    {
        var melodies = Create(Ask.Class(6), SingingTask.FromNotes, count: 120).Select(task => task.Written).ToList();
        Assert.Contains(melodies, melody => melody.Upbeat > 0);
        Assert.Contains(melodies, melody => melody.Variant == MinorVariant.Dorian);
        Assert.Contains(melodies, melody => melody.Variant is { Scale: ScaleVariant.Natural });
        Assert.All(Create(Ask.Class(2), SingingTask.FromNotes), task => Assert.Equal(0, task.Written.Upbeat));
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    [InlineData(6, true)]
    public void Melody_moves_to_another_key(int classNumber, bool bass)
    {
        var level = Ask.Class(classNumber);
        var directions = new HashSet<int>();
        foreach (var task in Create(level, SingingTask.InOtherKey, bass))
        {
            var (written, sung) = (task.Written, task.Sung);
            Assert.NotEqual(written.Tonality, sung.Tonality);
            Assert.Equal(written.Tonality.IsMajor, sung.Tonality.IsMajor);
            Assert.Contains(sung.Tonality, level.Tonalities);

            // Każdy dźwięk przesuwa się tak samo: o sekundę albo tercję
            var (from, to) = (GetKeys(written.Bars), GetKeys(sung.Bars));
            var shift = Assert.Single(from.Zip(to, (first, second) => second - first).Distinct());
            Assert.InRange(Math.Abs(shift), 1, 4);
            directions.Add(Math.Sign(shift));
            Assert.Equal(
                0, (sung.Tonality.CreateScale(ScaleVariant.Natural, false)[0].MidiKey - written.Tonality.CreateScale(ScaleVariant.Natural, false)[0].MidiKey - shift) % 12);
            Assert.Equal(written.Bars.SelectMany(bar => bar).Select(note => (note.Duration, note.IsRest)), sung.Bars.SelectMany(bar => bar).Select(note => (note.Duration, note.IsRest)));

            // Nazwa interwału zgadza się z liczbą półtonów
            var name = new[] { "", "sekundę małą", "sekundę wielką", "tercję małą", "tercję wielką" }[Math.Abs(shift)];
            Assert.Equal($"o {name} {(shift > 0 ? "wyżej" : "niżej")}", task.DescribeShift());

            // Najwyżej o sekundę poza wygodną skalą
            Assert.All(to, key => Assert.InRange(key + (bass ? 12 : 0), LowestKey - 2, HighestKey + 2));
        }

        Assert.Equal(new[] { -1, 1 }, directions.Order());
    }

    [Fact]
    public void Range_with_one_key_borrows_the_other_one()
    {
        var level = Ask.Own(4, own => own.Tonalities = new List<string> { "D-dur" });
        Assert.All(Create(level, SingingTask.InOtherKey), task =>
        {
            Assert.Equal("D-dur", task.Written.Tonality.Name);
            Assert.NotEqual("D-dur", task.Sung.Tonality.Name);
        });
    }

    // ---- Dźwięk ----

    [Theory]
    [InlineData(3, 0)]
    [InlineData(4, 4)]
    [InlineData(5, 4)]
    public void Key_is_given_as_the_class_knows_it(int classNumber, int chords)
    {
        foreach (var name in new[] { "D-dur", "a-moll" })
        {
            var tonality = Tonality.All.Single(item => item.Name == name);
            var task = Create(Ask.Class(classNumber), SingingTask.FromNotes, count: 1, tonality: tonality)[0];
            var tonic = tonality.CreateScale(ScaleVariant.Natural, false)[0].MidiKey;
            var third = tonality.IsMajor ? 4 : 3;
            var groups = task.CreateIntro(Ask.Class(classNumber), new Random(1)).GroupBy(tone => tone.Start).OrderBy(group => group.Key)
                .Select(group => string.Join(" ", group.Select(tone => (tone.MidiKey - tonic + 48) % 12).Distinct().Order())).ToList();

            // Na końcu zawsze rozłożona tonika i akord
            Assert.Equal(new[] { "0", $"{third}", "7", $"{third}", "0", $"0 {third} 7" }, groups.Skip(chords));
            if (chords > 0)
            {
                // T–S–D–T, a od klasy 5 dominanta ma septymę i rozwiązanie
                Assert.Equal($"0 {third} 7", groups[0]);
                Assert.Equal(tonality.IsMajor ? "0 5 9" : "0 5 8", groups[1]);
                Assert.Contains(groups[2], classNumber == 4 ? new[] { "2 7 11" } : new[] { "2 5 7 11", "5 7 11" });
                Assert.StartsWith($"0 {third}", groups[3]);
            }
        }
    }

    [Theory]
    [InlineData("2/4")]
    [InlineData("3/4")]
    [InlineData("6/8")]
    public void Count_in_has_only_the_pulse(string metre)
    {
        Screen.SelectedMetre = Screen.Metres.Single(option => option.Name == metre);
        Screen.Tempo = 60;
        Screen.TogglePlaybackCommand.Execute(null);
        var melody = Screen.Singing!.Sung;
        Assert.All(Screen.LastScore!, tone => Assert.Equal(NoteTimbre.Xylophone, tone.Timbre));

        // Dwa takty tym samym dźwiękiem, a potem puls do końca melodii
        var beat = melody.Metre.Unit == 8 ? 0.5 : 1.0;
        var bar = melody.Metre.Length / 48.0;
        var length = melody.Bars.SelectMany(notes => notes).Sum(note => note.Duration) / 48.0;
        var start = 2 * bar - melody.Upbeat / 48.0;
        Assert.Single(Screen.LastScore!.Where(tone => tone.Start < start - 0.01).Select(tone => tone.MidiKey).Distinct());
        Assert.Equal((int)Math.Round((start + length) / beat), Screen.LastScore!.Count);
        Assert.Equal(start + length - beat, Screen.LastScore!.Max(tone => tone.Start), 3);
        Assert.False(Screen.HasPulse);
    }

    [Fact]
    public void First_note_and_key_help_to_start()
    {
        Play("Pierwszy dźwięk");
        Assert.Equal(GetKeys(Screen.Singing!.Sung.Bars).Take(1), GetMelody(Screen.LastScore));
        Assert.True(Screen.IsTonicVisible);
        Screen.PlayTonicCommand.Execute(null);
        Assert.Equal(
            DictationPlayback.CreateTonic(Screen.Dictation!.Tonality, bass: false).Select(tone => tone.MidiKey), Screen.LastScore!.Select(tone => tone.MidiKey));
    }

    // ---- Ekran ----

    [Fact]
    public void Exercise_has_its_own_group()
    {
        var info = Screen.Kind;
        Assert.Equal((ExerciseGroup.Performing, ExerciseSection.Dictations, 1, StudyArea.Singing), (info.Group, info.Group.Section, info.FromClass, info.Area));
        Assert.True(Screen.IsTonalityVisible && Screen.IsMetreVisible && Screen.IsBarCountVisible && Screen.IsClefVisible && Screen.IsSolmizationVisible);
        Assert.False(Screen.IsPulseVisible || Screen.HasCheckButton || Screen.HasClearButton || Screen.HasRemoveButton || Screen.IsPaletteVisible
            || Screen.IsWrittenSoundVisible || Screen.IsFirstNoteVisible || Screen.HasOwnPlayback || Screen.IsWriting);
        Assert.DoesNotContain(info, WorksheetTask.Kinds);
        _student.Open(DictationKind.Rhythm);
        Assert.False(Screen.IsSinging || Screen.HasSingingStep || Screen.IsRatingVisible || Screen.CanLookAgain || Screen.IsSolmizationVisible);
        Assert.True(Screen.IsPulseVisible);
    }

    [Fact]
    public void Pupil_sings_listens_and_judges()
    {
        Screen.HasPulse = true;
        Assert.Equal("Przejrzyj nuty, posłuchaj tonacji i włącz odliczanie.", Screen.Message);
        Assert.Equal(("▶  Odliczanie", true), (Screen.PlayButtonText, Screen.AreNotesShown));
        Assert.Equal(new[] { "Pierwszy dźwięk" }, Fragments);
        Assert.All(GetNames(), name => Assert.Equal(" ", name));
        Assert.False(Screen.IsRatingVisible || Screen.IsNextReady);

        // Oceniać można dopiero po wzorze
        Rate(1);
        Screen.SelectByDigit(1);
        Assert.False(Screen.IsFinished);

        Move("Posłuchaj wzoru");
        Assert.Equal(GetKeys(Screen.Dictation!.Bars), GetMelody(Screen.LastScore));
        Assert.Equal(0, Screen.LastScore!.Min(tone => tone.Start), 3);
        Assert.DoesNotContain(Screen.LastScore!, tone => tone.Timbre == NoteTimbre.Xylophone);
        Assert.True(Screen.IsRatingVisible);
        Assert.False(Screen.HasSingingStep);
        Assert.Equal(new[] { "Odliczanie", "Takty 1–2", "3–4" }, Fragments);
        Assert.Equal(
            Screen.Dictation.Bars.SelectMany(bar => bar).Where(note => !note.IsRest).Select(note => note.Note.LetterName), GetNames());
        Screen.StopPlayback();
        Assert.Equal("▶  Wzór", Screen.PlayButtonText);
        Assert.Empty(Results);

        Rate(1);
        Assert.Equal("Brawo! Spróbuj teraz następnej melodii. Gwiazdki: +1.", Screen.Message);
        Assert.True(Screen.IsFinished && Screen.IsNextReady && Screen.HasSingingStep && !Screen.IsRatingVisible && !Screen.IsSingingStepMain);
        Assert.Equal((1, 1), (Assert.Single(Results).Right, Results[0].Total));
        Assert.Equal(1, _student.Review.Stars);
    }

    [Fact]
    public void Only_the_first_singing_counts()
    {
        Move("Posłuchaj wzoru");
        var melody = Screen.Dictation;
        Rate(3);
        Assert.Equal("Dobrze, że ćwiczysz! Śpiewaj razem ze wzorem, po jednym fragmencie. Gwiazdki: +1.", Screen.Message);
        Assert.Equal(MascotMood.Happy, Screen.Mood);

        // Ta sama melodia jeszcze raz, już z nazwami nut
        Move("Śpiewam jeszcze raz");
        Assert.Same(melody, Screen.Dictation);
        Assert.DoesNotContain(" ", GetNames());
        Assert.False(Screen.IsFinished);
        Assert.Equal("▶  Odliczanie", Screen.PlayButtonText);
        Move("Posłuchaj wzoru");
        Rate(1);
        Assert.Equal("Brawo! Spróbuj teraz następnej melodii.", Screen.Message);
        Assert.Equal((0, 1), (Assert.Single(Results).Right, Results[0].Total));
        Assert.Equal(1, _student.Review.Stars);

        Screen.NextCommand.Execute(null);
        Assert.NotSame(melody, Screen.Dictation);
        Assert.All(GetNames(), name => Assert.Equal(" ", name));
        Move("Posłuchaj wzoru");
        Rate(2);
        Assert.StartsWith("Prawie!", Screen.Message);
        Assert.Equal(new[] { 0, 0 }, Results.Select(answer => answer.Right));
        Assert.Equal(2, _student.Review.Stars);
    }

    [Fact]
    public void Notes_disappear_when_singing_from_memory()
    {
        Open(4, "z pamięci");
        Assert.Equal("Naucz się tej melodii na pamięć. Śpiewaj ją z nut, ile razy chcesz.", Screen.Message);
        Assert.True(Screen.AreNotesShown);
        Move("Schowaj nuty");
        Assert.Equal("Teraz zaśpiewaj tę melodię z pamięci.", Screen.Message);
        Assert.True(!Screen.AreNotesShown && Screen.CanLookAgain);
        Screen.LookAgainCommand.Execute(null);
        Assert.True(Screen.AreNotesShown && !Screen.CanLookAgain);
        Screen.LookAgainCommand.Execute(null);
        Move("Schowaj nuty");
        Move("Posłuchaj wzoru");
        Assert.True(Screen.AreNotesShown && !Screen.CanLookAgain);
        Assert.DoesNotContain(" ", GetNames());
        Rate(2);
        Assert.Equal(("śpiewanie z pamięci", 0, (string?)null), (Results[0].Asked, Results[0].Right, Results[0].Given));

        // Za drugim razem nazwy znikają razem z nutami
        Move("Śpiewam jeszcze raz");
        Assert.True(Screen.AreNotesShown);
        Assert.DoesNotContain(" ", GetNames());
        Move("Schowaj nuty");
        Assert.All(GetNames(), name => Assert.Equal(" ", name));
        Screen.UseSolmization = true;
        Assert.All(GetNames(), name => Assert.Equal(" ", name));
    }

    [Fact]
    public void Everything_sounds_in_the_other_key()
    {
        Open(5, "w innej tonacji");
        var task = Screen.Singing!;
        Assert.Equal($"Nuty są w {task.Written.Tonality}, a Ty zaśpiewaj w {task.Sung.Tonality}, {task.DescribeShift()}.", Screen.Message);
        Assert.Same(task.Written, Screen.Dictation);
        Assert.Single(Screen.Rows!);
        Assert.Equal(task.Written.Tonality, ((SheetBarsRow)Screen.Rows![0]).Tonality);

        Play("Pierwszy dźwięk");
        Assert.Equal(GetKeys(task.Sung.Bars)[0], Screen.LastScore![0].MidiKey);
        Screen.PlayTonicCommand.Execute(null);
        var tonic = task.Sung.Tonality.CreateScale(ScaleVariant.Natural, false)[0].MidiKey;
        Assert.Equal(0, (Screen.LastScore![^3].MidiKey - tonic) % 12);
        Assert.Equal(
            new[] { 0, task.Sung.Tonality.IsMajor ? 4 : 3, 7 },
            Screen.LastScore!.Where(tone => tone.Start < 0.1).Select(tone => (tone.MidiKey - tonic + 48) % 12).Distinct().Order());

        Move("Posłuchaj wzoru");
        Assert.Equal(GetKeys(task.Sung.Bars), GetMelody(Screen.LastScore));
        Assert.Equal($"Na dole jest ta sama melodia w {task.Sung.Tonality}.", Screen.Comment);
        Assert.Equal(new[] { task.Written.Tonality, task.Sung.Tonality }, Screen.Rows!.Cast<SheetBarsRow>().Select(row => row.Tonality));
        Assert.Equal(task.Sung.Bars.SelectMany(bar => bar).Where(note => !note.IsRest).Select(note => note.Note.LetterName), GetNames(row: 1));
        Play("Takty 1–2");
        Assert.Equal(GetKeys(task.Sung.Bars.Take(task.Sung.Upbeat > 0 ? 3 : 2)), GetMelody(Screen.LastScore));
        Play("3–4");
        Assert.Equal(GetKeys(task.Sung.Bars.TakeLast(2)), GetMelody(Screen.LastScore));
        Rate(1);
        Assert.Equal(string.Empty, Screen.Comment);
        Assert.Equal("śpiewanie w innej tonacji", Assert.Single(Results).Asked);
    }

    [Fact]
    public void Ways_of_singing_start_in_class_4()
    {
        Assert.False(Screen.HasSetting);
        Open(4, "w innej tonacji");
        Assert.Equal(("Śpiewam", "z nut, z pamięci, w innej tonacji"), (Screen.Setting!.Title, string.Join(", ", Screen.Setting.Items.Select(item => item.Name))));
        Screen.SelectedLevel = Ask.Class(2);
        Assert.False(Screen.HasSetting || Screen.Singing!.IsInOtherKey);
        Screen.SelectedLevel = Ask.Class(6);
        Assert.True(Screen.Singing!.IsInOtherKey);
    }

    // Osiem taktów od razu w innej tonacji to za dużo dla głosu i dla małego ekranu
    [Fact]
    public void Melodies_in_another_key_are_short()
    {
        Open(6, "z nut");
        Assert.Equal(new[] { 2, 4, 8 }, Screen.BarCounts);
        Screen.SelectedBarCount = 2;
        _student.Choose("w innej tonacji");
        Assert.Equal(new[] { 2, 4 }, Screen.BarCounts);
        Assert.Equal((2, 2), (Screen.SelectedBarCount, Screen.Singing!.Written.NumberedBars));
        _student.Choose("z pamięci");
        Screen.SelectedBarCount = 8;
        _student.Choose("w innej tonacji");
        Assert.Equal((4, 4), (Screen.SelectedBarCount, Screen.Singing!.Written.NumberedBars));
        _student.Choose("z nut");
        Assert.Equal((new[] { 2, 4, 8 }.Length, 4), (Screen.BarCounts.Count, Screen.SelectedBarCount));
    }

    [Fact]
    public void Rests_have_no_names()
    {
        var notes = Create(Ask.Class(4), SingingTask.FromNotes)
            .SelectMany(task => SingingTask.CreateRow(task.Written, note => note.LetterName).Bars).SelectMany(bar => bar.Notes).ToList();
        Assert.Contains(notes, note => note.IsRest);
        Assert.All(notes, note => Assert.Equal(note.IsRest ? " " : note.Note.LetterName, note.Caption));
    }

    // Długi opis zabierałby miejsce poleceniu
    [Fact]
    public void Only_the_key_is_described()
    {
        Open(6, "z nut");
        Screen.SelectedTonality = Screen.Tonalities.Single(item => item.Name == "c-moll");
        Screen.SelectedVariant = Screen.Variants.Single(item => item.Value == MinorVariant.Harmonic);
        Assert.Equal("c-moll harmoniczna", Screen.Details);
        Screen.SelectedTonality = Screen.Tonalities.Single(item => item.Name == "D-dur");
        Assert.Equal("D-dur", Screen.Details);
    }

    [Fact]
    public void Bass_clef_can_be_sung_an_octave_higher()
    {
        Assert.Equal("Zacznij po dwóch taktach stukania. Śpiewaj nazwami nut albo na „la”.", Screen.Comment);
        Screen.IsBass = true;
        Assert.Equal("Zacznij po dwóch taktach stukania. Możesz śpiewać oktawę wyżej.", Screen.Comment);
        Assert.All(((SheetBarsRow)Screen.Rows![0]).Bars, bar => Assert.True(bar.Bass));
        Move("Posłuchaj wzoru");
        Rate(2);
        Assert.Equal("melodie w kluczu basowym", Results[0].Asked);
    }

    [Fact]
    public void Names_can_be_solmization()
    {
        Screen.SelectedTonality = Screen.Tonalities.Single(option => option.Name == "D-dur");
        Move("Posłuchaj wzoru");
        Screen.UseSolmization = true;
        var expected = Screen.Dictation!.Bars.SelectMany(bar => bar).Where(note => !note.IsRest).Select(note =>
            new Dictionary<string, string>
            {
                ["d"] = "re", ["e"] = "mi", ["fis"] = "fa♯", ["g"] = "sol", ["a"] = "la", ["h"] = "si", ["cis"] = "do♯"
            }[note.Note.LetterName]);
        Assert.Equal(expected, GetNames());
        Rate(1);
        Assert.Equal("melodie durowe", Results[0].Asked);
    }

    [Fact]
    public void Enter_and_digits_lead_through_the_exercise()
    {
        Open(4, "z pamięci");
        Screen.Confirm();
        Assert.False(Screen.AreNotesShown);
        Screen.Confirm();
        Assert.True(Screen.IsRatingVisible);

        // Enter nie ocenia za ucznia
        Screen.Confirm();
        Assert.False(Screen.IsFinished);
        Screen.SelectByDigit(4);
        Assert.False(Screen.IsFinished);
        Screen.SelectByDigit(2);
        Assert.True(Screen.IsFinished);
        var melody = Screen.Dictation;
        Screen.Confirm();
        Assert.NotSame(melody, Screen.Dictation);
        Assert.Single(Results);
    }

    // ---- Co już umiem ----

    [Fact]
    public void Results_say_that_it_is_own_opinion()
    {
        for (var number = 1; number <= 6; number++)
        {
            Move("Posłuchaj wzoru");
            Rate(number <= 4 ? 1 : 2);
            Screen.NextCommand.Execute(null);
        }

        var results = new ResultsViewModel(_student.Results, new StudyViewModel(), _student.Review);
        results.OpenCommand.Execute(null);
        var area = results.Areas.Single(item => item.Title == "Śpiewanie");
        var row = Assert.Single(area.Rows);
        Assert.Equal(("Zaśpiewaj z nut", "4 z 6"), (row.Title, row.Score));
        Assert.Contains("własna ocena", row.Details);
        Assert.DoesNotContain(results.Areas.Where(item => item != area).SelectMany(item => item.Rows), item => item.Details.Contains("własna ocena"));
    }
}
