using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.Knowledge;

/// <summary>Czy w przykładzie naprawdę słychać to, co jest odpowiedzią: elementy dzieła, faktura, formy i budowa.</summary>
[DisplayName("23b. Elementy dzieła, faktura i formy")]
public sealed class WorksTests
{
    private const int Count = 70;

    private static IReadOnlyList<EarQuestion> GetQuestions(string topic, int count = Count, int seed = 7) =>
        Ask.Questions(new WorkExercise(new Random(seed)), 6, count, topics: new[] { topic });

    // Melodia jest głośniejsza od towarzyszenia
    private static List<NoteSound.ScoreTone> GetMelody(IReadOnlyList<NoteSound.ScoreTone> score) =>
        score.Where(tone => tone.Gain == score.Max(other => other.Gain)).OrderBy(tone => tone.Start).ToList();

    private static List<NoteSound.ScoreTone> GetAccompaniment(IReadOnlyList<NoteSound.ScoreTone> score) => score.Except(GetMelody(score)).ToList();

    private static List<double> GetGaps(IReadOnlyList<NoteSound.ScoreTone> tones) =>
        tones.Zip(tones.Skip(1), (first, second) => second.Start - first.Start).ToList();

    private static string Join<T>(IEnumerable<T> items) => string.Join(" ", items);

    private static string Round(IEnumerable<double> values) => Join(values.Select(value => Math.Round(value, 3)));

    [Theory]
    [InlineData(4, "co się zmienia, faktura")]
    [InlineData(5, "co się zmienia, faktura, forma, budowa")]
    [InlineData(6, "co się zmienia, faktura, forma, budowa")]
    public void Topics_of_the_class(int classNumber, string topics) =>
        Assert.Equal(topics, string.Join(", ", Ask.GetTopics(new WorkExercise(), classNumber).Select(topic => topic.Title)));

    [Theory]
    [InlineData("co się zmienia", "melodyka rytmika harmonika dynamika artykulacja tempo kolorystyka")]
    [InlineData("faktura", "jednogłosowa homofoniczna polifoniczna")]
    [InlineData("forma", "AB ABA rondo wariacje kanon")]
    [InlineData("budowa", "okresowa ewolucyjna")]
    public void Every_answer_is_right_equally_often(string topic, string answers)
    {
        var titles = answers.Split(' ');
        var questions = GetQuestions(topic, 10 * titles.Length);
        Assert.All(questions, question => Assert.Equal(titles, question.Answers.Select(answer => answer.Title)));
        Assert.All(titles, title => Assert.Equal(10, questions.Count(question => question.Correct.Title == title)));
        Assert.True(questions.Select(question => Join(Reader.GetKeys(question.Score))).Distinct().Count() > questions.Count * 0.9);
    }

    // Wysokość od d wielkiego do a trzykreślnego: niżej i wyżej fortepian brzmiałby już źle
    [Fact]
    public void Examples_are_short_and_easy_to_hear()
    {
        foreach (var question in Ask.Questions(new WorkExercise(new Random(3)), 6, 240))
        {
            Assert.All(question.Score, tone =>
            {
                Assert.InRange(tone.MidiKey, 38, 93);
                Assert.InRange(tone.Gain, 0.05, 1);
                Assert.True(tone.Start >= 0 && tone.Seconds > 0.05);
            });
            Assert.InRange(question.Score.Max(tone => tone.Start + tone.Seconds), 4, 26);
        }
    }

    // ---- Co się zmienia ----

    /// <summary>Wszystko, co można zmienić, zmierzone w samym dźwięku.</summary>
    private static Dictionary<string, string> Measure(IReadOnlyList<NoteSound.ScoreTone> score)
    {
        var (melody, accompaniment) = (GetMelody(score), GetAccompaniment(score));
        var starts = accompaniment.Select(tone => tone.Start).Distinct().Order().ToList();
        var beat = starts[1] - starts[0];
        var gaps = GetGaps(melody);
        return new Dictionary<string, string>
        {
            ["melodyka"] = Join(melody.Select(tone => tone.MidiKey)),
            ["rytmika"] = Round(melody.Select(tone => tone.Start / beat)),
            ["harmonika"] = Join(accompaniment.OrderBy(tone => tone.Start).ThenBy(tone => tone.MidiKey).Select(tone => tone.MidiKey)),
            ["dynamika"] = Round(new[] { melody[0].Gain }),
            ["artykulacja"] = Round(gaps.Zip(melody, (gap, tone) => tone.Seconds / gap)),
            ["tempo"] = Round(new[] { beat }),
            ["kolorystyka"] = Join(melody.Select(tone => tone.Timbre).Distinct())
        };
    }

