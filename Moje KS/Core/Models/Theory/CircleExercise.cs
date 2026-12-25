using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Koło kwintowe: znaki przykluczowe, kolejność tonacji i ich pokrewieństwo. Podstawa programowa, s. 213: uczeń „wyjaśnia pokrewieństwo
/// tonacji (równoległość, równoimienność, pokrewieństwo kwintowe)”. Podział na klasy według wymagań edukacyjnych szkoły.
/// </summary>
public sealed class CircleExercise : ReadingExercise
{
    private const int AnswerCount = 4;

    internal const string OfClass = "class";
    internal const string Whole = "whole";

    private static readonly EarSettingItem[] Ranges = { new(OfClass, "z mojej klasy"), new(Whole, "całe koło") };

    private static readonly EarTopic Signs = new("signs", "znaki", "Ile krzyżyków albo bemoli ma tonacja?");
    private static readonly EarTopic Order = new("order", "kolejność", "Co stoi na kole obok D-dur?");
    private static readonly EarTopic Relative = new("relative", "równoległe", "Te same znaki, a inna tonika: C-dur i a-moll");
    private static readonly EarTopic Parallel = new("parallel", "jednoimienne", "Ta sama tonika, a inne znaki: C-dur i c-moll");
    private static readonly EarTopic Fifth = new("fifth", "kwintowe", "Toniki odległe o kwintę: C-dur i G-dur");
    private static readonly EarTopic Kinds = new("kinds", "co je łączy", "Równoległe, jednoimienne czy kwintowe?");

    private static readonly (EarTopic Topic, int FromClass)[] Topics =
        { (Signs, 4), (Order, 4), (Relative, 4), (Parallel, 5), (Fifth, 5), (Kinds, 5) };

    // Nazwy w podsumowaniu wyników, a trzy ostatnie także na kartach
    private const string SignsName = "liczba znaków";
    private const string OrderName = "kolejność na kole";
    private const string RelativeName = "tonacje równoległe";
    private const string ParallelName = "tonacje jednoimienne";
    private const string FifthName = "tonacje spokrewnione kwintowo";

    private readonly Dictionary<string, EarDeck> _keys = new();

    public CircleExercise(Random? random = null) : base(random)
    {
    }

    public override ReviewKind Review => ReviewKind.Circle;

    public override bool HasClef => false;

    public override int MinTopics => 1;

