using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Theory;

/// <summary>Progresja: dopisywanie ogniw i czytanie z nut.</summary>
[DisplayName("12. Progresja")]
public sealed class SequenceTests
{
    private readonly WriteSequenceExercise _writing = new(new Random(5));
    private readonly ReadSequencesExercise _reading = new(new Random(5));

    /// <summary>Stopnie dzielące początki sąsiednich taktów, jeśli każdy następny jest przesuniętym powtórzeniem pierwszego.</summary>
    private static int? FindShift(IReadOnlyList<IReadOnlyList<(int Number, int Duration)>> bars)
    {
        var step = bars[1][0].Number - bars[0][0].Number;
        for (var link = 1; link < bars.Count; link++)
        {
            if (!bars[link].SequenceEqual(bars[0].Select(note => (note.Number + link * step, note.Duration))))
            {
                return null;
            }
        }

        return step;
    }

    private static List<IReadOnlyList<(int Number, int Duration)>> GetBars(BuildTask task)
    {
        var bars = new List<IReadOnlyList<(int, int)>>();
        var bar = new List<(int, int)>();
        foreach (var slot in task.Slots)
        {
            bar.Add((slot.Notes[0].Number, slot.Duration));
            if (slot.EndLine != SheetBarLine.None)
            {
                bars.Add(bar);
                bar = new List<(int, int)>();
            }
        }

        return bars;
    }

    private static List<IReadOnlyList<(int Number, int Duration)>> GetBars(IEnumerable<SheetRow>? rows) => Assert.IsType<SheetBarsRow>(Assert.Single(rows!)).Bars
        .Select(bar => (IReadOnlyList<(int, int)>)bar.Notes.Select(note => (note.Note.Number, note.Note.Duration)).ToList()).ToList();

    // ---- Dopisz progresję ----

    [Theory]
    [InlineData("o sekundę", 1, false)]
    [InlineData("o tercję", 2, false)]
    [InlineData("o sekundę", 1, true)]
    [InlineData("o tercję", 2, true)]
    public void Motif_wanders_through_four_bars(string topic, int distance, bool bass)
    {
        var tasks = Ask.Tasks(_writing, 6, 60, topics: new[] { topic }, bass: bass);
        Assert.All(tasks, task =>
        {
            var bars = GetBars(task);
            Assert.Equal(4, bars.Count);
            Assert.All(bars, bar => Assert.Equal(task.Metre!.Length, bar.Sum(note => note.Duration)));
            var shift = FindShift(bars)!.Value;
            Assert.Equal(distance, Math.Abs(shift));
            Assert.Equal($"Motyw za każdym razem przesuwa się {topic} {(shift > 0 ? "w górę" : "w dół")}.", task.Explanation);

            // Dwa pierwsze takty są podane, a wszystkie nuty mają znaki z klucza
            Assert.Equal(bars.SelectMany((bar, index) => bar.Select(_ => index < 2)), task.Slots.Select(slot => slot.Given.Count == 1));
            Assert.True(task.Tonality.IsMajor);
            Assert.All(task.Slots, slot => Assert.True(slot.Notes[0].IsSame(new MusicNote(slot.Notes[0].Number, task.Tonality.KeySignFor(slot.Notes[0])))));
            Assert.True(bars[0].Select(note => note.Number).Distinct().Count() > 1);

            // Długa nuta bywa pierwsza, a następna czeka, aż się skończy
            var tones = task.CreateScore();
            var quarter = tones[0].Seconds * RhythmicValue.Quarter / task.Slots[0].Duration;
            Assert.InRange(quarter, 0.4, 0.8);
            Assert.Equal(
                task.Slots.Select((_, index) => Math.Round(task.Slots.Take(index).Sum(slot => slot.Duration) * quarter / RhythmicValue.Quarter, 4)),
                tones.Select(tone => Math.Round(tone.Start, 4)));
        });
        Assert.InRange(tasks.Count(task => task.Explanation.Contains("w górę")), 15, 45);
        Assert.Equal(new[] { "3/4", "4/4" }, tasks.Select(task => task.Metre!.ToString()).Distinct().Order());
    }

