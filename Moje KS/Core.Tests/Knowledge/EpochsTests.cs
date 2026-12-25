using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.ViewModels;
using KsztalcenieSluchu.Tests.Views;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Knowledge;

/// <summary>Epoki, kompozytorzy, utwory, zawody i wydarzenia. Fakty są tu zapisane niezależnie od programu.</summary>
[DisplayName("23d. Epoki i kompozytorzy")]
public sealed class EpochsTests
{
    private const string Middle = "średniowiecze";
    private const string Renaissance = "renesans";
    private const string Baroque = "barok";
    private const string Classic = "klasycyzm";
    private const string Romantic = "romantyzm";
    private const string Modern = "XX i XXI wiek";

    /// <summary>Epoki po kolei.</summary>
    private static readonly string[] Epochs = { Middle, Renaissance, Baroque, Classic, Romantic, Modern };

    private static readonly Dictionary<string, string> Years = new()
    {
        [Middle] = "od 500 do 1450 roku", [Renaissance] = "od 1450 do 1600 roku", [Baroque] = "od 1600 do 1750 roku",
        [Classic] = "od 1750 do 1820 roku", [Romantic] = "od 1820 do 1900 roku", [Modern] = "od 1900 roku do dziś"
    };

    private static readonly Dictionary<string, string> Traits = new()
    {
        ["chorał gregoriański"] = Middle, ["„Bogurodzica”"] = Middle, ["„Gaude Mater Polonia”"] = Middle, ["pierwsze nuty na liniach"] = Middle,
        ["śpiew mnichów po łacinie, na jeden głos"] = Middle,
        ["złoty wiek muzyki polskiej"] = Renaissance, ["śpiew a cappella na wiele głosów"] = Renaissance, ["pierwsze drukowane nuty"] = Renaissance,
        ["psalmy z tekstami Kochanowskiego"] = Renaissance, ["lutnia jako ulubiony instrument"] = Renaissance,
        ["rozkwit fugi"] = Baroque, ["pierwsze opery"] = Baroque, ["basso continuo"] = Baroque, ["concerto grosso"] = Baroque, ["suity na klawesyn"] = Baroque,
        ["powstanie formy sonatowej"] = Classic, ["pierwsze kwartety smyczkowe"] = Classic, ["prostota i symetryczna budowa"] = Classic,
        ["fortepian wypiera klawesyn"] = Classic, ["Haydn, Mozart i Beethoven w Wiedniu"] = Classic,
        ["nokturny i ballady na fortepian"] = Romantic, ["opery narodowe"] = Romantic, ["pierwsze poematy symfoniczne"] = Romantic,
        ["uczucia i fantazja najważniejsze"] = Romantic, ["wielcy wirtuozi, np. Paganini i Liszt"] = Romantic,
        ["muzyka elektroniczna"] = Modern, ["jazz"] = Modern, ["muzyka bez tonacji, czyli atonalna"] = Modern, ["aleatoryzm, czyli udział przypadku"] = Modern,
        ["muzyka filmowa"] = Modern
    };

    /// <summary>Lata życia (albo działalności, gdy innych nie znamy) i epoka, do której zalicza się twórcę.</summary>
    private static readonly Dictionary<string, (int From, int To, string Epoch)> People = new()
    {
        ["Guido z Arezzo"] = (992, 1050, Middle), ["Wincenty z Kielczy"] = (1200, 1262, Middle), ["Mikołaj z Radomia"] = (1400, 1450, Middle),
        ["Mikołaj Gomółka"] = (1535, 1609, Renaissance), ["Wacław z Szamotuł"] = (1520, 1560, Renaissance), ["Giovanni Pierluigi da Palestrina"] = (1525, 1594, Renaissance),
        ["Johann Sebastian Bach"] = (1685, 1750, Baroque), ["Antonio Vivaldi"] = (1678, 1741, Baroque), ["Georg Friedrich Händel"] = (1685, 1759, Baroque),
        ["Arcangelo Corelli"] = (1653, 1713, Baroque), ["Adam Jarzębski"] = (1590, 1649, Baroque),
        ["Joseph Haydn"] = (1732, 1809, Classic), ["Wolfgang Amadeus Mozart"] = (1756, 1791, Classic), ["Ludwig van Beethoven"] = (1770, 1827, Classic),
        ["Fryderyk Chopin"] = (1810, 1849, Romantic), ["Stanisław Moniuszko"] = (1819, 1872, Romantic), ["Henryk Wieniawski"] = (1835, 1880, Romantic),
        ["Franz Schubert"] = (1797, 1828, Romantic), ["Bedřich Smetana"] = (1824, 1884, Romantic), ["Edvard Grieg"] = (1843, 1907, Romantic),
        ["Piotr Czajkowski"] = (1840, 1893, Romantic),
        ["Karol Szymanowski"] = (1882, 1937, Modern), ["Witold Lutosławski"] = (1913, 1994, Modern), ["Krzysztof Penderecki"] = (1933, 2020, Modern),
        ["Grażyna Bacewicz"] = (1909, 1969, Modern), ["Janina Garścia"] = (1920, 2004, Modern), ["Béla Bartók"] = (1881, 1945, Modern)
    };

