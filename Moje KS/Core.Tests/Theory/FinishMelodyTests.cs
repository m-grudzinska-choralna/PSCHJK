using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Theory;

/// <summary>Układanie poprzednika z przykładowym następnikiem i ocena tego, co napisze uczeń.</summary>
[DisplayName("13. Dokończ melodię: poprzednik i ocena następnika")]
public sealed class FinishMelodyTests
{
    public static TheoryData<int, int> Lengths => new() { { 4, 4 }, { 4, 8 }, { 5, 4 }, { 5, 8 }, { 6, 4 }, { 6, 8 } };

    private static Dictation Create(DictationGenerator generator, StudyLevel level, Metre? metre, int bars, bool bass = false, Tonality? tonality = null) =>
        generator.Create(new DictationRequest(DictationKind.FinishMelody, level, tonality, metre, bars, bass, IsRhythmOnly: false, HasFeatures: true));

    private static IReadOnlyList<Dictation> CreateMany(int classNumber, int bars, int count = 25)
    {
        var generator = new DictationGenerator(new Random(classNumber * 10 + bars));
        return Ask.Class(classNumber).Metres
            .SelectMany(metre => Enumerable.Range(0, count).Select(index => Create(generator, Ask.Class(classNumber), metre, bars, bass: index % 3 == 0)))
            .ToList();
    }

    private static int GetLastDegree(Dictation dictation, int bar) =>
        Textbook.AboveTonic(dictation.Tonality, dictation.Bars[bar].Last(note => !note.IsRest).Note.MidiKey);

    // ---- Poprzednik i przykład ----

    [Theory]
    [MemberData(nameof(Lengths))]
    public void Antecedent_stops_on_the_dominant_and_the_example_ends_on_the_tonic(int classNumber, int bars)
    {
        foreach (var dictation in CreateMany(classNumber, bars))
        {
            Assert.Equal((bars, bars / 2, 0), (dictation.Bars.Count, dictation.ConsequentStart, dictation.Upbeat));
            Assert.All(dictation.Bars, bar => Assert.Equal(dictation.Metre.Length, bar.Sum(note => note.Duration)));

            // II albo V stopień należy do dominanty, a nie do toniki albo jest jej kwintą
            Assert.Contains(GetLastDegree(dictation, bars / 2 - 1), new[] { 2, 7 });
            Assert.Equal(0, GetLastDegree(dictation, bars - 1));

            var scale = Textbook.GetHarmonicScale(dictation.Tonality);
            var notes = dictation.Bars.SelectMany(bar => bar).Where(note => !note.IsRest).ToList();
            Assert.All(notes, note => Assert.Contains(Textbook.AboveTonic(dictation.Tonality, note.Note.MidiKey), scale));
            Assert.Contains(Textbook.AboveTonic(dictation.Tonality, notes[0].Note.MidiKey), new[] { 0, scale[2], 7 });
            var (from, to) = Ask.Class(classNumber).GetRange(dictation.Bass);
            Assert.All(notes, note => Assert.InRange(note.Note.Number, from, to));
        }
    }

    [Theory]
    [MemberData(nameof(Lengths))]
    public void Example_starts_like_the_antecedent_and_goes_its_own_way(int classNumber, int bars)
    {
        var dictations = CreateMany(classNumber, bars);
        foreach (var dictation in dictations)
        {
            var described = dictation.Bars.Select(bar => DictationNote.Describe(bar, rhythmOnly: false)).ToList();
            Assert.Equal(described.Take(bars / 4), described.Skip(bars / 2).Take(bars / 4));
            Assert.NotEqual(described[bars / 2 - 1], described[^1]);
            Assert.True(dictation.Bars.Skip(bars / 2).SelectMany(bar => bar).Where(note => !note.IsRest).Select(note => note.Note.Number).Distinct().Count() >= 3);

            // Wszystkie przejścia da się zaśpiewać: bez skoków większych od oktawy i bez sekundy zwiększonej w moll
            var keys = dictation.Bars.SelectMany(bar => bar).Where(note => !note.IsRest).Select(note => note.Note).ToList();
            Assert.All(keys.Zip(keys.Skip(1)), pair => Assert.True(
                Math.Abs(pair.First.MidiKey - pair.Second.MidiKey) <= 12
                && (Math.Abs(pair.First.Number - pair.Second.Number) != 1 || Math.Abs(pair.First.MidiKey - pair.Second.MidiKey) < 3)));
        }

        Assert.True(dictations.Select(dictation => string.Join("|", dictation.Bars.Select(bar => DictationNote.Describe(bar, rhythmOnly: false)))).Distinct().Count()
            > dictations.Count * 9 / 10);
        Assert.True(dictations.Select(dictation => dictation.Tonality).Distinct().Count() > 5);
    }

