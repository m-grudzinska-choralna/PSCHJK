using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Progresja w nutach: dokąd idzie motyw, o ile się przesuwa i w których taktach jest. Podstawa programowa, s. 214, klasa 6.</summary>
public sealed class ReadSequencesExercise : EarExercise
{
    private const string Direction = "direction";
    private const string DistanceCode = "distance";
    private const string Place = "place";

    private const int Links = 3;
    private const int Tempo = 100;
    private const int MaxAttempts = 200;

    /// <summary>Takty melodii, w której progresji trzeba poszukać, bez ostatniego.</summary>
    private const int SearchedBars = 5;

    private static readonly EarTopic[] Topics =
    {
        new(Direction, "kierunek", "Motyw idzie w górę, w dół czy tylko się powtarza?"),
        new(DistanceCode, "odległość", "O jaki interwał przesuwa się motyw?"),
        new(Place, "miejsce", "W których taktach jest progresja?")
    };

    // Numer odpowiedzi to przesunięcie w stopniach albo pierwszy takt progresji
    private static readonly EarAnswer[] Distances = new[] { "sekundę", "tercję", "kwartę" }
        .Select((name, index) => new EarAnswer($"{index + 1}", $"o {name}", string.Empty) { Name = $"progresja o {name}" }).ToArray();

    private static readonly EarAnswer[] Places = Enumerable.Range(1, SearchedBars - Links + 1)
        .Select(bar => new EarAnswer($"{bar}", $"takty {bar}–{bar + Links - 1}", string.Empty) { Name = string.Empty }).ToArray();

    private readonly EarDeck _topics;

    // Każde pytanie ma własną talię, żeby odpowiedzi rozkładały się równo
    private readonly Dictionary<string, EarDeck> _answers = new();

    public ReadSequencesExercise(Random? random = null) : base(random) => _topics = new EarDeck(Random);

    public override int MinTopics => 1;

    public override bool HasClef => true;

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => Topics;

    public override IReadOnlyList<Tonality> GetTonalities(StudyLevel level) =>
        EarKeys.Get(level, isMajor: true) is { Count: > 1 } known ? known : Array.Empty<Tonality>();

    public override void Reset()
    {
        _topics.Reset();
        _answers.Clear();
    }

    public override EarQuestion Create(EarRequest request)
    {
        var topic = _topics.Draw(request.Topics);
        var tonality = request.Tonality ?? Pick(EarKeys.Get(request.Level, isMajor: true));

        // Najpierw metrum, bo motywów na dwa jest więcej
        var metre = Pick(MelodyMotif.All.Select(item => item.Metre).Distinct().ToList());
        var motif = Pick(MelodyMotif.All.Where(item => item.Metre == metre).ToList());
        var sign = Random.Next(2) == 0 ? 1 : -1;
        switch (topic)
        {
            case Direction:
            {
                var answer = Draw(topic, SequenceAnswers.All);
                var step = answer == SequenceAnswers.Rising ? 1 : answer == SequenceAnswers.Falling ? -1 : 0;
                return CreateQuestion(
                    request, tonality, motif, step, before: 0, after: 0, "Co dzieje się z motywem?", SequenceAnswers.All, answer,
                    step == 0 ? "Motyw powtarza się na tej samej wysokości, więc to nie jest progresja."
                        : $"To {answer.Title}: motyw w każdym takcie zaczyna się o stopień {Compare(step)}.");
            }

            case DistanceCode:
            {
                var answer = Draw(topic, Distances);
                var step = sign * int.Parse(answer.Code);
                return CreateQuestion(
                    request, tonality, motif, step, before: 0, after: 0, "O jaki interwał motyw przesuwa się z taktu na takt?", Distances, answer,
                    $"Motyw w każdym następnym takcie jest {answer.Title} {Compare(step)}.");
            }

            default:
            {
                var answer = Draw(topic, Places);
                var step = sign * Random.Next(1, 3);
                var before = int.Parse(answer.Code) - 1;
                return CreateQuestion(
                    request, tonality, motif, step, before, SearchedBars - Links - before, "W których taktach jest progresja?", Places, answer,
                    $"Progresja to {answer.Title}: motyw powtarza się coraz {Compare(step)}, za każdym razem {Distances[Math.Abs(step) - 1].Title}.",
                    asked: "miejsce progresji");
            }
        }
    }