    [Fact]
    public void Exactly_one_element_changes()
    {
        foreach (var question in GetQuestions("co się zmienia", 140))
        {
            var (first, second) = (Reader.GetPart(question, "Pierwszy raz"), Reader.GetPart(question, "Drugi raz"));
            var (before, after) = (Measure(first), Measure(second));
            var changed = before.Keys.Where(element => before[element] != after[element]).ToList();

            // Fortepian to brzmienie domyślne, więc jego podanie wprost też nic nie zmienia
            Assert.Equal(new[] { question.Correct.Title }, changed);
            Assert.StartsWith($"Zmienił{(question.Correct.Title == "tempo" ? "o" : "a")} się {question.Correct.Title}: za drugim razem ", question.Explanation);

            // W całości słychać najpierw jedno, a potem drugie
            var end = first.Max(tone => tone.Start + tone.Seconds);
            Assert.Equal(first.Count + second.Count, question.Score.Count);
            Assert.InRange(question.Score.Skip(first.Count).Min(tone => tone.Start) - end, 0.5, 1.5);
        }
    }

    [Fact]
    public void Change_is_big_enough_and_well_described()
    {
        var seen = new HashSet<string>();
        foreach (var question in GetQuestions("co się zmienia", 280))
        {
            var (first, second) = (Reader.GetPart(question, "Pierwszy raz"), Reader.GetPart(question, "Drugi raz"));
            var (before, after) = (GetMelody(first), GetMelody(second));
            var ending = question.Explanation.Split("za drugim razem ")[1];
            seen.Add(ending);
            switch (question.Correct.Title)
            {
                case "dynamika":
                    AssertRatio(after[0].Gain / before[0].Gain, 3, ending == "było głośniej.");
                    break;
                case "tempo":
                    AssertRatio(before[^1].Start / after[^1].Start, 1.5, ending == "było szybciej.");
                    break;
                case "artykulacja":
                    AssertRatio(after[0].Seconds / before[0].Seconds, 2, ending == "było legato.");
                    break;
                case "melodyka":
                    var same = before.Zip(after).Count(pair => pair.First.MidiKey == pair.Second.MidiKey);
                    Assert.InRange(same, 0, before.Count / 2);
                    break;
                case "rytmika":
                    var gaps = GetGaps(after);
                    Assert.Equal(3, gaps[0] / gaps[1], precision: 6);
                    break;
                case "harmonika":
                    var (low, high) = (GetAccompaniment(first), GetAccompaniment(second));
                    Assert.True(low.Zip(high).Count(pair => pair.First.MidiKey != pair.Second.MidiKey) >= low.Count / 4);
                    break;
                default:
                    Assert.Equal(NoteTimbre.Piano, before[0].Timbre);
                    var name = after[0].Timbre switch
                    {
                        NoteTimbre.Flute => "grał flet", NoteTimbre.Violin => "grały skrzypce", NoteTimbre.Clarinet => "grał klarnet",
                        NoteTimbre.Trumpet => "grała trąbka", _ => "grała gitara"
                    };
                    Assert.Equal($"melodię {name}.", ending);
                    Assert.All(GetAccompaniment(second), tone => Assert.Equal(NoteTimbre.Piano, tone.Timbre));
                    break;
            }
        }

        Assert.Equal(3 + 2 * 3 + 5, seen.Count);

        static void AssertRatio(double ratio, double least, bool isMore) => Assert.True(isMore ? ratio > least : ratio < 1 / least, $"{ratio}");
    }

