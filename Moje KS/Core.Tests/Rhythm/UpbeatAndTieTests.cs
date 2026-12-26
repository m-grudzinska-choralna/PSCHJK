using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.Rhythm;

/// <summary>Układanie dyktand, dźwięki przedłużone łukiem, sprawdzanie, belki i odtwarzanie.</summary>
[DisplayName("14b. Przedtakt i łuk")]
public sealed class UpbeatAndTieTests
{
    private const int Quarter = RhythmicValue.Quarter;

    private static readonly DictationKind[] WithUpbeat = { DictationKind.Rhythm, DictationKind.Melody, DictationKind.MelodyRhythm, DictationKind.Memory, DictationKind.Singing, DictationKind.Tapping };
    private static readonly DictationKind[] WithTies = { DictationKind.Rhythm, DictationKind.MelodyRhythm, DictationKind.Memory, DictationKind.Tapping };

    /// <summary>Po sześć dyktand na każde metrum klasy i na 2, 4 i 8 taktów.</summary>
    private static IReadOnlyList<(Dictation Dictation, int Bars)> Create(StudyLevel level, DictationKind kind, bool hasFeatures = true)
    {
        const int count = 6;
        var generator = new DictationGenerator(new Random(level.Number));
        return (
            from metre in DictationGenerator.GetMetres(kind, level)
            from bars in new[] { 2, 4, 8 }
            where kind != DictationKind.Puzzle || bars > 2
            from index in Enumerable.Range(0, count)
            select (generator.Create(new DictationRequest(
                kind, level, Tonality: null, metre, bars, Bass: index % 2 == 0, IsRhythmOnly: kind == DictationKind.Rhythm, HasFeatures: hasFeatures)), bars))
            .ToList();
    }

    private static bool HasTie(Dictation dictation) => dictation.Bars.SelectMany(bar => bar).Any(note => note.IsTied);

    public static TheoryData<int> Classes => new() { 1, 2, 3, 4, 5, 6 };

    [Theory]
    [MemberData(nameof(Classes))]
    public void Classes_from_the_third_know_both(int classNumber)
    {
        var level = Ask.Class(classNumber);
        Assert.Equal(classNumber >= 3 ? new[] { "przedtakt", "łuk" } : Array.Empty<string>(), level.Features.Take(2).Select(feature => feature.Title));
        foreach (var kind in DictationKindInfo.All.Where(info => info.IsDictation && info.Kind != DictationKind.Song).Select(info => info.Kind))
        {
            var dictations = Create(level, kind).Select(item => item.Dictation).ToList();
            Check(dictations.Count(dictation => dictation.Upbeat > 0), WithUpbeat.Contains(kind), "przedtakt");
            Check(dictations.Count(HasTie), WithTies.Contains(kind), "łuk");

            void Check(int found, bool isPossible, string name)
            {
                if (isPossible && classNumber >= 3)
                {
                    // Trafia się często, ale nie zawsze
                    Assert.True(found > dictations.Count / 8 && found < dictations.Count * 3 / 4, $"{kind}, {name}: {found} z {dictations.Count}");
                }
                else
                {
                    Assert.True(found == 0, $"{kind}, {name}: {found}");
                }
            }
        }
    }

    // Melodie do rozpoznawania są grane i rysowane bez przedtaktu
    [Fact]
    public void Melodies_for_other_exercises_have_neither() => Assert.All(
        WithUpbeat.SelectMany(kind => Create(Ask.Class(6), kind, hasFeatures: false)),
        item => Assert.True(item.Dictation.Upbeat == 0 && !HasTie(item.Dictation) && item.Dictation.Bars.Count == item.Bars));

