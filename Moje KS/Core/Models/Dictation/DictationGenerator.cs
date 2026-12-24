using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <param name="Tonality">Null oznacza losową z zakresu klasy.</param>
/// <param name="Metre">Null oznacza losowe z zakresu klasy.</param>
/// <param name="WritesUpper">W dwugłosie uczeń dopisuje głos górny, a dolny ma podany.</param>
public sealed record DictationRequest(
    DictationKind Kind,
    DictationLevel Level,
    Tonality? Tonality,
    Metre? Metre,
    int BarCount,
    bool Bass,
    bool IsRhythmOnly,
    bool WritesUpper = true,
    DictationSong? Song = null);

/// <summary>Układa dyktanda: rytm z komórek poznanych w danej klasie, a melodię głównie krokami i dźwiękami triady, z końcem na tonice.</summary>
public sealed class DictationGenerator
{
    private const int MaxAttempts = 200;
    private const int VariantCount = 3;

    private readonly Random _random;

    public DictationGenerator(Random? random = null) => _random = random ?? new Random();

    public Dictation Create(DictationRequest request)
    {
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            if (TryCreate(request) is { } dictation)
            {
                return dictation;
            }
        }

        throw new InvalidOperationException($"Nie udało się ułożyć dyktanda: {request.Kind}.");
    }

    // Null, gdy z wylosowanej melodii nie da się zrobić układanki, błędów albo wariantów
    private Dictation? TryCreate(DictationRequest request)
    {
        var level = request.Level;
        var tonality = request.Tonality ?? Pick(level.Tonalities);
        if (request.Kind == DictationKind.Song)
        {
            return CreateSong(request);
        }

        var metres = level.Metres.Where(metre => IsMetreAvailable(request.Kind, metre)).ToList();
        var metre = request.Metre is { } chosen && metres.Contains(chosen) ? chosen : Pick(metres);
        if (request.Kind == DictationKind.TwoVoices)
        {
            return CreateTwoVoices(request, tonality, metre);
        }

        var isEven = request.Kind == DictationKind.Melody;
        var rhythm = CreateRhythm(level, metre, request.BarCount, isEven, cell => true);
        var range = level.GetRange(request.Bass);
        var bars = AddPitches(rhythm, tonality, metre, range, level.Number, request.Bass);
        var dictation = new Dictation(request.Kind, tonality, metre, request.Bass, request.IsRhythmOnly, bars);
        return request.Kind switch
        {
            DictationKind.Puzzle => bars.Select(bar => DictationNote.Describe(bar, request.IsRhythmOnly)).Distinct().Count() == bars.Count
                ? dictation
                : null,
            DictationKind.Errors => CreateMistaken(dictation, level, changes: Math.Max(1, bars.Count / 2)) is { } mistaken
                ? dictation with { Mistaken = mistaken }
                : null,
            DictationKind.Choice => CreateVariants(dictation, level) is { } variants ? dictation with { Variants = variants } : null,
            _ => dictation
        };
    }

    /// <summary>Same wysokości i dwugłos zapisuje się w równych wartościach, więc tylko w taktach ćwierćnutowych.</summary>
    public static bool IsMetreAvailable(DictationKind kind, Metre metre) =>
        kind is not (DictationKind.Melody or DictationKind.TwoVoices) || metre.Unit == 4;

    private Dictation CreateSong(DictationRequest request)
    {
        // Melodie są durowe
        var tonality = request.Tonality is { IsMajor: true } chosen
            ? chosen
            : Pick(request.Level.Tonalities.Where(item => item.IsMajor).ToList());
        var song = request.Song ?? Pick(DictationSong.All.Where(item => item.FromClass <= request.Level.Number).ToList());
        return new Dictation(request.Kind, tonality, song.Metre, request.Bass, request.IsRhythmOnly, song.CreateBars(tonality, request.Bass))
        {
            Title = song.Title
        };
    }

    private List<List<int>> CreateRhythm(DictationLevel level, Metre metre, int barCount, bool isEven, Func<RhythmCell, bool> isAllowed)
    {
        var bars = new List<List<int>>();
        for (var index = 0; index < barCount; index++)
        {
            var isLast = index == barCount - 1;
            if (isEven)
            {
                bars.Add(CreateEvenBar(metre, isLast));
            }
            else if (isLast)
            {
                var endings = level.GetEndings(metre).Where(isAllowed).ToList();
                bars.Add(PickWeighted(endings, cell => cell.Weight).Durations.ToList());
            }
            else if (barCount >= 4 && index == barCount / 2 && _random.Next(2) == 0)
            {
                // Następnik zaczyna się często tym samym rytmem co poprzednik
                bars.Add(bars[0].ToList());
            }
            else
            {
                bars.Add(CreateBar(level, metre, isFirst: index == 0, isAllowed));
            }
        }

        return bars;
    }

    private static List<int> CreateEvenBar(Metre metre, bool isLast)
    {
        const int quarter = 16;
        var beats = metre.Length / quarter;
        return !isLast ? Enumerable.Repeat(quarter, beats).ToList()
            : beats == 4 ? new List<int> { quarter, quarter, 2 * quarter }
            : new List<int> { metre.Length };
    }

    private List<int> CreateBar(DictationLevel level, Metre metre, bool isFirst, Func<RhythmCell, bool> isAllowed)
    {
        var cells = level.GetCells(metre).Where(isAllowed).ToList();
        var bar = new List<int>();
        for (var position = 0; position < metre.Length;)
        {
            var fitting = cells.Where(cell =>
                position + cell.Length <= metre.Length
                // Dłuższa komórka w 4/4 nie przechodzi przez środek taktu
                && (cell.Length <= metre.Groups[0] || metre.Length != 64 || position % 32 == 0)
                && (cell.Durations[0] > 0 || (bar.Count > 0 ? bar[^1] > 0 : !isFirst))).ToList();

            // Nowe wartości z tej klasy pojawiają się częściej
            var cell = PickWeighted(fitting, item => item.FromClass == level.Number && level.Number > 1 ? item.Weight * 2 : item.Weight);
            bar.AddRange(cell.Durations);
            position += cell.Length;
        }

        return bar;
    }

    private sealed record Event(int Bar, int Duration, bool IsStrong);

    private IReadOnlyList<IReadOnlyList<DictationNote>> AddPitches(
        IReadOnlyList<List<int>> rhythm, Tonality tonality, Metre metre, (int From, int To) range, int level, bool bass)
    {
        var events = new List<Event>();
        for (var bar = 0; bar < rhythm.Count; bar++)
        {
            var position = 0;
            foreach (var duration in rhythm[bar])
            {
                if (duration > 0)
                {
                    events.Add(new Event(bar, duration, metre.IsGroupBorder(position)));
                }

                position += Math.Abs(duration);
            }
        }

        var numbers = CreateMelody(events, rhythm.Count, tonality, range, level);
        var next = 0;
        return rhythm.Select(bar => (IReadOnlyList<DictationNote>)bar
            .Select(duration => duration < 0
                ? DictationNote.CreateRest(-duration, bass)
                : CreateScaleNote(tonality, numbers[next++], duration))
            .ToList()).ToList();
    }

    // Stopnie liczone od 0 (tonika)
    private static readonly int[] TonicChord = { 0, 2, 4 };
    private static readonly int[] SubdominantChord = { 3, 5, 0 };
    private static readonly int[] DominantChord = { 4, 6, 1 };

    private static int[] GetChord(int bar, int barCount) =>
        bar == barCount - 1 ? TonicChord
        : (bar % 4, barCount) switch
        {
            (0, _) => TonicChord,
            (1, > 2) => SubdominantChord,
            (2, _) or (3, _) => DominantChord,
            _ => TonicChord
        };

    private List<int> CreateMelody(IReadOnlyList<Event> events, int barCount, Tonality tonality, (int From, int To) range, int level)
    {
        var pool = Enumerable.Range(range.From, range.To - range.From + 1).ToList();
        var numbers = new List<int>();
        for (var index = 0; index < events.Count; index++)
        {
            var isLast = index == events.Count - 1;
            if (index == 0 && !isLast)
            {
                numbers.Add(PickWeighted(pool, number => Degree(tonality, number) switch { 0 => 6, 4 => 3, 2 => 3, _ => 0 }));
                continue;
            }

            if (isLast)
            {
                numbers.Add(pool.Where(number => Degree(tonality, number) == 0)
                    .MinBy(number => numbers.Count == 0 ? 0 : Math.Abs(number - numbers[^1])));
                continue;
            }

            var chord = GetChord(events[index].Bar, barCount);
            numbers.Add(PickWeighted(pool, number =>
            {
                var weight = GetWeight(tonality, numbers, number, level);
                if (events[index].IsStrong && chord.Contains(Degree(tonality, number)))
                {
                    weight *= 3;
                }

                // Przedostatni dźwięk prowadzi do toniki: krokiem albo z dominanty
                if (index == events.Count - 2 && Degree(tonality, number) is not (1 or 6 or 4 or 2))
                {
                    weight *= 0.01;
                }

                return weight;
            }));
        }

        return numbers;
    }

    private static double GetWeight(Tonality tonality, IReadOnlyList<int> previous, int number, int level)
    {
        var last = previous[^1];
        var from = Degree(tonality, last);
        var to = Degree(tonality, number);
        var step = number - last;
        var size = Math.Abs(step);
        var isRepeatedTwice = previous.Count > 1 && previous[^2] == last;
        var weight = size switch
        {
            0 => isRepeatedTwice ? 0.05 : 1.2,
            1 => 5,
            2 => 2.5,
            3 when level >= 2 => 1,
            4 when level >= 3 => 0.8,
            4 when from == 0 || to == 0 => 0.6,
            5 when level >= 5 => 0.4,
            7 when level >= 4 => 0.3,
            _ => 0
        };

        // Kwarty i dalsze skoki są między dźwiękami triady toniki albo z dominanty na tonikę
        if (size >= 3 && !(TonicChord.Contains(from) && TonicChord.Contains(to)))
        {
            weight *= level >= 5 ? 0.3 : 0.05;
        }

        // Tryton między IV a VII stopniem, a w tonacji molowej także między II a VI
        if ((from, to) is (3, 6) or (6, 3) || (!tonality.IsMajor && (from, to) is (1, 5) or (5, 1)))
        {
            weight *= level >= 5 ? 0.1 : 0;
        }

        if (from == 6 && to != 0)
        {
            weight *= 0.15;
        }

        // W odmianie harmonicznej między VI a podwyższonym VII stopniem jest sekunda zwiększona
        if (!tonality.IsMajor && (from, to) is (5, 6) or (6, 5) or (2, 6) or (6, 2) or (6, 1) or (6, 3))
        {
            return 0;
        }

        if (previous.Count > 1)
        {
            // Po skoku melodia zawraca
            var previousStep = last - previous[^2];
            if (Math.Abs(previousStep) >= 3)
            {
                weight *= Math.Sign(step) == Math.Sign(previousStep) ? 0.05 : size == 1 ? 3 : 1;
            }
        }

        return weight;
    }

    private static int TonicInOctave(Tonality tonality) => tonality.CreateScale(ScaleVariant.Natural, 4)[0].NumberInOctave;

    /// <summary>Stopień gamy liczony od 0.</summary>
    private static int Degree(Tonality tonality, int number) => ((number + 5) % 7 - TonicInOctave(tonality) + 7) % 7;

    /// <summary>Dźwięk gamy; w tonacji molowej VII stopień jest podwyższony (odmiana harmoniczna).</summary>
    internal static DictationNote CreateScaleNote(Tonality tonality, int number, int duration)
    {
        var isLeading = !tonality.IsMajor && Degree(tonality, number) == 6;
        return DictationNote.Create(number, isLeading ? GetRaisedSign(tonality, number) : GetKeySign(tonality, number), duration);
    }

    /// <summary>Dźwięk ze znakiem przykluczowym, bez podwyższenia VII stopnia.</summary>
    public static string GetKeySign(Tonality tonality, int number) => tonality.KeySignFor(new MusicNote(number));

    /// <summary>Podwyższony VII stopień gamy molowej w podanym zakresie.</summary>
    public static IEnumerable<int> GetLeadingNotes(Tonality tonality, int from, int to) =>
        tonality.IsMajor ? Array.Empty<int>() : Enumerable.Range(from, to - from + 1).Where(number => Degree(tonality, number) == 6);

    public static string GetRaisedSign(Tonality tonality, int number) => GetKeySign(tonality, number) switch
    {
        "bemol" => "none",
        "krzyzyk" => "double-sharp",
        _ => "sharp"
    };

    private Dictation? CreateTwoVoices(DictationRequest request, Tonality tonality, Metre metre)
    {
        // Oba głosy mają ten sam rytm (nota przeciw nocie), bez wartości krótszych od ćwierćnuty
        var rhythm = CreateRhythm(
            request.Level, metre, request.BarCount, isEven: false, cell => cell.Durations.All(duration => duration is 16 or 32 or 48 or 64));
        var upper = AddPitches(rhythm, tonality, metre, (27, 34), request.Level.Number, bass: false);
        var lowerRange = request.Bass ? (From: 12, To: 23) : (From: 20, To: 27);
        var pool = Enumerable.Range(lowerRange.From, lowerRange.To - lowerRange.From + 1).ToList();
        var melody = upper.SelectMany(bar => bar).ToList();
        var lower = new List<DictationNote>();
        foreach (var (note, index) in melody.Select((note, index) => (note, index)))
        {
            var candidates = pool
                .Select(number => CreateScaleNote(tonality, number, note.Duration))
                .Select(item => (Note: item, Weight: GetVoiceWeight(tonality, melody, lower, item, index)))
                .Where(item => item.Weight > 0)
                .ToList();
            if (candidates.Count == 0)
            {
                return null;
            }

            lower.Add(PickWeighted(candidates, item => item.Weight).Note);
        }

        var next = 0;
        var lowerBars = rhythm
            .Select(bar => (IReadOnlyList<DictationNote>)bar.Select(_ => lower[next++]).ToList())
            .ToList();
        return request.WritesUpper
            ? new Dictation(request.Kind, tonality, metre, Bass: false, IsRhythmOnly: false, upper)
            {
                GivenVoice = new DictationVoice(request.Bass, IsUpper: false, lowerBars)
            }
            : new Dictation(request.Kind, tonality, metre, request.Bass, IsRhythmOnly: false, lowerBars)
            {
                GivenVoice = new DictationVoice(Bass: false, IsUpper: true, upper)
            };
    }

    // Głosy tworzą konsonanse, bez równoległych kwint i oktaw; na końcu jest oktawa albo pryma toniki
    private static double GetVoiceWeight(
        Tonality tonality, IReadOnlyList<DictationNote> upper, IReadOnlyList<DictationNote> lower, DictationNote candidate, int index)
    {
        var degree = Degree(tonality, candidate.Note.Number);
        if (index == upper.Count - 1 && degree != 0)
        {
            return 0;
        }

        int GetInterval(DictationNote high, DictationNote low) => (high.Note.Number - low.Note.Number) % 7;
        var distance = upper[index].Note.Number - candidate.Note.Number;
        var interval = distance % 7;
        var semitones = (upper[index].Note.MidiKey - candidate.Note.MidiKey) % 12;
        if (distance < 2 || interval is not (0 or 2 or 4 or 5) || semitones is not (0 or 3 or 4 or 7 or 8 or 9) || (interval == 4 && semitones != 7))
        {
            return 0;
        }

        var weight = interval switch { 2 => 5.0, 5 => 4, 0 => 1, _ => 1.5 };
        if (interval == 0 && degree == 6)
        {
            return 0;
        }

        if (index == 0)
        {
            return degree == 0 ? weight * 6 : weight;
        }

        var step = candidate.Note.Number - lower[^1].Note.Number;
        var upperStep = upper[index].Note.Number - upper[index - 1].Note.Number;
        if (interval is 0 or 4 && step != 0 && GetInterval(upper[index - 1], lower[^1]) == interval)
        {
            return 0;
        }

        // W molowej odmianie harmonicznej głos nie robi sekundy zwiększonej
        if (!tonality.IsMajor && Math.Abs(step) == 1 && Math.Abs(candidate.Note.MidiKey - lower[^1].Note.MidiKey) > 2)
        {
            return 0;
        }

        weight *= Math.Abs(step) switch { 0 => 1, 1 => 5, 2 => 2.5, 3 or 4 => 1, 7 => 0.3, _ => 0.1 };
        return Math.Sign(step) == -Math.Sign(upperStep) ? weight * 1.5 : weight;
    }

    private IReadOnlyList<IReadOnlyList<DictationNote>>? CreateMistaken(Dictation dictation, DictationLevel level, int changes)
    {
        var bars = dictation.Bars;
        var changed = new HashSet<int>();
        for (var attempt = 0; attempt < MaxAttempts && changed.Count < changes; attempt++)
        {
            var index = _random.Next(bars.Count);
            if (changed.Contains(index))
            {
                continue;
            }

            // Błędy rytmiczne w melodii program przewiduje od klasy 4
            var changesRhythm = dictation.IsRhythmOnly || (level.Number >= 4 && _random.Next(2) == 0);
            var bar = changesRhythm ? ChangeRhythm(dictation, bars[index], level) : ChangePitch(dictation, bars[index], level, isFirstBar: index == 0);
            if (bar is not null)
            {
                bars = bars.Select((item, position) => position == index ? bar : item).ToList();
                changed.Add(index);
            }
        }

        return changed.Count == changes ? bars : null;
    }

    private IReadOnlyList<IReadOnlyList<IReadOnlyList<DictationNote>>>? CreateVariants(Dictation dictation, DictationLevel level)
    {
        var variants = new List<IReadOnlyList<IReadOnlyList<DictationNote>>> { dictation.Bars };
        string Describe(IReadOnlyList<IReadOnlyList<DictationNote>> bars) =>
            string.Join("|", bars.Select(bar => DictationNote.Describe(bar, dictation.IsRhythmOnly)));

        for (var attempt = 0; attempt < MaxAttempts && variants.Count < VariantCount; attempt++)
        {
            // W młodszych klasach zapisy różnią się bardziej
            var changes = level.Number <= 3 ? Math.Min(2, dictation.Bars.Count) : 1;
            if (CreateMistaken(dictation, level, changes) is { } variant && variants.All(item => Describe(item) != Describe(variant)))
            {
                variants.Add(variant);
            }
        }

        return variants.Count == VariantCount ? Shuffle(variants) : null;
    }

    private IReadOnlyList<DictationNote>? ChangePitch(Dictation dictation, IReadOnlyList<DictationNote> bar, DictationLevel level, bool isFirstBar)
    {
        var (from, to) = level.GetRange(dictation.Bass);

        // Pierwsza nuta dyktanda jest punktem oparcia, więc zostaje poprawna
        var indexes = Enumerable.Range(0, bar.Count).Where(index => !bar[index].IsRest && !(isFirstBar && index == 0)).ToList();
        if (indexes.Count == 0)
        {
            return null;
        }

        var changed = Pick(indexes);
        var number = bar[changed].Note.Number;
        var candidates = new[] { -2, -1, 1, 2 }.Select(step => number + step).Where(item => item >= from && item <= to).ToList();
        var note = CreateScaleNote(dictation.Tonality, Pick(candidates), bar[changed].Duration);
        return bar.Select((item, index) => index == changed ? note : item).ToList();
    }

    /// <summary>Inny rytm z tą samą liczbą nut: zmieniona kolejność wartości albo inny podział dwóch sąsiednich.</summary>
    private IReadOnlyList<DictationNote>? ChangeRhythm(Dictation dictation, IReadOnlyList<DictationNote> bar, DictationLevel level)
    {
        var original = bar.Select(note => note.IsRest ? -note.Duration : note.Duration).ToList();
        var values = level.GetValues(dictation.Metre).Where(value => value > 0).ToHashSet();
        var candidates = new List<List<int>>();
        for (var attempt = 0; attempt < 20; attempt++)
        {
            candidates.Add(Shuffle(original).ToList());
        }

        for (var index = 0; index + 1 < original.Count; index++)
        {
            var (first, second) = (original[index], original[index + 1]);
            foreach (var value in values.Where(value => first > 0 && second > 0 && value != first && values.Contains(first + second - value)))
            {
                var split = original.ToList();
                split[index] = value;
                split[index + 1] = first + second - value;
                candidates.Add(split);
            }
        }

        var available = candidates.Where(item => !item.SequenceEqual(original) && IsReadable(item, dictation.Metre, level.Number)).ToList();
        if (available.Count == 0)
        {
            return null;
        }

        var pitches = new Queue<DictationNote>(bar.Where(note => !note.IsRest));
        return Pick(available)
            .Select(duration => duration < 0 ? DictationNote.CreateRest(-duration, dictation.Bass) : pitches.Dequeue().WithDuration(duration))
            .ToList();
    }

    // Wartość zaczęta poza początkiem grupy nie wychodzi z niej, oprócz synkopy od klasy 4
    private static bool IsReadable(IReadOnlyList<int> bar, Metre metre, int level)
    {
        // Dwie ósemki z kropką w grupie trójkowej to duola, której szkoła I stopnia nie wprowadza
        if (metre.Unit == 8 && Enumerable.Range(1, bar.Count - 1).Any(index => bar[index - 1] == 12 && bar[index] == 12))
        {
            return false;
        }

        var position = 0;
        var isRest = true;
        foreach (var value in bar)
        {
            var duration = Math.Abs(value);
            var (start, length) = metre.GetGroup(position);
            var isInside = position + duration <= start + length;
            var isOnBeat = position == start && (length == 24 || metre.Length != 64 || position % 32 == 0 || duration <= 16 || metre.Length - position <= 32);
            var isSyncopation = level >= 4 && length == 16 && position % 16 == 8 && duration == 16;
            if (!(isInside || isOnBeat || isSyncopation) || (value < 0 && isRest))
            {
                return false;
            }

            isRest = value < 0;
            position += duration;
        }

        return true;
    }

    private T Pick<T>(IReadOnlyList<T> items) => items[_random.Next(items.Count)];

    private T PickWeighted<T>(IReadOnlyList<T> items, Func<T, double> getWeight)
    {
        var weights = items.Select(getWeight).ToList();
        var left = _random.NextDouble() * weights.Sum();
        for (var index = 0; index < items.Count; index++)
        {
            left -= weights[index];
            if (left < 0)
            {
                return items[index];
            }
        }

        return items[weights.LastIndexOf(weights.Max())];
    }

    public IReadOnlyList<T> Shuffle<T>(IReadOnlyList<T> items)
    {
        var result = items.ToArray();
        _random.Shuffle(result);
        return result;
    }
}
