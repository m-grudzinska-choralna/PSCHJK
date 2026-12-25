using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Epoki, kompozytorzy, ich utwory, zawody muzyczne i wydarzenia. Podstawa programowa, wiedza o muzyce, s. 219, a w podstawie z 2019 r.
/// audycje muzyczne. Podział na klasy według wymagań edukacyjnych szkoły: w klasie 5 nazwy epok i cechy pierwszych trzech.
/// </summary>
public sealed class EpochsExercise : ReadingExercise
{
    private const int AnswerCount = 4;

    private static readonly EarTopic Epochs = new("epochs", "epoki", "Co było w średniowieczu, a co w baroku?");
    private static readonly EarTopic Order = new("order", "kolejność epok", "Która epoka była zaraz po baroku?");
    private static readonly EarTopic People = new("people", "kompozytorzy", "Kim był Vivaldi i w jakiej epoce tworzył?");
    private static readonly EarTopic Works = new("works", "utwory", "Kto skomponował „Cztery pory roku”?");
    private static readonly EarTopic Jobs = new("jobs", "zawody", "Czym zajmuje się lutnik?");
    private static readonly EarTopic Events = new("events", "wydarzenia", "Polskie konkursy i festiwale");

    /// <summary>Jedno pytanie z jedną dobrą odpowiedzią.</summary>
    /// <param name="Code">Stały kod karty w „Nauce z sową”.</param>
    /// <param name="Word">To, o co się pyta; w „Nauce z sową” stoi w miejscu nut.</param>
    /// <param name="Right">Dobra odpowiedź: nazwa do wyników i napis na karcie.</param>
    /// <param name="Wrong">Wszystkie odpowiedzi, które na pewno są złe. Najpierw te, które uczeń już zna.</param>
    internal sealed record Item(
        EarTopic Topic, string Code, int FromClass, string Text, string Word, (string Name, string Title) Right, string Explanation,
        IReadOnlyList<(string Name, string Title, int FromClass)> Wrong)
    {
        /// <summary>Nagrania, z których jedno słychać po odpowiedzi.</summary>
        public IReadOnlyList<Recording> Recordings { get; init; } = Array.Empty<Recording>();

        /// <summary>Tyle samo dobrych odpowiedzi ma kilka kart, więc sowa o to nie pyta: raz dobry byłby Bach, a raz Vivaldi.</summary>
        public bool HasOtherAnswers { get; init; }
    }

    private static readonly (string Name, string Meaning)[] JobList =
    {
        ("dyrygent", "prowadzi orkiestrę albo chór"),
        ("kompozytor", "tworzy muzykę"),
        ("solista", "gra albo śpiewa najważniejszą partię"),
        ("akompaniator", "towarzyszy soliście, np. na fortepianie"),
        ("koncertmistrz", "przewodzi skrzypkom w orkiestrze"),
        ("aranżer", "przerabia utwór dla innych wykonawców"),
        ("lutnik", "buduje i naprawia instrumenty strunowe"),
        ("organmistrz", "buduje i naprawia organy"),
        ("stroiciel", "stroi fortepiany i pianina"),
        ("reżyser dźwięku", "czuwa nad brzmieniem nagrania"),
        ("krytyk muzyczny", "opisuje i ocenia koncerty")
    };

    private static readonly (string Name, string Meaning)[] EventList =
    {
        ("Konkurs Chopinowski", "konkurs pianistyczny w Warszawie co pięć lat"),
        ("Konkurs im. Henryka Wieniawskiego", "konkurs skrzypcowy w Poznaniu"),
        ("Konkurs im. Grzegorza Fitelberga", "konkurs dyrygentów w Katowicach"),
        ("Warszawska Jesień", "festiwal muzyki współczesnej"),
        ("Wratislavia Cantans", "festiwal we Wrocławiu, głównie dla śpiewu"),
        ("Festiwal Moniuszkowski", "letni festiwal opery i pieśni w Kudowie-Zdroju"),
        ("Festiwal Chopinowski", "letni festiwal pianistyczny w Dusznikach-Zdroju")
    };

