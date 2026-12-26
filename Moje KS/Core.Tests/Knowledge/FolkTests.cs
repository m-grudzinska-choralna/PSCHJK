using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.ViewModels;
using KsztalcenieSluchu.Tests.Views;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Knowledge;

[DisplayName("23e. Instrumenty ludowe")]
public sealed class FolkTests
{
    private const string Listen = "ze słuchu";
    private const string Look = "z rysunku";
    private const string Describe = "z opisu";

    // Podstawa programowa z 2026 r., s. 218–219, a do tego trombita
    private static readonly string[] Required = { "burczybas", "cymbały", "diabelskie skrzypce", "dudy", "ligawka", "lira korbowa" };
    private static readonly string[] Recorded = { "dudy", "lira korbowa", "cymbały", "burczybas", "trombita" };

    private static readonly Dictionary<string, (string Picture, string Place)> Instruments = new()
    {
        ["dudy"] = ("dudy", "Wielkopolsce"), ["lira korbowa"] = ("lira", "wędrowni"), ["cymbały"] = ("cymbaly", "Rzeszowa"), ["burczybas"] = ("burczybas", "Kaszub"),
        ["ligawka"] = ("ligawka", "Mazowszu i Podlasiu"), ["diabelskie skrzypce"] = ("diabelskie", "Kaszub"), ["trombita"] = ("trombita", "Beskidach")
    };

    /// <summary>Słowa, które w opisie wskazują tylko jeden instrument.</summary>
    private static readonly Dictionary<string, string[]> Marks = new()
    {
        ["dudy"] = new[] { "worek" }, ["lira korbowa"] = new[] { "korb" }, ["cymbały"] = new[] { "pałeczki" }, ["burczybas"] = new[] { "włosi" },
        ["ligawka"] = new[] { "adwen", "Mazowsza" }, ["diabelskie skrzypce"] = new[] { "kiju", "kij ze" }, ["trombita"] = new[] { "trąba" }
    };

    private static string GetPrefix(string recording) => recording[..recording.LastIndexOf('-')];

    // ---- Pytania ----

    [Fact]
    public void Folk_instruments_start_in_the_fifth_class()
    {
        foreach (var setting in new[] { Listen, Look, Describe })
        {
            Assert.Empty(Ask.GetTopics(new FolkExercise(), 4, setting));
            var topics = Ask.GetTopics(new FolkExercise(), 5, setting);
            Assert.Equal((setting == Listen ? Recorded : Required.Append("trombita")).Order(), topics.Select(topic => topic.Code).Order());
            Assert.All(topics, topic =>
            {
                Assert.InRange(topic.Title.Length, 3, 12);
                Assert.StartsWith(topic.Title, topic.Code);
                Assert.Equal(topic.Title != topic.Code, topic.Description.StartsWith(topic.Code + ": "));
            });
            Assert.Equal(topics, Ask.GetTopics(new FolkExercise(), 6, setting));
        }
    }

    [Fact]
    public void Heard_instrument_is_the_right_answer()
    {
        var questions = Ask.Questions(new FolkExercise(new Random(3)), 5, 60);
        Assert.All(questions, question =>
        {
            Assert.Equal("Co to za instrument?", question.Text);
            Assert.False(question.IsRead);
            Assert.Equal(Recorded, question.Answers.Select(answer => answer.Title));
            Assert.All(question.Answers, answer => Assert.Equal((Instruments[answer.Title].Picture, string.Empty, null), (answer.Picture, answer.Description, answer.SolvedTitle)));
            Assert.Equal(Instruments[question.Correct.Title].Picture, GetPrefix(question.Source!.Name));
            Assert.Equal(question.Source.CreateScore(), question.Score);
            AssertExplained(question, question.Correct.Title);
        });
        foreach (var group in questions.GroupBy(question => question.Correct.Title))
        {
            var names = group.Select(question => question.Source!.Name).ToList();
            Assert.Equal(12, names.Count);
            var available = FolkRecordings.All.Count(recording => GetPrefix(recording.Name) == Instruments[group.Key].Picture);
            Assert.Equal(Enumerable.Repeat(12 / available, available), names.GroupBy(name => name).Select(item => item.Count()));
            Assert.True(available == 1 || names.Zip(names.Skip(1)).All(pair => pair.First != pair.Second));
        }
    }

