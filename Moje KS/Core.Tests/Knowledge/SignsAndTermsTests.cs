using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Knowledge;

/// <summary>Znaczenia słów i to, co słychać przy znakach, są spisane ręcznie, a nie policzone przez program.</summary>
[DisplayName("10. Znaki i określenia: poprawność muzyczna")]
public sealed class SignsAndTermsTests
{
    // ---- Znaki ----

    // Klawisze MIDI w kolejności grania: 67 to g¹, a 71 to h¹
    [Theory]
    [InlineData("klucz wiolinowy", "67")]
    [InlineData("klucz basowy", "53")]
    [InlineData("krzyżyk", "69 70")]
    [InlineData("bemol", "71 70")]
    [InlineData("kasownik", "70 69")]
    [InlineData("podwójny krzyżyk", "69 71")]
    [InlineData("podwójny bemol", "71 69")]
    [InlineData("znak repetycji", "67 69 71 67 67 69 71 67")]
    [InlineData("kreska końcowa", "71 69 67")]
    [InlineData("pierwsza i druga volta", "67 71 74 67 71 67")]
    [InlineData("da capo al fine", "67 69 69 65 67 69")]
    [InlineData("segno", "")]
    [InlineData("coda", "")]
    [InlineData("kropka przy nucie", "71 67")]
    [InlineData("dwie kropki przy nucie", "71 67")]
    [InlineData("łuk przedłużający", "71")]
    [InlineData("fermata", "67 71 74")]
    [InlineData("przenośnik oktawowy w górę", "83 84 86 88")]
    [InlineData("przenośnik oktawowy w dół", "59 57 55 53")]
    [InlineData("powtórzenie taktu", "67 71 67 71")]
    [InlineData("skrócony zapis ósemek", "67 67 67 67 71 71 71 71")]
    public void Sign_is_heard_as_it_is_written(string name, string keys)
    {
        var sign = MusicSign.All.Single(item => item.Name == name);
        Assert.Equal(keys, string.Join(" ", Reader.GetKeys(SignExample.CreateScore(sign.Code))));
    }

    // Czas od początku jednej nuty do początku następnej, w ćwierćnutach
    [Theory]
    [InlineData("dot", 3)]
    [InlineData("double-dot", 3.5)]
    public void Dots_make_the_note_longer(string code, double beats)
    {
        var score = SignExample.CreateScore(code);
        Assert.Equal(beats, (score[1].Start - score[0].Start) / Beat, precision: 6);
    }

    // Ćwierćnuta w przykładzie z krzyżykiem to jednostka czasu
    private static double Beat { get; } = SignExample.CreateScore("sharp")[1].Start;

    [Theory]
    [InlineData("tie", 4)]
    [InlineData("fermata", 4)]
    [InlineData("tremolo", 0.5)]
    public void Last_note_lasts_as_long_as_the_sign_says(string code, double beats) =>
        Assert.Equal(beats, SignExample.CreateScore(code)[^1].Seconds / Beat, tolerance: 0.1 * beats);

    [Fact]
    public void Articulation_and_dynamics_are_audible()
    {
        double GetShare(string code)
        {
            var score = SignExample.CreateScore(code);
            return score[0].Seconds / (score[1].Start - score[0].Start);
        }

        Assert.True(GetShare("staccato") < 0.4);
        Assert.InRange(GetShare("tenuto"), 0.99, 1.01);
        Assert.True(GetShare("legato") > 1);

        var gains = new[] { "pp", "p", "mp", "mf", "f", "ff" }.Select(code => SignExample.CreateScore(code)[0].Gain).ToList();
        Assert.Equal(gains.Order(), gains);
        Assert.Equal(6, gains.Distinct().Count());

        var louder = SignExample.CreateScore("crescendo").Select(tone => tone.Gain).ToList();
        Assert.Equal(louder.Order(), louder);
        Assert.True(louder[^1] > 5 * louder[0]);
        var softer = SignExample.CreateScore("diminuendo").Select(tone => tone.Gain).ToList();
        Assert.Equal(softer.OrderDescending(), softer);
        Assert.True(softer[0] > 5 * softer[^1]);

        var accent = SignExample.CreateScore("accent");
        Assert.Equal(74, accent.MaxBy(tone => tone.Gain)!.MidiKey);
        Assert.Single(accent, tone => tone.Gain > 0.5);
    }