    [Fact]
    public void Written_links_are_explained_and_counted()
    {
        var task = Ask.Tasks(_writing, 6, 1, topics: new[] { "o sekundę" })[0];
        var perBar = GetBars(task)[0].Count;
        var part = Assert.Single(task.Parts);
        Assert.Equal("Początek", part.Label);
        Assert.Equal(task.Slots.Take(2 * perBar).Select(slot => slot.Notes[0].MidiKey), Reader.GetKeys(part.Score));

        var high = Writer.Write(task, (slot, notes) => slot == 3 * perBar ? new[] { new MusicNote(notes[0].Number + 1) } : notes).Check();
        Assert.Equal(new[] { 1, 0 }, task.CreateResults(high).Select(result => result.Right));
        Assert.All(task.CreateResults(high), result => Assert.Equal("progresja o sekundę", result.Asked));
        Assert.StartsWith("Popraw takt 4. ", task.Explain(high));

        var sharp = Writer.Write(task, (slot, notes) => slot == 2 * perBar
            ? new[] { new MusicNote(notes[0].Number, notes[0].ChromaticSign == "sharp" ? "none" : "sharp") } : notes).Check();
        Assert.Equal(
            $"W takcie 3 miejsca są dobre, a znak nie. Progresja zostaje w gamie {task.Tonality}, więc wystarczą znaki przy kluczu.", task.Explain(sharp));
    }

    // ---- Progresja w zapisie ----

    private IReadOnlyList<EarQuestion> AskAbout(string topic, bool bass = false) => Ask.Questions(_reading, 6, 60, topics: new[] { topic }, bass: bass);

    [Fact]
    public void Direction_is_read_from_the_notes()
    {
        Assert.All(AskAbout("kierunek"), question =>
        {
            var shift = FindShift(GetBars(question.Sheet).Take(3).ToList())!.Value;
            Assert.Equal(shift > 0 ? "progresja w górę" : shift < 0 ? "progresja w dół" : "powtórzenie", question.Correct.Title);
            Assert.Equal(shift == 0 ? "Motyw powtarza się na tej samej wysokości, więc to nie jest progresja."
                : $"To {question.Correct.Title}: motyw w każdym takcie zaczyna się o stopień {(shift > 0 ? "wyżej" : "niżej")}.", question.Explanation);
        });
        AssertEven(AskAbout("kierunek"));
    }

    [Fact]
    public void Distance_is_read_from_the_notes()
    {
        var questions = AskAbout("odległość");
        Assert.All(questions, question =>
        {
            var shift = FindShift(GetBars(question.Sheet).Take(3).ToList())!.Value;
            Assert.Equal(new[] { "", "o sekundę", "o tercję", "o kwartę" }[Math.Abs(shift)], question.Correct.Title);
            Assert.Equal($"Motyw w każdym następnym takcie jest {question.Correct.Title} {(shift > 0 ? "wyżej" : "niżej")}.", question.Explanation);
            Assert.Equal($"progresja {question.Correct.Title}", question.Asked);
        });
        AssertEven(questions);
        Assert.InRange(questions.Count(question => question.Explanation.EndsWith("wyżej.")), 15, 45);
    }

    // Progresja jest dokładnie w jednym miejscu, więc jest jedna dobra odpowiedź
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Only_the_named_bars_form_a_sequence(bool bass)
    {
        var questions = AskAbout("miejsce", bass);
        Assert.All(questions, question =>
        {
            var bars = GetBars(question.Sheet);
            Assert.Equal(6, bars.Count);
            var pairs = Enumerable.Range(0, 5).Where(bar => FindShift(bars.GetRange(bar, 2)) is not null).ToList();
            Assert.Equal(new[] { pairs[0], pairs[0] + 1 }, pairs);
            var shift = FindShift(bars.GetRange(pairs[0], 3))!.Value;
            Assert.InRange(Math.Abs(shift), 1, 2);
            Assert.Equal($"takty {pairs[0] + 1}–{pairs[0] + 3}", question.Correct.Title);
            Assert.Equal("takty 1–3, takty 2–4, takty 3–5", string.Join(", ", question.Answers.Select(answer => answer.Title)));
            Assert.Equal("miejsce progresji", question.Asked);
            Assert.Equal(
                $"Progresja to {question.Correct.Title}: motyw powtarza się coraz {(shift > 0 ? "wyżej" : "niżej")}, za każdym razem o {(Math.Abs(shift) == 1 ? "sekundę" : "tercję")}.",
                question.Explanation);

            // Takty łączą się krokiem albo tercją, a sama progresja tak, jak wypadnie
            foreach (var border in new[] { 0, 1, 2, 3 }.Where(border => !pairs.Contains(border)))
            {
                Assert.InRange(Math.Abs(bars[border + 1][0].Number - bars[border][^1].Number), 1, 2);
            }
        });
        AssertEven(questions);
    }