    private static readonly Dictionary<string, string> Works = new()
    {
        ["„Melodie na psałterz polski”"] = "Mikołaj Gomółka", ["„Już się zmierzcha”"] = "Wacław z Szamotuł",
        ["„Koncerty brandenburskie”"] = "Johann Sebastian Bach", ["„Pasja według św. Mateusza”"] = "Johann Sebastian Bach", ["„Cztery pory roku”"] = "Antonio Vivaldi",
        ["„Mesjasz”"] = "Georg Friedrich Händel", ["„Muzyka na wodzie”"] = "Georg Friedrich Händel",
        ["Symfonia „Z uderzeniem w kocioł”"] = "Joseph Haydn", ["Oratorium „Stworzenie świata”"] = "Joseph Haydn",
        ["„Czarodziejski flet”"] = "Wolfgang Amadeus Mozart", ["„Wesele Figara”"] = "Wolfgang Amadeus Mozart", ["„Eine kleine Nachtmusik”"] = "Wolfgang Amadeus Mozart",
        ["„Dla Elizy”"] = "Ludwig van Beethoven", ["Sonata „Księżycowa”"] = "Ludwig van Beethoven", ["Symfonia „Eroica”"] = "Ludwig van Beethoven",
        ["Etiuda „Rewolucyjna”"] = "Fryderyk Chopin", ["Preludium „Deszczowe”"] = "Fryderyk Chopin", ["Walc „Minutowy”"] = "Fryderyk Chopin",
        ["„Halka”"] = "Stanisław Moniuszko", ["„Straszny dwór”"] = "Stanisław Moniuszko", ["„Prząśniczka”"] = "Stanisław Moniuszko",
        ["„Król Olch”"] = "Franz Schubert", ["Kwintet „Pstrąg”"] = "Franz Schubert", ["„Wełtawa”"] = "Bedřich Smetana", ["Suita „Peer Gynt”"] = "Edvard Grieg",
        ["„Jezioro łabędzie”"] = "Piotr Czajkowski", ["„Dziadek do orzechów”"] = "Piotr Czajkowski",
        ["„Harnasie”"] = "Karol Szymanowski", ["„Król Roger”"] = "Karol Szymanowski", ["„Pieśni kurpiowskie”"] = "Karol Szymanowski",
        ["„Gry weneckie”"] = "Witold Lutosławski", ["„Łańcuch”"] = "Witold Lutosławski", ["„Tren ofiarom Hiroszimy”"] = "Krzysztof Penderecki", ["„Mikrokosmos”"] = "Béla Bartók"
    };

    private static IReadOnlyList<EarQuestion> GetQuestions(string topic, int count, int classNumber = 6, int seed = 5) =>
        Ask.Questions(new EpochsExercise(new Random(seed)), classNumber, count, topics: new[] { topic });

    private static List<string> GetNames(EarQuestion question) => question.Answers.Select(answer => answer.Code).ToList();

    private static void AssertCards(EarQuestion question)
    {
        Assert.Equal(4, question.Answers.Count);
        Assert.Equal(4, question.Answers.Select(answer => answer.Title).Distinct().Count());
        Assert.Contains(question.Correct, question.Answers);
        Assert.All(question.Answers, answer => Assert.Empty(answer.Description));
        Assert.Equal(question.Correct.Name, question.Asked);
        Assert.EndsWith($" – {question.Correct.Title}", question.Word!.Value.Solved);
        Assert.StartsWith(question.Word.Value.Asked, question.Word.Value.Solved);
    }

