using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Rozpoznawanie funkcji akordu po utrwaleniu tonacji triadą T–S–D–T.</summary>
public sealed class FunctionExercise : EarExercise
{
    private sealed record FunctionAnswer(HarmonicFunction Function, EarAnswer Answer, int FromClass);

    private static readonly FunctionAnswer[] Functions =
    {
        new(HarmonicFunction.Tonic, new("t", "T", "tonika") { Name = "tonika" }, 4),
        new(HarmonicFunction.Subdominant, new("s", "S", "subdominanta") { Name = "subdominanta" }, 4),
        new(HarmonicFunction.Dominant, new("d", "D", "dominanta") { Name = "dominanta" }, 4),
        new(HarmonicFunction.DominantSeventh, new("d7", "D7", "dominanta septymowa") { Name = "dominanta septymowa" }, 5)
    };

    private readonly EarDeck _deck;

    public FunctionExercise(Random? random = null) : base(random) => _deck = new EarDeck(Random);

    public override IReadOnlyList<Tonality> GetTonalities(StudyLevel level) => EarKeys.Get(level);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => Functions
        .Where(item => item.FromClass <= level.Number)
        .Select(item => new EarTopic(item.Answer.Code, item.Answer.Title, item.Answer.Description))
        .ToList();

    public override void Reset() => _deck.Reset();

    public override EarQuestion Create(EarRequest request)
    {
        var tonality = request.Tonality ?? Pick(GetTonalities(request.Level));
        var answers = Functions.Where(item => request.Topics.Contains(item.Answer.Code)).ToList();
        var code = _deck.Draw(answers.Select(item => item.Answer.Code));
        var answer = answers.First(item => item.Answer.Code == code);

        // Układ akordu nie wynika z poprzedniego, żeby trzeba było słuchać całości, a nie tylko najwyższego głosu
        var isTonic = answer.Function == HarmonicFunction.Tonic;
        var chords = ChordProgression.Create(
            tonality, isTonic ? new[] { answer.Function } : new[] { answer.Function, HarmonicFunction.Tonic }, Random);
        var asked = ChordProgression.CreateScore(new[] { chords[0] }, step: 0, last: 1.8);
        var intro = KeyIntro.CreateTriad(tonality, Random);
        return new EarQuestion(
            "Jaką funkcję ma ostatni akord?", answers.Select(item => item.Answer).ToList(), answer.Answer, EarScore.Join(0.8, intro, asked),
            $"To {answer.Answer.Description} ({ChordProgression.GetSymbol(answer.Function, tonality)}) w {tonality}.")
        {
            Parts = new[] { new EarPart("Tonacja", intro), new EarPart("Sam akord", asked) },
            SolutionParts = isTonic
                ? Array.Empty<EarPart>()
                : new[] { new EarPart("Rozwiązanie", ChordProgression.CreateScore(chords, step: 1.1, last: 1.8)) },
            Solution = new SheetRow[] { ChordProgression.CreateRow(tonality, chords) }
        };
    }
}

/// <summary>Rozpoznawanie kadencji: doskonałej małej i wielkiej, plagalnej, zawieszonej i zwodniczej.</summary>
public sealed class CadenceExercise : EarExercise
{
    private const string Triad = "d";
    private const string Seventh = "d7";
    private const string Mixed = "any";

    private static readonly EarSettingItem[] Dominants =
    {
        new(Triad, "trójdźwięk (D)"),
        new(Seventh, "z septymą (D7)"),
        new(Mixed, "raz D, raz D7")
    };

    private const HarmonicFunction T = HarmonicFunction.Tonic;
    private const HarmonicFunction S = HarmonicFunction.Subdominant;
    private const HarmonicFunction D = HarmonicFunction.Dominant;
    private const HarmonicFunction Vi = HarmonicFunction.SixthDegree;

    /// <param name="Forms">Przebiegi zaczynające się od toniki, która utrwala tonację.</param>
    private sealed record Cadence(EarAnswer Answer, string ShortTitle, params HarmonicFunction[][] Forms);

    // Z tyloma samymi akordami w różnych kadencjach nie da się zgadywać z ich liczby. Pierwsze trzy poznaje się w klasie 5
    private static readonly Cadence[] Cadences =
    {
        new(new("mala", "doskonała mała", "D – T"), "mała", new[] { T, D, T }, new[] { T, T, D, T }),
        new(new("wielka", "doskonała wielka", "S – D – T"), "wielka", new[] { T, S, D, T }),
        new(new("zawieszona", "zawieszona", "kończy się na D"), "zawieszona", new[] { T, S, D }, new[] { T, T, S, D }, new[] { T, T, D }),
        new(new("plagalna", "plagalna", "S – T (kościelna)"), "plagalna", new[] { T, S, T }, new[] { T, T, S, T }),
        new(new("zwodnicza", "zwodnicza", "D – TVI"), "zwodnicza", new[] { T, S, D, Vi }, new[] { T, D, Vi })
    };

    private readonly EarDeck _deck;

    public CadenceExercise(Random? random = null) : base(random) => _deck = new EarDeck(Random);

    public override IReadOnlyList<Tonality> GetTonalities(StudyLevel level) => EarKeys.Get(level);

    public override EarSetting GetSetting(StudyLevel level) => new("Dominanta", Dominants, Dominants[level.Number >= 6 ? 2 : 0]);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => Cadences
        .Select((cadence, index) => new EarTopic(
            cadence.Answer.Code, cadence.ShortTitle, $"Kadencja {cadence.Answer.Title}: {cadence.Answer.Description}", level.Number >= 6 || index < 3))
        .ToList();

    public override void Reset() => _deck.Reset();

    public override EarQuestion Create(EarRequest request)
    {
        var tonality = request.Tonality ?? Pick(GetTonalities(request.Level));
        var cadences = Cadences.Where(cadence => request.Topics.Contains(cadence.Answer.Code)).ToList();
        var code = _deck.Draw(cadences.Select(cadence => cadence.Answer.Code));
        var cadence = cadences.First(item => item.Answer.Code == code);
        var hasSeventh = request.Setting == Seventh || (request.Setting == Mixed && Random.Next(2) == 0);

        // Septyma wymaga rozwiązania, więc kadencja zawieszona kończy się zwykłą dominantą
        var form = Pick(cadence.Forms);
        var functions = form
            .Select((function, index) => function == D && hasSeventh && index < form.Length - 1 ? HarmonicFunction.DominantSeventh : function)
            .ToList();
        var chords = ChordProgression.Create(tonality, functions, Random);
        var symbols = string.Join(" – ", functions.Select(function => ChordProgression.GetSymbol(function, tonality)));
        return new EarQuestion(
            "Jaka to kadencja?", cadences.Select(item => item.Answer).ToList(), cadence.Answer,
            ChordProgression.CreateScore(chords, step: 1.05, last: 2),
            $"To kadencja {cadence.Answer.Title} w {tonality}: {symbols}.")
        {
            Solution = new SheetRow[] { ChordProgression.CreateRow(tonality, chords) }
        };
    }
}
