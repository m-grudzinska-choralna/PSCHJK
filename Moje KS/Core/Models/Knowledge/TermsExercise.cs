using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Włoskie określenia dynamiki, artykulacji, tempa i wyrazu. Podstawa programowa, wiedza o muzyce, s. 218.</summary>
public sealed class TermsExercise : ReadingExercise
{
    private const string Mixed = "mixed";
    private const string AskMeaning = "meaning";
    private const string AskTerm = "term";
    private const string AskAbbreviation = "abbreviation";
    private const string AskMost = "most";
    private const string AskLeast = "least";

    private const int AnswerCount = 4;

    private static readonly EarSettingItem[] Questions =
    {
        new(Mixed, "różne"),
        new(AskMeaning, "co znaczy słowo"),
        new(AskTerm, "jak to po włosku")
    };

    private readonly EarDeck _terms;
    private readonly EarDeck _questions;

    public TermsExercise(Random? random = null) : base(random)
    {
        _terms = new EarDeck(Random);
        _questions = new EarDeck(Random);
    }

    public override ReviewKind Review => ReviewKind.Terms;

    public override bool HasClef => false;

    public override int MinTopics => 1;

    public override EarSetting GetSetting(StudyLevel level) => new("Pytania", Questions, Questions[0]);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => TermGroup.All
        .Where(group => MusicTerm.ForClass(level.Number).Any(term => term.Group == group))
        .Select(group => new EarTopic(group.Code, group.Title, group.Description))
        .ToList();

    public override void Reset()
    {
        base.Reset();
        _terms.Reset();
        _questions.Reset();
    }

    private static List<MusicTerm> GetTerms(EarRequest request) =>
        MusicTerm.ForClass(request.Level.Number).Where(term => request.Topics.Contains(term.Group.Code)).ToList();

    public override EarQuestion Create(EarRequest request)
    {
        // Rodzaj słowa jest losowany osobno, bo inaczej liczne określenia wyrazu wypierałyby pozostałe
        var group = DrawTopic(request.Topics);
        var term = MusicTerm.Get(_terms.Draw(GetTerms(request).Where(item => item.Group.Code == group).Select(item => item.Name)));
        if (request.Setting is not (null or Mixed))
        {
            return Create(request, term, request.Setting);
        }

        var question = _questions.Draw(new[] { AskMeaning, AskTerm, AskAbbreviation, AskMost, AskLeast });
        return question switch
        {
            // Skrótów dynamiki uczy ćwiczenie ze znakami
            AskAbbreviation when term.Abbreviation is null || term.Order is not null => Create(request, term, AskMeaning),
            AskMost or AskLeast when term.Order is null => Create(request, term, AskTerm),
            AskMost or AskLeast => CreateOrder(request, term.Group, question == AskMost),
            _ => Create(request, term, question)
        };
    }

    private EarQuestion Create(EarRequest request, MusicTerm term, string question)
    {
        var shown = ChooseOthers(request, term).Take(AnswerCount - 1).Append(term).OrderBy(_ => Random.Next()).ToList();
        var answers = shown.Select(item => ToAnswer(item, question)).ToList();
        return new EarQuestion(
            GetText(term, question), answers, answers.First(answer => answer.Code == term.Name), CreateScore(term),
            $"{ToSentence(term.Name)} znaczy: {term.Meaning}.")
        {
            Asked = term.Name, Word = (question == AskTerm ? term.Meaning : term.Name, $"{term.Name} – {term.Meaning}")
        };
    }

    private static string GetText(MusicTerm term, string question) => question switch
    {
        AskTerm => $"Jak jest po włosku: {term.Meaning}?",
        AskAbbreviation => $"Co oznacza skrót „{term.Abbreviation}”?",
        _ => $"Co znaczy „{term.Name}”?"
    };

    private static EarAnswer ToAnswer(MusicTerm term, string question) =>
        new(term.Name, question == AskTerm ? term.Name : term.Meaning, string.Empty) { Name = term.Name };

    /// <summary>Słowa do pomylenia, z różnych rodzin, od najbardziej podobnych.</summary>
    private IEnumerable<MusicTerm> ChooseOthers(EarRequest request, MusicTerm term) => MusicTerm.All
        .Where(item => item.Family != term.Family && item.Meaning != term.Meaning)
        .OrderBy(item => item.FromClass <= request.Level.Number ? 0 : 1)
        .ThenBy(item => item.Group == term.Group ? 0 : 1)
        .ThenBy(_ => Random.Next())
        .DistinctBy(item => item.Family);