    // Co jest w wymaganiach klasy, czytane z listy, a nie z programu
    [Theory]
    [InlineData(1, "bemol, kasownik, klucz basowy, klucz wiolinowy, kreska końcowa, krzyżyk, znak repetycji")]
    [InlineData(2, "fermata, kropka przy nucie, pierwsza i druga volta, łuk przedłużający")]
    [InlineData(3, "akcent, crescendo, diminuendo, forte, fortissimo, mezzoforte, mezzopiano, pianissimo, piano, staccato, łuk legato")]
    [InlineData(4, "da capo al fine, przenośnik oktawowy w dół, przenośnik oktawowy w górę")]
    [InlineData(5, "coda, dwie kropki przy nucie, podwójny bemol, podwójny krzyżyk, powtórzenie taktu, segno, skrócony zapis ósemek, tenuto")]
    [InlineData(6, "")]
    public void New_signs_of_the_class(int classNumber, string names) => Assert.Equal(
        names, string.Join(", ", MusicSign.All.Where(sign => sign.FromClass == classNumber).Select(sign => sign.Name).Order(StringComparer.Ordinal)));

    public static TheoryData<int, string?> SignCases
    {
        get
        {
            var cases = new TheoryData<int, string?>();
            for (var number = 1; number <= 6; number++)
            {
                foreach (var setting in new[] { null, "nazwa znaku", "co znak oznacza", "znajdź znak" })
                {
                    cases.Add(number, setting);
                }
            }

            return cases;
        }
    }

    [Theory]
    [MemberData(nameof(SignCases))]
    public void Question_about_a_sign(int classNumber, string? setting)
    {
        var known = MusicSign.ForClass(classNumber);
        var questions = Ask.Questions(new SignsExercise(new Random(classNumber)), classNumber, 6 * known.Count, setting);
        foreach (var question in questions)
        {
            var sign = known.Single(item => item.Code == question.Correct.Code);
            Assert.Equal(4, question.Answers.Count);
            Assert.Equal(4, question.Answers.Select(answer => answer.Code).Distinct().Count());
            Assert.All(question.Answers, answer => Assert.Contains(known, item => item.Code == answer.Code));
            Assert.Equal($"To {sign.Name}: {sign.Meaning}.", question.Explanation);
            Assert.Equal(sign.Name, question.Asked);
            if (question.Text == $"Gdzie jest {sign.Name}?")
            {
                Assert.True(setting is null or "znajdź znak");
                Assert.Null(question.Sheet);
                Assert.Equal(new[] { "A", "B", "C", "D" }, question.Answers.Select(answer => answer.Title));

                // Podpis pod rysunkiem pojawia się dopiero po odpowiedzi
                Assert.All(question.Answers, answer =>
                {
                    Assert.Equal((answer.Code, string.Empty), GetSign(answer.Sheet));
                    Assert.Equal((answer.Code, MusicSign.Get(answer.Code).Name), GetSign(answer.Solution));
                });
                continue;
            }

            Assert.Equal((sign.Code, string.Empty), GetSign(question.Sheet));
            Assert.Equal((sign.Code, sign.Name), GetSign(question.Solution));
            if (question.Text == "Co oznacza ten znak?")
            {
                Assert.True(setting is null or "co znak oznacza");
                Assert.Equal(sign.Meaning, question.Correct.Title);
            }
            else
            {
                Assert.Equal("Jak nazywa się ten znak?", question.Text);
                Assert.True(setting is null or "nazwa znaku");
                Assert.Equal(sign.Name, question.Correct.Title);
            }
        }

        // Każdy znak tak samo często, a pytania różnie zadane
        Assert.All(known, sign => Assert.Equal(6, questions.Count(question => question.Correct.Code == sign.Code)));
        Assert.Equal(setting is null ? 3 : 1, questions.Select(question => question.Text.Split(' ')[0]).Distinct().Count());

        static (string Code, string Caption) GetSign(IReadOnlyList<SheetRow>? rows)
        {
            var row = Assert.IsType<SheetSignRow>(Assert.Single(rows!));
            return (row.Code, row.Caption);
        }
    }