    [Fact]
    public void Only_chosen_instruments_are_heard()
    {
        var questions = Ask.Questions(new FolkExercise(new Random(3)), 5, 8, Listen, new[] { "dudy", "lira korbowa" });
        Assert.All(questions, question => Assert.Equal(new[] { "dudy", "lira korbowa" }, question.Answers.Select(answer => answer.Title)));
        Assert.Equal(2, questions.Select(question => question.Correct.Title).Distinct().Count());
    }

    [Theory]
    [InlineData(Look)]
    [InlineData(Describe)]
    public void Four_cards_do_not_give_the_answer_away(string setting)
    {
        var questions = Ask.Questions(new FolkExercise(new Random(5)), 6, 140, setting);
        Assert.All(questions, question =>
        {
            Assert.True(question.IsRead);
            Assert.Equal(4, question.Answers.Select(answer => answer.Code).Distinct().Count());
            Assert.All(question.Answers, answer => Assert.Equal(answer.Code, answer.Name));
            AssertExplained(question, question.Correct.Code);

            // Po odpowiedzi brzmi ten sam instrument, a gdy nie ma nagrania, nie brzmi nic
            Assert.Equal(Recorded.Contains(question.Correct.Code) ? Instruments[question.Correct.Code].Picture : null, question.Source is { } source ? GetPrefix(source.Name) : null);
            Assert.Equal(question.Source?.CreateScore() ?? Array.Empty<NoteSound.ScoreTone>(), question.Score);
        });
        Assert.All(Instruments.Keys, name => Assert.Equal(20, questions.Count(question => question.Correct.Code == name)));

        // Dobra karta stoi w każdym miejscu, a błędne odpowiedzi się zmieniają
        Assert.All(Enumerable.Range(0, 4), place => Assert.InRange(questions.Count(question => question.Answers[place] == question.Correct), 20, 50));
        Assert.All(Instruments.Keys, name => Assert.InRange(questions.Count(question => question.Correct.Code != name && question.Answers.Any(answer => answer.Code == name)), 40, 80));

        // Do wybranych instrumentów też są cztery karty
        Assert.All(Ask.Questions(new FolkExercise(new Random(5)), 6, 10, setting, new[] { "dudy", "ligawka" }), question =>
        {
            Assert.Contains(question.Correct.Code, new[] { "dudy", "ligawka" });
            Assert.Equal(4, question.Answers.Count);
        });
    }

    [Fact]
    public void Pictures_have_letters_until_the_answer()
    {
        var questions = Ask.Questions(new FolkExercise(new Random(6)), 5, 70, Look);
        Assert.All(questions, question =>
        {
            Assert.Equal(new[] { "A", "B", "C", "D" }, question.Answers.Select(answer => answer.Title));
            Assert.All(question.Answers, answer =>
            {
                Assert.Equal(Instruments[answer.Code].Picture, answer.Picture);
                Assert.Equal((answer.Code, string.Empty), (answer.SolvedTitle, answer.Description));
            });
        });
        Assert.Equal(
            new[]
            {
                "Na którym rysunku jest burczybas?", "Na którym rysunku są cymbały?", "Na którym rysunku są diabelskie skrzypce?", "Na którym rysunku są dudy?",
                "Na którym rysunku jest ligawka?", "Na którym rysunku jest lira korbowa?", "Na którym rysunku jest trombita?"
            }.Order(),
            questions.Select(question => question.Text).Distinct().Order());
    }

