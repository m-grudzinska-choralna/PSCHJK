using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Listening;

[DisplayName("4. Cechy melodii")]
public sealed class MelodyFeatureExerciseTests
{
    private readonly MelodyFeatureExercise _exercise = new(new Random(1));

    private IReadOnlyList<EarQuestion> AskAbout(string feature, int classNumber, int count) =>
        Ask.Questions(_exercise, classNumber, count, topics: new[] { feature });

    private static string JoinTitles(EarQuestion question) => string.Join(", ", question.Answers.Select(answer => answer.Title));

    [Theory]
    [InlineData(1, "kierunek, takie same?, metrum", "kierunek, takie same?, metrum")]
    [InlineData(2, "kierunek, takie same?, metrum", "kierunek, takie same?, metrum")]
    [InlineData(3, "kierunek, takie same?, metrum, tryb", "kierunek, takie same?, metrum, tryb")]
    [InlineData(4, "kierunek, takie same?, metrum, tryb", "kierunek, takie same?, metrum, tryb")]
    [InlineData(5, "kierunek, takie same?, metrum, tryb, obcy dźwięk, progresja", "takie same?, metrum, tryb, obcy dźwięk")]
    [InlineData(6, "kierunek, takie same?, metrum, tryb, obcy dźwięk, progresja", "takie same?, metrum, tryb, obcy dźwięk, progresja")]
    public void Material_grows_with_the_class(int classNumber, string available, string selected)
    {
        var topics = Ask.GetTopics(_exercise, classNumber);
        Assert.Equal(available, string.Join(", ", topics.Select(topic => topic.Title)));
        Assert.Equal(selected, string.Join(", ", topics.Where(topic => topic.IsSelected).Select(topic => topic.Title)));
    }

    // W serii nie może być samych jednakowych odpowiedzi
    [Theory]
    [InlineData("kierunek", 1)]
    [InlineData("kierunek", 2)]
    [InlineData("takie same?", 1)]
    [InlineData("metrum", 4)]
    [InlineData("tryb", 3)]
    [InlineData("obcy dźwięk", 5)]
    [InlineData("progresja", 6)]
    public void Answers_come_equally_often(string feature, int classNumber)
    {
        const int rounds = 5;
        var count = AskAbout(feature, classNumber, 1)[0].Answers.Count;
        _exercise.Reset();
        var correct = AskAbout(feature, classNumber, rounds * count).Select(question => question.Correct.Title);
        Assert.Equal(Enumerable.Repeat(rounds, count), correct.GroupBy(title => title).Select(group => group.Count()));
    }