    [Theory]
    [InlineData("faktura", "To faktura jednogłosowa: sama melodia.|To faktura homofoniczna: melodia z towarzyszeniem.|To faktura polifoniczna: kilka melodii naraz.")]
    [InlineData("forma", "To forma AB: dwie różne części.|To forma ABA: pierwsza część wraca.|To rondo: ABACA, refren wraca.|To wariacje: temat i jego zmiany.|To kanon: głosy wchodzą po kolei.")]
    [InlineData("budowa", "To budowa okresowa: poprzednik zawiesza się na dominancie, a następnik kończy się na tonice.|To budowa ewolucyjna: jeden motyw snuje się bez zatrzymania i bez podziału na odcinki.")]
    public void Explanation_is_a_full_sentence(string topic, string expected) =>
        Assert.Equal(expected.Split('|').Order(), GetQuestions(topic, 20).Select(question => question.Explanation).Distinct().Order());

    // ---- Faktura ----

    [Fact]
    public void Texture_is_what_the_answer_says()
    {
        var styles = new HashSet<bool>();
        foreach (var question in GetQuestions("faktura", 90))
        {
            var (melody, rest) = (GetMelody(question.Score), GetAccompaniment(question.Score));
            switch (question.Correct.Title)
            {
                case "jednogłosowa":
                    Assert.Empty(rest);
                    Assert.All(melody.Zip(melody.Skip(1)), pair => Assert.True(pair.First.Start + pair.First.Seconds <= pair.Second.Start + 1e-9));
                    break;
                case "homofoniczna":
                    // Towarzyszenie jest niżej niż melodia i dużo cichsze
                    Assert.True(rest.Count > melody.Count);
                    Assert.True(rest.Average(tone => tone.MidiKey) < melody.Average(tone => tone.MidiKey) - 5);
                    Assert.All(rest, tone => Assert.True(tone.Gain < 0.7 * melody[0].Gain));
                    styles.Add(rest.GroupBy(tone => tone.Start).Any(group => group.Count() > 1));
                    break;
                default:
                    Assert.Empty(rest);
                    AssertVoices(question.Score, 0, -12);
                    break;
            }
        }

        Assert.Equal(2, styles.Count);
    }

    /// <summary>Wszystkie głosy mają tę samą melodię, a każdy następny zaczyna o takt później.</summary>
    /// <param name="shifts">Przesunięcia głosów w półtonach.</param>
    private static void AssertVoices(IReadOnlyList<NoteSound.ScoreTone> score, params int[] shifts)
    {
        var count = score.Count / shifts.Length;
        var melody = score.OrderBy(tone => tone.Start).ToList();
        var total = score.Max(tone => tone.Start + tone.Seconds);
        var first = new List<NoteSound.ScoreTone>();

        // Cztery takty melodii, a potem po jednym takcie na każdy następny głos
        var bar = total / (3 + shifts.Length);
        var second = score.Where(tone => tone.MidiKey == melody[0].MidiKey + (shifts.Length > 1 ? shifts[1] : 0)).Min(tone => Math.Abs(tone.Start - bar));
        Assert.InRange(second, 0, 0.1);
        var exact = score.Select(tone => tone.Start).OrderBy(start => Math.Abs(start - bar)).First();
        first.AddRange(melody.Where(tone => tone.Start < exact - 1e-6));
        Assert.All(first, tone =>
        {
            for (var voice = 0; voice < shifts.Length; voice++)
            {
                Assert.Contains(score, other => other.MidiKey == tone.MidiKey + shifts[voice] && Math.Abs(other.Start - tone.Start - voice * exact) < 1e-6);
            }
        });
        Assert.Equal(score.Count, count * shifts.Length);
        for (var voice = 0; voice < shifts.Length; voice++)
        {
            // W ostatnim takcie głosu jest już słychać tylko następne głosy
            var end = (4 + voice) * exact;
            Assert.Equal(shifts.Length - voice - 1 > 0, score.Any(tone => tone.Start > end - 1e-6));
        }
    }

    // Głosy śpiewane razem muszą do siebie pasować: na początku każdej miary nie ma sekund ani trytonów z basem
    [Fact]
    public void Voices_of_the_round_agree()
    {
        foreach (var question in GetQuestions("forma", 100).Where(question => question.Correct.Title == "kanon"))
        {
            var beat = 60d / 104;
            for (var index = 0; index < 24; index++)
            {
                var time = index * beat + 0.01;
                var sounding = question.Score.Where(tone => tone.Start <= time && tone.Start + tone.Seconds > time).Select(tone => tone.MidiKey % 12).Distinct().ToList();
                Assert.InRange(sounding.Count, 1, 3);
                Assert.All(
                    from one in sounding from other in sounding where one < other select (other - one),
                    interval => Assert.True(interval is not (1 or 2 or 6 or 10 or 11), $"Zgrzyt: {interval} półtonów"));
            }
        }
    }