    [Theory]
    [MemberData(nameof(Classes))]
    public void Bars_are_full_and_the_last_completes_the_upbeat(int classNumber) => Assert.All(
        WithUpbeat.SelectMany(kind => Create(Ask.Class(classNumber), kind)),
        item =>
        {
            var (dictation, count) = item;
            var lengths = dictation.Bars.Select(bar => bar.Sum(note => note.Duration)).ToList();
            Assert.Equal(count, dictation.NumberedBars);
            Assert.Equal(Enumerable.Range(0, lengths.Count).Select(dictation.GetLength), lengths);
            var full = dictation.Metre.Length;
            if (dictation.Upbeat == 0)
            {
                Assert.All(lengths, length => Assert.Equal(full, length));
                Assert.Equal(Enumerable.Range(1, count).Cast<int?>(), Enumerable.Range(0, lengths.Count).Select(dictation.GetNumber));
                return;
            }

            Assert.Equal(full, lengths[0] + lengths[^1]);
            Assert.Equal(dictation.Metre.Beat, lengths[0]);
            Assert.All(lengths.Skip(1).SkipLast(1), length => Assert.Equal(full, length));
            Assert.DoesNotContain(dictation.Bars[0], note => note.IsRest || note.IsTied);
            Assert.Equal(Enumerable.Range(1, count).Cast<int?>().Prepend(null), Enumerable.Range(0, lengths.Count).Select(dictation.GetNumber));
        });

    [Fact]
    public void Upbeat_leads_from_the_dominant_to_the_tonic()
    {
        var melodies = new[] { 3, 4, 5, 6 }.SelectMany(number => Create(Ask.Class(number), DictationKind.MelodyRhythm))
            .Select(item => item.Dictation).Where(dictation => dictation.Upbeat > 0).ToList();
        int GetDegree(Dictation dictation, DictationNote note) => DictationGenerator.GetDegree(dictation.Tonality, note.Note.Number);
        Assert.All(melodies, melody =>
        {
            Assert.Contains(GetDegree(melody, melody.Bars[0][0]), new[] { 0, 2, 4 });
            Assert.Equal(0, GetDegree(melody, melody.Bars[^1].Last(note => !note.IsRest)));
        });
        var dominants = melodies.Count(melody => GetDegree(melody, melody.Bars[0][0]) == 4);
        Assert.True(dominants > melodies.Count / 2, $"{dominants} z {melodies.Count}");
        var chords = melodies.Count(melody => GetDegree(melody, melody.Bars[1].First(note => !note.IsRest)) is 0 or 2 or 4);
        Assert.True(chords > melodies.Count * 2 / 3, $"{chords} z {melodies.Count}");
    }

    [Theory]
    [MemberData(nameof(Classes))]
    public void Ties_are_needed_and_can_be_heard(int classNumber) => Assert.All(
        WithTies.SelectMany(kind => Create(Ask.Class(classNumber), kind)).Where(item => HasTie(item.Dictation)),
        item =>
        {
            var (dictation, count) = item;
            var sounds = DictationSound.Find(dictation, dictation.Bars);
            var tied = sounds.Where(sound => sound.Parts.Count > 1).ToList();
            Assert.DoesNotContain(sounds, sound => sound.IsBroken);
            Assert.InRange(tied.Count, 1, Math.Max(1, (count + 1) / 4));
            Assert.Equal(dictation.Bars.Sum(bar => bar.Count), sounds.Sum(sound => sound.Parts.Count));
            foreach (var sound in tied)
            {
                Assert.Equal(2, sound.Parts.Count);
                var notes = sound.Parts.Select(part => dictation.Bars[part.Bar][part.Index]).ToList();
                Assert.DoesNotContain(notes, note => note.Note.IsTriplet);

                // Na dwie nuty rozdziela ją kreska taktowa albo to, że jedna taka nuta nie istnieje
                Assert.True(sound.Parts[1].Bar > sound.Bar || RhythmicValue.FromDuration(sound.Length) is null);
                Assert.NotEqual((0, 0), sound.Parts[0]);
                Assert.True(sound.Parts[1].Bar < dictation.Bars.Count - 1 || sound.Bar == dictation.Bars.Count - 1);
                Assert.True(notes[0].Duration >= Quarter);
                if (classNumber < 5)
                {
                    Assert.True(notes[1].Duration >= Quarter / 2 && notes[1].Duration <= notes[0].Duration);
                }
            }
        });

