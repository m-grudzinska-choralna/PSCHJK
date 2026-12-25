using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Pytania o pojęcia: co oznaczają, jak się nazywają i co jest ich przykładem.</summary>
public abstract class FactsExercise : ReadingExercise
{
    private const string Mixed = "mixed";
    private const string AskMeaning = "meaning";
    private const string AskName = "name";
    private const string AskExample = "example";

    private const int AnswerCount = 4;

    private readonly IReadOnlyList<MusicFact> _facts;
    private readonly EarDeck _names;

    // Przykłady ma tylko część pojęć, więc w jednej talii zaburzałyby kolejność pozostałych
    private readonly EarDeck _namesWithExamples;
    private readonly EarDeck _questions;
    private readonly Dictionary<string, EarDeck> _examples = new();

    protected FactsExercise(IReadOnlyList<MusicFact> facts, Random? random) : base(random)
    {
        _facts = facts;
        _names = new EarDeck(Random);
        _namesWithExamples = new EarDeck(Random);
        _questions = new EarDeck(Random);
    }

    /// <summary>Pytanie o znaczenie, np. „Co to jest rondo?”.</summary>
    protected abstract string GetMeaningQuestion(MusicFact fact);

    /// <summary>Pytanie o nazwę, np. „Jak to się nazywa: cykl tańców?”.</summary>
    protected virtual string GetNameQuestion(MusicFact fact) => $"Jak to się nazywa: {fact.Meaning}?";

    protected abstract string GetExampleQuestion(MusicFact fact, string example);

    /// <summary>Zdanie z odpowiedzią.</summary>
    protected virtual string Explain(MusicFact fact) => $"{ToSentence(fact.Name)} to {fact.Meaning}.";

    /// <summary>Przykład, który słychać po odpowiedzi.</summary>
    protected virtual IReadOnlyList<NoteSound.ScoreTone> GetScore(MusicFact fact) => Array.Empty<NoteSound.ScoreTone>();

    /// <summary>Nagranie, które słychać po odpowiedzi zamiast przykładu ułożonego przez program.</summary>
    protected virtual Recording? DrawRecording(MusicFact fact) => null;

    public override bool HasClef => false;

    public override int MinTopics => 1;

    public override EarSetting GetSetting(StudyLevel level)
    {
        var items = new List<EarSettingItem> { new(Mixed, "różne"), new(AskMeaning, "co to jest"), new(AskName, "jak to się nazywa") };
        if (_facts.Any(fact => fact.Examples.Count > 0))
        {
            items.Add(new(AskExample, "przykłady"));
        }

        return new EarSetting("Pytania", items, items[0]);
    }

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => _facts
        .Where(fact => fact.FromClass <= level.Number && (setting != AskExample || fact.Examples.Count > 0))
        .Select(fact => fact.Group)
        .Distinct()
        .Select(group => new EarTopic(group.Code, group.Title, group.Description))
        .ToList();

    public override void Reset()
    {
        base.Reset();
        _names.Reset();
        _namesWithExamples.Reset();
        _questions.Reset();
        _examples.Clear();
    }

    private IEnumerable<MusicFact> GetFacts(EarRequest request) =>
        _facts.Where(fact => fact.FromClass <= request.Level.Number && request.Topics.Contains(fact.Group.Code));

    public override EarQuestion Create(EarRequest request)
    {
        var question = request.Setting is null or Mixed ? _questions.Draw(new[] { AskMeaning, AskName, AskExample }) : request.Setting;
        var facts = GetFacts(request).ToList();
        if (question == AskExample)
        {
            var withExamples = facts.Where(fact => fact.Examples.Count > 0).ToList();
            (facts, question) = withExamples.Count > 0 ? (withExamples, question) : (facts, AskName);
        }

        var name = (question == AskExample ? _namesWithExamples : _names).Draw(facts.Select(fact => fact.Name));
        return Create(request, facts.First(fact => fact.Name == name), question);
    }

    private EarQuestion Create(EarRequest request, MusicFact fact, string question)
    {
        var example = question == AskExample ? DrawExample(fact) : null;
        var shown = ChooseOthers(request, fact).Take(AnswerCount - 1).Append(fact).OrderBy(_ => Random.Next()).ToList();
        var answers = shown.Select(item => ToAnswer(item, question)).ToList();
        var explanation = example is null ? Explain(fact) : $"{ToSentence(example)}: {fact.Name}, czyli {fact.Meaning}.";
        var recording = DrawRecording(fact);
        return new EarQuestion(
            question switch
            {
                AskMeaning => GetMeaningQuestion(fact),
                AskExample => GetExampleQuestion(fact, example!),
                _ => GetNameQuestion(fact)
            },
            answers, answers.First(answer => answer.Code == fact.Name), recording?.CreateScore() ?? GetScore(fact), explanation)
        {
            Source = recording,
            Asked = fact.Name, Word = (question == AskName ? fact.Meaning : example ?? fact.Name, $"{fact.Name} – {example ?? fact.Meaning}")
        };
    }

    private string DrawExample(MusicFact fact)
    {
        if (!_examples.TryGetValue(fact.Name, out var deck))
        {
            _examples[fact.Name] = deck = new EarDeck(Random);
        }

        return deck.Draw(fact.Examples);
    }

    private static EarAnswer ToAnswer(MusicFact fact, string question) =>
        new(fact.Name, question == AskMeaning ? fact.Meaning : fact.Name, string.Empty) { Name = fact.Name };

    /// <summary>Pojęcia do pomylenia, z różnych rodzin, od najbardziej podobnych.</summary>
    private IEnumerable<MusicFact> ChooseOthers(EarRequest request, MusicFact fact) => _facts
        .Where(item => item.Family != fact.Family)
        .OrderBy(item => item.FromClass <= request.Level.Number ? 0 : 1)
        .ThenBy(item => item.Group == fact.Group ? 0 : 1)
        .ThenBy(_ => Random.Next())
        .DistinctBy(item => item.Family);

    protected static string ToSentence(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    // ---- Nauka z sową ----

    public override IReadOnlyList<ReviewCard> CreateCards(EarRequest request) => GetFacts(request)
        .SelectMany(fact => new[] { AskMeaning, AskName }.Select((question, order) => (fact, question, order)))
        .Select(item => CreateCard(
            request with { Bass = false }, $"{item.fact.Name}|{item.question}", 10 * (item.fact.FromClass - 1) + item.order, ToAnswer(item.fact, item.question),
            ChooseOthers(request, item.fact).Select(other => ToAnswer(other, item.question)), Array.Empty<EarAnswer>(),
            () => Create(request, item.fact, item.question)))
        .ToList();
}
