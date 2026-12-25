using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Interwał między sąsiednimi dźwiękami melodii razem z kierunkiem.</summary>
/// <param name="Direction">1 w górę, -1 w dół, 0 w prymie.</param>
public sealed record IntervalStep(MusicInterval Interval, int Direction)
{
    public const string Tritone = "4<";
    public const string TritoneText = "4< 5>";

    private string Arrow => Direction switch { 1 => "↑", -1 => "↓", _ => string.Empty };

    /// <summary>Symbol ze strzałką, np. „3>↑”. Ze słuchu nie wiadomo, jak zapisano tryton, więc ma oba symbole.</summary>
    public string Text => (Interval.Symbol == Tritone ? TritoneText : Interval.Symbol) + Arrow;

    /// <summary>Symbol zgodny z zapisem w nutach.</summary>
    public string WrittenText => Interval.Symbol + Arrow;

    public string Name => (Interval.Symbol == Tritone ? "tryton" : Interval.FullName) + Direction switch { 1 => " w górę", -1 => " w dół", _ => string.Empty };

    /// <summary>Kwarta zwiększona i kwinta zmniejszona brzmią tak samo, więc ze słuchu są jedną odpowiedzią.</summary>
    public bool SoundsLike(IntervalStep other) => Direction == other.Direction && Interval.Semitones == other.Interval.Semitones;

    /// <summary>
    /// Dźwięk po tym interwale albo null, gdyby wymagał potrójnego znaku chromatycznego. Tryton może być kwartą albo kwintą, więc dostaje
    /// zapis zgodny z tonacją, a poza nią ten z prostszym znakiem.
    /// </summary>
    public MusicNote? MoveFrom(MusicNote note, Tonality tonality)
    {
        var spellings = Interval.Symbol == Tritone ? MusicInterval.All.Where(interval => interval.Semitones == Interval.Semitones) : new[] { Interval };
        return spellings
            .Select(interval => Direction < 0 ? interval.Below(note) : interval.Above(note))
            .OfType<MusicNote>()
            .MinBy(moved => EarKeys.Contains(tonality, moved) ? 0 : moved.ChromaticSign.StartsWith("double") ? 2 : 1);
    }

    /// <summary>Null, gdy dwóch nut nie dzieli żaden prosty interwał.</summary>
    public static IntervalStep? Between(MusicNote first, MusicNote second) =>
        MusicInterval.FindBetween(first, second) is var (interval, direction) ? new IntervalStep(interval, direction) : null;
}

/// <summary>Łańcuszek interwałów: kolejne odległości między dźwiękami krótkiej melodii.</summary>
/// <param name="Steps">O jeden mniej niż nut.</param>
public sealed record IntervalChain(Tonality Tonality, bool Bass, IReadOnlyList<MusicNote> Notes, IReadOnlyList<IntervalStep> Steps);

public sealed class IntervalChainGenerator
{
    private readonly Random _random;

    public IntervalChainGenerator(Random? random = null) => _random = random ?? new Random();

    /// <summary>Liczby interwałów do wyboru.</summary>
    public static IReadOnlyList<int> Lengths { get; } = new[] { 3, 4, 5, 6, 8 };

    public static int GetDefaultLength(StudyLevel level) => level.Number switch { <= 2 => 3, 3 => 4, 4 => 5, _ => 6 };

    /// <summary>Interwały klasy z obu kierunkami: najpierw w górę (z prymą), potem w dół.</summary>
    public static IReadOnlyList<IntervalStep> GetPalette(StudyLevel level) => level.Intervals
        .Select(interval => new IntervalStep(interval, interval.Semitones == 0 ? 0 : 1))
        .Concat(level.Intervals.Where(interval => interval.Semitones > 0).Select(interval => new IntervalStep(interval, -1)))
        .ToList();

    /// <exception cref="NoMaterialException">Interwały własnego zakresu nie wystarczają na łańcuszek.</exception>
    public IntervalChain Create(StudyLevel level, int length, bool bass)
    {
        const int maxAttempts = 100;
        var tonalities = EarKeys.Get(level);
        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            if (TryCreate(level, tonalities[_random.Next(tonalities.Count)], length, bass) is { } chain)
            {
                return chain;
            }
        }