    [Fact]
    public void Too_short_melody_is_lengthened_and_the_chosen_key_is_kept()
    {
        var generator = new DictationGenerator(new Random(3));
        foreach (var name in new[] { "Es-dur", "fis-moll" })
        {
            var dictation = Create(generator, Ask.Class(6), metre: null, bars: 2, tonality: Textbook.GetKey(name));
            Assert.Equal((4, name), (dictation.Bars.Count, dictation.Tonality.Name));
        }
    }

    // W dwóch taktach po jednej nucie nie ma trzech różnych dźwięków
    [Fact]
    public void Scope_without_enough_rhythms_is_reported()
    {
        var level = Ask.Own(4, own => (own.Metres, own.Rhythms) = (new() { "3/8" }, new()));
        var generator = new DictationGenerator(new Random(1));
        Assert.Throws<NoMaterialException>(() => Create(generator, level, metre: null, bars: 4));
        Assert.Equal(8, Create(generator, level, metre: null, bars: 8).Bars.Count);
    }

    // ---- Ocena ----

    /// <summary>Takty oddzielone kreską, np. „c1/4 e1/8 fis1/8 | p/4 c2/4”.</summary>
    private static IReadOnlyList<IReadOnlyList<DictationNote>> Parse(string text) => text
        .Split('|').Select(bar => (IReadOnlyList<DictationNote>)bar.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(ParseNote).ToList()).ToList();

    private static DictationNote ParseNote(string text)
    {
        const int middleC = 23;
        var parts = text.Split('/');
        var duration = RhythmicValue.Parse(parts[1])[0];
        if (parts[0] == "p")
        {
            return DictationNote.CreateRest(duration, bass: false);
        }

        var name = parts[0][..^1];
        var sign = name.EndsWith("is") ? "sharp" : name.Length > 1 && name.EndsWith('s') ? "flat" : "none";
        return DictationNote.Create(middleC + "cdefgah".IndexOf(name[0]) + 7 * (parts[0][^1] - '1'), sign, duration);
    }

    private const string Major = "c1/4 e1/4 | d1/2 | ";
    private const string Minor = "a1/4 c2/4 | h1/2 | ";

    private static Dictation Period(string text)
    {
        var (key, start) = text.StartsWith("moll:") ? ("a-moll", Minor) : ("C-dur", Major);
        return new Dictation(DictationKind.FinishMelody, Textbook.GetKey(key), Metre.All.Single(metre => metre.ToString() == "2/4"), Bass: false,
            IsRhythmOnly: false, Parse(start + text.Replace("moll:", string.Empty)));
    }

    private static ConsequentCheck Check(string text) => ConsequentCheck.Create(Period(text), Period(text).Bars, firstWritten: 2);

    [Theory]
    // Zupełnie inny niż przykład, z pauzą na końcu, z powtórzonym początkiem
    [InlineData("g1/8 f1/8 e1/8 d1/8 | c1/2")]
    [InlineData("c1/4 e1/4 | d1/4 c1/4")]
    [InlineData("h1/4 d2/4 | c2/4 p/4")]
    [InlineData("p/4 g1/4 | e1/4 c1/4")]
    // Moll naturalna, harmoniczna i dorycka
    [InlineData("moll:a1/4 g1/4 | e1/4 a1/4")]
    [InlineData("moll:a1/4 gis1/4 | h1/4 a1/4")]
    [InlineData("moll:e1/8 fis1/8 gis1/4 | a1/2")]
    [InlineData("moll:c2/8 h1/8 f1/4 | e1/4 a1/4")]
    public void Every_melody_that_keeps_the_rules_is_right(string text)
    {
        var check = Check(text);
        Assert.Equal((true, 3, 3), (check.IsRight, check.Right, check.Total));
        Assert.Empty(check.WrongBars);
    }

