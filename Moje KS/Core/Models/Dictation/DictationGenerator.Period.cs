using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Melodia o budowie okresowej do „Dokończ melodię”: poprzednik zatrzymuje się na dominancie, a następnik zaczyna się tak samo i kończy
/// na tonice.
/// </summary>
public sealed partial class DictationGenerator
{
    /// <summary>Najkrótszy okres: dwa takty poprzednika i dwa następnika.</summary>
    public const int ShortestPeriod = 4;

    // Zawieszenie najlepiej słychać na V i II stopniu. Na VII melodia zatrzymałaby się w miejscu, które ciągnie dalej
    private static readonly int[] HalfCadence = { 1, 4 };
    private static readonly int[] FullCadence = { 0 };

    /// <summary>Null, gdy z wylosowanego rytmu nie wyszła melodia, która spełnia zasady ćwiczenia.</summary>
    private Dictation? CreatePeriod(DictationRequest request, Tonality tonality, Metre metre)
    {
        var level = request.Level;
        var half = Math.Max(ShortestPeriod, request.BarCount) / 2;
        var copied = half / 2;
        var rhythm = CreatePhraseRhythm(level, metre, half, Array.Empty<List<int>>());
        rhythm.AddRange(CreatePhraseRhythm(level, metre, half, rhythm.Take(copied).ToList()));

        var range = level.GetRange(request.Bass);
        var first = CreatePhrase(rhythm.Take(half).ToList(), Array.Empty<int>(), HalfCadence);
        if (first is null)
        {
            return null;
        }

        var start = first.Take(CountNotes(rhythm.Take(copied))).ToList();
        var second = CreatePhrase(rhythm.Skip(half).ToList(), start, FullCadence);
        if (second is null || GetWeight(tonality, first, second[0], level.Number, variant: null) == 0)
        {
            return null;
        }

        var numbers = new Queue<int>(first.Concat(second));
        var bars = rhythm.Select(bar => (IReadOnlyList<DictationNote>)bar
            .Select(duration => duration < 0
                ? DictationNote.CreateRest(-duration, request.Bass)
                : CreateScaleNote(tonality, numbers.Dequeue(), duration))
            .ToList()).ToList();
        var dictation = new Dictation(request.Kind, tonality, metre, request.Bass, IsRhythmOnly: false, bars);

        // Przykład też musi spełniać zasady, z których rozlicza się ucznia
        return ConsequentCheck.Create(dictation, bars, half).IsRight ? dictation : null;

        // Dalszy ciąg odcinka, którego początkowe dźwięki są już znane
        List<int>? CreatePhrase(IReadOnlyList<List<int>> phrase, IReadOnlyList<int> known, int[] endings)
        {
            var pool = Enumerable.Range(range.From, range.To - range.From + 1).ToList();
            var result = known.ToList();
            var count = CountNotes(phrase);
            var index = 0;
            for (var bar = 0; bar < phrase.Count; bar++)
            {
                var chord = GetPhraseChord(bar, phrase.Count, endings);
                var position = 0;
                foreach (var duration in phrase[bar])
                {
                    var isStrong = metre.IsGroupBorder(position);
                    position += Math.Abs(duration);
                    if (duration < 0 || index++ < known.Count)
                    {
                        continue;
                    }

                    double Weigh(int number)
                    {
                        var degree = GetDegree(tonality, number);
                        if (result.Count == 0)
                        {
                            return degree switch { 0 => 6, 2 or 4 => 3, _ => 0 };
                        }

                        var weight = GetWeight(tonality, result, number, level.Number, variant: null);
                        if (index == count)
                        {
                            return endings.Contains(degree) ? weight : 0;
                        }

                        // Do toniki prowadzi krok albo dominanta
                        return weight * (isStrong && chord.Contains(degree) ? 3 : 1)
                            * (index == count - 1 && endings == FullCadence && degree is not (1 or 6 or 4 or 2) ? 0.01 : 1);
                    }

                    if (pool.All(number => Weigh(number) == 0))
                    {
                        return null;
                    }

                    result.Add(PickWeighted(pool, Weigh));
                }
            }

            return result;
        }
    }

    private static int CountNotes(IEnumerable<IReadOnlyList<int>> rhythm) => rhythm.Sum(bar => bar.Count(duration => duration > 0));

    private static int[] GetPhraseChord(int bar, int barCount, int[] endings) =>
        bar == barCount - 1 ? endings == FullCadence ? TonicChord : DominantChord
        : bar == 1 ? SubdominantChord
        : bar == 2 && endings == FullCadence ? DominantChord
        : TonicChord;

    /// <summary>Rytm odcinka zakończonego długą nutą.</summary>
    /// <param name="start">Takty powtórzone z poprzednika.</param>
    private List<List<int>> CreatePhraseRhythm(StudyLevel level, Metre metre, int count, IReadOnlyList<List<int>> start) =>
        start.Concat(Enumerable.Range(start.Count, count - start.Count).Select(index => index == count - 1
            ? PickWeighted(level.GetEndings(metre), ending => ending.Weight).Durations.ToList()
            : CreateBar(level, metre, isFirst: index == 0, durations => true))).ToList();
}