        throw new NoMaterialException("Nie udało się ułożyć łańcuszka interwałów.");
    }

    // Null, gdy w trakcie nie ma już dokąd pójść
    private IntervalChain? TryCreate(StudyLevel level, Tonality tonality, int length, bool bass)
    {
        var palette = GetPalette(level);
        var (from, to) = level.GetRange(bass);

        // Gama naturalna: podwyższony VII stopień dawałby sekundę zwiększoną, która brzmi jak tercja mała
        var pool = Enumerable.Range(from, to - from + 1)
            .Select(number => new MusicNote(number, DictationGenerator.GetKeySign(tonality, number)))
            .ToList();
        var starts = pool.Where(note => DictationGenerator.GetDegree(tonality, note.Number) is 0 or 2 or 4).ToList();
        var notes = new List<MusicNote> { starts[_random.Next(starts.Count)] };
        var steps = new List<IntervalStep>();
        while (steps.Count < length)
        {
            var candidates = pool
                .Select(note => (Note: note, Step: IntervalStep.Between(notes[^1], note)))
                .Where(item => item.Step is { } step && palette.Any(step.SoundsLike))
                .Select(item => (item.Note, Step: item.Step!, Weight: GetWeight(notes, steps, item.Note, item.Step!)))
                .Where(item => item.Weight > 0)
                .ToList();
            if (candidates.Count == 0)
            {
                return null;
            }

            var left = _random.NextDouble() * candidates.Sum(item => item.Weight);
            var chosen = candidates.First(item => (left -= item.Weight) <= 0 || item == candidates[^1]);
            notes.Add(chosen.Note);
            steps.Add(chosen.Step);
        }

        return new IntervalChain(tonality, bass, notes, steps);
    }

    private static double GetWeight(IReadOnlyList<MusicNote> notes, IReadOnlyList<IntervalStep> steps, MusicNote note, IntervalStep step)
    {
        const int leap = 4;
        var size = step.Interval.Degrees;
        var weight = size switch { 1 => 0.5, 2 or 3 => 3, 4 or 5 => 2.4, 6 => 1.4, 7 => 0.6, _ => 1 };

        // Pryma najwyżej raz, a ten sam interwał z tym samym kierunkiem nie kilka razy z rzędu
        if (steps.Any(item => item.SoundsLike(step)))
        {
            weight *= size == 1 ? 0 : 0.35;
        }

        // Po skoku melodia zawraca, ale nie krąży między dwoma dźwiękami
        if (steps.Count > 0 && steps[^1].Interval.Degrees >= leap && steps[^1].Direction == step.Direction)
        {
            weight *= size >= leap ? 0 : 0.4;
        }

        if (notes.Count > 1 && notes[^2].Number == note.Number)
        {
            weight *= 0.3;
        }

        return weight;
    }
}

/// <summary>Melodia, w której trzeba wskazać dwie sąsiednie nuty tworzące podany interwał.</summary>
/// <param name="Pairs">Numery pierwszych nut wszystkich pasujących par.</param>
public sealed record IntervalSearch(Dictation Melody, string TargetSymbol, string TargetName, IReadOnlyList<int> Pairs)
{
    public IReadOnlyList<DictationNote> Notes { get; } = Melody.Bars.SelectMany(bar => bar).ToList();

    /// <summary>Nazwa bez wyjaśnienia, że tryton ma dwa zapisy.</summary>
    public string TargetShortName => TargetSymbol == IntervalStep.TritoneText ? "tryton" : TargetName;

    /// <summary>Interwał od nuty o podanym numerze do następnej, np. „3>↑”.</summary>
    public string Describe(int index) => MusicInterval.DescribeBetween(Notes[index].Note, Notes[index + 1].Note);

    /// <summary>Pełna nazwa tego interwału.</summary>
    public string DescribeFully(int index) =>
        MusicInterval.FindBetween(Notes[index].Note, Notes[index + 1].Note) is var (interval, _) ? interval.FullName : "inny interwał";
}

public sealed class IntervalSearchGenerator
{
    private readonly Random _random;
    private readonly DictationGenerator _melodies;
    private readonly EarDeck _deck;

    public IntervalSearchGenerator(Random? random = null)
    {
        _random = random ?? new Random();
        _melodies = new DictationGenerator(_random);
        _deck = new EarDeck(_random);
    }