    private static void AssertEven(IReadOnlyList<EarQuestion> questions) =>
        Assert.Equal(new[] { 20, 20, 20 }, questions.GroupBy(question => question.Correct.Code).Select(group => group.Count()));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Melody_is_readable_and_sounds_like_the_notes(bool bass)
    {
        var (lowest, highest) = bass ? (9, 26) : (20, 37);
        foreach (var question in new[] { "kierunek", "odległość", "miejsce" }.SelectMany(topic => AskAbout(topic, bass)))
        {
            var row = Assert.IsType<SheetBarsRow>(Assert.Single(question.Sheet!));
            var notes = Reader.GetNotes(row);
            Assert.All(row.Bars, bar => Assert.Equal((bass, row.Metre!.Length), (bar.Bass, bar.Notes.Sum(note => note.Note.Duration))));
            Assert.All(notes, note => Assert.InRange(note.Note.Number, lowest, highest));
            Assert.All(notes, note => Assert.Null(note.Color));
            Assert.Equal(Enumerable.Range(1, row.Bars.Count), row.Bars.Select(bar => bar.Number!.Value));
            Assert.Equal(0, Textbook.AboveTonic(row.Tonality, notes[^1].Note.MidiKey));
            Assert.Equal(Reader.GetKeys(notes), Reader.GetKeys(question.Score));
            Assert.Contains(question.Correct, question.Answers);
            Assert.EndsWith("?", question.Text);

            // Po odpowiedzi każde ogniwo ma swój kolor, a reszta zostaje czarna
            var solved = Reader.GetRow(question).Bars.Select(bar => Assert.Single(bar.Notes.Select(note => note.Color).Distinct())).ToList();
            var links = Enumerable.Range(0, solved.Count).Where(bar => solved[bar] is not null).ToList();
            Assert.Equal(Enumerable.Range(links[0], 3), links);
            Assert.Equal(3, solved.OfType<string>().Distinct().Count());
            Assert.True(question.Answers.Count != 3 || !question.Correct.Title.StartsWith("takty") || question.Correct.Title.StartsWith($"takty {links[0] + 1}–"));
        }
    }

    [Fact]
    public void Chosen_key_is_used()
    {
        foreach (var tonality in _reading.GetTonalities(Ask.Class(6)))
        {
            Assert.True(tonality.IsMajor);

            // W każdej tonacji da się ułożyć melodię z toniką na końcu, także w kluczu basowym
            foreach (var bass in new[] { false, true })
            {
                Assert.All(Ask.Questions(_reading, 6, 30, tonality: tonality, bass: bass), question => Assert.Equal(tonality, Reader.GetRow(question).Tonality));
            }

            Assert.All(Ask.Tasks(_writing, 6, 6, tonality: tonality), task => Assert.Equal(tonality, task.Tonality));
        }

        Assert.Equal(_reading.GetTonalities(Ask.Class(6)), _writing.GetTonalities(Ask.Class(6)));
        Assert.True(_reading.GetTonalities(Ask.Class(6)).Count >= 5);
    }

    [Fact]
    public void Every_question_is_asked_in_turn()
    {
        var texts = Ask.Questions(_reading, 6, 9).Select(question => question.Text).ToList();
        Assert.Equal(new[] { 3, 3, 3 }, texts.GroupBy(text => text).Select(group => group.Count()));
        Assert.DoesNotContain(texts.Zip(texts.Skip(1)), pair => pair.First == pair.Second);
    }
}
