using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Ćwiczenie, w którym uczeń porównuje to, co słyszy, z tym, co widzi w nutach. Podstawa programowa nazywa to percepcją
/// słuchowo-wzrokową, a takie zadania są w testach końcowych klasy 6.
/// </summary>
public abstract class ComparisonExercise : EarExercise
{
    private readonly ExampleMaterial[] _materials;
    private readonly EarDeck _topics;

    private protected ComparisonExercise(Random? random, params ExampleMaterial[] materials) : base(random)
    {
        _materials = materials;
        _topics = new EarDeck(Random);
    }

    public override bool HasClef => true;

    public override EarSetting GetSetting(StudyLevel level)
    {
        var items = _materials.Where(material => material.FromClass <= level.Number).Select(material => material.Setting).ToList();
        return new EarSetting("Materiał", items, items[0]);
    }

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => GetMaterial(setting).GetTopics(level);

    public override void Reset() => _topics.Reset();

    private protected ExampleMaterial GetMaterial(string? setting) =>
        _materials.FirstOrDefault(material => material.Setting.Code == setting) ?? _materials[0];

    /// <summary>Następny temat z zaznaczonych.</summary>
    protected string DrawTopic(EarRequest request) => _topics.Draw(request.Topics);

    /// <summary>Losowe pozycje podobne do podanej. Same najbliższe zdradzałyby odpowiedź, bo podana byłaby zawsze pośrodku.</summary>
    /// <param name="from">Spośród ilu najbardziej podobnych.</param>
    private protected IReadOnlyList<string> PickSimilar(ExampleMaterial material, string code, IReadOnlyList<string> topics, int count, int from)
    {
        var similar = material.SortBySimilarity(code, topics).Take(from).ToArray();
        Random.Shuffle(similar);
        return similar.Take(count).ToList();
    }

    /// <summary>W młodszych klasach wszystkie przykłady są od tej samej nuty, bo wtedy łatwiej je porównać.</summary>
    protected bool DrawIsSameStart(StudyLevel level) => level.Number <= 3 || Random.Next(2) == 0;

    // ---- Zapis ----

    /// <summary>Po karcie na każdy przykład, z literą i z nutami. Nazwy pod nutami pojawiają się dopiero po odpowiedzi.</summary>
    private protected static IReadOnlyList<EarAnswer> CreateCards(EarRequest request, ExampleMaterial material, IReadOnlyList<Example> examples)
    {
        return examples.Select((example, index) => new EarAnswer(GetLetter(index), GetLetter(index), string.Empty)
        {
            Name = example.Topic.Name,
            Sheet = Create(example, string.Empty),
            Solution = Create(example, example.Symbol)
        }).ToList();

        IReadOnlyList<SheetRow> Create(Example example, string caption) =>
            material.CreateSheet(request, example.Key, example.CreateSlots(material.Width, caption), examples);
    }

    protected static string GetLetter(int index) => ((char)('A' + index)).ToString();
}

/// <summary>Prawda czy fałsz: czy zabrzmiało to, co jest w nutach.</summary>
public sealed class TrueOrFalseExercise : ComparisonExercise
{
    private const int Similar = 3;
    private readonly EarCoin _outcomes;

    public TrueOrFalseExercise(Random? random = null) : base(random, ExampleMaterial.Intervals, ExampleMaterial.Chords, ExampleMaterial.Scales) =>
        _outcomes = new EarCoin(Random);

    public override void Reset()
    {
        base.Reset();
        _outcomes.Reset();
    }

