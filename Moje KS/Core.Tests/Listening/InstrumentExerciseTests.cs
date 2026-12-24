using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Listening;

[DisplayName("6. Jaki to instrument?")]
public sealed class InstrumentExerciseTests
{
    private const string AskName = "nazwę instrumentu";
    private const string AskGroup = "grupę instrumentów";

    private readonly InstrumentExercise _exercise = new(new Random(1));

    /// <summary>
    /// Nazwa, klasa, od której instrument się pojawia, barwa, rodzaj oraz najniższy i najwyższy dźwięk instrumentu jako klawisze MIDI
    /// (60 to c razkreślne).
    /// </summary>
    public static TheoryData<string, int, NoteTimbre, string, int, int> Instruments => new()
    {
        { "fortepian", 1, NoteTimbre.Piano, "instrument klawiszowy", 21, 108 },
        { "organy", 1, NoteTimbre.Organ, "instrument klawiszowy", 24, 103 },
        { "skrzypce", 1, NoteTimbre.Violin, "instrument strunowy smyczkowy", 55, 103 },
        { "gitara", 1, NoteTimbre.Guitar, "instrument strunowy szarpany", 40, 83 },
        { "flet", 1, NoteTimbre.Flute, "instrument dęty drewniany", 60, 98 },
        { "trąbka", 1, NoteTimbre.Trumpet, "instrument dęty blaszany", 54, 84 },
        { "klarnet", 2, NoteTimbre.Clarinet, "instrument dęty drewniany", 50, 94 },
        { "werbel", 2, NoteTimbre.SnareDrum, "instrument perkusyjny", 21, 108 },
        { "kotły", 3, NoteTimbre.Timpani, "instrument perkusyjny", 38, 57 },
        { "ksylofon", 3, NoteTimbre.Xylophone, "instrument perkusyjny", 65, 108 },
        { "klawesyn", 4, NoteTimbre.Harpsichord, "instrument klawiszowy", 29, 89 },
        { "wiolonczela", 4, NoteTimbre.Cello, "instrument strunowy smyczkowy", 36, 84 },
        { "obój", 4, NoteTimbre.Oboe, "instrument dęty drewniany", 58, 93 },
        { "waltornia", 4, NoteTimbre.Horn, "instrument dęty blaszany", 34, 77 },
        { "puzon", 4, NoteTimbre.Trombone, "instrument dęty blaszany", 40, 72 },
        { "kontrabas", 5, NoteTimbre.DoubleBass, "instrument strunowy smyczkowy", 28, 67 },
        { "saksofon", 5, NoteTimbre.Saxophone, "instrument dęty drewniany", 49, 80 },
        { "harfa", 5, NoteTimbre.Harp, "instrument strunowy szarpany", 24, 103 },
        { "marimba", 5, NoteTimbre.Marimba, "instrument perkusyjny", 45, 96 },
        { "wibrafon", 6, NoteTimbre.Vibraphone, "instrument perkusyjny", 53, 89 },
        { "dzwony rurowe", 6, NoteTimbre.Bells, "instrument perkusyjny", 60, 77 },
        { "fagot", 6, NoteTimbre.Bassoon, "instrument dęty drewniany", 34, 75 },
        { "tuba", 6, NoteTimbre.Tuba, "instrument dęty blaszany", 26, 65 },
        { "akordeon", 6, NoteTimbre.Accordion, "instrument klawiszowy", 28, 93 }
    };

    private static IEnumerable<string> GetNames(Func<int, bool> isInClass) =>
        Instruments.Where(item => isInClass((int)item[1])).Select(item => (string)item[0]);

    [Theory]
    [MemberData(nameof(Instruments))]
    public void Instrument_plays_with_its_own_sound(string name, int fromClass, NoteTimbre timbre, string kind, int lowest, int highest)
    {
        // Druga nazwa jest potrzebna, bo jednej karty nie byłoby z czego wybierać
        var other = name == "fortepian" ? "skrzypce" : "fortepian";
        var questions = Ask.Questions(_exercise, fromClass, 80, AskName, new[] { name, other }).Where(question => question.Correct.Title == name).ToList();
        Assert.Equal(40, questions.Count);
        Assert.All(questions, question =>
        {
            Assert.Equal($"To {name}, {kind}.", question.Explanation);
            Assert.All(question.Score, tone =>
            {
                Assert.Equal(timbre, tone.Timbre);
                Assert.InRange(tone.MidiKey, lowest, highest);
            });
        });
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void Class_knows_its_instruments_and_the_earlier_ones(int classNumber) => Assert.Equal(
        GetNames(fromClass => fromClass <= classNumber), Ask.GetTopics(_exercise, classNumber, AskName).Select(topic => topic.Title));

    // Więcej kart nie zmieściłoby się w jednym rzędzie
    [Fact]
    public void Six_cards_are_shown_in_a_fixed_order()
    {
        var order = GetNames(_ => true).ToList();
        Assert.All(Ask.Questions(_exercise, 6, 100, AskName), question =>
        {
            var places = question.Answers.Select(answer => order.IndexOf(answer.Title)).ToList();
            Assert.Equal(6, places.Count);
            Assert.Equal(places.Order(), places);
        });
    }

    [Fact]
    public void Group_is_the_group_of_the_playing_instrument()
    {
        var groups = new Dictionary<string, string>
        {
            ["instrument strunowy smyczkowy"] = "smyczkowe", ["instrument strunowy szarpany"] = "szarpane", ["instrument dęty drewniany"] = "dęte drewniane",
            ["instrument dęty blaszany"] = "dęte blaszane", ["instrument klawiszowy"] = "klawiszowe", ["instrument perkusyjny"] = "perkusyjne"
        };
        var heard = new HashSet<string>();
        Assert.All(Ask.Questions(_exercise, 6, 150, AskGroup), question =>
        {
            var instrument = Instruments.Single(item => (NoteTimbre)item[2] == question.Score[0].Timbre);
            Assert.Equal(groups[(string)instrument[3]], question.Correct.Title);
            Assert.Equal(groups.Values, question.Answers.Select(answer => answer.Title));
            heard.Add((string)instrument[0]);
        });

        // W obrębie grupy też nie powtarza się wciąż to samo
        Assert.Equal(GetNames(_ => true).Order(), heard.Order());
    }

    [Theory]
    [InlineData(1, "smyczkowe, szarpane, dęte drewniane, dęte blaszane, klawiszowe")]
    [InlineData(2, "smyczkowe, szarpane, dęte drewniane, dęte blaszane, klawiszowe, perkusyjne")]
    public void Group_is_asked_only_when_the_class_knows_its_instruments(int classNumber, string expected) =>
        Assert.Equal(expected, string.Join(", ", Ask.GetTopics(_exercise, classNumber, AskGroup).Select(topic => topic.Title)));
}