    /// <summary>Pryma to po prostu dwie jednakowe nuty, więc nie ma czego szukać.</summary>
    public static IReadOnlyList<EarTopic> GetTopics(StudyLevel level) => level.Intervals
        .Where(interval => interval.Semitones > 0)
        .Select(interval => interval.Symbol == IntervalStep.Tritone
            ? new EarTopic(interval.Code, IntervalStep.TritoneText, "tryton, czyli kwarta zwiększona albo kwinta zmniejszona")
            : new EarTopic(interval.Code, interval.Symbol, interval.FullName))
        .ToList();

    public void Reset() => _deck.Reset();

    /// <exception cref="NoMaterialException">W tonacjach i na wysokościach zakresu nie ma szukanego interwału.</exception>
    public IntervalSearch Create(StudyLevel level, IReadOnlyList<string> topics, bool bass)
    {
        const int maxAttempts = 120;
        const int searchAttempts = 25;
        var code = _deck.Draw(topics);
        var topic = GetTopics(level).First(item => item.Code == code);
        var target = level.Intervals.First(interval => interval.Code == code);
        var range = level.GetRange(bass);
        var tonalities = level.Tonalities.Where(tonality => FindPairs(tonality, target, range).Any()).ToList();
        for (var attempt = 0; attempt < maxAttempts && tonalities.Count > 0; attempt++)
        {
            var melody = _melodies.Create(new DictationRequest(
                DictationKind.MelodyRhythm, level, tonalities[_random.Next(tonalities.Count)], Metre: null, BarCount: level.Number == 2 ? 2 : 4, bass,
                IsRhythmOnly: false));

            // Rzadkich interwałów nie ma w większości melodii, więc po kilkunastu próbach program sam je wstawia
            if (attempt >= searchAttempts)
            {
                melody = Plant(melody, target, range) ?? melody;
            }

            var pairs = FindPairs(melody, target);
            if (pairs.Count is >= 1 and <= 3 && melody.Bars.SelectMany(bar => bar).All(note => !note.IsRest))
            {
                return new IntervalSearch(melody, topic.Title, topic.Description, pairs);
            }
        }

        throw new NoMaterialException($"Nie udało się ułożyć melodii z interwałem {topic.Title}.");
    }

    /// <summary>Pary dźwięków gamy, które w podanym zakresie tworzą szukany interwał.</summary>
    internal static IEnumerable<(int First, int Second)> FindPairs(Tonality tonality, MusicInterval target, (int From, int To) range)
    {
        const int anyDuration = RhythmicValue.Quarter;
        var notes = Enumerable.Range(range.From, range.To - range.From + 1)
            .Select(number => DictationGenerator.CreateScaleNote(tonality, number, anyDuration).Note)
            .ToList();
        return
            from first in notes
            from second in notes
            where IsTarget(first, second, target)
            select (first.Number, second.Number);
    }

    private static IReadOnlyList<int> FindPairs(Dictation melody, MusicInterval target)
    {
        var notes = melody.Bars.SelectMany(bar => bar).ToList();
        return Enumerable.Range(0, notes.Count - 1).Where(index => IsTarget(notes[index].Note, notes[index + 1].Note, target)).ToList();
    }

    // W nutach tryton jest zapisany jako kwarta zwiększona albo kwinta zmniejszona; inne interwały trzeba czytać z zapisu
    internal static bool IsTarget(MusicNote first, MusicNote second, MusicInterval target) =>
        MusicInterval.FindBetween(first, second) is var (interval, _)
        && (interval == target || (target.Symbol == IntervalStep.Tritone && interval.Semitones == target.Semitones));

