using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Elementy dzieła, faktura, forma i budowa ze słuchu, na przykładach układanych przez program. Podstawa programowa, wiedza o muzyce,
/// s. 217–219.
/// </summary>
public sealed class WorkExercise : EarExercise
{
    private const double PauseBetweenParts = 0.25;
    private const double PauseBetweenVersions = 0.9;

    private sealed record Feature(
        string Code, string Title, string Description, int FromClass, string Text, IReadOnlyList<EarAnswer> Answers, Func<EarAnswer, Example> Create);

    /// <param name="Explanation">Zdanie z odpowiedzią; null oznacza zwykłe „To …”.</param>
    private sealed record Example(IReadOnlyList<NoteSound.ScoreTone> Score, string? Explanation = null)
    {
        public IReadOnlyList<EarPart> Parts { get; init; } = Array.Empty<EarPart>();
        public IReadOnlyList<EarPart> SolutionParts { get; init; } = Array.Empty<EarPart>();
    }

    private readonly IReadOnlyList<Feature> _features;
    private readonly WorkComposer _composer;
    private readonly EarDeck _deck;
    private readonly Dictionary<string, EarDeck> _answers = new();

    public WorkExercise(Random? random = null) : base(random)
    {
        _composer = new WorkComposer(Random);
        _deck = new EarDeck(Random);
        _features = new Feature[]
        {
            new("element", "co się zmienia", "Ta sama melodia dwa razy, za drugim razem z jedną zmianą", 4, "Co się zmieniło za drugim razem?",
                new EarAnswer[]
                {
                    new("melodyka", "melodyka", "inne dźwięki"), new("rytmika", "rytmika", "inne długości nut"), new("harmonika", "harmonika", "inne akordy"),
                    new("dynamika", "dynamika", "inna głośność"), new("artykulacja", "artykulacja", "inny sposób grania"), new("tempo", "tempo", "inna szybkość"),
                    new("kolorystyka", "kolorystyka", "inny instrument")
                }, CreateElement),
            new("texture", "faktura", "Jedna melodia, melodia z akordami czy kilka melodii naraz", 4, "Jaka to faktura?",
                new EarAnswer[]
                {
                    new("mono", "jednogłosowa", "sama melodia"), new("homo", "homofoniczna", "melodia z towarzyszeniem"),
                    new("poly", "polifoniczna", "kilka melodii naraz")
                }, CreateTexture),
            new("form", "forma", "AB, ABA, rondo, wariacje czy kanon", 5, "Jaka to forma?",
                new EarAnswer[]
                {
                    new("ab", "AB", "dwie różne części"), new("aba", "ABA", "pierwsza część wraca"), new("rondo", "rondo", "ABACA, refren wraca"),
                    new("variations", "wariacje", "temat i jego zmiany"), new("canon", "kanon", "głosy wchodzą po kolei")
                }, CreateForm),
            new("structure", "budowa", "Okres z poprzednikiem i następnikiem czy melodia snuta bez podziału", 5, "Jaka jest budowa tej melodii?",
                new EarAnswer[]
                {
                    new("period", "okresowa", "poprzednik i następnik"), new("evolution", "ewolucyjna", "snuje się bez podziału")
                }, CreateStructure)
        };
    }

    public override int MinTopics => 1;

    // Bez nagrań nie byłoby słychać zmiany instrumentu
    public override bool NeedsRecordings => true;

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => _features
        .Where(feature => feature.FromClass <= level.Number)
        .Select(feature => new EarTopic(feature.Code, feature.Title, feature.Description))
        .ToList();

    public override void Reset()
    {
        _deck.Reset();
        _answers.Clear();
    }

    public override EarQuestion Create(EarRequest request)
    {
        var code = _deck.Draw(request.Topics);
        var feature = _features.First(item => item.Code == code);
        if (!_answers.TryGetValue(code, out var deck))
        {
            _answers[code] = deck = new EarDeck(Random);
        }

        var drawn = deck.Draw(feature.Answers.Select(item => item.Code));
        var answer = feature.Answers.First(item => item.Code == drawn);
        var example = feature.Create(answer);
        return new EarQuestion(feature.Text, feature.Answers, answer, example.Score, example.Explanation ?? $"To {GetFullName(code, answer)}: {answer.Description}.")
        {
            Parts = example.Parts, SolutionParts = example.SolutionParts
        };
    }