    [Theory]
    [InlineData("g1/4 | e1/4 c1/4", 2, new[] { 2 }, "Takt 3 ma złą długość. W metrum 2/4 takt trwa tyle co 2 ćwierćnuty.")]
    [InlineData("g1/4 e1/2 | d1/4 c1/4", 2, new[] { 2 }, "Takt 3 ma złą długość. W metrum 2/4 takt trwa tyle co 2 ćwierćnuty.")]
    // Bez pełnego ostatniego taktu nie ma jeszcze końca
    [InlineData("g1/4 e1/4 | c1/4", 1, new[] { 3 }, "Takt 4 ma złą długość. W metrum 2/4 takt trwa tyle co 2 ćwierćnuty.")]
    [InlineData("g1/4 | ", 0, new[] { 2, 3 }, "Takty 3 i 4 mają złą długość. W metrum 2/4 takt trwa tyle co 2 ćwierćnuty.")]
    [InlineData("g1/4 fis1/4 | e1/4 c1/4", 2, new[] { 2 }, "W takcie 3 jest dźwięk, którego nie ma w gamie C-dur.")]
    [InlineData("g1/4 e1/4 | cis1/4 c1/4", 2, new[] { 3 }, "W takcie 4 jest dźwięk, którego nie ma w gamie C-dur.")]
    [InlineData("g1/4 ais1/4 | h1/4 c2/4", 2, new[] { 2 }, "W takcie 3 jest dźwięk, którego nie ma w gamie C-dur.")]
    [InlineData("g1/4 e1/4 | f1/4 d1/4", 2, new[] { 3 }, "Koniec ma być na tonice, czyli na pierwszym stopniu gamy C-dur.")]
    [InlineData("g1/4 e1/4 | d1/4 cis1/4", 1, new[] { 3 }, "W takcie 4 jest dźwięk, którego nie ma w gamie C-dur.")]
    // W moll podwyższać można tylko VI i VII stopień, i tylko o półton
    [InlineData("moll:a1/4 cis2/4 | h1/4 a1/4", 2, new[] { 2 }, "W takcie 3 jest dźwięk, którego nie ma w gamie a-moll.")]
    [InlineData("moll:a1/4 ges1/4 | h1/4 a1/4", 2, new[] { 2 }, "W takcie 3 jest dźwięk, którego nie ma w gamie a-moll.")]
    [InlineData("moll:a1/4 c2/4 | h1/4 as1/4", 1, new[] { 3 }, "W takcie 4 jest dźwięk, którego nie ma w gamie a-moll.")]
    [InlineData("moll:a1/4 c2/4 | h1/4 c2/4", 2, new[] { 3 }, "Koniec ma być na tonice, czyli na pierwszym stopniu gamy a-moll.")]
    [InlineData("p/2 | g1/8 f1/8 e1/8 c1/8", 2, new[] { 2 }, "W takcie 3 są same pauzy. Dopisz tam melodię.")]
    [InlineData("c1/4 e1/4 | p/2", 1, new[] { 3 }, "Koniec ma być na tonice, czyli na pierwszym stopniu gamy C-dur.")]
    [InlineData("c1/2 | c1/2", 2, new int[0], "Melodia stoi w miejscu. Użyj co najmniej trzech różnych dźwięków.")]
    [InlineData("c1/4 d1/4 | d1/4 c1/4", 2, new int[0], "Melodia stoi w miejscu. Użyj co najmniej trzech różnych dźwięków.")]
    public void Every_mistake_is_found_and_explained(string text, int right, int[] wrongBars, string explanation)
    {
        var check = Check(text);
        Assert.Equal((false, right, 3), (check.IsRight, check.Right, check.Total));
        Assert.Equal(wrongBars, check.WrongBars);
        Assert.Equal(explanation, check.Explain(Period(text)));
    }

    [Theory]
    [InlineData("3/8", "3 ósemki")]
    [InlineData("6/8", "6 ósemek")]
    [InlineData("4/4", "4 ćwierćnuty")]
    public void Length_of_the_bar_is_given_in_the_units_of_the_metre(string metre, string length)
    {
        var dictation = Period("c1/4 | c1/4") with { Metre = Metre.All.Single(item => item.ToString() == metre) };
        Assert.EndsWith($"W metrum {metre} takt trwa tyle co {length}.", ConsequentCheck.Create(dictation, dictation.Bars, 2).Explain(dictation));
    }

