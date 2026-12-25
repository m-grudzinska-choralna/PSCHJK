using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Porządek w takcie: kreski taktowe, belki i brakujące wartości. Zasady grupowania w taktach 2/4, 3/4, 4/4, 3/8 i 6/8 wymienia podstawa
/// programowa (s. 213), a takie zadania są w testach dla szkół I stopnia. Rytmy każdej klasy są te same co w dyktandach rytmicznych.
/// </summary>
public sealed class BarExercise : TopicExercise
{
    private const int Quarter = RhythmicValue.Quarter;

    private static readonly EarTopic Lines = new("lines", "kreski taktowe", "Podziel rytm na takty");
    private static readonly EarTopic Beams = new("beams", "belki", "Połącz krótkie nuty tak, żeby było widać miary taktu");
    private static readonly EarTopic Notes = new("notes", "brak nuty", "Dopisz nutę, której brakuje w takcie");
    private static readonly EarTopic Rests = new("rests", "brak pauzy", "Dopisz pauzę, której brakuje w takcie");

    // Grupowanie jest w wymaganiach dopiero od klasy 3
    private static readonly (EarTopic Topic, int FromClass)[] Topics = { (Lines, 2), (Beams, 3), (Notes, 2), (Rests, 2) };

    private readonly DictationGenerator _rhythms;
    private readonly EarDeck _topics;
    private readonly Dictionary<string, EarDeck> _metres = new();

    public BarExercise(Random? random = null) : base(random)
    {
        _rhythms = new DictationGenerator(Random);
        _topics = new EarDeck(Random);
    }

