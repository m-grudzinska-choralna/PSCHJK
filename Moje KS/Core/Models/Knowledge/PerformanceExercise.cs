using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Dynamika, tempo i artykulacja ze słuchu. Podstawa programowa, wiedza o muzyce, s. 218; test CEA też każe rozpoznać je w usłyszanym utworze.
/// </summary>
public sealed class PerformanceExercise : EarExercise
{
    private const double SlowTempo = 50;
    private const double ModerateTempo = 92;
    private const double FastTempo = 160;

    private const int MelodyLength = 9;

    /// <param name="Create">Sposób grania, który pasuje do odpowiedzi o tym kodzie: jeden albo dwa po kolei.</param>
    private sealed record Feature(
        string Code, string Title, string Description, int FromClass, string Text, IReadOnlyList<EarAnswer> Answers,
        Func<string, IReadOnlyList<Performance>> Create);

    private static readonly EarAnswer Unchanged = new("same", "bez zmian", string.Empty);

    private static readonly Feature[] Features =
    {
        new("loudness", "głośność", "Ta sama melodia dwa razy, za drugim razem głośniej albo ciszej", 1, "Jak melodia zabrzmiała za drugim razem?",
            new EarAnswer[] { new("louder", "głośniej", string.Empty), new("softer", "ciszej", string.Empty) },
            code => InOrder(code == "louder", new(Gain: 0.2), new(Gain: 0.9))),
        new("speed", "szybkość", "Ta sama melodia dwa razy, za drugim razem szybciej albo wolniej", 1, "Jak melodia zabrzmiała za drugim razem?",
            new EarAnswer[] { new("faster", "szybciej", string.Empty), new("slower", "wolniej", string.Empty) },
            code => InOrder(code == "faster", new(Tempo: 84), new(Tempo: 144))),
        new("articulation", "artykulacja", "Dźwięki połączone albo krótkie i oddzielone", 3, "Jaka to artykulacja?",
            new EarAnswer[] { new("legato", "legato", "płynnie"), new("staccato", "staccato", "krótko, z przerwami") },
            code => new[] { new Performance { Share = code == "legato" ? 1.05 : 0.28 } }),
        new("swell", "crescendo", "Coraz głośniej, coraz ciszej czy bez zmian", 3, "Jak zmienia się głośność?",
            new[] { new("crescendo", "crescendo", "coraz głośniej"), new("diminuendo", "diminuendo", "coraz ciszej"), Unchanged },
            code => new[]
            {
                code switch
                {
                    "crescendo" => new Performance(Gain: 0.12) { EndGain = 1 },
                    "diminuendo" => new Performance(Gain: 1) { EndGain = 0.12 },
                    _ => new Performance()
                }
            }),
        new("change", "zmiany tempa", "Accelerando, ritardando albo równe tempo", 4, "Co dzieje się z tempem?",
            new[] { new("accelerando", "accelerando", "coraz szybciej"), new("ritardando", "ritardando", "coraz wolniej"), Unchanged },
            code => new[]
            {
                code switch
                {
                    "accelerando" => new Performance(Tempo: 76) { EndTempo = 190 },
                    "ritardando" => new Performance(Tempo: 150) { EndTempo = 56 },
                    _ => new Performance(Tempo: 108)
                }
            }),
        new("tempo", "rodzaj tempa", "Wolne, umiarkowane czy szybkie", 4, "Jakie to tempo?",
            new EarAnswer[]
            {
                new("slow", "wolne", "np. lento, adagio"), new("moderate", "umiarkowane", "np. andante, moderato"), new("fast", "szybkie", "np. allegro, presto")
            },
            code => new[] { new Performance(Tempo: code switch { "slow" => SlowTempo, "moderate" => ModerateTempo, _ => FastTempo }) })
    };

    private readonly DictationGenerator _melodies;
    private readonly EarDeck _deck;

    // Każda pozycja ma własną talię, żeby w serii odpowiedzi rozkładały się równo
    private readonly Dictionary<string, EarDeck> _answers = new();

    public PerformanceExercise(Random? random = null) : base(random)
    {
        _melodies = new DictationGenerator(Random);
        _deck = new EarDeck(Random);
    }

    private static Performance[] InOrder(bool isRising, Performance lower, Performance higher) => isRising ? new[] { lower, higher } : new[] { higher, lower };

    public override int MinTopics => 1;

    public override bool HasFixedTempo => true;

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => Features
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
        var feature = Features.First(item => item.Code == code);
        if (!_answers.TryGetValue(code, out var deck))
        {
            _answers[code] = deck = new EarDeck(Random);
        }

        var drawn = deck.Draw(feature.Answers.Select(item => item.Code));
        var answer = feature.Answers.First(item => item.Code == drawn);

        var melody = CreateMelody(request.Level);
        var scores = feature.Create(drawn).Select(performance => performance.Play(melody)).ToList();
        return new EarQuestion(feature.Text, feature.Answers, answer, EarScore.Join(0.8, scores.ToArray()), Explain(answer))
        {
            Parts = scores.Count > 1
                ? scores.Select((score, index) => new EarPart(index == 0 ? "Pierwszy raz" : "Drugi raz", score)).ToList()
                : Array.Empty<EarPart>()
        };
    }

    // Same ćwierćnuty z półnutą na końcu, bo drobny rytm udawałby szybkie tempo, a pauzy staccato
    private IReadOnlyList<(int Key, double Beats)> CreateMelody(StudyLevel level)
    {
        var melody = _melodies.Create(new DictationRequest(
            DictationKind.Melody, level, Tonality: null, Metre: null, BarCount: 4, Bass: false, IsRhythmOnly: false));
        var keys = melody.Bars.SelectMany(bar => bar).Where(note => !note.IsRest).Select(note => note.Note.MidiKey).TakeLast(MelodyLength).ToList();
        return keys.Select((key, index) => (key, index == keys.Count - 1 ? 2.0 : 1)).ToList();
    }

    private static string Explain(EarAnswer answer) => answer.Code switch
    {
        "louder" => "Za drugim razem było głośniej.",
        "softer" => "Za drugim razem było ciszej.",
        "faster" => "Za drugim razem było szybciej.",
        "slower" => "Za drugim razem było wolniej.",
        "slow" or "moderate" or "fast" => $"To tempo {answer.Title}, {answer.Description}.",
        "same" => "Od początku do końca nic się nie zmieniło.",
        _ => $"To {answer.Title}, czyli {answer.Description}."
    };
}