    // ---- Forma ----

    private static readonly Dictionary<string, string> Letters = new()
    {
        ["AB"] = "A B", ["ABA"] = "A B A", ["rondo"] = "A B A C A", ["wariacje"] = "temat, 1. wariacja, 2. wariacja, 3. wariacja", ["kanon"] = "Jeden głos, Dwa głosy"
    };

    [Fact]
    public void Form_is_built_of_the_right_parts()
    {
        foreach (var question in GetQuestions("forma", 50))
        {
            var parts = question.SolutionParts;
            Assert.Empty(question.Parts);
            Assert.Equal(Letters[question.Correct.Title], string.Join(question.Correct.Title is "wariacje" or "kanon" ? ", " : " ", parts.Select(part => part.Label)));
            if (question.Correct.Title == "kanon")
            {
                AssertVoices(question.Score, 0, -12, 12);
                AssertVoices(parts[1].Score, 0, -12);
                Assert.All(parts[0].Score.OrderBy(tone => tone.Start).Zip(parts[0].Score.OrderBy(tone => tone.Start).Skip(1)),
                    pair => Assert.True(pair.First.Start + pair.First.Seconds <= pair.Second.Start + 1e-9));
                continue;
            }

            // Całość to wszystkie części po kolei
            Assert.Equal(parts.SelectMany(part => part.Score.Select(tone => tone.MidiKey)), question.Score.Select(tone => tone.MidiKey));
            Assert.All(parts.GroupBy(part => part.Label), group => Assert.All(group, part => Assert.Equal(group.First().Score, part.Score)));

            var different = parts.DistinctBy(part => part.Label).ToList();
            foreach (var (one, other) in from one in different from other in different where different.IndexOf(one) < different.IndexOf(other) select (one, other))
            {
                Assert.NotEqual(Join(one.Score), Join(other.Score));
                if (question.Correct.Title != "wariacje")
                {
                    // Inny rytm melodii i inna tonacja, żeby części nie dało się pomylić
                    Assert.NotEqual(Round(GetMelody(one.Score).Select(tone => tone.Start)), Round(GetMelody(other.Score).Select(tone => tone.Start)));
                    Assert.NotEqual(GetLastBass(one) % 12, GetLastBass(other) % 12);
                }
            }
        }

        // Każda część kończy się na tonice, więc ostatni bas mówi, w jakiej jest tonacji
        static int GetLastBass(EarPart part)
        {
            var bars = part.Score.Max(tone => tone.Start);
            return part.Score.Where(tone => tone.Gain < part.Score.Max(other => other.Gain)).Where(tone => tone.Start >= bars * 0.7).OrderBy(tone => tone.MidiKey).First().MidiKey;
        }
    }

    [Fact]
    public void Theme_can_be_recognized_in_the_variations()
    {
        foreach (var question in GetQuestions("forma", 50).Where(question => question.Correct.Title == "wariacje"))
        {
            var melodies = question.SolutionParts.Select(part => GetMelody(part.Score)).ToList();
            var theme = melodies[0];

            // Pierwsza ma więcej nut, ale te z tematu są na swoich miejscach
            Assert.True(melodies[1].Count > theme.Count);
            Assert.All(theme, tone => Assert.Contains(melodies[1], other => other.MidiKey == tone.MidiKey && Math.Abs(other.Start - tone.Start) < 1e-6));

            // Druga jest w moll: nuty te same albo niższe o półton
            Assert.Equal(theme.Count, melodies[2].Count);
            Assert.All(theme.Zip(melodies[2]), pair => Assert.InRange(pair.First.MidiKey - pair.Second.MidiKey, 0, 1));
            Assert.True(theme.Zip(melodies[2]).Count(pair => pair.First.MidiKey != pair.Second.MidiKey) >= 3);

            // Trzecia jest o oktawę wyżej i staccato
            Assert.Equal(theme.Select(tone => tone.MidiKey + 12), melodies[3].Select(tone => tone.MidiKey));
            Assert.True(melodies[3][0].Seconds < theme[0].Seconds / 2);
        }
    }

    // ---- Budowa ----