    [Theory]
    [MemberData(nameof(Classes))]
    public void There_is_a_button_for_every_value(int classNumber)
    {
        var level = Ask.Class(classNumber);
        Assert.All(WithUpbeat.SelectMany(kind => Create(level, kind)), item => Assert.All(
            item.Dictation.Bars.SelectMany(bar => bar),
            note => Assert.Contains(note.IsRest ? -note.Duration : note.Duration, level.GetValues(item.Dictation.Metre))));
    }

    // Bez ćwierćnuty z ósemką nie ma czym dopełnić ósemkowego przedtaktu
    [Theory]
    [InlineData("3/8", "8 8 8", 0)]
    [InlineData("6/8", "8 8 8", 0)]
    [InlineData("3/8", "4 8", 24)]
    [InlineData("6/8", "4 8", 24)]
    [InlineData("2/4", "8 8", 48)]
    [InlineData("3/4", "", 48)]
    [InlineData("4/4", "", 48)]
    public void Upbeat_needs_rhythms_of_the_range(string metre, string rhythm, int expected)
    {
        var level = Ask.Own(3, own =>
        {
            own.Metres = new() { metre };
            own.Rhythms = new() { rhythm };
        });
        Assert.Equal(expected, level.GetUpbeat(level.Metres[0]));
        var upbeats = Create(level, DictationKind.Rhythm).Select(item => item.Dictation).ToList();
        Assert.Equal(expected > 0 ? new[] { 0, expected } : new[] { 0 }, upbeats.Select(dictation => dictation.Upbeat).Distinct().Order());
        Assert.All(upbeats.SelectMany(dictation => dictation.Bars).SelectMany(bar => bar), note => Assert.Contains(note.Duration, level.GetValues(level.Metres[0])));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void Own_range_chooses_each_of_them(bool hasUpbeat, bool hasTies)
    {
        // Także w zakresie wychodzącym z klasy, która ich jeszcze nie zna
        var level = Ask.Own(2, own => own.Features = new[] { hasUpbeat ? "upbeat" : "?", hasTies ? "tie" : "?" }.ToList());
        var dictations = Create(level, DictationKind.MelodyRhythm).Select(item => item.Dictation).ToList();
        Assert.Equal(hasUpbeat, dictations.Any(dictation => dictation.Upbeat > 0));
        Assert.Equal(hasTies, dictations.Any(HasTie));
        Assert.Equal(level.Features, StudyLevel.Create(level.ToOwn("w2", "Kopia")).Features);
    }

    [Fact]
    public void Editor_saves_the_choice()
    {
        var editor = new StudyLevelEditor(Ask.Class(3).ToOwn("w1", "Trzecia"), Array.Empty<string>(), isNew: true);
        var section = editor.Sections.Single(item => item.Title == "Dodatki w dyktandach");
        Assert.All(section.Items.Take(2), item => Assert.True(item.IsSelected && item.CanChange));
        section.Items.Single(item => item.Title == "łuk").IsSelected = false;
        Assert.Equal(new[] { "upbeat" }, editor.CreateLevel().Features);

        editor.SelectedClass = Ask.Class(2);
        Assert.Empty(editor.CreateLevel().Features);
    }

    [Fact]
    public void Range_saved_by_an_older_version_has_neither()
    {
        using var storage = new Storage();
        storage.Saved[StudySettings.Key] = """
            {"Selected":"w1","Own":[{"Code":"w1","Name":"Piąta a","Class":5,"Tonalities":["C-dur"],"Metres":["2/4"],"Intervals":[],"Chords":[],"Rhythms":["8 8"],
            "TrebleFrom":20,"TrebleTo":34,"BassFrom":9,"BassTo":23}],"Topics":{},"Options":{}}
            """;
        var own = Assert.Single(StudySettings.Load().Own);
        Assert.Equal("Piąta a", own.Name);
        Assert.Empty(StudyLevel.Create(own).Features);
    }

    [Fact]
    public void Happy_Birthday_starts_with_an_upbeat()
    {
        var song = DictationSong.All.Single(item => item.Title == "Happy Birthday");
        Assert.DoesNotContain(song, DictationSong.GetFor(Ask.Class(3)));
        Assert.Contains(song, DictationSong.GetFor(Ask.Class(4)));
        Assert.DoesNotContain(song, DictationSong.GetFor(Ask.Own(4, own => own.Features.Remove("upbeat"))));
        Assert.All(DictationSong.All, item => Assert.Equal(item == song ? Quarter : 0, item.Upbeat));

        var dictation = new DictationGenerator().Create(new DictationRequest(
            DictationKind.Song, Ask.Class(4), Tonality.CMajor, Metre: null, 4, Bass: false, IsRhythmOnly: false, Song: song));
        Assert.Equal((Quarter, 8), (dictation.Upbeat, dictation.NumberedBars));
        Assert.Equal(Enumerable.Range(0, 9).Select(dictation.GetLength), dictation.Bars.Select(bar => bar.Sum(note => note.Duration)));
        Assert.Equal(
            "g g | a g c | h g g | a g d | c g g | g e c | h a f f | e c d | c",
            string.Join(" | ", dictation.Bars.Select(bar => string.Join(" ", bar.Select(note => note.Note.BaseLetterName)))));
        var keys = dictation.Bars.SelectMany(bar => bar).Select(note => note.Note.MidiKey).ToList();
        Assert.Equal(12, keys.Max() - keys[0]);
        Assert.Equal(keys[0], keys.Min());
    }

    /// <summary>Dźwięki zapisane jako „takt.miejsce:długość”, a za złym łukiem stoi „!”.</summary>
    [Theory]
    [InlineData("2/4", "4 4 | 2", "0.0:48 0.48:48 1.0:96")]
    [InlineData("2/4", "4~ 4 | 2", "0.0:96 1.0:96")]
    [InlineData("2/4", "4 4~ | 4 4", "0.0:48 0.48:96 1.48:48")]
    [InlineData("2/4", "4 4~ | 2~ | 2", "0.0:48 0.48:240")]
    [InlineData("2/4", "4 4a~ | 4 4", "0.0:48 0.48:48! 1.0:48 1.48:48")]
    [InlineData("2/4", "4~ p4 | 2", "0.0:48! 0.48:48 1.0:96")]
    [InlineData("2/4", "2 | 4 4~", "0.0:96 1.0:48 1.48:48!")]
    // W niepełnym albo przepełnionym takcie nuty nie leżą obok siebie
    [InlineData("2/4", "4~ | 4 4", "0.0:48! 1.0:48 1.48:48")]
    [InlineData("2/4", "2 4~ | 4 4", "0.0:96 0.96:48! 1.0:48 1.48:48")]
    [InlineData("2/4", "2~ | | 2", "0.0:96! 2.0:96")]
    public void Tied_notes_are_one_sound(string metre, string text, string expected)
    {
        var bars = Score.Read(text);
        var dictation = new Dictation(DictationKind.Memory, Tonality.CMajor, Score.GetMetre(metre), Bass: false, IsRhythmOnly: false, bars);
        Assert.Equal(expected, string.Join(" ", DictationSound.Find(dictation, bars).Select(sound =>
            $"{sound.Bar}.{sound.Position}:{sound.Length}{(sound.IsBroken ? "!" : string.Empty)}")));
    }

    [Fact]
    public void Tie_can_lead_from_the_upbeat()
    {
        var dictation = Score.CreateDictation("3/4", "4~ | 4 2 | 2");
        Assert.Equal(new[] { 96, 96, 96 }, DictationSound.Find(dictation, dictation.Bars).Select(sound => sound.Length));
    }

    // Wysokość na jednej linii nie ma znaczenia
    [Fact]
    public void Tie_in_a_rhythm_ignores_pitch()
    {
        var dictation = Score.CreateDictation("2/4", "4a~ 4 | 2");
        Assert.Equal(2, DictationSound.Find(dictation, dictation.Bars).Count);
    }

    [Theory]
    // To samo, co słychać, można zapisać inaczej
    [InlineData("3/4", "2~ 8 8 | 2.", "2~ 8 8 | 2.", 3, 3, "", "")]
    [InlineData("3/4", "2~ 8 8 | 2.", "4~ 4.  8 | 2.", 3, 3, "", "")]
    [InlineData("3/4", "2 4 | 2.", "4~ 4 4 | 4~ 2", 3, 3, "", "")]
    // Bez łuku ta sama nuta brzmi dwa razy
    [InlineData("3/4", "2~ 8 8 | 2.", "2 8 8 | 2.", 2, 3, "1", "nuta przedłużona łukiem")]
    [InlineData("3/4", "4 2~ | 4 2 | 2.", "4 2 | 4 2 | 2.", 3, 4, "1 2", "nuta przedłużona łukiem")]
    // Zbędny łuk
    [InlineData("3/4", "2 4 | 2.", "2~ 4 | 2.", 1, 3, "1", "półnuta")]
    [InlineData("3/4", "4 8 8 4 | 2.", "4 8~ 8 4 | 2.", 3, 5, "1", "dwie ósemki")]
    // Łuk do nuty o innej wysokości niczego nie przedłuża
    [InlineData("3/4", "2 4a | 2.", "2~ 4a | 2.", 2, 3, "1", "półnuta")]
    // Przedtakt
    [InlineData("3/4", "8 8 | 2 4 | 2", "8 8 | 2 4 | 2", 5, 5, "", "")]
    [InlineData("3/4", "8 8 | 2 4 | 2", "4 | 2 4 | 2", 3, 5, "0", "dwie ósemki")]
    [InlineData("3/8", "8 | 4 8 | 4", "8 | 8 4 | 4", 2, 4, "1", "ćwierćnuta i ósemka")]
    public void Checking_compares_what_sounds(string metre, string text, string written, int right, int total, string wrongBars, string missed)
    {
        var dictation = Score.CreateDictation(metre, text, isRhythmOnly: false);
        var answer = Score.Write(dictation, written);
        Assert.True(answer.IsComplete);
        Assert.Equal((right, total), answer.Check());
        Assert.Equal(wrongBars.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).Select(bar => dictation.Upbeat > 0 ? bar : bar - 1), answer.GetWrongBars());
        Assert.Equal(wrongBars.Length == 0, answer.IsCorrect);
        Assert.Equal(missed, string.Join(", ", answer.GetMistakes().MissedRhythms));
    }

