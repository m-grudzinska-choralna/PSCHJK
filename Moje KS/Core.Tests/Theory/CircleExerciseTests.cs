using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Theory;

/// <summary>Koło kwintowe: wzorce są przepisane z podręcznikowego koła, a nie policzone przez program.</summary>
[DisplayName("9. Koło kwintowe: poprawność muzyczna")]
public sealed class CircleExerciseTests
{
    // Od siedmiu bemoli do siedmiu krzyżyków
    private static readonly string[] Major = "Ces Ges Des As Es B F C G D A E H Fis Cis".Split(' ').Select(name => name + "-dur").ToArray();
    private static readonly string[] Minor = "as es b f c g d a e h fis cis gis dis ais".Split(' ').Select(name => name + "-moll").ToArray();

    private static readonly string[] AllTopics = { "znaki", "kolejność", "równoległe", "jednoimienne", "kwintowe", "co je łączy" };

    private readonly CircleExercise _exercise = new(new Random(9));

    private static int GetSigns(string key) => (key.EndsWith("dur", StringComparison.Ordinal) ? Array.IndexOf(Major, key) : Array.IndexOf(Minor, key)) - 7;

    private static string GetTonic(string key) => key.Split('-')[0].ToLowerInvariant();

    private static bool IsMajor(string key) => key.EndsWith("dur", StringComparison.Ordinal);

    private static bool AreRelative(string first, string second) => IsMajor(first) != IsMajor(second) && GetSigns(first) == GetSigns(second);

    private static bool AreParallel(string first, string second) => IsMajor(first) != IsMajor(second) && GetTonic(first) == GetTonic(second);

    private static bool AreFifth(string first, string second) => IsMajor(first) == IsMajor(second) && Math.Abs(GetSigns(first) - GetSigns(second)) == 1;

    private static Func<string, string, bool> GetRelation(string topic) => topic switch
    {
        "równoległe" => AreRelative,
        "jednoimienne" => AreParallel,
        _ => AreFifth
    };

    private IReadOnlyList<EarQuestion> AskAbout(string topic, int classNumber, int count, string? setting = null) =>
        Ask.Questions(_exercise, classNumber, count, setting, new[] { topic });

    // ---- Tonacje na kole ----

    [Fact]
    public void Keys_stand_on_the_circle_as_in_the_textbook()
    {
        foreach (var key in Tonality.All)
        {
            Assert.Equal(GetSigns(key.Name), CircleOfFifths.GetSignNumber(key));
            Assert.Equal(new CirclePlace((GetSigns(key.Name) + 12) % 12, IsMajor(key.Name)), CirclePlace.Of(key));
            Assert.Equal(Major.Concat(Minor).SingleOrDefault(other => AreParallel(key.Name, other)), CircleOfFifths.GetParallel(key)?.Name);
            Assert.Equal(Major.Concat(Minor).SingleOrDefault(other => AreFifth(key.Name, other) && GetSigns(other) > GetSigns(key.Name)), CircleOfFifths.GetNeighbour(key, 1)?.Name);
            Assert.Equal(Major.Concat(Minor).SingleOrDefault(other => AreFifth(key.Name, other) && GetSigns(other) < GetSigns(key.Name)), CircleOfFifths.GetNeighbour(key, -1)?.Name);
        }

        // Kwinta czysta to siedem półtonów w górę
        foreach (var key in Tonality.All.Where(key => CircleOfFifths.GetNeighbour(key, 1) is not null))
        {
            Assert.Equal(7, (Textbook.AboveTonic(Textbook.GetKey("C-dur"), CircleOfFifths.GetNeighbour(key, 1)!.CreateScale(ScaleVariant.Natural, bass: false)[0].MidiKey)
                - Textbook.AboveTonic(Textbook.GetKey("C-dur"), key.CreateScale(ScaleVariant.Natural, bass: false)[0].MidiKey) + 12) % 12);
        }
    }

    [Theory]
    [InlineData("Fis-dur", "Ges-dur", true)]
    [InlineData("H-dur", "Ces-dur", true)]
    [InlineData("ais-moll", "b-moll", true)]
    [InlineData("C-dur", "a-moll", false)]
    [InlineData("C-dur", "C-dur", false)]
    [InlineData("C-dur", "G-dur", false)]
    public void Same_sounds_have_two_names(string first, string second, bool expected) =>
        Assert.Equal(expected, CircleOfFifths.AreEnharmonic(Textbook.GetKey(first), Textbook.GetKey(second)));