    /// <summary>W klasie 6 uczeń ma znać całe koło, do siedmiu znaków.</summary>
    public override EarSetting GetSetting(StudyLevel level) => new("Tonacje", Ranges, Ranges[level is { Number: >= 6, IsOwn: false } ? 1 : 0]);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) =>
        Topics.Select(item => item.Topic with { IsSelected = item.FromClass <= level.Number }).ToList();

    public override void Reset()
    {
        base.Reset();
        _keys.Clear();
    }

    private static IReadOnlyList<Tonality> GetKeys(EarRequest request)
    {
        // Pokrewieństwo widać dopiero przy kilku tonacjach
        const int fewest = 6;
        var known = EarKeys.Get(request.Level);
        return request.Setting == Whole ? Tonality.All : known.Count >= fewest ? known : StudyLevel.Classes[3].Tonalities;
    }

    public override EarQuestion Create(EarRequest request)
    {
        var topic = DrawTopic(request.Topics);
        var keys = GetKeys(request);
        return topic == Kinds.Code ? CreateKindQuestion(keys) : Create(topic, DrawKey(topic, keys), keys);
    }

    private EarQuestion Create(string topic, Tonality key, IReadOnlyList<Tonality> keys) =>
        topic == Signs.Code ? CreateSignQuestion(key, keys)
        : topic == Order.Code ? CreateOrderQuestion(key, keys)
        : CreateRelationQuestion(topic, key, keys);

    /// <summary>Tonacja, dla której odpowiedź też jest w zakresie, np. w klasie 5 bez pytania o E-dur, które ma cztery krzyżyki.</summary>
    private Tonality DrawKey(string topic, IReadOnlyList<Tonality> keys)
    {
        var possible = GetPossible(topic, keys).ToList();
        if (possible.Count == 0)
        {
            throw new NoMaterialException($"Żadna tonacja z zakresu nie ma pary: {topic}.");
        }

        var name = GetDeck(topic).Draw(possible.Select(key => key.Name));
        return possible.First(key => key.Name == name);
    }

    private static IEnumerable<Tonality> GetPossible(string topic, IReadOnlyList<Tonality> keys) =>
        keys.Where(key => topic == Signs.Code || topic == Order.Code || GetRelated(topic, key, keys).Any());

    private EarDeck GetDeck(string code)
    {
        if (!_keys.TryGetValue(code, out var deck))
        {
            _keys[code] = deck = new EarDeck(Random);
        }

        return deck;
    }

    private static IEnumerable<Tonality> GetRelated(string topic, Tonality key, IReadOnlyList<Tonality> keys) =>
        GetRelated(topic, key).Where(keys.Contains);

    private static IEnumerable<Tonality> GetRelated(string topic, Tonality key) => (topic == Relative.Code ? new[] { key.Relative }
        : topic == Parallel.Code ? new[] { CircleOfFifths.GetParallel(key) }
        : new[] { CircleOfFifths.GetNeighbour(key, 1), CircleOfFifths.GetNeighbour(key, -1) }).OfType<Tonality>();

    // ---- Liczba znaków ----

    private EarQuestion CreateSignQuestion(Tonality key, IReadOnlyList<Tonality> keys)
    {
        var number = CircleOfFifths.GetSignNumber(key);
        var numbers = new[] { -number, number - 1, number + 1, number - 2, number + 2 }
            .Where(other => other != number && Math.Abs(other) <= Tonality.MaxKeySigns)
            .Distinct().Take(AnswerCount - 1).Append(number).Order().ToList();
        var answers = numbers.Select(other => CreateSignAnswer(other, number)).ToList();
        var steps = Math.Abs(number);
        var way = number == 0 ? $"{key} stoi na samej górze koła."
            : $"Na kole to {steps}. miejsce {(number > 0 ? "w prawo" : "w lewo")} od {GetTop(key)}: z każdym krokiem przybywa {(number > 0 ? "krzyżyk" : "bemol")}.";
        return new EarQuestion(
            $"Ile znaków przy kluczu ma {key}?", answers, answers.First(answer => answer.Code == GetCode(number)), CreateScale(key),
            $"{key}: {TheoryText.DescribeKeySigns(key)}. {way}")
        {
            Asked = SignsName,
            Word = ($"{key}: znaki", $"{key}: {TheoryText.DescribeKeySigns(key)}"),
            Circle = new CircleDiagram(new[] { GetTop(key) }, Array.Empty<CircleMark>()),
            SolvedCircle = CreateSolved(keys, key),
            Solution = CreateSignature(key)
        };
    }

    private static string GetCode(int number) => number.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static EarAnswer CreateSignAnswer(int number, int right)
    {
        var count = Math.Abs(number);
        var text = count == 0 ? "bez znaków"
            : number > 0 ? PolishText.Count(count, "krzyżyk", "krzyżyki", "krzyżyków") : PolishText.Count(count, "bemol", "bemole", "bemoli");
        return new EarAnswer(GetCode(number), text, string.Empty) { Name = number == right ? SignsName : string.Empty };
    }

    private static Tonality GetTop(Tonality key) => Tonality.All.First(top => top.KeySignLetters.Count == 0 && top.IsMajor == key.IsMajor);

    // ---- Kolejność ----

    private EarQuestion CreateOrderQuestion(Tonality key, IReadOnlyList<Tonality> keys)
    {
        var ring = keys.Where(other => other.IsMajor == key.IsMajor && other != key && !CircleOfFifths.AreEnharmonic(other, key)).ToList();
        var before = CircleOfFifths.GetNeighbour(key, key.KeySign == "bemol" ? 1 : -1)!;
        var change = key.KeySignLetters.Count == 0 ? "nie ma znaków"
            : key.KeySign == "krzyzyk" ? "ma o jeden krzyżyk więcej" : "ma o jeden bemol więcej";
        return CreateQuestion(
            key, OrderBySigns(key, ring), OrderName, "Jaka tonacja stoi na kole tam, gdzie jest znak zapytania?",
            key.KeySignLetters.Count == 0 ? $"{key} stoi na górze koła, bo {change}."
                : $"Kwintę {(key.KeySign == "bemol" ? "niżej" : "wyżej")} od {before} jest {key}: {change}.",
            CreateScale(key)) with
        {
            Word = ("miejsce na kole", $"{key}"),
            Circle = new CircleDiagram(ring, new[] { new CircleMark(CirclePlace.Of(key), CircleDiagram.AskedColor, "?") }),
            SolvedCircle = CreateSolved(keys, key),
            Solution = CreateSignature(key)
        };
    }

    // ---- Pokrewieństwo ----

    private EarQuestion CreateRelationQuestion(string topic, Tonality key, IReadOnlyList<Tonality> keys)
    {
        var other = Pick(GetRelated(topic, key, keys).ToList());
        var (name, text) = topic == Relative.Code ? (RelativeName, $"Jaka tonacja jest równoległa do {key}?")
            : topic == Parallel.Code ? (ParallelName, $"Jaka tonacja jest jednoimienna z {key}?")
            : (FifthName, $"Jaka tonacja jest spokrewniona kwintowo z {key}?");
        return CreateQuestion(
            other, GetOthers(topic, key, other, keys), name, text, Explain(topic, key, other), CreateScales(key, other), wrong => NameRelation(key, wrong)) with
        {
            Word = ($"{key}: {GetAdjective(topic)}", $"{key}: {GetAdjective(topic)} {other}"),
            Circle = new CircleDiagram(new[] { GetTop(key), key }.Distinct().ToList(), new[] { new CircleMark(CirclePlace.Of(key), CircleDiagram.OtherColor) }),
            SolvedCircle = CreateSolved(keys, other, key),
            Solution = CreateSignature(key, other)
        };
    }

    /// <summary>Wynik mówi, z jakim pokrewieństwem uczeń pomylił to, o które było pytanie.</summary>
    private static string NameRelation(Tonality key, Tonality other) => other == key.Relative ? RelativeName
        : other == CircleOfFifths.GetParallel(key) ? ParallelName
        : GetRelated(Fifth.Code, key).Contains(other) ? FifthName
        : string.Empty;

    private static string GetAdjective(string topic) => topic == Relative.Code ? "równoległa" : topic == Parallel.Code ? "jednoimienna" : "kwintowa";

    /// <summary>Złe odpowiedzi: najpierw te, które najłatwiej pomylić, a więc inny rodzaj pokrewieństwa.</summary>
    private static IEnumerable<Tonality> GetOthers(string topic, Tonality key, Tonality other, IReadOnlyList<Tonality> keys)
    {
        var excluded = GetRelated(topic, key).Append(key).ToList();
        var confused = new[] { Relative, Parallel, Fifth }.Where(item => item.Code != topic).SelectMany(item => GetRelated(item.Code, key).Take(1));
        return confused.Concat(OrderBySigns(other, keys.Where(item => item.IsMajor == other.IsMajor)))
            .Concat(OrderBySigns(other, Tonality.All.Where(item => item.IsMajor == other.IsMajor)))
            .Where(item => !excluded.Contains(item))
            .Distinct();
    }

    private static string Explain(string topic, Tonality key, Tonality other)
    {
        if (topic == Relative.Code)
        {
            return $"{key} i {other} mają te same znaki, a tonika {other} leży tercję małą {(key.IsMajor ? "niżej" : "wyżej")}.";
        }

        if (topic == Parallel.Code)
        {
            return $"{key} i {other} mają tę samą tonikę, a różne znaki.";
        }

        var isHigher = CircleOfFifths.GetSignNumber(other) > CircleOfFifths.GetSignNumber(key);
        return $"Tonika {other} leży kwintę {(isHigher ? "wyżej" : "niżej")}. Na kole te tonacje stoją obok siebie i różnią się jednym znakiem.";
    }

    // ---- Co je łączy ----

    private EarQuestion CreateKindQuestion(IReadOnlyList<Tonality> keys)
    {
        var kinds = new (string Topic, string Name)[] { (Relative.Code, RelativeName), (Parallel.Code, ParallelName), (Fifth.Code, FifthName) };
        var name = GetDeck(Kinds.Code).Draw(kinds.Where(kind => GetPossible(kind.Topic, keys).Any()).Select(kind => kind.Name));
        var topic = kinds.First(kind => kind.Name == name).Topic;
        var key = DrawKey(topic, keys);
        var other = Pick(GetRelated(topic, key, keys).ToList());
        var answers = new[]
        {
            new EarAnswer(Relative.Code, "równoległe", string.Empty) { Name = RelativeName },
            new EarAnswer(Parallel.Code, "jednoimienne", string.Empty) { Name = ParallelName },
            new EarAnswer(Fifth.Code, "kwintowe", string.Empty) { Name = FifthName }
        };
        return new EarQuestion(
            $"Jakie to tonacje: {key} i {other}?", answers, answers.First(answer => answer.Code == topic), CreateScales(key, other), Explain(topic, key, other))
        {
            Circle = new CircleDiagram(new[] { GetTop(key) }, Array.Empty<CircleMark>()),
            SolvedCircle = CreateSolved(keys, other, key),
            Solution = CreateSignature(key, other)
        };
    }

    // ---- Wspólne ----

    /// <param name="wrong">Złe odpowiedzi, od najbardziej podobnych.</param>
    private EarQuestion CreateQuestion(
        Tonality right, IEnumerable<Tonality> wrong, string name, string text, string explanation, IReadOnlyList<NoteSound.ScoreTone> score,
        Func<Tonality, string>? nameWrong = null)
    {
        var answers = wrong.Take(AnswerCount - 1).Append(right).OrderBy(_ => Random.Next())
            .Select(key => new EarAnswer(key.Name, key.Name, string.Empty) { Name = key == right ? name : nameWrong?.Invoke(key) ?? string.Empty }).ToList();
        return new EarQuestion(text, answers, answers.First(answer => answer.Code == right.Name), score, explanation) { Asked = name };
    }

    private static IEnumerable<Tonality> OrderBySigns(Tonality key, IEnumerable<Tonality> source) =>
        source.OrderBy(other => Math.Abs(CircleOfFifths.GetSignNumber(other) - CircleOfFifths.GetSignNumber(key)));

    /// <summary>Koło po odpowiedzi: wszystkie poznane tonacje i liczby znaków.</summary>
    private static CircleDiagram CreateSolved(IReadOnlyList<Tonality> keys, Tonality right, Tonality? other = null)
    {
        var marks = new List<CircleMark> { new(CirclePlace.Of(right), CircleDiagram.RightColor) };
        if (other is not null)
        {
            marks.Add(new CircleMark(CirclePlace.Of(other), CircleDiagram.OtherColor));
        }

        return new CircleDiagram(keys.Append(right).Concat(other is null ? Array.Empty<Tonality>() : new[] { other }).Distinct().ToList(), marks) { ShowsSigns = true };
    }

    /// <summary>Znaki przykluczowe podanych tonacji, w kluczu wiolinowym i basowym.</summary>
    internal static IReadOnlyList<SheetRow> CreateSignature(params Tonality[] keys) => keys
        .Select(key => (SheetRow)new SheetStaffRow(key, new[] { false, true }, Array.Empty<MusicNote>(), Array.Empty<int>(), Array.Empty<(int, int)>()))
        .ToList();

    internal static IReadOnlyList<NoteSound.ScoreTone> CreateScale(Tonality key) =>
        EarScore.CreateMelody(key.CreateScale(key.IsMajor ? ScaleVariant.Natural : ScaleVariant.Harmonic, bass: false), 0.28, 0.9);

    private static IReadOnlyList<NoteSound.ScoreTone> CreateScales(Tonality first, Tonality second) =>
        EarScore.Join(0.35, CreateScale(first), CreateScale(second));

    /// <summary>Wszystko o klikniętej tonacji: znaki i tonacje spokrewnione.</summary>
    public static string Describe(Tonality key)
    {
        var parallel = CircleOfFifths.GetParallel(key);
        var neighbours = GetRelated(Fifth.Code, key).Select(neighbour => neighbour.Name).ToList();
        return $"{key}: {TheoryText.DescribeKeySigns(key)}. Równoległa: {key.Relative}"
            + (parallel is null ? string.Empty : $", jednoimienna: {parallel}")
            + $", kwintowo: {TheoryText.Join(neighbours)}.";
    }

    // ---- Nauka z sową ----

    public override IReadOnlyList<ReviewCard> CreateCards(EarRequest request)
    {
        var keys = GetKeys(request);
        return keys
            .SelectMany(key => new[] { Signs, Relative, Parallel }
                .Where(topic => request.Topics.Contains(topic.Code))
                .Where(topic => topic == Signs || GetRelated(topic.Code, key, keys).Any())
                .Select((topic, order) => CreateCard(request, key, topic, order, keys)))
            .ToList();
    }

    private ReviewCard CreateCard(EarRequest request, Tonality key, EarTopic topic, int order, IReadOnlyList<Tonality> keys)
    {
        var question = Create(topic.Code, key, keys);
        return CreateCard(
            request, $"{key.Name}|{topic.Code}", 10 * key.KeySignLetters.Count + order, question.Correct,
            question.Answers.Where(answer => answer != question.Correct), Array.Empty<EarAnswer>(), () => Create(topic.Code, key, keys));
    }
}