    [Fact]
    public void Period_has_a_question_and_an_answer()
    {
        foreach (var question in GetQuestions("budowa", 40).Where(question => question.Correct.Title == "okresowa"))
        {
            var (before, after) = (Reader.GetPart(question, "Poprzednik"), Reader.GetPart(question, "Następnik"));
            Assert.Equal(before.Concat(after).Select(tone => tone.MidiKey).Order(), question.Score.Select(tone => tone.MidiKey).Order());

            // Pierwsze dwa takty z czterech są takie same
            var half = after.Max(tone => tone.Start) / 2;
            Assert.Equal(before.Where(tone => tone.Start < half), after.Where(tone => tone.Start < half));
            var tonic = GetMelody(after)[^1].MidiKey;
            var last = GetMelody(before)[^1].MidiKey;
            Assert.Equal(7, (last - tonic + 24) % 12);

            // Oba odcinki kończą się długą nutą
            Assert.All(new[] { before, after }, part => Assert.True(GetMelody(part)[^1].Seconds > 1.5 * GetMelody(part)[0].Seconds));
        }
    }

    [Fact]
    public void Evolving_melody_never_stops()
    {
        foreach (var question in GetQuestions("budowa", 40).Where(question => question.Correct.Title == "ewolucyjna"))
        {
            Assert.Empty(question.SolutionParts);
            var melody = GetMelody(question.Score);
            Assert.Equal(4 * 7 + 1, melody.Count);
            var gaps = GetGaps(melody);
            Assert.All(gaps, gap => Assert.Equal(gaps[0], gap, precision: 6));

            // Motyw ma w każdym takcie ten sam kształt, ale inną wysokość
            var bars = melody.Take(28).Chunk(4).ToList();
            Assert.All(bars, bar => Assert.Equal(GetShape(bars[0]), GetShape(bar)));
            Assert.All(bars.Zip(bars.Skip(1)), pair => Assert.NotEqual(pair.First[0].MidiKey, pair.Second[0].MidiKey));
        }

        static string GetShape(NoteSound.ScoreTone[] bar) => Join(bar.Zip(bar.Skip(1), (first, second) => Math.Sign(second.MidiKey - first.MidiKey)));
    }

    // Barwa jest jedną z odpowiedzi, więc bez nagrań instrumentów ćwiczenie musi poczekać
    [Fact]
    public void Exercise_waits_for_the_recordings()
    {
        Assert.True(new WorkExercise().NeedsRecordings);
        var student = new Student(5, DictationKind.Works);
        Assert.False(student.Screen.IsSlowerVisible);
    }

    // ---- Pojęcia ----

    // Obok siebie dobre byłyby dwie odpowiedzi
    private static readonly string[][] Similar =
    {
        new[] { "faktura polifoniczna", "imitacja", "kanon", "inwencja", "fuga" }, new[] { "faktura homofoniczna", "akompaniament" },
        new[] { "rytmika", "metrum" }, new[] { "sonata", "forma sonatowa" }
    };

    private static readonly Dictionary<string, string> Examples = new()
    {
        ["melodia wznosząca się"] = "melodyka", ["skok o oktawę w górę"] = "melodyka", ["synkopa"] = "rytmika", ["triola"] = "rytmika", ["rytm punktowany"] = "rytmika",
        ["takt na trzy czwarte"] = "metrum", ["przedtakt"] = "metrum", ["dominanta septymowa"] = "harmonika", ["kadencja wielka doskonała"] = "harmonika",
        ["crescendo"] = "dynamika", ["mezzoforte"] = "dynamika", ["pianissimo"] = "dynamika", ["allegro"] = "agogika", ["ritardando"] = "agogika", ["andante"] = "agogika",
        ["staccato"] = "artykulacja", ["legato"] = "artykulacja", ["pizzicato"] = "artykulacja",
        ["melodia przechodzi z fletu do trąbki"] = "kolorystyka", ["jasne brzmienie skrzypiec"] = "kolorystyka"
    };