    [Theory]
    [InlineData(4, "")]
    [InlineData(5, "epoki, kolejność epok, kompozytorzy, utwory, zawody")]
    [InlineData(6, "epoki, kolejność epok, kompozytorzy, utwory, zawody, wydarzenia")]
    public void Topics_of_the_class(int classNumber, string topics) =>
        Assert.Equal(topics, string.Join(", ", Ask.GetTopics(new EpochsExercise(), classNumber).Select(topic => topic.Title)));

    [Fact]
    public void Every_kind_of_question_comes_equally_often()
    {
        // Rodzaj pytania poznaje się po kodzie, bo treść bywa podobna
        var questions = Ask.Questions(new EpochsExercise(new Random(5)), 6, 120);
        var topics = questions.Select(question => EpochsExercise.Items.Where(item => item.Text == question.Text && item.Right.Name == question.Correct.Code).Select(item => item.Topic.Title).Distinct().Single());
        Assert.All(topics.GroupBy(topic => topic), group => Assert.Equal(20, group.Count()));
    }

    // ---- Epoki ----

    [Fact]
    public void Trait_belongs_to_the_epoch()
    {
        var asked = new HashSet<string>();
        foreach (var question in GetQuestions("epoki", 72))
        {
            AssertCards(question);
            Assert.Subset(Epochs.ToHashSet(), GetNames(question).ToHashSet());
            var word = question.Word!.Value.Asked;
            Assert.Equal($"Jaka to epoka: {word}?", question.Text);
            Assert.True(asked.Add(word) || asked.Count == 36, word);
            if (Traits.TryGetValue(word, out var epoch))
            {
                Assert.Equal(epoch, question.Correct.Code);
                Assert.Equal($"{ToSentence(word)}: {epoch} ({Years[epoch]}).", question.Explanation);
            }
            else
            {
                Assert.Equal(Years[question.Correct.Code], word);
                Assert.Equal($"{ToSentence(question.Correct.Code)}: {word}.", question.Explanation);
            }
        }

        Assert.Equal(Traits.Keys.Concat(Years.Values).Order(), asked.Order());
    }

    // W klasie 5 uczeń zna już wszystkie nazwy, ale cechy tylko trzech pierwszych epok
    [Fact]
    public void Fifth_class_knows_the_first_three_epochs()
    {
        var words = GetQuestions("epoki", 60, classNumber: 5).Select(question => question.Word!.Value.Asked).Distinct().ToList();
        Assert.Equal(Traits.Where(trait => Array.IndexOf(Epochs, trait.Value) < 3).Select(trait => trait.Key).Concat(Years.Values).Order(), words.Order());
        Assert.Equal(Epochs.Order(), GetQuestions("epoki", 60, classNumber: 5).SelectMany(GetNames).Distinct().Order());
    }

    [Fact]
    public void Epochs_follow_one_another()
    {
        var after = new Dictionary<string, string>
        {
            ["po średniowieczu"] = Renaissance, ["po renesansie"] = Baroque, ["po baroku"] = Classic, ["po klasycyzmie"] = Romantic, ["po romantyzmie"] = Modern,
            ["przed renesansem"] = Middle, ["przed barokiem"] = Renaissance, ["przed klasycyzmem"] = Baroque, ["przed romantyzmem"] = Classic, ["przed XX wiekiem"] = Romantic
        };
        var questions = GetQuestions("kolejność epok", 20, classNumber: 5);
        Assert.Equal(after.Keys.Order(), questions.Take(10).Select(question => question.Word!.Value.Asked).Order());
        Assert.All(questions, question =>
        {
            AssertCards(question);
            var word = question.Word!.Value.Asked;
            Assert.Equal($"Która epoka była {(word.StartsWith("po ") ? "zaraz" : "tuż")} {word}?", question.Text);
            Assert.Equal(after[word], question.Correct.Code);
            Assert.Equal($"{ToSentence(word)}: {after[word]} ({Years[after[word]]}).", question.Explanation);

            // Epoka z pytania nie jest odpowiedzią
            Assert.DoesNotContain(question.Answers, answer => word.Contains(answer.Title[..4]));
        });
    }