    // Obie nuty pod łukiem są dobre albo złe razem
    [Fact]
    public void Both_tied_notes_have_the_same_mark()
    {
        var dictation = Score.CreateDictation("3/4", "4 2~ | 4 2 | 2.", isRhythmOnly: false);
        var answer = Score.Write(dictation, "4 2a~ | 4a 2 | 2.");
        Assert.Equal((3, 4), answer.Check());
        Assert.Equal((0, 1), (answer.GetMistakes().Rhythm, answer.GetMistakes().Pitch));

        // Uczeń poprawia nutę w obu taktach, także w tym, w którym nic się nie zaczyna
        Assert.Equal(new[] { 0, 1 }, answer.GetWrongBars());
        var colors = answer.CreateSheet(isEditable: true, isMarked: true).SelectMany(bar => bar.Notes).Select(note => note.Color).ToList();
        Assert.Equal(colors[1], colors[2]);
        Assert.NotEqual(colors[0], colors[1]);
        Assert.Equal(colors[0], colors[3]);
    }

    [Fact]
    public void Tie_stays_when_the_note_changes_and_goes_with_a_rest()
    {
        var dictation = Score.CreateDictation("3/4", "2~ 8 8 | 2.", isRhythmOnly: false);
        var answer = DictationAnswer.CreateEmpty(dictation, giveFirstNote: false);
        Assert.Null(answer.TieNote);
        Assert.False(answer.ToggleTie());

        var note = Score.Read("4")[0][0];
        answer.Add(note);
        Assert.True(answer.ToggleTie());
        Assert.True(answer.HasBrokenTie);
        answer.Add(note);
        Assert.False(answer.HasBrokenTie);

        // Zaznaczona nuta zamiast ostatniej
        answer.Select(0);
        Assert.True(answer.TieNote!.IsTied);
        answer.ReplaceSelected(note.WithDuration(Quarter / 2));
        Assert.True(answer.TieNote!.IsTied);
        answer.ReplaceSelected(DictationNote.CreateRest(Quarter, bass: false));
        Assert.False(answer.TieNote!.IsTied);
        Assert.False(answer.ToggleTie());
        answer.ReplaceSelected(note);
        Assert.False(answer.TieNote!.IsTied);
        Assert.True(answer.ToggleTie() && answer.ToggleTie());
        Assert.False(answer.TieNote!.IsTied);
    }