    // Najpierw nazwa z mniejszą liczbą znaków, bo jej się częściej używa
    [Theory]
    [InlineData(0, "C-dur a-moll", "0")]
    [InlineData(3, "A-dur fis-moll", "3")]
    [InlineData(5, "H-dur Ces-dur gis-moll as-moll", "5 -7")]
    [InlineData(6, "Fis-dur Ges-dur dis-moll es-moll", "6 -6")]
    [InlineData(7, "Des-dur Cis-dur b-moll ais-moll", "-5 7")]
    [InlineData(10, "B-dur g-moll", "-2")]
    public void Every_place_has_its_keys_and_signs(int hour, string keys, string signs)
    {
        var circle = new CircleDiagram(Tonality.All, Array.Empty<CircleMark>());
        Assert.Equal(keys, string.Join(" ", new[] { true, false }.SelectMany(isMajor => circle.GetKeys(new CirclePlace(hour, isMajor)))));
        Assert.Equal(signs, string.Join(" ", circle.GetSigns(hour)));
        Assert.Empty(new CircleDiagram(Array.Empty<Tonality>(), Array.Empty<CircleMark>()).GetSigns(hour));
    }

    // ---- Materiał ----

    [Theory]
    [InlineData(4, "znaki, kolejność, równoległe", "z mojej klasy", 2)]
    [InlineData(5, "znaki, kolejność, równoległe, jednoimienne, kwintowe, co je łączy", "z mojej klasy", 3)]
    [InlineData(6, "znaki, kolejność, równoległe, jednoimienne, kwintowe, co je łączy", "całe koło", 7)]
    public void Material_grows_with_the_class(int classNumber, string topics, string range, int signs)
    {
        Assert.Equal(topics, string.Join(", ", Ask.GetTopics(_exercise, classNumber).Where(topic => topic.IsSelected).Select(topic => topic.Title)));
        Assert.Equal(AllTopics, Ask.GetTopics(_exercise, classNumber).Select(topic => topic.Title));
        Assert.Equal(range, _exercise.GetSetting(Ask.Class(classNumber)).Default.Name);
        var shown = Ask.Questions(_exercise, classNumber, 200).SelectMany(question => question.SolvedCircle!.Keys).Distinct().ToList();
        Assert.Equal(signs, shown.Max(key => key.KeySignLetters.Count));
        Assert.Equal(Tonality.All.Where(key => key.KeySignLetters.Count <= signs), Tonality.All.Where(shown.Contains));
    }

    [Fact]
    public void Own_range_is_respected()
    {
        var level = Ask.Own(6, own => own.Tonalities = new[] { "C-dur", "G-dur", "D-dur", "F-dur", "a-moll", "e-moll", "h-moll" }.ToList());
        Assert.Equal("z mojej klasy", _exercise.GetSetting(level).Default.Name);
        var request = new EarRequest(level, _exercise.GetTopics(level, null).Where(topic => topic.Title != "jednoimienne").Select(topic => topic.Code).ToList(), "class", null, Bass: false);
        Assert.All(Enumerable.Range(0, 80).Select(_ => _exercise.Create(request)), question =>
        {
            Assert.All(question.SolvedCircle!.Keys, key => Assert.Contains(key, level.Tonalities));
            Assert.NotEqual("jednoimienne", question.Correct.Title);
        });

        // W tym zakresie żadne dwie tonacje nie mają tej samej toniki
        Assert.Throws<NoMaterialException>(() => _exercise.Create(request with { Topics = new[] { "parallel" } }));

        // Z jednej tonacji nie dałoby się ułożyć pytań
        level = Ask.Own(5, own => own.Tonalities = new[] { "C-dur" }.ToList());
        var single = request with { Level = level, Topics = _exercise.GetTopics(level, null).Select(topic => topic.Code).ToList() };
        Assert.All(Enumerable.Range(0, 80).Select(_ => _exercise.Create(single)), question => Assert.InRange(question.Answers.Count, 3, 4));
    }

