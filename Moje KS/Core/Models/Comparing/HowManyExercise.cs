using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Liczenie, ile razy w melodii jest podany interwał albo ile razy wśród akordów podany trójdźwięk.</summary>
public sealed class HowManyExercise : EarExercise
{
    private const string InMelody = "melody";
    private const string AmongChords = "chords";

    private static readonly EarSettingItem[] Sources =
    {
        new(InMelody, "interwały w melodii"),
        new(AmongChords, "akordy")
    };

    private readonly EarDeck _topics;
    private readonly EarDeck _counts;

    public HowManyExercise(Random? random = null) : base(random)
    {
        _topics = new EarDeck(Random);
        _counts = new EarDeck(Random);
    }

    /// <summary>Inne interwały i akordy, wśród których ukryty jest podany, nie muszą być zaznaczone.</summary>
    public override int MinTopics => 1;

    public override bool HasClef => true;

    public override EarSetting GetSetting(StudyLevel level) => new("Liczę", Sources, Sources[0]);

    /// <summary>Bez prymy, bo to po prostu powtórzona nuta, i bez przewrotów, bo nie byłoby jasne, czy też się liczą.</summary>
    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => setting == AmongChords
        ? ExampleMaterial.Chords.GetTopics(level).Where(topic => TheoryChords.Get(topic.Code).Inversion == 0).ToList()
        : IntervalSearchGenerator.GetTopics(level);

    public override void Reset()
    {
        _topics.Reset();
        _counts.Reset();
    }

    public override EarQuestion Create(EarRequest request)
    {
        var code = _topics.Draw(request.Topics);
        var answers = Enumerable.Range(1, request.Level.Number <= 3 ? 3 : 4)
            .Select(number => new EarAnswer(number.ToString(CultureInfo.InvariantCulture), number.ToString(CultureInfo.InvariantCulture), number == 1 ? "raz" : "razy")
            {
                Name = string.Empty
            })
            .ToList();
        var count = int.Parse(_counts.Draw(answers.Select(answer => answer.Code)), CultureInfo.InvariantCulture);
        return request.Setting == AmongChords
            ? CreateChordQuestion(request, code, answers, count)
            : CreateMelodyQuestion(request, code, answers, count);
    }

    private static string Describe(string name, int count) => $"{TheoryText.Capitalize(name)} jest tu {PolishText.Count(count, "raz", "razy", "razy")}.";

    // ---- Akordy ----

    private EarQuestion CreateChordQuestion(EarRequest request, string code, IReadOnlyList<EarAnswer> answers, int count)
    {
        const double pause = 0.2;
        var chord = TheoryChords.Get(code);

        // Z jednym akordem w zakresie nie byłoby wśród czego szukać, więc dochodzą te, które klasa już zna
        var others = request.Level.Chords.Concat(HarmonyAnswer.AllChords.Where(other => other.FromClass <= Math.Max(3, request.Level.Number)))
            .Where(other => other.Inversion == 0 && other != chord)
            .Distinct()
            .Take(Math.Max(1, request.Level.Chords.Count(other => other.Inversion == 0 && other != chord)))
            .ToList();
        var codes = Enumerable.Range(0, answers.Count + 1).Select(index => index < count ? code : Pick(others).Code).ToArray();
        Random.Shuffle(codes);
        var examples = ExampleMaterial.Chords.Create(Random, request, codes, isSameStart: false, HarmonyPlayback.Together);
        const double width = 7;
        return new EarQuestion(
            $"Posłuchaj akordów. Ile razy jest wśród nich {TheoryChords.GetName(chord)}?", answers, answers[count - 1],
            EarScore.Join(pause, examples.Select(example => example.Score).ToArray()), Describe(TheoryChords.GetName(chord), count))
        {
            Asked = chord.Name,
            Solution = ExampleMaterial.Chords.CreateSheet(request, Tonality.CMajor, examples.SelectMany(example => example.CreateSlots(
                width, example.Symbol, _ => example.Topic.Code == code ? EarSheet.Accent : null)).ToList(), examples)
        };
    }

    // ---- Interwały w melodii ----