    // Zaokrąglone lata życia mają większą część wspólną z tą epoką niż z każdą inną
    [Fact]
    public void Composers_lived_in_their_epoch()
    {
        var limits = new[] { 500, 1450, 1600, 1750, 1820, 1900, 2100 };
        Assert.Equal(People.Keys.Order(), Composer.All.Select(composer => composer.Name).Order());
        Assert.All(Composer.All, composer =>
        {
            var (from, to, epoch) = People[composer.Name];
            Assert.Equal(epoch, composer.Epoch);

            // Twórca mógł zacząć za młodu, więc liczy się czas od dwudziestego roku życia
            var years = Epochs.Select((_, index) => Math.Min(to, limits[index + 1]) - Math.Max(from + 20, limits[index])).ToList();
            var best = Epochs[years.IndexOf(years.Max())];
            Assert.True(best == epoch || composer.Border == best, $"{composer.Name}: {best}");
        });
        Assert.Equal(
            new[] { "Mikołaj z Radomia", "Ludwig van Beethoven", "Franz Schubert", "Edvard Grieg" }, Composer.All.Where(composer => composer.Border is not null).Select(composer => composer.Name));
    }

    // ---- Kompozytorzy ----

    [Fact]
    public void Only_one_composer_is_right()
    {
        var kinds = new Dictionary<string, HashSet<string>>();
        foreach (var question in GetQuestions("kompozytorzy", 4 * People.Count))
        {
            AssertCards(question);
            var (word, correct) = (question.Word!.Value.Asked, question.Correct.Code);
            var kind = question.Text[..question.Text.IndexOf(' ', 5)];
            var name = kind == "Jaka to" ? word : correct;
            var composer = Composer.All.Single(item => item.Name == name);
            kinds.TryAdd(kind, new HashSet<string>());
            Assert.True(kinds[kind].Add(name), $"{kind}: {name}");
            Assert.Equal($"{name}: {People[name].Epoch}, {composer.Meaning}.", question.Explanation);
            switch (kind)
            {
                case "Jaka to":
                    Assert.Equal($"Jaka to epoka: {name}?", question.Text);
                    Assert.Equal(People[name].Epoch, correct);

                    // Beethovena zalicza się też do romantyzmu, więc tej odpowiedzi nie ma na kartach
                    Assert.DoesNotContain(composer.Border, GetNames(question));
                    break;
                case "Kto tworzył":
                    Assert.All(question.Answers.Where(answer => answer != question.Correct), answer =>
                    {
                        Assert.NotEqual(People[name].Epoch, People[answer.Code].Epoch);
                        Assert.NotEqual(People[name].Epoch, Composer.All.Single(item => item.Name == answer.Code).Border);
                    });
                    Assert.Equal(People[name].Epoch, word);
                    Assert.All(question.Answers, answer => Assert.Equal(answer.Code, answer.Title));
                    break;
                case "Kto to" when question.Text.StartsWith("Kto to jest"):
                    break;
                default:
                    Assert.Equal($"Kto to: {composer.Meaning}?", question.Text);
                    Assert.All(question.Answers, answer => Assert.Equal(answer.Code, answer.Title));
                    break;
            }
        }
    }

    [Theory]
    [InlineData("w średniowieczu", Middle)]
    [InlineData("w renesansie", Renaissance)]
    [InlineData("w baroku", Baroque)]
    [InlineData("w klasycyzmie", Classic)]
    [InlineData("w romantyzmie", Romantic)]
    [InlineData("w XX wieku", Modern)]
    public void Composers_of_the_epoch(string text, string epoch)
    {
        var asked = GetQuestions("kompozytorzy", 4 * People.Count).Where(question => question.Text == $"Kto tworzył {text}?").Select(question => question.Correct.Code);
        Assert.Equal(People.Where(person => person.Value.Epoch == epoch).Select(person => person.Key).Order(), asked.Order());
    }