    [Fact]
    public void Description_fits_only_one_instrument()
    {
        var questions = Ask.Questions(new FolkExercise(new Random(7)), 5, 70, Describe);
        Assert.All(questions, question =>
        {
            Assert.StartsWith("Który to instrument: ", question.Text);
            Assert.All(question.Answers, answer => Assert.Equal((answer.Code, null, null), (answer.Title, answer.Picture, answer.SolvedTitle)));
            Assert.Equal(question.Correct.Code, Assert.Single(Marks, mark => mark.Value.Any(question.Text.Contains)).Key);

            // Opis nie zdradza nazwy
            Assert.All(question.Correct.Code.Split(' '), word => Assert.DoesNotContain(word[..Math.Min(5, word.Length)], question.Text["Który to instrument: ".Length..]));
        });
        foreach (var group in questions.GroupBy(question => question.Correct.Code))
        {
            var texts = group.Select(question => question.Text).ToList();
            Assert.Equal(new[] { 5, 5 }, texts.GroupBy(text => text).Select(item => item.Count()));
            Assert.DoesNotContain(texts.Zip(texts.Skip(1)), pair => pair.First == pair.Second);
        }
    }

    private static void AssertExplained(EarQuestion question, string name)
    {
        Assert.StartsWith($"To {name}: ", question.Explanation);
        Assert.Contains(Instruments[name].Place, question.Explanation);
        Assert.InRange(question.Explanation.Length, 40, 120);
    }

    // ---- Nagrania ----

    [Fact]
    public void Similar_drum_is_named_honestly()
    {
        Assert.Equal(Recorded.Select(name => Instruments[name].Picture), FolkRecordings.All.Select(recording => GetPrefix(recording.Name)).Distinct());
        Assert.Equal(FolkRecordings.All.Count, FolkRecordings.All.DistinctBy(recording => recording.Name).Count());
        Assert.All(FolkRecordings.All, recording => Assert.Equal(GetPrefix(recording.Name) == "burczybas", recording.Work.EndsWith("podobnym do burczybasa")));
    }

    // Autora i licencję każdego pliku sprawdzają testy nagrań w „Głosach i zespołach”
    [Fact]
    public async Task Credits_mention_the_exercise()
    {
        var sources = Encoding.UTF8.GetString(await Recordings.Download("nagrania/zrodla.txt"));
        Assert.Contains("„Instrumenty ludowe”", sources.Split('\n')[0]);
    }

    // ---- Uczeń ----

    [Theory]
    [InlineData(Look)]
    [InlineData(Describe)]
    public void Instrument_is_heard_only_after_the_answer(string setting)
    {
        var student = new Student(5, DictationKind.FolkInstruments);
        student.Choose(setting);
        student.Screen.IsSoundEnabled = true;
        var heard = new HashSet<bool>();
        for (var number = 0; number < 10; number++)
        {
            var question = student.Screen.Question!;
            Assert.True(student.Screen.IsPlayVisible);
            Assert.False(student.Screen.TogglePlaybackCommand.CanExecute(null));
            Assert.Null(student.Screen.Source);
            Assert.Equal(question.Answers.Select(answer => answer.Title), student.Screen.Choices.Select(card => card.Title));
            student.Answer(isRight: number % 2 == 0);

            // Od razu gra nagranie, jeśli jest, a przed nim melodyjka oceny
            Assert.Equal(question.Score.Select(tone => tone.Clip), student.Screen.LastScore!.Where(tone => tone.Clip is not null).Select(tone => tone.Clip));
            student.Screen.StopPlayback();
            Assert.Equal(question.Score.Count > 0, student.Screen.TogglePlaybackCommand.CanExecute(null));
            Assert.Same(question.Source, student.Screen.Source);
            Assert.Contains(question.Explanation, student.Screen.Message);
            Assert.DoesNotContain("Posłuchaj jeszcze raz", student.Screen.Message);

            // Teraz podpisane są wszystkie rysunki, także te niewybrane
            Assert.Equal(question.Answers.Select(answer => answer.Code), student.Screen.Choices.Select(card => card.Title));
            Assert.Equal(question.Answers.Select(answer => answer.Code), student.Screen.Choices.Select(card => Assert.Single(card.TitleLines)));
            heard.Add(question.Score.Count > 0);
            student.Screen.NextCommand.Execute(null);
        }

        Assert.Equal(2, heard.Count);
        student.Screen.StopPlayback();
    }