    private static readonly Dictionary<string, string> Meanings = new()
    {
        ["melodyka"] = "następstwo dźwięków o różnej wysokości", ["rytmika"] = "układ dźwięków dłuższych i krótszych", ["metrum"] = "układ akcentów w takcie",
        ["harmonika"] = "akordy i ich następstwa", ["dynamika"] = "głośność i jej zmiany", ["agogika"] = "tempo i jego zmiany",
        ["artykulacja"] = "sposób wydobycia dźwięku", ["kolorystyka"] = "barwa głosów i instrumentów",
        ["faktura jednogłosowa"] = "sama melodia bez towarzyszenia", ["faktura homofoniczna"] = "główna melodia z towarzyszeniem",
        ["faktura polifoniczna"] = "kilka samodzielnych melodii naraz", ["akompaniament"] = "towarzyszenie dla głównej melodii",
        ["imitacja"] = "powtarzanie melodii jednego głosu przez drugi", ["forma AB"] = "dwie części, każda inna", ["forma ABA"] = "trzy części, ostatnia jak pierwsza",
        ["rondo"] = "refren, który wraca między kupletami", ["wariacje"] = "temat i jego kolejne przekształcenia", ["kanon"] = "melodia, w której głosy wchodzą po kolei",
        ["forma sonatowa"] = "ekspozycja, przetworzenie i repryza", ["okres"] = "budowa z poprzednika i następnika",
        ["budowa ewolucyjna"] = "melodia snuta bez podziału na odcinki", ["inwencja"] = "krótki utwór polifoniczny na klawesyn",
        ["fuga"] = "utwór, w którym temat wchodzi w każdym głosie", ["suita"] = "kilka tańców ułożonych w jeden utwór", ["sonata"] = "kilka części na jeden lub dwa instrumenty",
        ["symfonia"] = "wieloczęściowy utwór na orkiestrę", ["koncert"] = "utwór na solistę z orkiestrą", ["opera"] = "przedstawienie, w którym aktorzy śpiewają",
        ["balet"] = "przedstawienie, w którym artyści tańczą", ["pieśń"] = "utwór na głos z fortepianem",
        ["krakowiak"] = "szybki taniec na dwa, z synkopami", ["kujawiak"] = "wolny i śpiewny taniec na trzy", ["mazur"] = "szybki taniec z akcentem na słabej mierze",
        ["oberek"] = "najszybszy taniec, wirowy, na trzy", ["polonez"] = "uroczysty taniec w umiarkowanym tempie",
        ["sopran"] = "wysoki głos żeński", ["mezzosopran"] = "średni głos żeński", ["alt"] = "niski głos żeński", ["tenor"] = "wysoki głos męski",
        ["baryton"] = "średni głos męski", ["bas"] = "niski głos męski", ["kwartet smyczkowy"] = "dwoje skrzypiec, altówka i wiolonczela",
        ["kwintet dęty"] = "flet, obój, klarnet, fagot i waltornia", ["trio fortepianowe"] = "fortepian, skrzypce i wiolonczela",
        ["kwintet fortepianowy"] = "fortepian i kwartet smyczkowy", ["orkiestra symfoniczna"] = "smyczki, instrumenty dęte i perkusja", ["chór"] = "zespół śpiewaków"
    };