    public override EarQuestion Create(EarRequest request)
    {
        var material = GetMaterial(request.Setting);
        var code = DrawTopic(request);
        var isTrue = _outcomes.Flip();
        var others = isTrue ? Array.Empty<string>() : PickSimilar(material, code, request.Topics, count: 1, from: Similar);
        var examples = material.Create(Random, request, others.Prepend(code).ToList(), isSameStart: true);
        var (written, heard) = (examples[0], examples[^1]);

        var right = new EarAnswer("tak", "Prawda", "zgadza się z nutami") { Name = written.Topic.Name };
        var wrong = new EarAnswer("nie", "Fałsz", "słychać coś innego") { Name = string.Empty };
        return new EarQuestion(
            "Posłuchaj. Czy zabrzmiało to, co w nutach?", new[] { right, wrong }, isTrue ? right : wrong, heard.Score,
            isTrue ? heard.Explanation : $"W nutach: {written.Name}. Słychać: {heard.Name}.")
        {
            Asked = heard.Topic.Name,
            SolutionParts = isTrue ? Array.Empty<EarPart>() : new[] { new EarPart("To, co w nutach", written.Score) },
            Sheet = CreatePair("w nutach", null),
            Solution = CreatePair($"w nutach: {written.Symbol}", $"słychać: {heard.Symbol}"),
            IsWide = material.IsLong
        };

        // Miejsce na to, co zabrzmiało, jest od początku, więc po odpowiedzi nic się nie przesuwa
        IReadOnlyList<SheetRow> CreatePair(string first, string? second)
        {
            var differences = heard.FindDifferences(written);
            var slots = written.CreateSlots(material.Width, first).Concat(second is null
                ? new[] { new SheetSlot(Array.Empty<SheetNote>(), material.Width, "słychać: ?") { EndLine = SheetBarLine.Single } }
                : heard.CreateSlots(material.Width, second, index => differences.Contains(index) ? EarSheet.Accent : null)).ToList();
            return material.CreateSheet(request, written.Key, slots, examples);
        }
    }
}

/// <summary>Wskazywanie nut, które zabrzmiały, spośród kilku podobnych.</summary>
public sealed class WhichNotationExercise : ComparisonExercise
{
    private const int MaxCards = 4;
    private const int Similar = 5;

    public WhichNotationExercise(Random? random = null) : base(random, ExampleMaterial.Intervals, ExampleMaterial.Chords, ExampleMaterial.Scales)
    {
    }

    public override EarQuestion Create(EarRequest request)
    {
        var material = GetMaterial(request.Setting);
        var code = DrawTopic(request);
        var codes = PickSimilar(material, code, request.Topics, MaxCards - 1, Similar).Append(code).ToArray();
        Random.Shuffle(codes);
        var examples = material.Create(Random, request, codes, DrawIsSameStart(request.Level) && !material.IsLong);
        var cards = CreateCards(request, material, examples);
        var right = Array.IndexOf(codes, code);
        return new EarQuestion(
            "Posłuchaj. Które nuty słyszysz?", cards, cards[right], examples[right].Score, $"To nuty {cards[right].Title}: {examples[right].Name}.")
        {
            SolutionParts = examples.Select((example, index) => new EarPart(cards[index].Title, example.Score)).ToList(),
            IsWide = material.IsLong
        };
    }
}

/// <summary>Układanie kart z nutami w takiej kolejności, w jakiej zabrzmiały.</summary>
public sealed class SoundOrderExercise : ComparisonExercise
{
    private const int CardCount = 4;
    private const double Pause = 0.6;

    public SoundOrderExercise(Random? random = null) : base(random, ExampleMaterial.Intervals, ExampleMaterial.Chords)
    {
    }

    /// <summary>W każdym pytaniu są cztery przykłady do ułożenia.</summary>
    public override int SeriesLength => 5;

    public override EarQuestion Create(EarRequest request)
    {
        var material = GetMaterial(request.Setting);
        var codes = DrawCodes(request);
        var hasRepeated = codes.Distinct().Count() < codes.Count;
        var examples = material.Create(Random, request, codes, !hasRepeated && DrawIsSameStart(request.Level));
        var cards = CreateCards(request, material, examples);
        var order = Enumerable.Range(0, cards.Count).ToArray();
        do
        {
            // Kolejność A, B, C, D wyglądałaby na pomyłkę
            Random.Shuffle(order);
        }
        while (order.SequenceEqual(order.Order()));

        var scores = order.Select(index => examples[index].Score).ToArray();
        return new EarQuestion(
            "Posłuchaj i klikaj karty w takiej kolejności, w jakiej je słyszysz.", cards, cards[order[0]], EarScore.Join(Pause, scores),
            $"Kolejność: {string.Join(", ", order.Select(GetLetter))}.")
        {
            Order = order.Select(index => cards[index]).ToList(),
            Parts = scores.Select((score, index) => new EarPart($"{index + 1}.", score)).ToList()
        };
    }

    /// <summary>Cztery różne pozycje, a gdy zaznaczonych jest mniej, każda po kilka razy.</summary>
    private IReadOnlyList<string> DrawCodes(EarRequest request)
    {
        var first = DrawTopic(request);
        var others = request.Topics.Where(code => code != first).ToArray();
        Random.Shuffle(others);
        var different = others.Prepend(first).Take(CardCount).ToList();
        var codes = Enumerable.Range(0, CardCount).Select(index => different[index % different.Count]).ToArray();
        Random.Shuffle(codes);
        return codes;
    }
}