    [Theory]
    // Przedtakt jest końcem taktu, więc jego belki dzielą się tak jak tam
    [InlineData("4/4", "8 8", 48, "1 0")]
    [InlineData("3/4", "16 16 8", 48, "2 1 0")]
    [InlineData("6/8", "8 8 8", 0, "1 1 0")]
    [InlineData("6/8", "8 8 8", 24, "1 0 0")]
    [InlineData("4/4", "8 8 8 8", 0, "1 0 1 0")]
    public void Beams_of_the_upbeat(string metre, string codes, int start, string expected)
    {
        var notes = Score.Read(codes)[0].Select(note => DictationSheet.CreateNote(note)).ToList();
        Assert.Equal(expected, string.Join(" ", RhythmicGrouping.CreateBar(notes, Score.GetMetre(metre), start).Select(note => note.BeamsToNext)));
    }

    [Fact]
    public void Beams_of_the_upbeat_on_the_staff()
    {
        var dictation = Score.CreateDictation("6/8", "8 8 | 4. 4 8 | 4. 8");
        var full = Score.CreateDictation("6/8", "8 8 8 8 | 4. 4 8 | 4");
        Assert.Equal("1 0", GetBeams(dictation, dictation.Upbeat));

        // Cztery ósemki przed kreską to ostatnia ósemka pierwszej trójki i cała druga
        Assert.Equal("0 1 1 0", GetBeams(full, full.Upbeat));
        Assert.Equal("0 1 1 0", string.Join(" ", Score.Write(full, "8 8 8 8 | 4. 4 8 | 4").CreateSheet(isEditable: true, isMarked: false)[0].Notes.Select(note => note.BeamsToNext)));

        static string GetBeams(Dictation dictation, int upbeat) => string.Join(" ", DictationSheet
            .CreateRow(Tonality.CMajor, dictation.Metre, bass: false, isRhythmOnly: true, dictation.Bars, upbeat: upbeat).Bars[0].Notes.Select(note => note.BeamsToNext));
    }