    /// <summary>Zmienia jedną nutę tak, żeby z poprzednią tworzyła szukany interwał. Null, gdy się nie da.</summary>
    private Dictation? Plant(Dictation melody, MusicInterval target, (int From, int To) range)
    {
        const int longestStep = 5;
        var notes = melody.Bars.SelectMany(bar => bar).ToList();
        var candidates = new List<(int Index, DictationNote Note)>();
        for (var index = 1; index + 1 < notes.Count; index++)
        {
            foreach (var number in Enumerable.Range(range.From, range.To - range.From + 1))
            {
                var note = DictationGenerator.CreateScaleNote(melody.Tonality, number, notes[index].Duration);
                if (IsTarget(notes[index - 1].Note, note.Note, target)
                    && Math.Abs(notes[index + 1].Note.Number - number) <= longestStep
                    && MusicInterval.FindBetween(note.Note, notes[index + 1].Note) is var (next, _) && next.Symbol != "2<")
                {
                    candidates.Add((index, note));
                }
            }
        }

        if (candidates.Count == 0)
        {
            return null;
        }

        var (changed, planted) = candidates[_random.Next(candidates.Count)];
        var position = 0;
        return melody with
        {
            Bars = melody.Bars.Select(bar => (IReadOnlyList<DictationNote>)bar.Select(note => position++ == changed ? planted : note).ToList()).ToList()
        };
    }
}

/// <summary>Rozpoznawanie interwału, którym melodia się zaczyna albo kończy; takie zadania są w testach końcowych klasy 6.</summary>
public sealed class MelodyEndsExercise : EarExercise
{
    private const string Beginning = "start";
    private const string Ending = "end";
    private const string Mixed = "any";

    private static readonly EarSettingItem[] Places =
    {
        new(Mixed, "początek i koniec"),
        new(Beginning, "tylko początek"),
        new(Ending, "tylko koniec")
    };

    private readonly DictationGenerator _melodies;
    private readonly EarDeck _deck;

    public MelodyEndsExercise(Random? random = null) : base(random)
    {
        _melodies = new DictationGenerator(Random);
        _deck = new EarDeck(Random);
    }

    public override bool HasClef => true;

    public override EarSetting GetSetting(StudyLevel level) => new("Miejsce w melodii", Places, Places[0]);

    // Tryton nie kończy melodii, a pryma i septymy zdarzają się na jej końcach rzadko, więc są dla chętnych
    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => GetIntervals(level)
        .Select(interval => new EarTopic(interval.Code, interval.Symbol, interval.FullName, interval.Degrees is not (1 or 7)))
        .ToList();

    private static IEnumerable<MusicInterval> GetIntervals(StudyLevel level) =>
        level.Intervals.Where(interval => interval.Symbol != IntervalStep.Tritone);

    public override void Reset() => _deck.Reset();

    public override EarQuestion Create(EarRequest request)
    {
        const int maxAttempts = 150;
        var intervals = GetIntervals(request.Level).Where(interval => request.Topics.Contains(interval.Code)).ToList();
        var code = _deck.Draw(intervals.Select(interval => interval.Code));
        var target = intervals.First(interval => interval.Code == code);
        var isEnding = request.Setting == Ending || (request.Setting is null or Mixed && Random.Next(2) == 0);
        var range = request.Level.GetRange(request.Bass);
        var tonalities = GetTonalities(request.Level, target, isEnding, range);
        if (tonalities.Count == 0 && request.Setting is null or Mixed)
        {
            isEnding = !isEnding;
            tonalities = GetTonalities(request.Level, target, isEnding, range);
        }

        // Rytm klas 5 i 6 odwracałby uwagę od interwału, ale własny zakres ma taki, jaki wybrał nauczyciel
        var rhythm = request.Level.IsOwn ? request.Level : StudyLevel.Classes[Math.Min(request.Level.Number, 4) - 1];
        for (var attempt = 0; attempt < maxAttempts && tonalities.Count > 0; attempt++)
        {
            var melody = _melodies.Create(new DictationRequest(
                DictationKind.MelodyRhythm, rhythm, Pick(tonalities), Metre: null, BarCount: 4, request.Bass, IsRhythmOnly: false));
            if (TryPlace(melody, target, isEnding, range) is { } bars)
            {
                return CreateQuestion(request, intervals, target, melody with { Bars = bars }, isEnding);
            }
        }

        throw new NoMaterialException($"Nie udało się ułożyć melodii z interwałem {target.Symbol} na {(isEnding ? "końcu" : "początku")}.");
    }

    /// <summary>Tonacje, w których ten interwał może stać na początku albo na końcu melodii.</summary>
    private static IReadOnlyList<Tonality> GetTonalities(StudyLevel level, MusicInterval target, bool isEnding, (int From, int To) range) =>
        EarKeys.Get(level).Where(tonality => FindPairs(tonality, target, isEnding, range).Any()).ToList();

