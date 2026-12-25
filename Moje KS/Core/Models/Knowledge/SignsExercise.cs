using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Znaki w zapisie nutowym: nazwa, znaczenie i wygląd. Podstawa programowa, s. 212–213: klucze, przenośniki oktawowe, znaki chromatyczne,
/// przedłużające i zakończenia oraz skróty pisowni, a w wiedzy o muzyce (s. 218) dynamika i artykulacja.
/// </summary>
public sealed class SignsExercise : ReadingExercise
{
    private const string Mixed = "mixed";
    private const string AskName = "name";
    private const string AskMeaning = "meaning";
    private const string AskSign = "sign";

    private const int AnswerCount = 4;

    private static readonly EarSettingItem[] Questions =
    {
        new(Mixed, "różne"),
        new(AskName, "nazwa znaku"),
        new(AskMeaning, "co znak oznacza"),
        new(AskSign, "znajdź znak")
    };

    private readonly EarDeck _signs;
    private readonly EarDeck _questions;

    public SignsExercise(Random? random = null) : base(random)
    {
        _signs = new EarDeck(Random);
        _questions = new EarDeck(Random);
    }

    public override ReviewKind Review => ReviewKind.Signs;

    public override bool HasClef => false;

    public override int MinTopics => 1;

    public override EarSetting GetSetting(StudyLevel level) => new("Pytania", Questions, Questions[0]);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => SignGroup.All
        .Where(group => MusicSign.ForClass(level.Number).Any(sign => sign.Group == group))
        .Select(group => new EarTopic(group.Code, group.Title, group.Description))
        .ToList();

    public override void Reset()
    {
        base.Reset();
        _signs.Reset();
        _questions.Reset();
    }

    private static List<MusicSign> GetSigns(EarRequest request) =>
        MusicSign.ForClass(request.Level.Number).Where(sign => request.Topics.Contains(sign.Group.Code)).ToList();

    public override EarQuestion Create(EarRequest request)
    {
        var sign = MusicSign.Get(_signs.Draw(GetSigns(request).Select(item => item.Code)));
        return Create(request, sign, request.Setting is null or Mixed ? _questions.Draw(new[] { AskName, AskMeaning, AskSign }) : request.Setting);
    }

    private EarQuestion Create(EarRequest request, MusicSign sign, string question)
    {
        // Najpierw znaki tego samego rodzaju, bo to je najłatwiej pomylić
        var shown = OrderOthers(request, sign).Take(AnswerCount - 1).Append(sign).OrderBy(_ => Random.Next()).ToList();
        var answers = shown.Select((item, index) => question switch
        {
            AskSign => new EarAnswer(item.Code, ((char)('A' + index)).ToString(), string.Empty)
            {
                Name = item.Name, Sheet = CreateSheet(item), Solution = CreateSheet(item, item.Name)
            },
            AskMeaning => new EarAnswer(item.Code, item.Meaning, string.Empty) { Name = item.Name },
            _ => new EarAnswer(item.Code, item.Name, string.Empty)
        }).ToList();
        return new EarQuestion(
            question switch
            {
                AskSign => $"Gdzie jest {sign.Name}?",
                AskMeaning => "Co oznacza ten znak?",
                _ => "Jak nazywa się ten znak?"
            },
            answers, answers.First(answer => answer.Code == sign.Code), SignExample.CreateScore(sign.Code), $"To {sign.Name}: {sign.Meaning}.")
        {
            Sheet = question == AskSign ? null : CreateSheet(sign),
            Solution = question == AskSign ? null : CreateSheet(sign, sign.Name),
            Word = question == AskSign ? (sign.Name, $"{sign.Name} – {sign.Meaning}") : null
        };
    }

    private IEnumerable<MusicSign> OrderOthers(EarRequest request, MusicSign sign)
    {
        var selected = GetSigns(request);
        return MusicSign.All.Where(item => item != sign)
            .OrderBy(item => item.FromClass <= request.Level.Number ? 0 : 1)
            .ThenBy(item => item.Group == sign.Group ? 0 : 1)
            .ThenBy(item => selected.Contains(item) ? 0 : 1)
            .ThenBy(_ => Random.Next());
    }

    private static IReadOnlyList<SheetRow> CreateSheet(MusicSign sign, string caption = "") => new SheetRow[] { new SheetSignRow(sign.Code, caption) };

    // Znak ma trzy karty: jak się nazywa, co oznacza i który to rysunek
    public override IReadOnlyList<ReviewCard> CreateCards(EarRequest request) => GetSigns(request)
        .SelectMany(sign => new[] { AskName, AskMeaning, AskSign }.Select((question, order) => (sign, question, order)))
        .Select(item => CreateCard(
            request with { Bass = false }, $"{item.sign.Code}|{item.question}", 10 * (item.sign.FromClass - 1) + item.order, ToAnswer(item.sign, item.question),
            OrderOthers(request, item.sign).Select(other => ToAnswer(other, item.question)), Array.Empty<EarAnswer>(),
            () => Create(request, item.sign, item.question)))
        .ToList();

    private static EarAnswer ToAnswer(MusicSign sign, string question) => question switch
    {
        AskSign => new EarAnswer(sign.Code, string.Empty, string.Empty) { Name = sign.Name, Sheet = CreateSheet(sign) },
        AskMeaning => new EarAnswer(sign.Code, sign.Meaning, string.Empty) { Name = sign.Name },
        _ => new EarAnswer(sign.Code, sign.Name, string.Empty)
    };
}