    [Fact]
    public void Description_fits_one_person()
    {
        var questions = GetQuestions("kompozytorzy", 4 * People.Count).Where(question => question.Text.StartsWith("Kto to jest")).ToList();
        Assert.Equal(People.Count, questions.Count);
        Assert.All(questions, question =>
        {
            Assert.Equal($"Kto to jest {question.Correct.Code}?", question.Text);
            Assert.All(question.Answers, answer => Assert.Equal(Composer.All.Single(composer => composer.Name == answer.Code).Meaning, answer.Title));
        });
        Assert.Equal(People.Count, Composer.All.Select(composer => composer.Meaning).Distinct().Count());

        // Opis nie podaje nazwiska ani epoki, o którą też się pyta
        Assert.All(Composer.All, composer =>
        {
            Assert.DoesNotContain(composer.Name.Split(' ')[^1], composer.Meaning);
            Assert.All(Epochs, epoch => Assert.DoesNotContain(epoch, composer.Meaning));
        });
    }

    [Fact]
    public void Fifth_class_asks_only_about_its_composers()
    {
        var names = new[] { "Mikołaj Gomółka", "Wacław z Szamotuł", "Johann Sebastian Bach", "Antonio Vivaldi", "Georg Friedrich Händel" };
        var questions = GetQuestions("kompozytorzy", 60, classNumber: 5).Concat(GetQuestions("utwory", 30, classNumber: 5)).ToList();
        Assert.All(questions, question => Assert.Contains(names, name => question.Explanation.Contains(name)));
        Assert.Equal(names.Order(), questions.Select(question => question.Correct.Code).Except(Epochs).Distinct().Order());

        // Na kartach są przede wszystkim ci, których uczeń już zna
        Assert.All(questions.Where(question => question.Text.StartsWith("Kto to")), question => Assert.Subset(names.ToHashSet(), GetNames(question).ToHashSet()));
    }

    [Fact]
    public void Work_has_the_right_composer()
    {
        var questions = GetQuestions("utwory", Works.Count);
        Assert.Equal(Works.Keys.Order(), questions.Select(question => question.Word!.Value.Asked).Order());
        Assert.All(questions, question =>
        {
            AssertCards(question);
            var work = question.Word!.Value.Asked;
            Assert.Equal($"Kto skomponował: {work}?", question.Text);
            Assert.Equal(Works[work], question.Correct.Code);
            Assert.Equal($"{work}: {Works[work]} ({People[Works[work]].Epoch}).", question.Explanation);
            Assert.DoesNotContain(question.Answers, answer => People[answer.Code].Epoch == Middle);
        });
    }

    // ---- Zawody i wydarzenia ----

    [Theory]
    [InlineData("zawody", "Co robi lutnik?", "buduje i naprawia instrumenty strunowe", "Lutnik buduje i naprawia instrumenty strunowe.")]
    [InlineData("zawody", "Kto stroi fortepiany i pianina?", "stroiciel", "Stroiciel stroi fortepiany i pianina.")]
    [InlineData("zawody", "Kto prowadzi orkiestrę albo chór?", "dyrygent", "Dyrygent prowadzi orkiestrę albo chór.")]
    [InlineData("wydarzenia", "Co to jest Warszawska Jesień?", "festiwal muzyki współczesnej", "Warszawska Jesień to festiwal muzyki współczesnej.")]
    [InlineData("wydarzenia", "Jak to się nazywa: konkurs skrzypcowy w Poznaniu?", "Konkurs im. Henryka Wieniawskiego", "Konkurs im. Henryka Wieniawskiego to konkurs skrzypcowy w Poznaniu.")]
    [InlineData("wydarzenia", "Jak to się nazywa: konkurs dyrygentów w Katowicach?", "Konkurs im. Grzegorza Fitelberga", "Konkurs im. Grzegorza Fitelberga to konkurs dyrygentów w Katowicach.")]
    [InlineData("wydarzenia", "Co to jest Konkurs Chopinowski?", "konkurs pianistyczny w Warszawie co pięć lat", "Konkurs Chopinowski to konkurs pianistyczny w Warszawie co pięć lat.")]
    public void Jobs_and_events_are_asked_both_ways(string topic, string text, string answer, string explanation)
    {
        var questions = GetQuestions(topic, topic == "zawody" ? 22 : 14);
        Assert.Equal(questions.Count, questions.Select(question => question.Text).Distinct().Count());
        Assert.All(questions, AssertCards);
        var question = questions.Single(question => question.Text == text);
        Assert.Equal((answer, explanation), (question.Correct.Title, question.Explanation));
    }

    // ---- Nagrania ----