    // Zakończenie zawsze wchodzi na tonikę, a początek ma w sobie dźwięk trójdźwięku tonicznego
    private static IEnumerable<(int First, int Second)> FindPairs(Tonality tonality, MusicInterval target, bool isEnding, (int From, int To) range)
    {
        int GetDegree(int number) => DictationGenerator.GetDegree(tonality, number);
        return IntervalSearchGenerator.FindPairs(tonality, target, range).Where(pair => isEnding
            ? GetDegree(pair.Second) == 0
            : GetDegree(pair.First) is 0 or 2 or 4 || GetDegree(pair.Second) is 0 or 2 or 4);
    }

    private static EarQuestion CreateQuestion(
        EarRequest request, IReadOnlyList<MusicInterval> intervals, MusicInterval target, Dictation melody, bool isEnding)
    {
        var notes = melody.Bars.SelectMany(bar => bar).Select(note => note.Note).ToList();
        var first = isEnding ? notes.Count - 2 : 0;
        var symbol = MusicInterval.DescribeBetween(notes[first], notes[first + 1]);
        var answers = intervals.Select(interval => new EarAnswer(interval.Code, interval.Symbol, interval.FullName) { Name = interval.FullName }).ToList();
        return new EarQuestion(
            isEnding ? "Jaki interwał kończy melodię?" : "Jaki interwał zaczyna melodię?", answers, answers.First(answer => answer.Code == target.Code),
            EarScore.CreateBars(melody.Bars, melody.Metre, request.Level.DefaultTempo + 12),
            $"Melodię {(isEnding ? "kończy" : "zaczyna")} {target.FullName} ({symbol}).")
        {
            SolutionParts = new[] { new EarPart("Sam interwał", EarScore.CreateMelody(notes.Skip(first).Take(2), step: 0.8, last: 1.2)) },
            Solution = new SheetRow[]
            {
                EarSheet.CreateRow(melody.Tonality, melody.Metre, request.Bass, melody.Bars, (note, index) => index == first
                    ? note with { Color = EarSheet.Accent, Caption = symbol, IsCaptionBetween = true }
                    : index == first + 1 ? note with { Color = EarSheet.Accent } : note)
            }
        };
    }

    /// <summary>
    /// Wstawia interwał na początku albo na końcu melodii, tak żeby łączył się z resztą. Zakończenie zawsze wchodzi na tonikę.
    /// Null, gdy ta melodia się do tego nie nadaje.
    /// </summary>
    private IReadOnlyList<IReadOnlyList<DictationNote>>? TryPlace(Dictation melody, MusicInterval target, bool isEnding, (int From, int To) range)
    {
        const int longestStep = 3;
        const int shortest = RhythmicValue.Quarter / 2;
        var notes = melody.Bars.SelectMany(bar => bar).ToList();
        var first = isEnding ? notes.Count - 2 : 0;
        if (notes.Count < 5 || notes.Skip(first).Take(2).Any(note => note.IsRest || note.Duration < shortest))
        {
            return null;
        }

        var neighbour = notes[isEnding ? first - 1 : first + 2];
        if (neighbour.IsRest)
        {
            return null;
        }

        var pairs = (
            from pair in FindPairs(melody.Tonality, target, isEnding, range)
            let start = DictationGenerator.CreateScaleNote(melody.Tonality, pair.First, notes[first].Duration)
            let end = DictationGenerator.CreateScaleNote(melody.Tonality, pair.Second, notes[first + 1].Duration)
            let inner = isEnding ? start : end
            let step = MusicInterval.FindBetween(isEnding ? neighbour.Note : inner.Note, isEnding ? inner.Note : neighbour.Note)
            where step is var (interval, _) && interval.Degrees <= longestStep && interval.Degrees > 1 && interval.Symbol != "2<"
            select (Start: start, End: end)).ToList();
        if (pairs.Count == 0)
        {
            return null;
        }

        var (chosenStart, chosenEnd) = pairs[Random.Next(pairs.Count)];
        var position = 0;
        return melody.Bars
            .Select(bar => (IReadOnlyList<DictationNote>)bar.Select(note =>
            {
                var index = position++;
                return index == first ? chosenStart : index == first + 1 ? chosenEnd : note;
            }).ToList())
            .ToList();
    }
}