    private EarQuestion CreateMelodyQuestion(EarRequest request, string code, IReadOnlyList<EarAnswer> answers, int count)
    {
        const int maxAttempts = 300;
        var target = request.Level.Intervals.First(interval => interval.Code == code);
        var isTritone = target.Symbol == IntervalStep.Tritone;
        var (name, symbol) = isTritone ? ("tryton", IntervalStep.TritoneText) : (target.FullName, target.Symbol);
        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var tonality = Pick(EarKeys.Get(request.Level));
            if (TryCreateMelody(request, tonality, target, count, stepCount: answers.Count * 2) is not { } notes)
            {
                continue;
            }

            var steps = notes.Zip(notes.Skip(1), (first, second) => IntervalStep.Between(first, second)!).ToList();
            bool IsTarget(int index) => index >= 0 && index < steps.Count && steps[index].Interval.Semitones == target.Semitones;
            return new EarQuestion(
                $"Posłuchaj melodii. Ile razy jest w niej {name} ({symbol}), w górę albo w dół?", answers, answers[count - 1],
                EarScore.CreateMelody(notes, step: 0.6, last: 1.2), Describe($"{name} ({symbol})", count))
            {
                Asked = name,
                Solution = new SheetRow[]
                {
                    EarSheet.CreateRow(tonality, request.Bass, notes.Select((note, index) => new SheetNote(
                        note, IsTarget(index) ? steps[index].WrittenText : string.Empty,
                        Color: IsTarget(index) || IsTarget(index - 1) ? EarSheet.Accent : null, IsCaptionBetween: true)).ToList())
                }
            };
        }

        throw new NoMaterialException($"Nie udało się ułożyć melodii z interwałem {symbol}.");
    }

    /// <summary>Melodia z równych nut, w której podany interwał jest dokładnie tyle razy. Null, gdy w trakcie nie ma dokąd pójść.</summary>
    private IReadOnlyList<MusicNote>? TryCreateMelody(EarRequest request, Tonality tonality, MusicInterval target, int count, int stepCount)
    {
        var (from, to) = request.Level.GetRange(request.Bass);

        // Gama naturalna: podwyższony VII stopień dawałby sekundę zwiększoną, która brzmi jak tercja mała
        var pool = Enumerable.Range(from, to - from + 1)
            .Select(number => new MusicNote(number, DictationGenerator.GetKeySign(tonality, number)))
            .ToList();
        var places = Enumerable.Range(0, stepCount).ToArray();
        Random.Shuffle(places);
        var isTarget = places.Take(count).ToHashSet();
        var notes = new List<MusicNote> { Pick(pool.Where(note => DictationGenerator.GetDegree(tonality, note.Number) is 0 or 2 or 4).ToList()) };
        for (var place = 0; place < stepCount; place++)
        {
            var candidates = pool
                .Select(note => (Note: note, Step: IntervalStep.Between(notes[^1], note)))
                .Where(item => item.Step is { } step && isTarget.Contains(place) == (step.Interval.Semitones == target.Semitones))
                .Select(item => (item.Note, Weight: isTarget.Contains(place) ? 1 : GetWeight(request.Level, item.Step!.Interval)))
                .Select(item => (item.Note, Weight: notes.Count > 1 && notes[^2].Number == item.Note.Number ? item.Weight * 0.2 : item.Weight))
                .Where(item => item.Weight > 0)
                .ToList();
            if (candidates.Count == 0)
            {
                return null;
            }

            var left = Random.NextDouble() * candidates.Sum(item => item.Weight);
            notes.Add(candidates.First(item => (left -= item.Weight) <= 0 || item == candidates[^1]).Note);
        }

        return notes;
    }

    /// <summary>Pozostałe odległości to głównie sekundy i tercje, a większe tylko wtedy, gdy uczeń już je zna.</summary>
    private static double GetWeight(StudyLevel level, MusicInterval interval) => interval.Degrees switch
    {
        1 => 0,
        2 => 3,
        3 => 2.5,
        _ when !level.Intervals.Any(known => known.Semitones == interval.Semitones) => 0,
        4 or 5 => 1.5,
        _ => 0.5
    };
}