    [Theory]
    [InlineData(4, 24, "elementy dzieła, faktura, głosy, zespoły")]
    [InlineData(5, 38, "elementy dzieła, faktura, głosy, zespoły, formy, tańce polskie")]
    [InlineData(6, 47, "elementy dzieła, faktura, głosy, zespoły, formy, tańce polskie, gatunki")]
    public void Questions_about_the_words(int classNumber, int count, string topics)
    {
        Assert.Equal(topics, string.Join(", ", Ask.GetTopics(new WorkElementsExercise(), classNumber).Select(topic => topic.Title)));
        Assert.Equal(Meanings.OrderBy(pair => pair.Key), WorkElementsExercise.Facts.ToDictionary(fact => fact.Name, fact => fact.Meaning).OrderBy(pair => pair.Key));
        var asked = new HashSet<string>();
        var kinds = new HashSet<string>();
        foreach (var question in Ask.Questions(new WorkElementsExercise(new Random(classNumber)), classNumber, 400))
        {
            var names = question.Answers.Select(answer => answer.Code).ToList();
            Assert.Equal(4, names.Distinct().Count());
            Assert.Equal(4, question.Answers.Select(answer => answer.Title).Distinct().Count());
            Assert.All(Similar, group => Assert.True(group.Count(names.Contains) < 2, string.Join(", ", names)));
            Assert.All(names, name => Assert.True(WorkElementsExercise.Facts.Single(fact => fact.Name == name).FromClass <= classNumber, name));
            var correct = question.Correct.Code;
            asked.Add(correct);
            Assert.Equal(correct, question.Asked);
            kinds.Add(question.Text.Split(' ')[0]);
            Assert.Equal(
                question.Text.StartsWith("Do ") || question.Text.StartsWith("Jaki ") ? $"{ToSentence(question.Word!.Value.Asked)}: {correct}, czyli {Meanings[correct]}." : $"{ToSentence(correct)} to {Meanings[correct]}.",
                question.Explanation);
            switch (question.Text.Split(' ')[0])
            {
                case "Co":
                    Assert.Equal($"Co to {(correct == "wariacje" ? "są" : "jest")} {correct}?", question.Text);
                    Assert.All(question.Answers, answer => Assert.Equal(Meanings[answer.Code], answer.Title));
                    Assert.Equal((correct, $"{correct} – {Meanings[correct]}"), question.Word);
                    break;
                case "Jak":
                    Assert.Equal($"Jak to się nazywa: {Meanings[correct]}?", question.Text);
                    Assert.All(question.Answers, answer => Assert.Equal(answer.Code, answer.Title));
                    Assert.Equal((Meanings[correct], $"{correct} – {Meanings[correct]}"), question.Word);
                    break;
                case "Jaki":
                    // Pytania o melodie sprawdzają testy tańców
                    break;
                default:
                    var example = question.Text["Do którego elementu należy: ".Length..^1];
                    Assert.Equal(Examples[example], correct);
                    Assert.Equal((example, $"{correct} – {example}"), question.Word);
                    Assert.All(names, name => Assert.Contains(name, Examples.Values));
                    break;
            }
        }

        Assert.Equal(count, asked.Count);
        Assert.Equal(classNumber == 4 ? new[] { "Co", "Do", "Jak" } : new[] { "Co", "Do", "Jak", "Jaki" }, kinds.Order());

        static string ToSentence(string text) => char.ToUpperInvariant(text[0]) + text[1..];
    }

    [Theory]
    [InlineData("co to jest", "Co to ")]
    [InlineData("jak to się nazywa", "Jak to się nazywa: ")]
    [InlineData("przykłady", "Do którego elementu należy: ")]
    public void Kind_of_the_question_can_be_chosen(string setting, string start)
    {
        var questions = Ask.Questions(new WorkElementsExercise(new Random(3)), 4, 80, setting);
        Assert.All(questions, question => Assert.StartsWith(start, question.Text));
        if (setting == "przykłady")
        {
            Assert.Equal(new[] { "elementy dzieła" }, Ask.GetTopics(new WorkElementsExercise(), 4, setting).Select(topic => topic.Title));
            Assert.Equal(Examples.Keys.Order(), questions.Select(question => question.Word!.Value.Asked).Distinct().Order());
        }
    }

    [Fact]
    public void Chosen_group_gives_only_its_words()
    {
        var questions = Ask.Questions(new WorkElementsExercise(new Random(3)), 6, 60, topics: new[] { "gatunki" });
        Assert.Equal(9, questions.Select(question => question.Correct.Code).Distinct().Count());
        Assert.All(questions, question => Assert.Equal("gatunki", GetGroup(question.Correct.Code)));

        // Bez przykładów wśród gatunków zostają dwa rodzaje pytań
        Assert.Equal(new[] { "Co", "Jak" }, questions.Select(question => question.Text.Split(' ')[0]).Distinct().Order());
    }

    private static string GetGroup(string name) => WorkElementsExercise.Facts.Single(fact => fact.Name == name).Group.Title;

    // Pytania o przykłady mają osobną kolejność, bo przykładów nie mają wszystkie pojęcia
    [Fact]
    public void Every_word_comes_equally_often()
    {
        var count = WorkElementsExercise.Facts.Count;
        var questions = Ask.Questions(new WorkElementsExercise(new Random(5)), 6, 9 * count);
        var meanings = questions.Where(question => question.Text.StartsWith("Co ") || question.Text.StartsWith("Jak ")).GroupBy(question => question.Correct.Code).ToList();
        Assert.Equal(count, meanings.Count);
        Assert.All(meanings, group => Assert.Equal(6, group.Count()));
    }