    // Najłatwiej pomylić znaki tego samego rodzaju
    [Fact]
    public void Wrong_answers_are_of_the_same_kind()
    {
        foreach (var question in Ask.Questions(new SignsExercise(new Random(4)), 5, 40, topics: new[] { "dynamika", "klucze i znaki" }))
        {
            Assert.Single(question.Answers.Select(answer => MusicSign.Get(answer.Code).Group).Distinct());
        }
    }

    [Fact]
    public void Only_chosen_signs_are_asked()
    {
        var questions = Ask.Questions(new SignsExercise(new Random(4)), 4, 30, topics: new[] { "skróty pisowni" });
        Assert.Equal(new[] { "octave-down", "octave-up" }, questions.Select(question => question.Correct.Code).Distinct().Order());
        Assert.Equal("klucze i znaki, powtórki", string.Join(", ", Ask.GetTopics(new SignsExercise(), 1).Select(topic => topic.Title)));
        Assert.Equal(6, Ask.GetTopics(new SignsExercise(), 4).Count);
    }

    // ---- Określenia ----

    private static readonly Dictionary<string, string> Meanings = new()
    {
        ["pianissimo"] = "bardzo cicho", ["piano"] = "cicho", ["mezzopiano"] = "średnio cicho", ["mezzoforte"] = "średnio głośno", ["forte"] = "głośno",
        ["fortissimo"] = "bardzo głośno", ["crescendo"] = "coraz głośniej", ["diminuendo"] = "coraz ciszej", ["decrescendo"] = "coraz ciszej",
        ["sforzato"] = "z nagłym, mocnym akcentem", ["legato"] = "płynnie, łącząc dźwięki", ["staccato"] = "krótko, odrywając dźwięki",
        ["pizzicato"] = "szarpiąc struny palcami", ["arco"] = "grając smyczkiem", ["portato"] = "miękko oddzielając dźwięki",
        ["tenuto"] = "wytrzymując dźwięk do końca", ["glissando"] = "ślizgając się z dźwięku na dźwięk", ["tremolo"] = "szybko powtarzając dźwięk",
        ["arpeggio"] = "dźwięki akordu jeden po drugim", ["largo"] = "bardzo wolno, szeroko", ["grave"] = "bardzo wolno, poważnie", ["lento"] = "wolno",
        ["adagio"] = "wolno, spokojnie", ["andante"] = "w tempie spokojnego kroku", ["moderato"] = "umiarkowanie", ["allegretto"] = "dość szybko",
        ["allegro"] = "szybko", ["vivace"] = "żywo", ["presto"] = "bardzo szybko", ["prestissimo"] = "najszybciej, jak się da",
        ["accelerando"] = "coraz szybciej", ["ritardando"] = "coraz wolniej", ["rallentando"] = "coraz wolniej",
        ["a tempo"] = "z powrotem w poprzednim tempie", ["tempo primo"] = "z powrotem w tempie z początku utworu",
        ["rubato"] = "swobodnie, raz szybciej, raz wolniej", ["dolce"] = "słodko, łagodnie", ["cantabile"] = "śpiewnie", ["espressivo"] = "z wyrazem",
        ["maestoso"] = "uroczyście, majestatycznie", ["grazioso"] = "z wdziękiem", ["giocoso"] = "wesoło, żartobliwie", ["con fuoco"] = "z ogniem",
        ["tranquillo"] = "spokojnie", ["leggiero"] = "lekko", ["agitato"] = "niespokojnie, gwałtownie", ["con brio"] = "z werwą",
        ["energico"] = "energicznie", ["molto"] = "bardzo", ["poco"] = "trochę", ["poco a poco"] = "stopniowo, po trochu", ["più"] = "bardziej, więcej",
        ["meno"] = "mniej", ["non troppo"] = "nie za bardzo", ["sempre"] = "ciągle, zawsze", ["subito"] = "nagle"
    };