    [Theory]
    [InlineData(1, "w górę, w dół, w miejscu")]
    [InlineData(2, "w górę, w dół, w górę i w dół, w dół i w górę")]
    public void Direction_is_what_the_melody_does(int classNumber, string answers) => Assert.All(AskAbout("kierunek", classNumber, 60), question =>
    {
        var keys = Reader.GetKeys(question.Score);

        // Kolejne kierunki bez powtórzeń, np. „w górę, w górę, w dół” to „w górę i w dół”
        var turns = new List<string>();
        foreach (var turn in keys.Zip(keys.Skip(1), (from, to) => to > from ? "w górę" : to < from ? "w dół" : "w miejscu"))
        {
            if (turns.LastOrDefault() != turn)
            {
                turns.Add(turn);
            }
        }

        Assert.Equal(question.Correct.Title, string.Join(" i ", turns));
        Assert.Equal(answers, JoinTitles(question));
        Assert.Equal(keys, Reader.GetKeys(Reader.GetNotes(Reader.GetRow(question))));
    });

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(6)]
    public void Second_melody_is_the_same_or_changed_in_one_bar(int classNumber) => Assert.All(AskAbout("takie same?", classNumber, 60), question =>
    {
        var first = Reader.GetPart(question, "Pierwsza");
        var second = Reader.GetPart(question, "Druga");
        Assert.Equal(question.Correct.Title == "takie same", SoundsLike(first, second));
        Assert.True(SoundsLike(first, question.Score.Take(first.Count)));
        Assert.True(SoundsLike(second, question.Score.Skip(first.Count)));
        if (question.Correct.Title == "takie same")
        {
            Assert.Single(question.Solution!);
            return;
        }

        var bars = Reader.GetRow(question, 0).Bars.Zip(Reader.GetRow(question, 1).Bars, (before, after) => (Before: before.Notes, After: after.Notes)).ToList();
        var changed = Enumerable.Range(0, bars.Count).Where(index => Print(bars[index].Before) != Print(bars[index].After)).ToList();
        Assert.Equal($"Melodie są różne: druga zmienia się w takcie {Assert.Single(changed) + 1}.", question.Explanation);
        Assert.Equal(2, question.Solution!.Count);

        // Wyróżnione są dokładnie te nuty, które się zmieniły
        var (old, current) = bars[changed[0]];
        Assert.Equal(old.Zip(current, (from, to) => Print(new[] { from }) != Print(new[] { to })), current.Select(note => note.Color is not null));
    });

    /// <summary>Te same dźwięki w tych samych odstępach, choćby zaczynały się w innej chwili.</summary>
    private static bool SoundsLike(IEnumerable<NoteSound.ScoreTone> first, IEnumerable<NoteSound.ScoreTone> second)
    {
        const double tolerance = 0.001;
        var (one, two) = (first.ToList(), second.ToList());
        return one.Count == two.Count && one.Zip(two).All(pair => pair.First.MidiKey == pair.Second.MidiKey
            && Math.Abs(pair.First.Start - one[0].Start - (pair.Second.Start - two[0].Start)) < tolerance
            && Math.Abs(pair.First.Seconds - pair.Second.Seconds) < tolerance);
    }

    private static string Print(IEnumerable<SheetNote> notes) =>
        string.Join(" ", notes.Select(note => $"{(note.IsRest ? "pauza" : note.Note.FullName)}:{note.Note.Duration}"));

    // W klasie 1 zmieniony dźwięk jest dalej od właściwego
    [Theory]
    [InlineData(1, 3)]
    [InlineData(3, 2)]
    public void Change_is_easy_to_hear_for_the_youngest(int classNumber, int smallest)
    {
        var different = AskAbout("takie same?", classNumber, 80).Where(question => question.Correct.Title == "różne").ToList();
        Assert.All(different, question =>
        {
            var notes = Reader.GetNotes(Reader.GetRow(question, 0)).Zip(Reader.GetNotes(Reader.GetRow(question, 1)));
            foreach (var (before, after) in notes.Where(pair => !pair.First.IsRest && !pair.Second.IsRest && pair.First.Note.Duration == pair.Second.Note.Duration))
            {
                var distance = Math.Abs(before.Note.MidiKey - after.Note.MidiKey);
                Assert.True(distance == 0 || distance >= smallest);
            }
        });
    }

    [Theory]
    [InlineData(1, "na dwa, na trzy")]
    [InlineData(4, "na dwa, na trzy, na sześć")]
    public void Accompaniment_marks_the_metre(int classNumber, string answers) => Assert.All(AskAbout("metrum", classNumber, 45), question =>
    {
        var (metre, beats) = question.Correct.Title switch { "na dwa" => ("2/4", 2), "na trzy" => ("3/4", 3), _ => ("6/8", 6) };
        var row = Reader.GetRow(question);
        Assert.Equal(answers, JoinTitles(question));
        Assert.Equal(metre, row.Metre!.ToString());
        Assert.Equal($"Ta melodia jest {question.Correct.Title}, w takcie {metre}.", question.Explanation);

        // Najpierw jest melodia, a za nią akompaniament: na każdej mierze jedno uderzenie
        var melody = Reader.GetKeys(Reader.GetNotes(row));
        Assert.Equal(melody, question.Score.Take(melody.Count).Select(tone => tone.MidiKey));
        var strokes = question.Score.Skip(melody.Count).GroupBy(tone => tone.Start).OrderBy(group => group.Key).Select(group => group.ToList()).ToList();
        Assert.Equal(row.Bars.Count * beats, strokes.Count);

        // Bas, czyli jeden niski dźwięk, zaczyna każdą grupę miar (w 6/8 są dwie po trzy), a na pozostałych jest akord
        var group = beats == 6 ? 3 : beats;
        Assert.Equal(Enumerable.Range(0, strokes.Count).Select(index => index % group == 0), strokes.Select(stroke => stroke.Count == 1));
        Assert.True(strokes.Where(stroke => stroke.Count == 1).Max(stroke => stroke[0].MidiKey)
            < strokes.Where(stroke => stroke.Count > 1).Min(stroke => stroke.Min(tone => tone.MidiKey)));

        // Najgłośniejszy jest początek taktu
        var loudest = strokes.Max(stroke => stroke.Max(tone => tone.Gain));
        Assert.Equal(
            Enumerable.Range(0, strokes.Count).Where(index => index % beats == 0),
            Enumerable.Range(0, strokes.Count).Where(index => strokes[index].Any(tone => tone.Gain == loudest)));
    });

    [Theory]
    [InlineData(3)]
    [InlineData(6)]
    public void Mode_is_heard_in_the_third(int classNumber) => Assert.All(AskAbout("tryb", classNumber, 40), question =>
    {
        var row = Reader.GetRow(question);
        var keys = Reader.GetKeys(question.Score);
        Assert.Equal(question.Correct.Title == "dur", row.Tonality.IsMajor);
        Assert.Equal(keys, Reader.GetKeys(Reader.GetNotes(row)));
        Assert.True(keys.Count(key => Textbook.AboveTonic(row.Tonality, key) == (row.Tonality.IsMajor ? 4 : 3)) >= 2);
        Assert.Equal("T", Textbook.RecognizeFunction(row.Tonality, Reader.GetChords(Reader.GetPart(question, "Akord toniczny")).Single()));
        Assert.Equal($"To melodia {(row.Tonality.IsMajor ? "durowa" : "molowa")}, w tonacji {row.Tonality}.", question.Explanation);
    });

    [Fact]
    public void Foreign_note_is_outside_the_scale() => Assert.All(AskAbout("obcy dźwięk", 6, 80), question =>
    {
        var row = Reader.GetRow(question);
        var notes = Reader.GetNotes(row).Where(note => !note.IsRest).ToList();
        var foreign = notes.Where(note => !Textbook.GetNaturalScale(row.Tonality).Contains(Textbook.AboveTonic(row.Tonality, note.Note.MidiKey))).ToList();
        Assert.Equal(Reader.GetKeys(question.Score), Reader.GetKeys(notes));
        Assert.Equal(foreign, notes.Where(note => note.Color is not null));
        if (question.Correct.Title == "tylko dźwięki gamy")
        {
            Assert.Empty(foreign);
            return;
        }

        Assert.Equal("jest obcy dźwięk", question.Correct.Title);
        var letter = Assert.Single(foreign).Note.LetterName;
        Assert.Equal(letter, foreign[0].Caption);
        Assert.StartsWith($"Obcy dźwięk to {letter}: w {row.Tonality} jest ", question.Explanation);
    });

    [Fact]
    public void Sequence_repeats_the_motif_a_step_higher_or_lower() => Assert.All(AskAbout("progresja", 6, 60), question =>
    {
        var step = question.Correct.Title switch { "progresja w górę" => 1, "progresja w dół" => -1, _ => 0 };
        var row = Reader.GetRow(question);

        // Trzy razy motyw, a potem tonika na zakończenie
        Assert.Equal(4, row.Bars.Count);
        Assert.All(row.Bars, bar => Assert.Equal(row.Metre!.Length, bar.Notes.Sum(note => note.Note.Duration)));
        Assert.DoesNotContain(Reader.GetNotes(row), note => note.Note.IsTriplet);
        var motif = row.Bars[0].Notes;
        for (var repeat = 1; repeat < 3; repeat++)
        {
            var notes = row.Bars[repeat].Notes;
            Assert.Equal(motif.Select(note => note.Note.Number + repeat * step), notes.Select(note => note.Note.Number));
            Assert.Equal(motif.Select(note => note.Note.Duration), notes.Select(note => note.Note.Duration));
        }

        Assert.Equal(0, Textbook.AboveTonic(row.Tonality, Assert.Single(row.Bars[3].Notes).Note.MidiKey));
        Assert.Equal(Reader.GetKeys(question.Score), Reader.GetKeys(Reader.GetNotes(row)));
        Assert.Equal(Reader.GetKeys(motif), Reader.GetKeys(Reader.GetPart(question, "Sam motyw")));

        // Każde powtórzenie motywu ma swój kolor
        Assert.Equal(3, row.Bars.Take(3).Select(bar => Assert.Single(bar.Notes.Select(note => note.Color).Distinct())).Distinct().Count());
    });
}