    [Theory]
    [InlineData("c1/4 e1/4 | d1/4 c1/4", "Następnik zaczyna się jak poprzednik")]
    [InlineData("g1/4 e1/4 | d1/4 c1/4", "Następnik często zaczyna się tak samo")]
    [InlineData("g1/4 e1/4 | d1/8 e1/8 d1/8 c1/8", "Dłuższa nuta na końcu")]
    [InlineData("c1/4 e2/4 | d2/4 c2/4", "Przejście z c¹ na e² trudno zaśpiewać.")]
    [InlineData("f1/4 h1/4 | d2/4 c2/4", "Przejście z f¹ na h¹ trudno zaśpiewać.")]
    [InlineData("moll:f1/4 gis1/4 | h1/4 a1/4", "Przejście z h¹ na f¹ trudno zaśpiewać.")]
    [InlineData("moll:e1/4 f1/4 | gis1/4 a1/4", "Przejście z f¹ na gis¹ trudno zaśpiewać.")]
    [InlineData("moll:e1/4 e2/4 | h1/4 a1/4", "Następnik często zaczyna się tak samo")]
    public void Advice_is_about_the_melody_of_the_pupil(string text, string advice)
    {
        Assert.True(Check(text).IsRight);
        Assert.StartsWith(advice, ConsequentCheck.Advise(Period(text), Period(text).Bars));
    }

    // Poprzednik ułożył program, więc uczeń nie poprawi w nim skoku
    [Fact]
    public void Advice_leaves_the_antecedent_alone()
    {
        var bars = Parse("f1/4 h1/4 | d1/2 | c1/4 e1/4 | d1/4 c1/4");
        Assert.StartsWith("Następnik często zaczyna się tak samo", ConsequentCheck.Advise(Period("c1/2 | c1/2") with { Bars = bars }, bars));
    }

    // ---- Zapis ucznia ----

    [Theory]
    [InlineData(false, 2, 3)]
    [InlineData(true, 3, 2)]
    public void Only_the_consequent_is_written(bool giveStart, int firstWritten, int total)
    {
        var dictation = Period("c1/4 e1/4 | d1/4 c1/4");
        var answer = DictationAnswer.CreateConsequent(dictation, giveStart);
        Assert.False(answer.IsStarted);
        Assert.Equal(firstWritten, answer.TargetBar);
        Assert.Equal(dictation.Bars.Take(firstWritten), answer.Notes.Take(firstWritten));
        answer.Select(0);
        Assert.Null(answer.Selected);

        foreach (var note in Parse("g1/8 f1/8 e1/4 | d1/4 c1/4").Skip(giveStart ? 1 : 0).SelectMany(bar => bar))
        {
            Assert.True(answer.Add(note));
        }

        // Inna melodia niż przykładowa jest tak samo dobra
        Assert.True(answer.IsCorrect);
        Assert.Equal((total, total), answer.Check());
        var result = answer.CreateResult();
        Assert.Equal((total, total, 0, 0), (result.Right, result.Total, result.RhythmMistakes, result.PitchMistakes));
        Assert.Null(result.MissedRhythms);
        var marked = answer.CreateSheet(isEditable: false, isMarked: true);
        Assert.All(marked, bar => Assert.Null(bar.Background));
        Assert.All(marked.Take(firstWritten).SelectMany(bar => bar.Notes), note => Assert.Null(note.Color));
        Assert.All(marked.Skip(firstWritten).SelectMany(bar => bar.Notes), note => Assert.Equal("#1F7A3D", note.Color));
    }

    [Fact]
    public void Foreign_note_and_wrong_ending_are_red()
    {
        var answer = DictationAnswer.CreateConsequent(Period("c1/4 e1/4 | d1/4 c1/4"), giveStart: false);
        foreach (var note in Parse("g1/4 fis1/4 | e1/4 d1/4").SelectMany(bar => bar))
        {
            answer.Add(note);
        }

        Assert.Equal((1, 3), answer.Check());
        Assert.False(answer.IsCorrect);
        var bars = answer.CreateSheet(isEditable: true, isMarked: true).Skip(2).ToList();
        Assert.Equal(new[] { "#1F7A3D", "#D32F2F", "#1F7A3D", "#D32F2F" }, bars.SelectMany(bar => bar.Notes).Select(note => note.Color));
        Assert.All(bars, bar => Assert.Equal("#FFE3E3", bar.Background));
    }

    // W teście nauczyciel niczego nie podaje, nawet gdy inne dyktanda mają pierwszą nutę
    [Fact]
    public void Exam_gives_only_the_antecedent()
    {
        var dictation = Period("c1/4 e1/4 | d1/4 c1/4");
        var answer = DictationAnswer.Create(dictation, giveFirstNote: true, new Random(1));
        Assert.Equal(new[] { 2, 1, 0, 0 }, answer.Notes.Select(bar => bar.Count));
    }
}