    /// <summary>Początek podpisu, po którym poznaje się epokę nagrania.</summary>
    private static readonly Dictionary<string, string> Authors = new()
    {
        ["„Bogurodzica”"] = Middle, ["Chorał gregoriański"] = Middle, ["Mikołaj Gomółka"] = Renaissance, ["Wacław z Szamotuł"] = Renaissance,
        ["Giovanni Pierluigi da Palestrina"] = Renaissance, ["Tomás Luis de Victoria"] = Renaissance, ["Johann Sebastian Bach"] = Baroque, ["Antonio Vivaldi"] = Baroque,
        ["Georg Friedrich Händel"] = Baroque, ["Arcangelo Corelli"] = Baroque, ["Joseph Haydn"] = Classic, ["Wolfgang Amadeus Mozart"] = Classic,
        ["Ludwig van Beethoven"] = Classic, ["Fryderyk Chopin"] = Romantic, ["Bedřich Smetana"] = Romantic, ["Edvard Grieg"] = Romantic,
        ["Karol Szymanowski"] = Modern, ["Béla Bartók"] = Modern, ["George Gershwin"] = Modern
    };

    private static string GetEpoch(Recording recording) => Authors.Single(author => recording.Work.StartsWith(author.Key)).Value;

    [Fact]
    public void Recording_belongs_to_the_epoch()
    {
        const int rounds = 8;
        Assert.Equal(Epochs, Ask.GetTopics(new EpochSoundsExercise(), 6).Select(topic => topic.Title));
        Assert.Equal(Epochs[..3], Ask.GetTopics(new EpochSoundsExercise(), 5).Select(topic => topic.Title));
        Assert.Empty(Ask.GetTopics(new EpochSoundsExercise(), 4));
        Assert.True(new EpochSoundsExercise().HasFixedTempo);
        Assert.All(Ask.GetTopics(new EpochSoundsExercise(), 6), topic => Assert.Equal(ToSentence(Years[topic.Title]), topic.Description));

        var questions = Ask.Questions(new EpochSoundsExercise(new Random(3)), 6, rounds * Epochs.Length);
        Assert.All(questions, question =>
        {
            Assert.Equal("Z jakiej epoki jest ta muzyka?", question.Text);
            Assert.Equal(Epochs, question.Answers.Select(answer => answer.Title));
            Assert.Equal(6, question.Answers.Select(answer => answer.Picture).Distinct().Count());
            Assert.Equal(question.Correct.Title, GetEpoch(question.Source!));
            Assert.Equal(question.Source!.CreateScore(), question.Score);
            Assert.StartsWith($"To {question.Correct.Title}: ", question.Explanation);
        });

        // Każde nagranie zabrzmiało dwa razy, a drugi raz dopiero po wszystkich innych z tej epoki
        Assert.All(questions.GroupBy(question => question.Correct.Title), group =>
        {
            var names = group.Select(question => question.Source!.Name).ToList();
            Assert.Equal(rounds, names.Count);
            Assert.Equal(4, names.Take(4).Distinct().Count());
            Assert.Equal(4, names.Skip(4).Distinct().Count());
        });
    }

    [Fact]
    public void Music_after_the_question_fits_the_answer()
    {
        var heard = new HashSet<string>();
        var works = new HashSet<string>();
        foreach (var topic in Ask.GetTopics(new EpochsExercise(), 6).Select(topic => topic.Title))
        {
            foreach (var question in GetQuestions(topic, 110))
            {
                Assert.Equal(question.Source?.CreateScore() ?? Array.Empty<NoteSound.ScoreTone>(), question.Score);
                if (question.Source is not { } recording)
                {
                    Assert.False(topic is "epoki" or "kolejność epok");
                    continue;
                }

                heard.Add(topic);
                switch (topic)
                {
                    case "epoki" or "kolejność epok":
                        Assert.Equal(question.Correct.Code, GetEpoch(recording));
                        break;
                    case "kompozytorzy":
                        Assert.StartsWith(recording.Work.Split(',')[0], question.Explanation);
                        break;
                    default:
                        // Słychać właśnie ten utwór, a nie inny tego samego kompozytora
                        Assert.StartsWith(question.Correct.Code, recording.Work);
                        Assert.Contains(question.Word!.Value.Asked.Split('„')[1], recording.Work);
                        works.Add(question.Word.Value.Asked);
                        break;
                }
            }
        }

        Assert.Equal(new[] { "epoki", "kolejność epok", "kompozytorzy", "utwory" }, heard.Order());

        // „Wełtawa” i „Czarodziejski flet” to nagrania z „Głosów i zespołów”
        Assert.Superset(new HashSet<string> { "„Cztery pory roku”", "„Wesele Figara”", "„Pieśni kurpiowskie”", "„Wełtawa”", "„Czarodziejski flet”" }, works);
    }