    private static string Compare(int step) => step > 0 ? "wyżej" : "niżej";

    private EarAnswer Draw(string topic, IReadOnlyList<EarAnswer> answers)
    {
        if (!_answers.TryGetValue(topic, out var deck))
        {
            _answers[topic] = deck = new EarDeck(Random);
        }

        var code = deck.Draw(answers.Select(answer => answer.Code));
        return answers.First(answer => answer.Code == code);
    }

    /// <param name="before">Liczba taktów przed progresją.</param>
    /// <param name="after">Liczba taktów za nią, bez ostatniego z toniką.</param>
    private EarQuestion CreateQuestion(
        EarRequest request, Tonality tonality, MelodyMotif motif, int step, int before, int after, string text, IReadOnlyList<EarAnswer> answers,
        EarAnswer answer, string explanation, string? asked = null)
    {
        var range = TheoryNotes.GetReadableRange(request.Bass);
        var starts = motif.GetStarts(range, step, Links);
        var stable = starts.Where(number => DictationGenerator.GetDegree(tonality, number) is 0 or 2 or 4).ToList();
        var others = MelodyMotif.All.Where(item => item.Metre == motif.Metre && !HasSameRhythm(item, motif)).ToList();
        MelodyMotif? previous = null;

        // Tonika na końcu nie może wyjść poza zakres, w którym nuty łatwo przeczytać
        var bars = Enumerable.Range(0, MaxAttempts).Select(_ => CreateMelody())
            .First(melody => melody[^1][0].Note.Number is var last && last >= range.From && last <= range.To);
        var perLink = motif.Notes.Count;
        var firstNote = bars.Take(before).Sum(bar => bar.Count);
        return new EarQuestion(text, answers, answer, EarScore.CreateBars(bars, motif.Metre, Tempo), explanation)
        {
            Asked = asked ?? answer.Name,
            Sheet = new[] { CreateRow() },
            Solution = new[]
            {
                CreateRow((note, index) => index >= firstNote && index < firstNote + Links * perLink
                    ? note with { Color = SequenceAnswers.Colors[(index - firstNote) / perLink] }
                    : note)
            },
            IsWide = true
        };

        // Odpowiedzi wskazują takty, więc widać ich numery
        SheetBarsRow CreateRow(Func<SheetNote, int, SheetNote>? change = null)
        {
            var row = EarSheet.CreateRow(tonality, motif.Metre, request.Bass, bars, change);
            return row with { Bars = row.Bars.Select((bar, index) => bar with { Number = index + 1 }).ToList() };
        }

        // Pozostałe takty mają inny rytm niż motyw i niż sąsiednie, więc nie wyglądają na jego powtórzenie
        List<IReadOnlyList<DictationNote>> CreateMelody()
        {
            var melody = motif.CreateSequence(tonality, Pick(stable), step, Links).ToList();
            previous = null;
            for (var count = 0; count < before; count++)
            {
                var next = melody[0][0].Note.Number;
                melody.Insert(0, AddBar(bar => Math.Abs(bar[^1].Note.Number - next)));
            }

            previous = null;
            for (var count = 0; count < after; count++)
            {
                var last = melody[^1][^1].Note.Number;
                melody.Add(AddBar(bar => Math.Abs(bar[0].Note.Number - last)));
            }

            melody.Add(motif.CreateEnding(tonality, melody[^1][^1].Note.Number));
            return melody;
        }

        // Łączy się z sąsiednim taktem krokiem albo tercją
        IReadOnlyList<DictationNote> AddBar(Func<IReadOnlyList<DictationNote>, int> getGap)
        {
            var other = Pick(others.Where(item => previous is null || !HasSameRhythm(item, previous)).ToList());
            previous = other;
            var candidates = other.GetStarts(range, step: 0, count: 1).Select(start => other.CreateBar(tonality, start)).ToList();
            return Pick(candidates.Where(bar => getGap(bar) is 1 or 2).ToList());
        }
    }

    private static bool HasSameRhythm(MelodyMotif first, MelodyMotif second) =>
        first.Notes.Select(note => note.Duration).SequenceEqual(second.Notes.Select(note => note.Duration));
}