    [Fact]
    public void Solution_shows_ties_and_numbers()
    {
        var dictation = Score.CreateDictation("3/4", "4 | 2 4~ | 4 2 | 2");
        var row = DictationSheet.CreateRow(
            dictation.Tonality, dictation.Metre, dictation.Bass, dictation.IsRhythmOnly, dictation.Bars, offset: 0, dictation.Upbeat);
        Assert.Equal(new int?[] { null, 1, 2, 3 }, row.Bars.Select(bar => bar.Number));
        Assert.All(row.Bars, bar => Assert.Equal(0, bar.FreeSpace));
        var notes = row.Bars.SelectMany(bar => bar.Notes).ToList();
        Assert.Equal(new[] { 2 }, Enumerable.Range(0, notes.Count).Where(index => notes[index].IsTiedToNext));
        Assert.Equal(new[] { 3 }, Enumerable.Range(0, notes.Count).Where(index => notes[index].IsTiedFromPrevious));

        // Pusty zapis ucznia ma tyle samo miejsca
        var empty = DictationAnswer.CreateEmpty(dictation, giveFirstNote: false).CreateSheet(isEditable: true, isMarked: false);
        Assert.Equal(new int?[] { null, 1, 2, 3 }, empty.Select(bar => bar.Number));
        Assert.Equal(new int?[] { 0, 1, 2, 3 }, empty.Select(bar => bar.Index));
        Assert.Equal(new[] { 1.0, 3, 3, 2 }, empty.Select(bar => Math.Round(bar.FreeSpace / empty[0].FreeSpace, 6)));
    }