    [Fact]
    public void Heard_instrument_can_be_played_again()
    {
        var student = new Student(5, DictationKind.FolkInstruments);
        Assert.True(student.Screen.TogglePlaybackCommand.CanExecute(null));
        Assert.False(student.Screen.IsSlowerVisible);
        student.Answer(isRight: false);
        Assert.EndsWith("Posłuchaj jeszcze raz.", student.Screen.Message);
        Assert.True(student.Screen.TogglePlaybackCommand.CanExecute(null));

        // Zmiana sposobu pytania zmienia też listę instrumentów
        Assert.Equal(5, student.Screen.Topics.Count);
        student.Choose(Look);
        Assert.Equal(7, student.Screen.Topics.Count);
        Assert.All(student.Screen.Topics, topic => Assert.True(topic.IsSelected));
        Assert.StartsWith("Na którym rysunku", student.Screen.Message);
        student.Screen.StopPlayback();
    }

    [Fact]
    public void Title_change_is_announced()
    {
        var student = new Student(5, DictationKind.FolkInstruments);
        student.Choose(Look);
        var changed = new List<string?>();
        student.Screen.Choices[0].PropertyChanged += (_, change) => changed.Add(change.PropertyName);
        student.Answer(isRight: true);
        Assert.Contains(nameof(DictationCard.Title), changed);
        Assert.Contains(nameof(DictationCard.TitleLines), changed);
        student.Screen.StopPlayback();
    }

    // W zestawie od nauczyciela przycisk „Posłuchaj” zdradzałby, o jaki rysunek chodzi
    [Theory]
    [InlineData(null, 2)]
    [InlineData("sound", 2)]
    [InlineData("picture", 0)]
    [InlineData("clue", 0)]
    public void Worksheet_does_not_play_the_solution(string? setting, int plays)
    {
        var sheet = new Worksheet
        {
            Class = 5, Number = 7, IsLimited = true,
            Tasks = { new WorksheetTask { Kind = nameof(DictationKind.FolkInstruments), Count = 3, Setting = setting } }
        };
        Assert.True(sheet.IsValid);
        var task = Assert.Single(sheet.CreatePlan().Tasks);
        Assert.Equal((plays, plays > 0), (task.Plays, task.IsListening));
        sheet.IsLimited = false;
        Assert.Equal(plays > 0, Assert.Single(sheet.CreatePlan().Tasks).IsListening);
    }
}

[DisplayName("23e. Instrumenty ludowe: ekran")]
public sealed class FolkViewTests : ScreenTests
{
    private readonly Storage _storage = new();

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
        _storage.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;

    [Theory]
    [InlineData("ze słuchu", 5)]
    [InlineData("z rysunku", 4)]
    [InlineData("z opisu", 4)]
    public async Task Cards_and_the_source_are_visible_and_stay_in_place(string setting, int count)
    {
        Main.SelectExerciseCommand.Execute("Dyktanda");
        Screen.SelectedLevel = Ask.Class(5);
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.FolkInstruments).SelectCommand.Execute(null);
        Screen.SelectedSetting = Screen.Setting!.Items.Single(item => item.Name == setting);
        await InEveryWindow(async () =>
        {
            // Do końca serii, bo wtedy tekst w dymku jest najdłuższy
            for (var number = 1; number <= 10; number++)
            {
                var exercise = GetView<DictationView>();
                Assert.Equal(count, Screen.Choices.Count);
                AssertVisible("Answers");
                var before = GetCards(exercise);
                Screen.Choices[number % count].SelectCommand.Execute(null);
                await Settle();
                Assert.Equal(Screen.Question!.Source is not null, Find<Control>(exercise, "Source").IsVisible);
                AssertVisible("Answers");
                if (Screen.HasSource)
                {
                    AssertVisible("Source");
                }

                // Nazwa pod rysunkiem niczego nie przesuwa
                Assert.Equal(before, GetCards(exercise));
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

    private static List<(double Left, double Width, double Height)> GetCards(DictationView exercise) => Find<ItemsControl>(exercise, "Answers")
        .GetVisualDescendants().OfType<Button>()
        .Select(card => (Math.Round(card.TranslatePoint(default, exercise)!.Value.X), Math.Round(card.Bounds.Width), Math.Round(card.Bounds.Height)))
        .ToList();
}