    private static readonly Dictionary<string, string> Abbreviations = new()
    {
        ["cresc."] = "crescendo", ["dim."] = "diminuendo", ["decresc."] = "decrescendo", ["sf"] = "sforzato", ["pizz."] = "pizzicato", ["ten."] = "tenuto",
        ["gliss."] = "glissando", ["accel."] = "accelerando", ["rit."] = "ritardando", ["rall."] = "rallentando", ["Tempo I"] = "tempo primo",
        ["cant."] = "cantabile", ["espr."] = "espressivo"
    };

    // Od najwolniejszego i od najcichszego
    private static readonly string[] Tempos =
        { "grave", "largo", "lento", "adagio", "andante", "moderato", "allegretto", "allegro", "vivace", "presto", "prestissimo" };

    private static readonly string[] Dynamics = { "pianissimo", "piano", "mezzopiano", "mezzoforte", "forte", "fortissimo" };

    // Słowa, z których oba pasowałyby do jednego pytania
    private static readonly string[][] Similar =
    {
        new[] { "diminuendo", "decrescendo" }, new[] { "ritardando", "rallentando" }, new[] { "a tempo", "tempo primo" },
        new[] { "grave", "largo", "lento", "adagio" }, new[] { "allegro", "vivace" }, new[] { "presto", "prestissimo" }, new[] { "con fuoco", "con brio", "energico" }
    };