    private static string GetFullName(string topic, EarAnswer answer) => (topic, answer.Code) switch
    {
        ("texture", _) => $"faktura {answer.Title}",
        ("form", "ab" or "aba") => $"forma {answer.Title}",
        _ => answer.Title
    };

    /// <summary>Przykład na wybraną odpowiedź.</summary>
    /// <param name="topic">Kod tematu, np. „form”.</param>
    internal IReadOnlyList<NoteSound.ScoreTone> CreateScore(string topic, string answer)
    {
        var feature = _features.First(item => item.Code == topic);
        return feature.Create(feature.Answers.First(item => item.Code == answer)).Score;
    }

    // ---- Co się zmieniło ----

    private Example CreateElement(EarAnswer answer)
    {
        var usual = new Performance(Tempo: 104);
        var beats = Random.Next(2) == 0 ? 3 : 4;
        var phrase = _composer.CreatePhrase(_composer.DrawKey(), beats, Enumerable.Repeat(1d, beats).ToArray());
        var (first, second, change) = answer.Code switch
        {
            "melodyka" => (Play(phrase, usual), Play(_composer.ChangeMelody(phrase), usual), "była inna melodia"),
            "rytmika" => (Play(phrase, usual), Play(WorkComposer.ChangeRhythm(phrase), usual), "ta sama melodia miała rytm punktowany"),
            "harmonika" => (Play(phrase, usual), Play(WorkComposer.ChangeHarmony(phrase), usual), "pod tą samą melodią były inne akordy"),
            "dynamika" => Swap(usual with { Gain = 0.2 }, usual with { Gain = 0.9 }, "było głośniej", "było ciszej"),
            "artykulacja" => Swap(usual with { Share = 1 }, usual with { Share = 0.3 }, "było staccato", "było legato"),
            "tempo" => Swap(usual with { Tempo = 84 }, usual with { Tempo = 144 }, "było szybciej", "było wolniej"),
            _ => ChangeTimbre()
        };
        return new Example(EarScore.Join(PauseBetweenVersions, first, second), $"Zmienił{(answer.Code == "tempo" ? "o" : "a")} się {answer.Title}: za drugim razem {change}.")
        {
            Parts = new EarPart[] { new("Pierwszy raz", first), new("Drugi raz", second) }
        };

        (IReadOnlyList<NoteSound.ScoreTone>, IReadOnlyList<NoteSound.ScoreTone>, string) Swap(Performance lower, Performance higher, string up, string down)
        {
            var (low, high) = (Play(phrase, lower), Play(phrase, higher));
            return Random.Next(2) == 0 ? (low, high, up) : (high, low, down);
        }

        (IReadOnlyList<NoteSound.ScoreTone>, IReadOnlyList<NoteSound.ScoreTone>, string) ChangeTimbre()
        {
            var (timbre, name) = new[]
            {
                (NoteTimbre.Flute, "flet"), (NoteTimbre.Violin, "skrzypce"), (NoteTimbre.Clarinet, "klarnet"), (NoteTimbre.Trumpet, "trąbka"), (NoteTimbre.Guitar, "gitara")
            }[Random.Next(5)];

            // Zmienia się tylko instrument, który gra melodię
            var melody = Play(phrase, usual with { Timbre = NoteTimbre.Piano });
            var solo = WorkComposer.Play(phrase, usual with { Timbre = timbre }, AccompanimentStyle.None);
            var accompaniment = melody.Except(WorkComposer.Play(phrase, usual with { Timbre = NoteTimbre.Piano }, AccompanimentStyle.None)).ToList();
            return (melody, solo.Concat(accompaniment).OrderBy(tone => tone.Start).ToList(), $"melodię grał{(name is "skrzypce" ? "y" : name is "trąbka" or "gitara" ? "a" : string.Empty)} {name}");
        }
    }

    private static IReadOnlyList<NoteSound.ScoreTone> Play(Phrase phrase, Performance performance) =>
        WorkComposer.Play(phrase, performance, AccompanimentStyle.Chords);

    // ---- Faktura ----

    private static readonly double[][] Rhythms = { new[] { 1d, 1 }, new[] { 1, 0.5, 0.5 }, new[] { 0.5, 0.5, 1 } };