    // ---- Pytania ----

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void Number_of_signs_is_right(int classNumber) => Assert.All(AskAbout("znaki", classNumber, 80), question =>
    {
        var key = question.Text["Ile znaków przy kluczu ma ".Length..^1];
        var signs = GetSigns(key);
        Assert.Equal(GetTitle(signs), question.Correct.Title);
        Assert.Equal(4, question.Answers.Select(answer => answer.Title).Distinct().Count());
        // Więcej niż siedmiu znaków przy kluczu się nie pisze
        Assert.All(question.Answers, answer => Assert.Contains(answer.Title, Enumerable.Range(-7, 15).Select(GetTitle)));
        Assert.StartsWith($"{key}: ", question.Explanation);
        Assert.Equal(new[] { signs }, GetSignature(question));

        // Przed odpowiedzią koło niczego nie zdradza
        Assert.Equal(new[] { IsMajor(key) ? "C-dur" : "a-moll" }, question.Circle!.Keys.Select(item => item.Name));
        Assert.Empty(question.Circle.Marks);
        Assert.False(question.Circle.ShowsSigns);
        Assert.Equal((new CirclePlace((signs + 12) % 12, IsMajor(key)), CircleDiagram.RightColor), (question.SolvedCircle!.Marks.Single().Place, question.SolvedCircle.Marks[0].Color));
        Assert.True(question.SolvedCircle.ShowsSigns);

        static string GetTitle(int signs) => signs switch
        {
            0 => "bez znaków", 1 => "1 krzyżyk", -1 => "1 bemol",
            2 or 3 or 4 => $"{signs} krzyżyki", -2 or -3 or -4 => $"{-signs} bemole",
            > 0 => $"{signs} krzyżyków", _ => $"{-signs} bemoli"
        };
    });

    private static IEnumerable<int> GetSignature(EarQuestion question) =>
        question.Solution!.OfType<SheetStaffRow>().Select(row => GetSigns(row.Tonality.Name));

    [Theory]
    [InlineData("G-dur", "G-dur: jeden krzyżyk: fis. Na kole to 1. miejsce w prawo od C-dur: z każdym krokiem przybywa krzyżyk.")]
    [InlineData("C-dur", "C-dur: nie ma znaków. C-dur stoi na samej górze koła.")]
    [InlineData("c-moll", "c-moll: trzy bemole: b, es i as. Na kole to 3. miejsce w lewo od a-moll: z każdym krokiem przybywa bemol.")]
    public void Signs_are_explained(string key, string explanation) =>
        Assert.Equal(explanation, AskAbout("znaki", 5, 60).First(question => question.Text.Contains($" {key}?")).Explanation);

    [Theory]
    [InlineData(4)]
    [InlineData(6)]
    public void Question_mark_stands_in_the_place_of_the_answer(int classNumber) => Assert.All(AskAbout("kolejność", classNumber, 80), question =>
    {
        var right = question.Correct.Title;
        var mark = Assert.Single(question.Circle!.Marks);
        Assert.Equal((new CirclePlace((GetSigns(right) + 12) % 12, IsMajor(right)), "?"), (mark.Place, mark.Text));

        // Sąsiadów widać, a samej odpowiedzi, drugiego trybu i drugiej nazwy nie
        Assert.All(question.Circle.Keys, key => Assert.Equal(IsMajor(right), key.IsMajor));
        Assert.Empty(question.Circle.GetKeys(mark.Place));
        Assert.True(question.Circle.Keys.Count(key => AreFifth(key.Name, right)) >= 1);
        Assert.Equal(4, question.Answers.Select(answer => answer.Title).Distinct().Count());
        Assert.Single(question.Answers, answer => (GetSigns(answer.Title) + 12) % 12 == mark.Place.Hour);
        Assert.All(question.Answers, answer => Assert.Equal(IsMajor(right), IsMajor(answer.Title)));
    });

    [Theory]
    [InlineData("D-dur", "Kwintę wyżej od G-dur jest D-dur: ma o jeden krzyżyk więcej.")]
    [InlineData("Es-dur", "Kwintę niżej od B-dur jest Es-dur: ma o jeden bemol więcej.")]
    [InlineData("a-moll", "a-moll stoi na górze koła, bo nie ma znaków.")]
    public void Order_is_explained(string key, string explanation) =>
        Assert.Equal(explanation, AskAbout("kolejność", 5, 60).First(question => question.Correct.Title == key).Explanation);