    private static readonly double Beat = 60.0 / 60;

    /// <summary>Tempo 60, więc ćwierćnuta trwa sekundę. Stukanie to ksylofon.</summary>
    private static (List<(double Start, double Seconds)> Notes, List<(double Start, bool IsStrong)> Clicks) Play(
        Dictation dictation, bool countIn, bool hasPulse, int first = 0, int? count = null)
    {
        var bars = dictation.Bars.Skip(first).Take(count ?? dictation.Bars.Count).ToList();
        var score = DictationPlayback.Create(new[] { bars }, dictation.Metre, 60, isFlat: false, countIn, hasPulse, first == 0 ? dictation.Upbeat : 0);
        return (
            score.Where(tone => tone.Timbre is null).Select(tone => (Round(tone.Start), Round(tone.Seconds))).ToList(),
            score.Where(tone => tone.Timbre is not null).OrderBy(tone => tone.Start).Select(tone => (Round(tone.Start), tone.Gain > 0.3)).ToList());

        static double Round(double value) => Math.Round(value / Beat, 6);
    }

    [Fact]
    public void Tied_notes_sound_once()
    {
        var (notes, clicks) = Play(Score.CreateDictation("3/4", "4 2~ | 8 8 2a~ | 2.", isRhythmOnly: false), countIn: false, hasPulse: false);
        Assert.Empty(clicks);

        // Łuk do dźwięku o innej wysokości niczego nie łączy
        Assert.Equal(new[] { (0.0, 1.0), (1.0, 2.5), (3.5, 0.5), (4.0, 2.0), (6.0, 3.0) }, notes);
    }

    [Theory]
    [InlineData("3/4", "4 | 2. | 2", 5, 1)]
    [InlineData("3/4", "2. | 2.", 6, 0)]
    [InlineData("4/4", "4 | 1 | 2.", 7, 1)]
    [InlineData("3/8", "8 | 4 8 | 4", 2.5, 0.5)]
    public void Count_in_ends_where_the_upbeat_starts(string metre, string text, double start, double upbeat)
    {
        var dictation = Score.CreateDictation(metre, text);
        var (notes, clicks) = Play(dictation, countIn: true, hasPulse: true);
        Assert.Equal(start, notes[0].Start);

        // Stuknięcia są równe i bez przerwy od odliczania do końca melodii, a mocne wypadają na początku taktów
        var beat = (double)dictation.Metre.Beat / Quarter;
        var end = start + dictation.Bars.Sum(bar => bar.Sum(note => note.Duration)) / (double)Quarter;
        Assert.Equal(Enumerable.Range(0, (int)Math.Round(end / beat)).Select(index => index * beat), clicks.Select(click => click.Start));
        var bar = (double)dictation.Metre.Length / Quarter;
        Assert.Equal(clicks.Where(click => click.Start % bar == 0), clicks.Where(click => click.IsStrong));
        Assert.Equal(0, (start + upbeat) % bar);
    }

    [Fact]
    public void Fragment_after_the_upbeat_starts_with_a_full_bar()
    {
        var (notes, clicks) = Play(Score.CreateDictation("3/4", "4 | 2. | 4 2 | 2"), countIn: true, hasPulse: true, first: 2, count: 1);
        Assert.Equal(6, notes[0].Start);
        Assert.Equal(new[] { 0.0, 3, 6 }, clicks.Where(click => click.IsStrong).Select(click => click.Start));
    }
}