    internal static IReadOnlyList<Item> Items { get; } =
        CreateEpochs().Concat(CreateOrder()).Concat(CreatePeople()).Concat(CreateWorks())
            .Concat(CreatePairs(Jobs, 5, JobList, name => $"Co robi {name}?", meaning => $"Kto {meaning}?", (name, meaning) => $"{ToSentence(name)} {meaning}."))
            .Concat(CreatePairs(Events, 6, EventList, name => $"Co to jest {name}?", meaning => $"Jak to się nazywa: {meaning}?", (name, meaning) => $"{name} to {meaning}."))
            .ToList();

    private readonly EarDeck _items;
    private readonly EarDeck _recordings;

    public EpochsExercise(Random? random = null) : base(random)
    {
        _items = new EarDeck(Random);
        _recordings = new EarDeck(Random);
    }

    public override ReviewKind Review => ReviewKind.Epochs;

    public override bool HasClef => false;

    public override int MinTopics => 1;

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) =>
        Items.Where(item => item.FromClass <= level.Number).Select(item => item.Topic).Distinct().ToList();

    public override void Reset()
    {
        base.Reset();
        _items.Reset();
    }

    private static IEnumerable<Item> GetItems(EarRequest request) =>
        Items.Where(item => item.FromClass <= request.Level.Number && request.Topics.Contains(item.Topic.Code));

    public override EarQuestion Create(EarRequest request)
    {
        // Rodzaj pytania jest losowany osobno, bo inaczej liczni kompozytorzy wypieraliby pozostałe
        var topic = DrawTopic(request.Topics);
        var items = GetItems(request).Where(item => item.Topic.Code == topic).ToList();
        var code = _items.Draw(items.Select(item => item.Code));
        return Create(request, items.First(item => item.Code == code));
    }

    private EarQuestion Create(EarRequest request, Item item)
    {
        var correct = new EarAnswer(item.Right.Name, item.Right.Title, string.Empty) { Name = item.Right.Name };
        var answers = ChooseOthers(request, item).Take(AnswerCount - 1).Append(correct).OrderBy(_ => Random.Next()).ToList();
        var recording = Draw(item);
        return new EarQuestion(item.Text, answers, correct, recording?.CreateScore() ?? Array.Empty<NoteSound.ScoreTone>(), item.Explanation)
        {
            Source = recording, Word = (item.Word, $"{item.Word} – {item.Right.Title}")
        };
    }

    private Recording? Draw(Item item)
    {
        if (item.Recordings.Count == 0)
        {
            return null;
        }

        var name = _recordings.Draw(item.Recordings.Select(recording => recording.Name));
        return item.Recordings.First(recording => recording.Name == name);
    }

    private IEnumerable<EarAnswer> ChooseOthers(EarRequest request, Item item) => item.Wrong
        .OrderBy(answer => answer.FromClass <= request.Level.Number ? 0 : 1)
        .ThenBy(_ => Random.Next())
        .Select(answer => new EarAnswer(answer.Name, answer.Title, string.Empty) { Name = answer.Name });

    // ---- Pytania ----

    private static string ToSentence(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    private static IReadOnlyList<(string Name, string Title, int FromClass)> GetOtherEpochs(params string?[] excluded) =>
        Epoch.All.Where(epoch => !excluded.Contains(epoch.Name)).Select(epoch => (epoch.Name, epoch.Name, 5)).ToList();

    private static IEnumerable<Item> CreateEpochs()
    {
        foreach (var epoch in Epoch.All)
        {
            var recordings = EpochRecordings.Get(epoch);
            yield return new Item(
                Epochs, $"{epoch.Name}|lata", 5, $"Jaka to epoka: {epoch.Years}?", epoch.Years, (epoch.Name, epoch.Name),
                $"{ToSentence(epoch.Name)}: {epoch.Years}.", GetOtherEpochs(epoch.Name)) { Recordings = recordings };
            foreach (var trait in epoch.Traits)
            {
                yield return new Item(
                    Epochs, trait, epoch.FromClass, $"Jaka to epoka: {trait}?", trait, (epoch.Name, epoch.Name),
                    $"{ToSentence(trait)}: {epoch.Name} ({epoch.Years}).", GetOtherEpochs(epoch.Name)) { Recordings = recordings };
            }
        }
    }

    private static IEnumerable<Item> CreateOrder()
    {
        foreach (var (first, second) in Epoch.All.Zip(Epoch.All.Skip(1)))
        {
            yield return Create($"{second.Name}|po", $"Która epoka była zaraz po {first.After}?", $"po {first.After}", second, first);
            yield return Create($"{first.Name}|przed", $"Która epoka była tuż przed {second.Before}?", $"przed {second.Before}", first, second);
        }

        static Item Create(string code, string text, string word, Epoch right, Epoch known) => new(
            Order, code, 5, text, word, (right.Name, right.Name), $"{ToSentence(word)}: {right.Name} ({right.Years}).", GetOtherEpochs(right.Name, known.Name))
        {
            Recordings = EpochRecordings.Get(right)
        };
    }

    private static IEnumerable<Item> CreatePeople()
    {
        foreach (var composer in Composer.All)
        {
            var epoch = Epoch.Get(composer.Epoch);
            var recordings = EpochRecordings.Get(composer);
            var others = Composer.All.Where(other => other != composer).ToList();
            var explanation = $"{composer.Name}: {epoch.Name}, {composer.Meaning}.";
            yield return new Item(
                People, $"{composer.Name}|epoka", composer.FromClass, $"Jaka to epoka: {composer.Name}?", composer.Name, (epoch.Name, epoch.Name), explanation,
                GetOtherEpochs(epoch.Name, composer.Border)) { Recordings = recordings };
            yield return new Item(
                People, $"{composer.Name}|kto", composer.FromClass, $"Kto to: {composer.Meaning}?", composer.Meaning, (composer.Name, composer.Name), explanation,
                others.Select(other => (other.Name, other.Name, other.FromClass)).ToList()) { Recordings = recordings };
            yield return new Item(
                People, $"{composer.Name}|kim", composer.FromClass, $"Kto to jest {composer.Name}?", composer.Name, (composer.Name, composer.Meaning), explanation,
                others.Select(other => (other.Name, other.Meaning, other.FromClass)).ToList()) { Recordings = recordings };
            yield return new Item(
                People, $"{composer.Name}|w", composer.FromClass, $"Kto tworzył w {epoch.In}?", epoch.Name, (composer.Name, composer.Name), explanation,
                others.Where(other => other.Epoch != epoch.Name && other.Border != epoch.Name).Select(other => (other.Name, other.Name, other.FromClass)).ToList())
            {
                Recordings = recordings, HasOtherAnswers = true
            };
        }
    }

    private static IEnumerable<Item> CreateWorks() =>
        from composer in Composer.All
        from work in composer.Works
        select new Item(
            Works, work, composer.FromClass, $"Kto skomponował: {work}?", work, (composer.Name, composer.Name), $"{work}: {composer.Name} ({composer.Epoch}).",
            Composer.All.Where(other => other != composer && other.Epoch != "średniowiecze").Select(other => (other.Name, other.Name, other.FromClass)).ToList())
        {
            // Inny utwór tego kompozytora wprowadzałby w błąd
            Recordings = EpochRecordings.Get(composer).Where(recording => recording.Work.Contains(work[work.IndexOf('„')..])).ToList()
        };

    /// <summary>Nazwy i ich wyjaśnienia, w obie strony.</summary>
    private static IEnumerable<Item> CreatePairs(
        EarTopic topic, int fromClass, (string Name, string Meaning)[] pairs, Func<string, string> askMeaning, Func<string, string> askName, Func<string, string, string> explain)
    {
        foreach (var pair in pairs)
        {
            var others = pairs.Where(other => other != pair).ToList();
            yield return new Item(
                topic, $"{pair.Name}|co", fromClass, askMeaning(pair.Name), pair.Name, (pair.Name, pair.Meaning), explain(pair.Name, pair.Meaning),
                others.Select(other => (other.Name, other.Meaning, fromClass)).ToList());
            yield return new Item(
                topic, $"{pair.Name}|nazwa", fromClass, askName(pair.Meaning), pair.Meaning, (pair.Name, pair.Name), explain(pair.Name, pair.Meaning),
                others.Select(other => (other.Name, other.Name, fromClass)).ToList());
        }
    }

    // ---- Nauka z sową ----

    public override IReadOnlyList<ReviewCard> CreateCards(EarRequest request) => GetItems(request)
        .Where(item => !item.HasOtherAnswers)
        .Select(item => CreateCard(
            request with { Bass = false }, item.Code, 10 * (item.FromClass - 1),
            new EarAnswer(item.Right.Name, item.Right.Title, string.Empty) { Name = item.Right.Name },
            ChooseOthers(request, item), Array.Empty<EarAnswer>(), () => Create(request, item)))
        .ToList();
}