    private EarQuestion CreateOrder(EarRequest request, TermGroup group, bool isMost)
    {
        var shown = MusicTerm.ForClass(request.Level.Number).Where(item => item.Group == group && item.Order is not null)
            .OrderBy(_ => Random.Next()).DistinctBy(item => item.Family).Take(AnswerCount).ToList();
        var correct = isMost ? shown.MaxBy(item => item.Order)! : shown.MinBy(item => item.Order)!;
        var isTempo = group == TermGroup.Tempo;
        var quality = (isTempo, isMost) switch
        {
            (true, true) => "najszybsze",
            (true, false) => "najwolniejsze",
            (false, true) => "najgłośniejsze",
            _ => "najcichsze"
        };
        var answers = shown.Select(item => ToAnswer(item, AskTerm)).ToList();
        return new EarQuestion(
            isTempo ? $"Które tempo jest {quality}?" : $"Które określenie jest {quality}?", answers, answers.First(answer => answer.Code == correct.Name),
            CreateScore(correct), $"{ToSentence(correct.Name)} znaczy: {correct.Meaning}.") { Asked = correct.Name };
    }

    private static string ToSentence(string name) => char.ToUpperInvariant(name[0]) + name[1..];

    // ---- Dźwięk ----

    private static readonly (int Key, double Beats)[] Tune =
    {
        (67, 1), (72, 1), (71, 1), (72, 1), (74, 1), (71, 1), (72, 2)
    };

    private static readonly Performance Plain = new();

    /// <summary>Melodia zagrana tak, jak każe określenie. Pusta lista, gdy zwykła melodia by go nie pokazała.</summary>
    internal static IReadOnlyList<NoteSound.ScoreTone> CreateScore(MusicTerm term) => term switch
    {
        { Group.Code: "tempo", Order: { } tempo } => (Plain with { Tempo = tempo }).Play(Tune),
        { Group.Code: "dynamics", Order: not null } => (Plain with { Gain = SignExample.GetGain(term.Abbreviation!) }).Play(Tune),
        _ => term.Name switch
        {
            "crescendo" => (Plain with { Gain = 0.12, EndGain = 1 }).Play(Tune),
            "diminuendo" or "decrescendo" => (Plain with { Gain = 1, EndGain = 0.12 }).Play(Tune),
            "sforzato" => Plain.Play(Tune).Select((tone, index) => tone with { Gain = index == 4 ? 1 : 0.3 }).ToList(),
            "legato" => (Plain with { Share = 1.05 }).Play(Tune),
            "staccato" => (Plain with { Share = 0.3 }).Play(Tune),
            "portato" => (Plain with { Share = 0.65 }).Play(Tune),
            "tenuto" => (Plain with { Share = 1 }).Play(Tune),
            "pizzicato" => (Plain with { Timbre = NoteTimbre.Pizzicato, Gain = 0.8 }).Play(Tune),
            "arco" => (Plain with { Timbre = NoteTimbre.Violin, Gain = 0.8 }).Play(Tune),
            "tremolo" => (Plain with { Timbre = NoteTimbre.Tremolo, Gain = 0.8 }).Play(Tune),
            "arpeggio" => (Plain with { Share = 4 }).Play(new[] { (60, 0.25), (64, 0.25), (67, 0.25), (72, 0.25), (0, 0.5), (65, 0.25), (69, 0.25), (72, 0.25), (77, 0.25) }),
            "glissando" => (Plain with { Tempo = 150, Share = 1 }).Play(
                new[] { 60, 62, 64, 65, 67, 69, 71, 72, 74, 76, 77, 79, 81, 83 }.Select(key => (key, 0.2)).Append((84, 2.0)).ToList()),
            "accelerando" => (Plain with { Tempo = 70, EndTempo = 190 }).Play(Tune),
            "ritardando" or "rallentando" => (Plain with { Tempo = 150, EndTempo = 55 }).Play(Tune),
            _ => Array.Empty<NoteSound.ScoreTone>()
        }
    };

    // ---- Nauka z sową ----

    public override IReadOnlyList<ReviewCard> CreateCards(EarRequest request) => GetTerms(request)
        .SelectMany(term => new[] { AskMeaning, AskTerm }.Select((question, order) => (term, question, order)))
        // „Coraz wolniej” to po włosku i ritardando, i rallentando, więc pyta się tylko o pierwsze z nich
        .Where(item => item.question != AskTerm || MusicTerm.All.First(term => term.Meaning == item.term.Meaning) == item.term)
        .Select(item => CreateCard(
            request with { Bass = false }, $"{item.term.Name}|{item.question}", 10 * (item.term.FromClass - 1) + item.order, ToAnswer(item.term, item.question),
            ChooseOthers(request, item.term).Select(other => ToAnswer(other, item.question)), Array.Empty<EarAnswer>(),
            () => Create(request, item.term, item.question)))
        .ToList();
}