    // ---- Nauka z sową ----

    [Fact]
    public void Owl_has_one_answer_to_every_question()
    {
        var exercise = new EpochsExercise(new Random(5));
        foreach (var (classNumber, topicCount) in new[] { (5, 5), (6, 6) })
        {
            var request = Ask.CreateRequest(exercise, classNumber, setting: null, topics: null, tonality: null, bass: false);
            Assert.Equal(topicCount, request.Topics.Count);
            var cards = exercise.CreateCards(request);
            Assert.Equal(cards.Count, cards.Select(card => card.Key).Distinct().Count());
            Assert.All(cards, card => Assert.StartsWith("epoka|", card.Key));
            var questions = cards.Select(card => card.CreateQuestion()).ToList();
            Assert.Equal(cards.Count, questions.Select(question => question.Text).Distinct().Count());
            Assert.DoesNotContain(questions, question => question.Text!.StartsWith("Kto tworzył"));
            Assert.Equal(classNumber == 5 ? new[] { 40 } : new[] { 40, 50 }, cards.Select(card => card.Level).Distinct().Order());
            Assert.All(cards, card => Assert.Equal(4, card.CreateChoices(4, NoteNameMode.Full, new Random(1)).Select(choice => choice.Title).Distinct().Count()));
        }
    }

    private static string ToSentence(string text) => char.ToUpperInvariant(text[0]) + text[1..];
}

[DisplayName("23d. Epoki i kompozytorzy: ekran")]
public sealed class EpochsViewTests : ScreenTests
{
    private readonly Storage _storage = new();

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
        _storage.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;

    [Fact]
    public async Task Epochs_and_the_source_are_visible_without_scrolling()
    {
        Main.SelectExerciseCommand.Execute("Dyktanda");
        Screen.SelectedLevel = Ask.Class(6);
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.EpochSounds).SelectCommand.Execute(null);
        await InEveryWindow(async () =>
        {
            for (var number = 0; number < 12; number++)
            {
                AssertVisible("Answers");
                Assert.False(Find<Control>(GetView<DictationView>(), "Source").IsVisible);
                Screen.Choices[number % 6].SelectCommand.Execute(null);
                await Settle();
                AssertVisible("Answers");
                AssertVisible("Source");
                Assert.Equal(Screen.Question!.Source!.Caption, Assert.Single(Find<DockPanel>(GetView<DictationView>(), "Source").Children.OfType<TextBlock>()).Text);
                Screen.NextCommand.Execute(null);
                await Settle();
            }
        });

        void AssertVisible(string name)
        {
            var exercise = GetView<DictationView>();
            AssertTextsFit(exercise);
            AssertFits(Find<Control>(exercise, name), Find<ScrollViewer>(exercise, "Work"), name);
        }
    }

    // W „Teorii” podpis nagrania też musi być widoczny, bo wymaga tego licencja
    [Fact]
    public async Task Source_is_visible_in_theory()
    {
        Main.SelectExerciseCommand.Execute("Teoria");
        Screen.SelectedLevel = Ask.Class(6);
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.Epochs).SelectCommand.Execute(null);
        foreach (var topic in Screen.Topics)
        {
            topic.IsSelected = topic.Topic.Title == "epoki";
        }

        await InEveryWindow(async () =>
        {
            for (var number = 0; number < 12; number++)
            {
                Assert.False(Screen.HasSource);
                Screen.Choices[number % 4].SelectCommand.Execute(null);
                await Settle();
                var exercise = GetView<DictationView>();
                AssertFits(Find<Control>(exercise, "Source"), Find<ScrollViewer>(exercise, "Work"), "Podpis");
                AssertTextsFit(exercise);
                Screen.NextCommand.Execute(null);
                await Settle();
            }
        });
    }
}