    // Po odpowiedzi słychać to, o co było pytanie
    [Fact]
    public void Textures_and_forms_are_heard_after_the_answer()
    {
        var questions = Ask.Questions(new WorkElementsExercise(new Random(5)), 6, 200);
        var heard = questions.Where(question => question.Score.Count > 0 && GetGroup(question.Correct.Code) is not ("tańce polskie" or "głosy" or "zespoły")).Select(question => question.Correct.Code).Distinct().Order();
        Assert.Equal(
            new[]
            {
                "budowa ewolucyjna", "faktura homofoniczna", "faktura jednogłosowa", "faktura polifoniczna", "forma AB", "forma ABA", "imitacja", "kanon", "okres",
                "rondo", "wariacje"
            }.Order(), heard);
        Assert.All(questions.Where(question => question.Correct.Code == "kanon"), question => AssertVoices(question.Score, 0, -12, 12));
        Assert.All(questions.Where(question => question.Correct.Code is "imitacja" or "faktura polifoniczna"), question => AssertVoices(question.Score, 0, -12));
        Assert.All(questions.Where(question => question.Correct.Code == "faktura jednogłosowa"), question => Assert.Empty(GetAccompaniment(question.Score)));
        Assert.All(questions.Where(question => question.Correct.Code == "rondo"), question =>
        {
            Assert.InRange(GetSeconds(question), 18, 26);
            Assert.Equal(GetKeys(question, 0, 0.2), GetKeys(question, 0.4, 0.6));
            Assert.Equal(GetKeys(question, 0, 0.2), GetKeys(question, 0.8, 1));
        });
        Assert.All(questions.Where(question => question.Correct.Code == "forma AB"), question =>
        {
            Assert.InRange(GetSeconds(question), 8, 9);
            Assert.NotEqual(GetKeys(question, 0, 0.5), GetKeys(question, 0.5, 1));
        });
        Assert.All(questions.Where(question => question.Correct.Code == "forma ABA"), question =>
        {
            Assert.InRange(GetSeconds(question), 12, 13.5);
            Assert.Equal(GetKeys(question, 0, 1 / 3d), GetKeys(question, 2 / 3d, 1));
        });

        // Trzecia wariacja to temat o oktawę wyżej
        Assert.All(questions.Where(question => question.Correct.Code == "wariacje"), question =>
        {
            var melody = GetMelody(question.Score).Select(tone => tone.MidiKey).ToList();
            Assert.Equal(melody.Take(8).Select(key => key + 12), melody.TakeLast(10).Take(8));
        });
        Assert.All(questions.Where(question => question.Correct.Code == "budowa ewolucyjna"), question => Assert.Equal(29, GetMelody(question.Score).Count));
        Assert.All(questions.Where(question => question.Correct.Code == "okres"), question =>
            Assert.NotEqual(29, GetMelody(question.Score).Count));

        static double GetSeconds(EarQuestion question) => question.Score.Max(tone => tone.Start + tone.Seconds);
        static string GetKeys(EarQuestion question, double from, double to) => Join(
            question.Score.Where(tone => tone.Start >= from * GetSeconds(question) && tone.Start < to * GetSeconds(question)).Select(tone => tone.MidiKey));
    }

    // Pod tymi kodami zapisują się postępy, więc nie mogą się zmieniać
    [Fact]
    public void Owl_has_two_cards_for_every_word()
    {
        var random = new Random(4);
        var exercise = new WorkElementsExercise(random);
        var cards = exercise.CreateCards(Ask.CreateRequest(exercise, 6, setting: null, topics: null, tonality: null, bass: false));
        Assert.Equal(Meanings.Keys.SelectMany(name => new[] { $"dzielo|{name}|meaning", $"dzielo|{name}|name" }).Order(), cards.Select(card => card.Key).Order());
        Assert.All(cards, card =>
        {
            var choices = card.CreateChoices(4, NoteNameMode.Full, random);
            Assert.Equal(4, choices.Select(choice => choice.Title).Distinct().Count());
            Assert.Contains(card.Answer(NoteNameMode.Full), choices);
            Assert.All(Similar, group => Assert.True(group.Count(name => choices.Any(choice => choice.Name == name)) < 2));
        });
        Assert.True(cards.Where(card => card.Key.Contains("opera")).Min(card => card.Level) > cards.Where(card => card.Key.Contains("melodyka")).Max(card => card.Level));
    }
}
