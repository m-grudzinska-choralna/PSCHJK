using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Budowanie interwałów od podanej nuty w górę i w dół.</summary>
public sealed class BuildIntervalExercise : BuildExercise
{
    private const string DiminishedFifth = "5>";

    // Interwały dla chętnych od klasy 5: półton chromatyczny i pozostałe zwiększone i zmniejszone interwały moll harmonicznej
    private static readonly string[] Extra = { "1<", "2<", "4>", "5<", "7>" };

    public BuildIntervalExercise(Random? random = null) : base(random)
    {
    }

    /// <summary>W młodszych klasach program przewiduje budowanie tylko w górę.</summary>
    public override EarSetting GetSetting(StudyLevel level) => CreateDirectionSetting(level.Number <= 3 ? Up : UpAndDown);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting)
    {
        // Ze słuchu kwarta zwiększona i kwinta zmniejszona są jednym interwałem, a w zapisie dwoma
        var known = level.Intervals
            .SelectMany(interval => interval.Symbol == IntervalStep.Tritone ? new[] { interval, Find(DiminishedFifth) } : new[] { interval })
            .OrderBy(interval => interval.Degrees)
            .ThenBy(interval => interval.Semitones)
            .ToList();
        var extra = known.Count > 0 && level.Number >= 5 ? Extra.Select(Find) : Array.Empty<MusicInterval>();
        return known.Select(interval => new EarTopic(interval.Code, interval.Symbol, interval.FullName))
            .Concat(extra.Select(interval => new EarTopic(interval.Code, interval.Symbol, interval.FullName, IsSelected: false)))
            .ToList();
    }

    private static MusicInterval Find(string symbol) => MusicInterval.All.First(interval => interval.Symbol == symbol);

    public override BuildTask Create(EarRequest request)
    {
        var code = DrawTopic(request.Topics);
        var interval = MusicInterval.All.First(item => item.Code == code);
        var direction = GetDirection(request.Setting);
        var notes = TheoryNotes.Pick(Random, request, given =>
            (direction > 0 ? interval.Above(given) : interval.Below(given)) is { } target ? new[] { given, target } : null);
        var (first, second) = (notes[0], notes[1]);
        var isPrime = interval.Semitones == 0;
        var names = $"{TheoryText.GetMarkedName(first)}–{TheoryText.GetMarkedName(second)}";
        return new BuildTask(
            $"Zbuduj od {TheoryText.GetMarkedName(first)} {TheoryText.GetAccusative(interval)} ({interval.Symbol})"
                + (isPrime ? "." : $" {Describe(direction)}."),
            "Kliknij linię albo pole obok podanej nuty. Znak dodasz przyciskiem pod nutami.",
            $"{TheoryText.Capitalize(interval.FullName)} to {names}.", Tonality.CMajor, request.Bass,
            new[] { new BuildSlot(new[] { first }) { Given = new[] { first } }, new BuildSlot(new[] { second }) { EndLine = SheetBarLine.Final } })
        {
            Playback = BuildPlayback.Harmony,
            SlotWidth = 7,
            Direction = direction,
            Explain = check => Explain(first, second, check.Slots[1].Written[0], interval, direction),
            CreateResults = check => new[]
            {
                CreateResult(
                    interval.FullName, check.IsRight,
                    check.Slots[1].Written.Select(written => MusicInterval.FindBetween(first, written)?.Interval.FullName).FirstOrDefault())
            }
        };
    }

    private static string Explain(MusicNote given, MusicNote expected, MusicNote written, MusicInterval interval, int direction)
    {
        var name = TheoryText.Capitalize(interval.FullName);
        if (interval.Degrees == 1)
        {
            return interval.Semitones == 0
                ? "Pryma czysta to powtórzona ta sama nuta."
                : $"Pryma zwiększona zostaje na tym samym miejscu. O pół tonu {(direction > 0 ? "wyżej" : "niżej")} jest dzięki znakowi.";
        }

        var steps = $"Policz stopnie {Describe(direction)}: {TheoryText.CountSteps(given, expected)}.";
        if (Math.Sign(written.Number - given.Number) == -direction)
        {
            return $"Nuta stoi {(direction > 0 ? "niżej" : "wyżej")} od podanej, a miało być {Describe(direction)}. {steps}";
        }

        var found = MusicInterval.FindBetween(given, written)?.Interval;
        if (written.MidiKey == expected.MidiKey)
        {
            return $"Brzmi tak samo, ale {(found is null ? "zapis jest inny" : $"to jest {found.FullName}")}. {steps}";
        }

        if (written.Number == expected.Number)
        {
            var size = PolishText.Count(interval.Semitones, "półton", "półtony", "półtonów");
            return $"Miejsce jest dobre, ale {(found is null ? "znak jest zły" : $"to jest {found.FullName}")}. {name} ma {size}.";
        }

        var degrees = PolishText.Count(interval.Degrees, "stopień", "stopnie", "stopni");
        return $"{(found is null ? string.Empty : $"To jest {found.FullName}. ")}{TheoryText.Capitalize(interval.Name)} obejmuje {degrees}: "
            + $"{TheoryText.CountSteps(given, expected)}.";
    }
}