    [Theory]
    [InlineData(3, 15)]
    [InlineData(4, 24)]
    [InlineData(5, 50)]
    [InlineData(6, 56)]
    public void Question_about_a_term(int classNumber, int count)
    {
        var known = MusicTerm.ForClass(classNumber).Select(term => term.Name).ToList();
        Assert.Equal(count, known.Count);
        Assert.Equal(Meanings.Keys.Order(), MusicTerm.All.Select(term => term.Name).Order());
        var kinds = new HashSet<string>();
        foreach (var question in Ask.Questions(new TermsExercise(new Random(classNumber)), classNumber, 600))
        {
            Assert.InRange(question.Answers.Count, 3, 4);
            var names = question.Answers.Select(answer => answer.Code).ToList();
            Assert.All(names, name => Assert.Contains(name, known));
            Assert.Equal(names.Count, question.Answers.Select(answer => answer.Title).Distinct().Count());
            Assert.All(Similar, group => Assert.True(group.Count(names.Contains) < 2, string.Join(", ", names)));

            var correct = question.Correct.Code;
            Assert.Equal(correct, question.Asked);
            Assert.Equal($"{char.ToUpperInvariant(correct[0])}{correct[1..]} znaczy: {Meanings[correct]}.", question.Explanation);
            Assert.EndsWith($" – {Meanings[correct]}", question.Word?.Solved ?? $" – {Meanings[correct]}");
            kinds.Add(question.Text.Split(' ', ':')[0] + (question.Text.Contains("skrót") ? " skrót" : string.Empty));
            switch (question.Text)
            {
                case "Które tempo jest najszybsze?":
                    Assert.Equal(names.MaxBy(name => Array.IndexOf(Tempos, name)), correct);
                    Assert.All(names, name => Assert.Contains(name, Tempos));
                    break;
                case "Które tempo jest najwolniejsze?":
                    Assert.Equal(names.MinBy(name => Array.IndexOf(Tempos, name)), correct);
                    Assert.All(names, name => Assert.Contains(name, Tempos));
                    break;
                case "Które określenie jest najgłośniejsze?":
                    Assert.Equal(names.MaxBy(name => Array.IndexOf(Dynamics, name)), correct);
                    Assert.All(names, name => Assert.Contains(name, Dynamics));
                    break;
                case "Które określenie jest najcichsze?":
                    Assert.Equal(names.MinBy(name => Array.IndexOf(Dynamics, name)), correct);
                    Assert.All(names, name => Assert.Contains(name, Dynamics));
                    break;
                case var text when text.StartsWith("Jak jest po włosku: "):
                    Assert.Equal($"Jak jest po włosku: {Meanings[correct]}?", text);
                    Assert.Equal((Meanings[correct], correct), (question.Word!.Value.Asked, question.Correct.Title));
                    break;
                case var text when text.StartsWith("Co oznacza skrót „"):
                    Assert.Equal(correct, Abbreviations[text["Co oznacza skrót „".Length..^2]]);
                    Assert.All(question.Answers, answer => Assert.Equal(Meanings[answer.Code], answer.Title));
                    break;
                default:
                    Assert.Equal($"Co znaczy „{correct}”?", question.Text);
                    Assert.Equal(correct, question.Word!.Value.Asked);
                    Assert.All(question.Answers, answer => Assert.Equal(Meanings[answer.Code], answer.Title));
                    break;
            }
        }

        Assert.Equal(new[] { "Co", "Co skrót", "Jak", "Które" }, kinds.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("co znaczy słowo", "Co znaczy „")]
    [InlineData("jak to po włosku", "Jak jest po włosku: ")]
    public void Kind_of_the_question_can_be_chosen(string setting, string start) => Assert.All(
        Ask.Questions(new TermsExercise(new Random(3)), 6, 80, setting), question => Assert.StartsWith(start, question.Text));

    // Bez tego liczne określenia wyrazu wypierałyby pozostałe
    [Fact]
    public void Every_kind_of_terms_comes_equally_often()
    {
        var questions = Ask.Questions(new TermsExercise(new Random(3)), 6, 60);
        Assert.Equal(Enumerable.Repeat(10, 6), questions.GroupBy(question => MusicTerm.Get(question.Correct.Code).Group).Select(group => group.Count()));
    }

    [Fact]
    public void Term_is_heard_after_the_answer()
    {
        // Czas między początkami pierwszej i drugiej ćwierćnuty
        double GetTempo(string name)
        {
            var score = GetScore(name);
            return 60 / (score[1].Start - score[0].Start);
        }

        IReadOnlyList<NoteSound.ScoreTone> GetScore(string name) => TermsExercise.CreateScore(MusicTerm.Get(name));
        double GetShare(string name) => GetScore(name)[0].Seconds / (GetScore(name)[1].Start - GetScore(name)[0].Start);

        var tempos = Tempos.Select(GetTempo).ToList();
        Assert.Equal(tempos.Order(), tempos);
        Assert.Equal(11, tempos.Distinct().Count());
        Assert.InRange(GetTempo("largo"), 40, 60);
        Assert.InRange(GetTempo("andante"), 72, 84);
        Assert.InRange(GetTempo("moderato"), 88, 108);
        Assert.InRange(GetTempo("allegro"), 120, 152);
        Assert.InRange(GetTempo("presto"), 168, 200);

        var gains = Dynamics.Select(name => GetScore(name)[0].Gain).ToList();
        Assert.Equal(gains.Order(), gains);
        Assert.True(GetShare("staccato") < GetShare("portato") && GetShare("portato") < GetShare("tenuto") && GetShare("tenuto") < GetShare("legato"));
        Assert.All(GetScore("pizzicato"), tone => Assert.Equal(NoteTimbre.Pizzicato, tone.Timbre));
        Assert.All(GetScore("tremolo"), tone => Assert.Equal(NoteTimbre.Tremolo, tone.Timbre));
        Assert.All(GetScore("arco"), tone => Assert.Equal(NoteTimbre.Violin, tone.Timbre));

        // Ostatnia nuta jest dwa razy dłuższa, więc porównuje się odstępy między pierwszymi sześcioma
        static List<double> GetGaps(IReadOnlyList<NoteSound.ScoreTone> score) =>
            score.Zip(score.Skip(1), (first, second) => second.Start - first.Start).ToList();
        var faster = GetGaps(GetScore("accelerando"));
        Assert.Equal(faster.OrderDescending(), faster);
        var slower = GetGaps(GetScore("ritardando"));
        Assert.Equal(slower.Order(), slower);

        // Charakteru nie da się pokazać na jednej zwykłej melodii
        Assert.All(new[] { "dolce", "molto", "a tempo", "rubato" }, name => Assert.Empty(GetScore(name)));
    }

    // Numery programów według standardu General MIDI, liczone od zera
    [Fact]
    public void Plucked_and_tremolo_strings_have_their_own_sounds() => Assert.Equal(
        (45, 44), (SampledInstruments.ProgramOf(NoteTimbre.Pizzicato), SampledInstruments.ProgramOf(NoteTimbre.Tremolo)));

    // ---- Nauka z sową ----

    // Pod tymi kodami zapisują się postępy, więc nie mogą się zmieniać
    [Fact]
    public void Codes_of_the_cards_stay_the_same()
    {
        var signs = CreateCards(new SignsExercise(), 6);
        Assert.Equal(3 * 33, signs.Select(card => card.Key).Distinct().Count());
        Assert.Contains("znak|fermata|name", signs.Select(card => card.Key));
        Assert.Contains("znak|clef-g|meaning", signs.Select(card => card.Key));
        Assert.Contains("znak|octave-down|sign", signs.Select(card => card.Key));
        Assert.Equal(3 * 7, CreateCards(new SignsExercise(), 1).Count);

        // Po włosku „coraz ciszej” i „coraz wolniej” można powiedzieć na dwa sposoby
        var terms = CreateCards(new TermsExercise(), 6).Select(card => card.Key).ToList();
        Assert.Equal(2 * 56 - 2, terms.Distinct().Count());
        Assert.Contains("slowo|poco a poco|meaning", terms);
        Assert.Contains("slowo|ritardando|term", terms);
        Assert.DoesNotContain("slowo|rallentando|term", terms);
        Assert.DoesNotContain("slowo|decrescendo|term", terms);
    }

    private static IReadOnlyList<ReviewCard> CreateCards(ReadingExercise exercise, int classNumber) =>
        exercise.CreateCards(Ask.CreateRequest(exercise, classNumber, setting: null, topics: null, tonality: null, bass: false));

    [Theory]
    [InlineData(true, 1)]
    [InlineData(true, 6)]
    [InlineData(false, 3)]
    [InlineData(false, 6)]
    public void Cards_can_be_answered(bool isSign, int classNumber)
    {
        var random = new Random(11);
        var cards = CreateCards(isSign ? new SignsExercise(random) : new TermsExercise(random), classNumber);
        foreach (var card in cards)
        {
            var question = card.CreateQuestion();
            Assert.EndsWith("?", question.Text);
            Assert.True(question.Sheet is not null ^ question.Word is not null, card.Key);
            var correct = card.Answer(NoteNameMode.Full);
            Assert.NotNull(correct.Name);
            foreach (var count in new[] { 3, 4 })
            {
                var choices = card.CreateChoices(count, NoteNameMode.Full, random);
                Assert.Equal(count, choices.Count);
                Assert.Contains(correct, choices);

                // Na kafelkach są różne nazwy albo różne rysunki
                Assert.Equal(count, choices.Select(choice => choice.Sheet?.OfType<SheetSignRow>().Single().Code ?? choice.Title).Distinct().Count());
                Assert.Equal(count, choices.Select(choice => choice.Name).Distinct().Count());
            }
        }

        Assert.True(cards.Select(card => card.Level).Distinct().Count() > 1);
    }

    // ---- Rozpoznawanie symboli ----

    [Fact]
    public void Chosen_signs_join_the_symbols()
    {
        var none = Array.Empty<string>();
        Assert.Empty(SymbolQuestionGenerator.CreateSymbols(none, none, none, Array.Empty<SignGroup>()));
        Assert.Equal(
            "klucz wiolinowy, klucz basowy, kasownik",
            string.Join(", ", SymbolQuestionGenerator.CreateSymbols(none, none, none, new[] { SignGroup.Notes }).Select(symbol => symbol.Name)));
        Assert.Equal(8, SymbolQuestionGenerator.CreateSymbols(none, none, none, new[] { SignGroup.Dynamics }).Count);

        // Krzyżyk i bemol były tu już wcześniej, więc nie pojawiają się dwa razy
        var all = SymbolQuestionGenerator.AllSymbols;
        Assert.Equal(all.Count, all.Select(symbol => symbol.Code).Distinct().Count());
        Assert.Null(Assert.Single(all, symbol => symbol.Name == "krzyżyk").Sign);
        Assert.All(all.Where(symbol => symbol.Sign is not null), symbol => Assert.Single(all, other => other.Name == symbol.Name));
        Assert.Equal(29, all.Count(symbol => symbol.Sign is not null));
    }
}