    [Theory]
    [InlineData("równoległe", 4, "jest równoległa do")]
    [InlineData("równoległe", 6, "jest równoległa do")]
    [InlineData("jednoimienne", 5, "jest jednoimienna z")]
    [InlineData("jednoimienne", 6, "jest jednoimienna z")]
    [InlineData("kwintowe", 5, "jest spokrewniona kwintowo z")]
    [InlineData("kwintowe", 6, "jest spokrewniona kwintowo z")]
    public void Only_one_card_is_related(string topic, int classNumber, string words)
    {
        var isRelated = GetRelation(topic);
        Assert.All(AskAbout(topic, classNumber, 120), question =>
        {
            var key = question.Text[$"Jaka tonacja {words} ".Length..^1];
            Assert.Equal($"Jaka tonacja {words} {key}?", question.Text);
            Assert.Equal(4, question.Answers.Count);
            Assert.Equal(question.Correct.Title, Assert.Single(question.Answers, answer => isRelated(key, answer.Title)).Title);

            // Dwie nazwy tych samych dźwięków byłyby dwiema dobrymi odpowiedziami, a samej tonacji z pytania nie ma sensu proponować
            Assert.Equal(4, question.Answers.Select(answer => (IsMajor(answer.Title), (GetSigns(answer.Title) + 12) % 12)).Distinct().Count());
            Assert.DoesNotContain(question.Answers, answer => answer.Title == key);
            Assert.Equal(new[] { GetSigns(key), GetSigns(question.Correct.Title) }, GetSignature(question));

            // Koło pokazuje tylko tonację z pytania
            Assert.Equal(new[] { key, IsMajor(key) ? "C-dur" : "a-moll" }.Distinct().Order(), question.Circle!.Keys.Select(item => item.Name).Order());
            Assert.Equal(2, question.SolvedCircle!.Marks.Count);
            Assert.Equal(CirclePlace.Of(Textbook.GetKey(question.Correct.Title)), question.SolvedCircle.Marks.Single(mark => mark.Color == CircleDiagram.RightColor).Place);
        });
    }

    // Bywa, że spokrewnionymi nazywa się też tonacje równoległe do sąsiednich
    [Fact]
    public void Doubtful_answers_are_not_offered() => Assert.All(AskAbout("kwintowe", 6, 200), question =>
    {
        var key = question.Text["Jaka tonacja jest spokrewniona kwintowo z ".Length..^1];
        Assert.DoesNotContain(question.Answers, answer => IsMajor(answer.Title) != IsMajor(key) && Math.Abs(GetSigns(answer.Title) - GetSigns(key)) == 1);
    });

    [Theory]
    [InlineData("równoległe", "A-dur", "fis-moll", "A-dur i fis-moll mają te same znaki, a tonika fis-moll leży tercję małą niżej.")]
    [InlineData("równoległe", "d-moll", "F-dur", "d-moll i F-dur mają te same znaki, a tonika F-dur leży tercję małą wyżej.")]
    [InlineData("jednoimienne", "G-dur", "g-moll", "G-dur i g-moll mają tę samą tonikę, a różne znaki.")]
    [InlineData("kwintowe", "C-dur", "G-dur", "Tonika G-dur leży kwintę wyżej. Na kole te tonacje stoją obok siebie i różnią się jednym znakiem.")]
    [InlineData("kwintowe", "C-dur", "F-dur", "Tonika F-dur leży kwintę niżej. Na kole te tonacje stoją obok siebie i różnią się jednym znakiem.")]
    public void Relation_is_explained(string topic, string key, string other, string explanation) => Assert.Equal(
        explanation, AskAbout(topic, 5, 200).First(question => question.Text.EndsWith($" {key}?", StringComparison.Ordinal) && question.Correct.Title == other).Explanation);

    [Fact]
    public void Kind_of_relation_is_recognized()
    {
        var questions = AskAbout("co je łączy", 5, 90);
        Assert.All(questions, question =>
        {
            var keys = question.Text["Jakie to tonacje: ".Length..^1].Split(" i ");
            Assert.Equal(new[] { "równoległe", "jednoimienne", "kwintowe" }, question.Answers.Select(answer => answer.Title));
            Assert.Equal(new[] { AreRelative(keys[0], keys[1]), AreParallel(keys[0], keys[1]), AreFifth(keys[0], keys[1]) }, question.Answers.Select(answer => answer == question.Correct));
            Assert.Single(question.Circle!.Keys);
            Assert.All(keys, key => Assert.True(Textbook.GetKey(key).KeySignLetters.Count <= 3));
        });
        Assert.All(questions.GroupBy(question => question.Correct.Title), group => Assert.Equal(30, group.Count()));
    }