    private Example CreateTexture(EarAnswer answer)
    {
        var performance = new Performance(Tempo: 100, Gain: 0.7);
        var key = _composer.DrawKey();
        if (answer.Code == "poly")
        {
            return new Example(WorkComposer.PlayRound(_composer.CreateRound(key), voices: 2, performance));
        }

        var (first, second) = _composer.CreatePeriod(key, 2, Rhythms[Random.Next(Rhythms.Length)]);
        var style = answer.Code == "mono" ? AccompanimentStyle.None : Random.Next(2) == 0 ? AccompanimentStyle.Chords : AccompanimentStyle.Broken;
        return new Example(WorkComposer.Play(first.Then(second), performance, style));
    }

    // ---- Forma ----

    private Example CreateForm(EarAnswer answer)
    {
        var performance = new Performance(Tempo: 116, Gain: 0.7);
        var key = _composer.DrawKey();
        if (answer.Code == "canon")
        {
            var round = _composer.CreateRound(key);
            var slower = performance with { Tempo = 104 };
            return new Example(WorkComposer.PlayRound(round, voices: 3, slower))
            {
                SolutionParts = new EarPart[] { new("Jeden głos", WorkComposer.PlayRound(round, voices: 1, slower)), new("Dwa głosy", WorkComposer.PlayRound(round, voices: 2, slower)) }
            };
        }

        // Kuplety mają inną tonację, inny rytm i inny akompaniament, żeby nie dało się ich pomylić z refrenem
        var theme = _composer.CreateTheme(key, 2, 1, 0.5, 0.5);
        var a = WorkComposer.Play(theme, performance, AccompanimentStyle.Chords);
        if (answer.Code == "variations")
        {
            var variations = new[]
            {
                WorkComposer.Play(WorkComposer.Ornament(theme), performance, AccompanimentStyle.Chords),
                WorkComposer.Play(WorkComposer.ChangeMode(theme), performance with { Tempo = 92 }, AccompanimentStyle.Broken),
                WorkComposer.Play(theme, performance with { Share = 0.35 }, AccompanimentStyle.Broken, shift: 7)
            };
            return Join(("temat", a), ("1. wariacja", variations[0]), ("2. wariacja", variations[1]), ("3. wariacja", variations[2]));
        }

        var b = WorkComposer.Play(_composer.CreatePhrase(key.Relative, 2, 0.5, 0.5, 0.5, 0.5), performance, AccompanimentStyle.Broken);
        if (answer.Code == "ab")
        {
            return Join(("A", a), ("B", b));
        }

        if (answer.Code == "aba")
        {
            return Join(("A", a), ("B", b), ("A", a));
        }

        var c = WorkComposer.Play(_composer.CreatePhrase(WorkComposer.GetSubdominant(key), 2, 1.5, 0.5), performance with { Share = 0.4 }, AccompanimentStyle.Chords);
        return Join(("A", a), ("B", b), ("A", a), ("C", c), ("A", a));
    }

    private static Example Join(params (string Label, IReadOnlyList<NoteSound.ScoreTone> Score)[] parts) =>
        new(EarScore.Join(PauseBetweenParts, parts.Select(part => part.Score).ToArray()))
        {
            SolutionParts = parts.Select(part => new EarPart(part.Label, part.Score)).ToList()
        };

    // ---- Budowa ----

    private Example CreateStructure(EarAnswer answer)
    {
        var performance = new Performance(Tempo: 108, Gain: 0.7);
        var key = _composer.DrawKey();
        if (answer.Code == "evolution")
        {
            return new Example(
                WorkComposer.Play(_composer.CreateSpinning(key, 2), performance, AccompanimentStyle.Chords),
                "To budowa ewolucyjna: jeden motyw snuje się bez zatrzymania i bez podziału na odcinki.");
        }

        var (first, second) = _composer.CreatePeriod(key, 2, Rhythms[Random.Next(Rhythms.Length)]);
        var (before, after) = (WorkComposer.Play(first, performance, AccompanimentStyle.Chords), WorkComposer.Play(second, performance, AccompanimentStyle.Chords));
        return new Example(WorkComposer.Play(first.Then(second), performance, AccompanimentStyle.Chords), "To budowa okresowa: poprzednik zawiesza się na dominancie, a następnik kończy się na tonice.")
        {
            SolutionParts = new EarPart[] { new("Poprzednik", before), new("Następnik", after) }
        };
    }
}