    public override int MinTopics => 1;

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) =>
        Topics.Select(item => item.Topic with { IsSelected = item.FromClass <= level.Number }).ToList();

    public override void Reset()
    {
        _topics.Reset();
        _metres.Clear();
    }

    /// <exception cref="NoMaterialException">Z materiału zakresu nie da się ułożyć zadania na ten temat.</exception>
    public BarTask Create(EarRequest request)
    {
        // Rytm losuje się od nowa, aż będzie w nim co robić
        const int attempts = 60;
        var topic = _topics.Draw(request.Topics);
        for (var attempt = 0; attempt < attempts; attempt++)
        {
            var metre = DrawMetre(topic, request.Level);
            if ((topic == Lines.Code ? CreateLines(request.Level, metre)
                : topic == Beams.Code ? CreateBeams(request.Level, metre)
                : CreateValues(request.Level, metre, isRest: topic == Rests.Code)) is { } task)
            {
                return task;
            }
        }

        throw new NoMaterialException($"Z rytmów zakresu nie da się ułożyć zadania: {topic}.");
    }

    private Metre DrawMetre(string topic, StudyLevel level)
    {
        if (!_metres.TryGetValue(topic, out var deck))
        {
            _metres[topic] = deck = new EarDeck(Random);
        }

        var name = deck.Draw(level.Metres.Select(metre => metre.ToString()));
        return level.Metres.First(metre => metre.ToString() == name);
    }

    private IReadOnlyList<IReadOnlyList<DictationNote>> CreateRhythm(StudyLevel level, Metre metre, int count) => _rhythms.Create(new DictationRequest(
        DictationKind.Rhythm, level, Tonality: null, metre, count, Bass: false, IsRhythmOnly: true, HasFeatures: false)).Bars;

    // ---- Kreski taktowe ----

    private BarTask? CreateLines(StudyLevel level, Metre metre)
    {
        var bars = CreateRhythm(level, metre, level.Number <= 2 ? 3 : 4);

        // Gdy każdy takt wygląda tak samo, wystarczy patrzeć na powtórzenia, a nie liczyć
        if (bars.Select(bar => DictationNote.Describe(bar, rhythmOnly: true)).Distinct().Count() < 2)
        {
            return null;
        }

        var task = new BarTask(BarTaskKind.Lines, metre, bars, $"Metrum {metre}. Postaw kreski taktowe.",
                $"Licz wartości nut i pauz. Kliknij miejsce, w którym takt jest już pełny.", $"W metrum {metre} każdy takt trwa tyle co {CountBeats(metre)}.")
        {
            Asked = Lines.Title
        };

        // W 3/8 belka łączy cały takt, więc mogłoby nie być miejsc, w których kreska jest zła
        return task.Gaps.Count >= task.BarEnds.Count + 2 ? task : null;
    }

    private static string CountBeats(Metre metre) => metre.Unit == 4
        ? PolishText.Count(metre.Beats, "ćwierćnuta", "ćwierćnuty", "ćwierćnut")
        : PolishText.Count(metre.Beats, "ósemka", "ósemki", "ósemek");

    // ---- Belki ----

    private BarTask? CreateBeams(StudyLevel level, Metre metre)
    {
        // Ostatni takt kończy się długą nutą, więc nie byłoby w nim czego łączyć
        const int count = 2;
        var bars = CreateRhythm(level, metre, count + 1).Take(count).ToList();
        var joinable = BarRules.FindJoinable(bars);
        var right = BarRules.FindBeams(bars, metre).Intersect(joinable).ToList();
        if (right.Count < 2)
        {
            return null;
        }

        // Albo wszystkie nuty są osobno, albo belki idą przez granice miar
        var across = joinable.Except(right).ToList();
        var joined = across.Concat(right.Where(_ => Random.Next(3) == 0)).Order().ToList();
        var isWrong = across.Count > 0 && Random.Next(2) == 0;
        var task = new BarTask(
            BarTaskKind.Beams, metre, bars,
            $"Metrum {metre}. " + (isWrong ? "Belki są w złych miejscach. Popraw je." : "Połącz krótkie nuty belkami."),
            $"Kliknij między dwiema nutami, żeby je połączyć albo rozdzielić. Wspólną belkę mają nuty jednej {(metre.Unit == 4 ? "ćwierćnuty" : "grupy")}.",
            ExplainBeams(metre))
        {
            Asked = "grupowanie",
            Joined = isWrong ? joined : Array.Empty<int>()
        };

        // Poprawianie jednej pomyłki to za mało, a same ósemki połączone po kilka miar są dobrze
        return new BarAnswer(task).Check().Total >= 2 ? task : null;
    }

    private static string ExplainBeams(Metre metre) => metre.Unit == 8
        ? $"W metrum {metre} belka łączy nuty, które razem trwają tyle co trzy ósemki."
        : $"W metrum {metre} belka łączy nuty, które razem trwają ćwierćnutę." + (metre.Length == RhythmicValue.Whole
            ? " Same ósemki można łączyć po cztery, ale nie przez środek taktu."
            : " Same ósemki można też łączyć dalej.");

    // ---- Brakujące wartości ----

    private BarTask? CreateValues(StudyLevel level, Metre metre, bool isRest)
    {
        // Ostatni takt to często jedna długa nuta, a cały pusty takt niczego nie uczy
        const int count = 3;
        var bars = CreateRhythm(level, metre, count + 1).Take(count).ToList();
        var values = isRest ? GetRests(level, metre) : level.GetValues(metre).Where(IsPlainNote).OrderDescending().ToList();
        var blanks = new List<int>();
        var start = 0;
        for (var index = 0; index < bars.Count; index++)
        {
            var bar = bars[index];
            var possible = Enumerable.Range(0, bar.Count).Where(note => isRest ? CanBeRest(bar, note, metre, values) : values.Contains(Signed(bar[note]))).ToList();
            if (possible.Count == 0)
            {
                return null;
            }

            var blank = Pick(possible);
            if (isRest)
            {
                bars[index] = bar.Select((note, position) => position == blank ? DictationNote.CreateRest(note.Duration, bass: false) : note).ToList();
            }

            blanks.Add(start + blank);
            start += bar.Count;
        }

        // Trzy razy ta sama odpowiedź to za mało
        return bars.SelectMany(bar => bar).Where((_, index) => blanks.Contains(index)).Select(note => note.Duration).Distinct().Count() < 2 ? null
            : new BarTask(
                BarTaskKind.Values, metre, bars, $"Metrum {metre}. W każdym takcie dopisz {(isRest ? "brakującą pauzę" : "brakującą nutę")}.",
                "Policz, ile trwa reszta taktu, i wybierz wartość na dole.", $"W metrum {metre} każdy takt trwa tyle co {CountBeats(metre)}.")
            {
                Asked = isRest ? Rests.Title : Notes.Title,
                Blanks = blanks,
                Values = isRest ? values.Select(value => -value).ToList() : values
            };
    }

    private static int Signed(DictationNote note) => note.IsRest ? -note.Duration : note.Duration;

    private static bool IsPlainNote(int value) => value > 0 && RhythmicValue.FromDuration(value) is { IsTriplet: false };

    /// <summary>Pauzy do wyboru, od najdłuższej.</summary>
    private static IReadOnlyList<int> GetRests(StudyLevel level, Metre metre) =>
        new[] { 2 * Quarter, Quarter, Quarter / 2, Quarter / 4 }
            .Where(value => value < 2 * Quarter ? value > Quarter / 4 || level.Number >= 3 : metre.Unit == 4)
            .ToList();

    /// <summary>Pauza nie może zacierać miar, więc zaczyna się tam, gdzie zaczyna się jej wartość, a dwóch pauz obok siebie się nie pisze.</summary>
    private static bool CanBeRest(IReadOnlyList<DictationNote> bar, int index, Metre metre, IReadOnlyList<int> values)
    {
        var position = bar.Take(index).Sum(note => note.Duration);
        var duration = bar[index].Duration;
        return !bar[index].IsRest && values.Contains(duration)
            && !(index > 0 && bar[index - 1].IsRest) && !(index < bar.Count - 1 && bar[index + 1].IsRest)
            && (metre.Unit == 4 ? position % duration == 0 && (duration < 2 * Quarter || metre.Length == RhythmicValue.Whole)
                : duration < Quarter || metre.IsGroupBorder(position));
    }
}