    // ---- Dźwięk i wyniki ----

    [Fact]
    public void Both_scales_can_be_heard_after_the_answer()
    {
        var question = AskAbout("równoległe", 5, 60).First(item => item.Text.EndsWith(" C-dur?", StringComparison.Ordinal));
        var keys = Reader.GetKeys(question.Score);
        Assert.Equal(16, keys.Count);
        Assert.Equal(new[] { 0, 2, 4, 5, 7, 9, 11, 0 }, keys.Take(8).Select(key => key % 12));
        Assert.Equal(new[] { 9, 11, 0, 2, 4, 5, 8, 9 }, keys.Skip(8).Select(key => key % 12));
        Assert.Equal(8, AskAbout("znaki", 5, 1)[0].Score.Count);
    }

    [Fact]
    public void Results_say_which_relation_was_confused()
    {
        Assert.Equal("liczba znaków", AskAbout("znaki", 5, 1)[0].Asked);
        Assert.Equal("kolejność na kole", AskAbout("kolejność", 5, 1)[0].Asked);
        var question = AskAbout("równoległe", 5, 60).First(item => item.Text.EndsWith(" C-dur?", StringComparison.Ordinal));
        Assert.Equal("tonacje równoległe", question.Asked);
        Assert.Equal("tonacje jednoimienne", question.Answers.Single(answer => answer.Title == "c-moll").Name);
        Assert.Equal("tonacje spokrewnione kwintowo", question.Answers.Single(answer => answer.Title is "G-dur" or "F-dur").Name);
        Assert.Equal(string.Empty, question.Answers.Single(answer => answer.Title is not ("a-moll" or "c-moll" or "G-dur" or "F-dur")).Name);
        question = AskAbout("kwintowe", 5, 60).First(item => item.Text.EndsWith(" C-dur?", StringComparison.Ordinal));
        Assert.Equal(("tonacje spokrewnione kwintowo", "tonacje równoległe"), (question.Asked, question.Answers.Single(answer => answer.Title == "a-moll").Name));
    }

    [Theory]
    [InlineData("A-dur", "A-dur: trzy krzyżyki: fis, cis i gis. Równoległa: fis-moll, jednoimienna: a-moll, kwintowo: E-dur i D-dur.")]
    [InlineData("Ces-dur", "Ces-dur: siedem bemoli: b, es, as, des, ges, ces i fes. Równoległa: as-moll, kwintowo: Ges-dur.")]
    [InlineData("a-moll", "a-moll: nie ma znaków. Równoległa: C-dur, jednoimienna: A-dur, kwintowo: e-moll i d-moll.")]
    public void Clicked_key_is_described(string key, string description) => Assert.Equal(description, CircleExercise.Describe(Textbook.GetKey(key)));

    // ---- Nauka z sową ----

    [Fact]
    public void Owl_has_a_card_for_every_key_and_relation()
    {
        var request = Ask.CreateRequest(_exercise, 5, null, null, null, bass: false);
        var cards = _exercise.CreateCards(request);
        var keys = _exercise.CreateCards(request).Select(card => card.Key).ToList();
        Assert.Equal(keys.Count, keys.Distinct().Count());
        Assert.All(keys, key => Assert.StartsWith("kolo|", key));

        // 14 tonacji do trzech znaków: każda ma znaki i równoległą, a jednoimienną tylko te, których para też jest w zakresie
        var pairs = Major.Concat(Minor).Count(key => Math.Abs(GetSigns(key)) <= 3
            && Major.Concat(Minor).Any(other => AreParallel(key, other) && Math.Abs(GetSigns(other)) <= 3));
        Assert.Equal(14 + 14 + pairs, cards.Count);
        Assert.Equal("kolo|C-dur|signs", cards.OrderBy(card => card.Level).First().Key);
        foreach (var card in cards)
        {
            var question = card.CreateQuestion();
            var choices = card.CreateChoices(4, NoteNameMode.Letter, new Random(1));
            Assert.Equal(4, choices.Distinct().Count());
            if (!card.Key.EndsWith("signs", StringComparison.Ordinal))
            {
                Assert.EndsWith($" {card.Answer(NoteNameMode.Letter).Title}", question.Word!.Value.Solved);
                Assert.DoesNotContain(card.Answer(NoteNameMode.Letter).Title, question.Word.Value.Asked);
            }
        }
    }
}
