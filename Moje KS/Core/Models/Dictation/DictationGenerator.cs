using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <param name="Tonality">Null oznacza losową z zakresu klasy.</param>
/// <param name="Metre">Null oznacza losowe z zakresu klasy.</param>
/// <param name="WritesUpper">W dwugłosie uczeń dopisuje głos górny, a dolny ma podany.</param>
/// <param name="HasFeatures">Może mieć to, co <see cref="StudyLevel.Features"/>. Melodie do rozpoznawania tego nie mają.</param>
/// <param name="Variant">Odmiana melodii molowej. Null oznacza losową, o ile zna je klasa.</param>
public sealed record DictationRequest(
    DictationKind Kind,
    StudyLevel Level,
    Tonality? Tonality,
    Metre? Metre,
    int BarCount,
    bool Bass,
    bool IsRhythmOnly,
    bool WritesUpper = true,
    DictationSong? Song = null,
    bool HasFeatures = false,
    MinorVariant? Variant = null)
{
    /// <summary>Najniższa i najwyższa nuta; null oznacza zakres klasy.</summary>
    public (int From, int To)? Range { get; init; }

    /// <summary>Gotowe dyktando nauczyciela, z którego powstaje ćwiczenie.</summary>
    public OwnDictation? Own { get; init; }
}

/// <summary>Układa dyktanda: rytm z komórek poznanych w danej klasie, a melodię głównie krokami i dźwiękami triady, z końcem na tonice.</summary>
public sealed partial class DictationGenerator
{
    // W klasach wystarcza zwykle pierwsza próba, a najtrudniej jest o błędy w samym rytmie na 3/8, bo udaje się co piąta. Więcej prób niż
    // potrzeba kazałoby tylko dłużej czekać na wiadomość, że własny zakres ma za mało materiału
    private const int MaxAttempts = 60;
    private const int VariantCount = 3;

    // Po tylu nieudanych próbach lepiej ułożyć nowe dyktando niż szukać dalej
    private const int MaxDraws = 20;
    private const int MaxMisses = 6;

    private readonly Random _random;

    public DictationGenerator(Random? random = null) => _random = random ?? new Random();

    /// <exception cref="NoMaterialException">Własny zakres ma za mało materiału na takie dyktando.</exception>
    public Dictation Create(DictationRequest request)
    {
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            // Czasem nie da się dobrać melodii do odmiany moll, np. w dwóch taktach. Lepsza jest wtedy taka, po której jej nie znać
            if (TryCreate(request, needsVariant: attempt < MaxAttempts / 2) is { } dictation)
            {
                return dictation;
            }
        }

        throw new NoMaterialException($"Nie udało się ułożyć dyktanda: {request.Kind}.");
    }

    // Null, gdy z wylosowanej melodii nie da się zrobić układanki, błędów albo wariantów
    private Dictation? TryCreate(DictationRequest request, bool needsVariant)
    {
        if (request.Own is { } own)
        {
            return Finish(own.CreateDictation(request.Kind, request.IsRhythmOnly), request);
        }

        var level = request.Level;
        var tonality = request.Tonality ?? PickTonality(request);
        if (request.Kind == DictationKind.Song)
        {
            return CreateSong(request);
        }

        var metres = GetMetres(request.Kind, level);
        var metre = request.Metre is { } chosen && metres.Contains(chosen) ? chosen : Pick(metres);
        if (request.Kind == DictationKind.TwoVoices)
        {
            return CreateTwoVoices(request, tonality, metre);
        }

        if (request.Kind == DictationKind.FinishMelody)
        {
            return CreatePeriod(request, tonality, metre);
        }

        var upbeat = DrawsFeature(request, DictationFeature.Upbeat) ? level.GetUpbeat(metre) : 0;
        var isEven = request.Kind == DictationKind.Melody;
        var rhythm = request.Kind switch
        {
            DictationKind.Puzzle when request.IsRhythmOnly => CreateDistinctRhythm(level, metre, request.BarCount),
            DictationKind.RhythmPattern => CreateRepeatedRhythm(level, metre, request.BarCount),
            _ => CreateRhythm(level, metre, request.BarCount, isEven, durations => true, upbeat)
        };
        if (rhythm is null)
        {
            return null;
        }

        var ties = DrawsFeature(request, DictationFeature.Tie) ? ChooseTies(rhythm, metre, level, upbeat) : NoTies;
        var range = request.Range ?? level.GetRange(request.Bass);
        var variant = !tonality.IsMajor && AllowsFeature(request, DictationFeature.MinorVariants) ? request.Variant ?? Pick(MinorVariant.All) : null;
        var bars = AddPitches(rhythm, tonality, metre, range, level.Number, request.Bass, upbeat, ties, variant);
        if (variant?.IsRecognizable(tonality, bars) == false)
        {
            if (needsVariant)
            {
                return null;
            }

            variant = null;
        }

        // W moll zmienione są już stopnie VI i VII, więc obcy dźwięk jest tylko w dur
        if (tonality.IsMajor && DrawsFeature(request, DictationFeature.Alteration) && MelodyAlterations.Find(bars) is { Count: > 0 } alterations)
        {
            var (index, note) = Pick(alterations);
            bars = MelodyAlterations.Replace(bars, index, note);
        }

        return Finish(new Dictation(request.Kind, tonality, metre, request.Bass, request.IsRhythmOnly, bars) { Upbeat = upbeat, Variant = variant }, request);
    }

    // Dodaje to, czego wymaga rodzaj ćwiczenia, np. zapis z błędami. Null, gdy się nie da
    private Dictation? Finish(Dictation dictation, DictationRequest request)
    {
        var (bars, level) = (dictation.Bars, request.Level);
        return request.Kind switch
        {
            DictationKind.Puzzle => bars.Select(bar => DictationNote.Describe(bar, dictation.IsRhythmOnly)).Distinct().Count() >= GetDistinctCount(request)
                ? dictation
                : null,
            DictationKind.Errors => Math.Max(1, bars.Count / 2) is var changes && ChangeBars(dictation, level, changes, changes) is { } mistaken
                ? dictation with { Mistaken = mistaken }
                : null,
            // Melodia na dwóch dźwiękach brzmi prawie jak sam rytm
            DictationKind.RhythmPattern => bars.SelectMany(bar => bar).Select(note => note.Note.Number).Distinct().Count() > 2 ? dictation : null,
            DictationKind.Choice => CreateVariants(dictation, level) is { } variants ? dictation with { Variants = variants } : null,
            _ => dictation
        };
    }

    /// <summary>Metra, które da się rozróżnić ze słuchu. Takt 3/8 brzmi jak szybki 3/4, więc go nie ma.</summary>
    public static IReadOnlyList<Metre> PatternMetres { get; } =
        new[] { "2/4", "3/4", "4/4", "6/8" }.Select(name => Metre.All.First(metre => metre.ToString() == name)).ToList();

    /// <summary>
    /// Metra dyktanda. Same wysokości i dwugłos zapisuje się w równych wartościach, więc tylko w taktach ćwierćnutowych, także wtedy,
    /// gdy własny zakres ma same ósemkowe.
    /// </summary>
    public static IReadOnlyList<Metre> GetMetres(DictationKind kind, StudyLevel level)
    {
        if (kind is not (DictationKind.Melody or DictationKind.TwoVoices or DictationKind.RhythmPattern))
        {
            return level.Metres;
        }

        var metres = level.Metres.Where(metre => kind == DictationKind.RhythmPattern ? PatternMetres.Contains(metre) : metre.Unit == 4).ToList();
        return metres.Count > 0 ? metres : StudyLevel.Classes[0].Metres;
    }

    private Dictation CreateSong(DictationRequest request)
    {
        // Melodie są durowe
        var tonality = request.Tonality is { IsMajor: true } chosen
            ? chosen
            : Pick(EarKeys.Get(request.Level, isMajor: true));
        var song = request.Song ?? Pick(DictationSong.GetFor(request.Level));
        return new Dictation(request.Kind, tonality, song.Metre, request.Bass, request.IsRhythmOnly, song.CreateBars(tonality, request.Bass))
        {
            Title = song.Title,
            Upbeat = song.Upbeat
        };
    }

    private static readonly IReadOnlySet<(int Bar, int Index)> NoTies = new HashSet<(int, int)>();

    private Tonality PickTonality(DictationRequest request)
    {
        // Wybrana odmiana moll nie ma sensu w dur
        var minor = request.Level.Tonalities.Where(tonality => !tonality.IsMajor).ToList();
        return Pick(request.Variant is not null && minor.Count > 0 ? minor : request.Level.Tonalities);
    }

    /// <summary>Czy w takim dyktandzie może się to trafić.</summary>
    private static bool AllowsFeature(DictationRequest request, DictationFeature feature) =>
        request.HasFeatures && request.Level.Features.Contains(feature) && feature.IsIn(request.Kind, request.IsRhythmOnly);

    // Przedtakt, łuk i dźwięk zmieniony trafiają się w części dyktand, a częściej w klasie, która je poznaje, i w zakresie, do którego
    // ktoś je wybrał
    private bool DrawsFeature(DictationRequest request, DictationFeature feature)
    {
        var level = request.Level;
        // Na łuk często nie ma miejsca, np. w dwóch taktach
        return AllowsFeature(request, feature) && _random.Next(level.IsOwn || level.Number == feature.FromClass || feature == DictationFeature.Tie ? 2 : 3) == 0;
    }

    /// <summary>
    /// Nuty, od których prowadzi łuk: jedna na cztery takty. Łuk przechodzi przez kreskę taktową albo tworzy w takcie długość, której
    /// nie da się zapisać jedną nutą.
    /// </summary>
    private IReadOnlySet<(int Bar, int Index)> ChooseTies(IReadOnlyList<List<int>> rhythm, Metre metre, StudyLevel level, int upbeat)
    {
        const int barsPerTie = 4;
        const int sixteenth = EighthNote / 2;
        var isAdvanced = level.Number >= 5;
        var shortest = isAdvanced ? sixteenth : EighthNote;
        var firstBar = upbeat > 0 ? 1 : 0;
        var places = new List<(int Bar, int Index)>();
        for (var bar = firstBar; bar < rhythm.Count; bar++)
        {
            for (var index = 0; index < rhythm[bar].Count; index++)
            {
                var isLast = index == rhythm[bar].Count - 1;
                // Ostatni takt zaczyna się nową nutą, żeby było słychać zakończenie, a pierwsza nuta bywa podana
                if ((isLast && bar + 1 >= rhythm.Count - 1) || (bar == 0 && index == 0))
                {
                    continue;
                }

                var (first, second) = (rhythm[bar][index], isLast ? rhythm[bar + 1][0] : rhythm[bar][index + 1]);
                var isClear = first >= RhythmicValue.Quarter && second >= shortest && !IsTriplet(second) && (second <= first || isAdvanced);
                if (isClear && (isLast || RhythmicValue.FromDuration(first + second) is null))
                {
                    places.Add((bar, index));
                }
            }
        }

        // Dwa łuki obok siebie połączyłyby trzy nuty
        var ties = new HashSet<(int Bar, int Index)>();
        foreach (var place in Shuffle(places))
        {
            if (ties.Count < Math.Max(1, rhythm.Count / barsPerTie) && ties.All(tie => Math.Abs(tie.Bar - place.Bar) > 1))
            {
                ties.Add(place);
            }
        }

        return ties;
    }

    /// <param name="upbeat">Długość przedtaktu, który stoi wtedy przed podaną liczbą taktów.</param>
    private List<List<int>> CreateRhythm(
        StudyLevel level, Metre metre, int barCount, bool isEven, Func<IReadOnlyList<int>, bool> isAllowed, int upbeat = 0)
    {
        var bars = new List<List<int>>();
        for (var index = 0; index < barCount; index++)
        {
            var isLast = index == barCount - 1;
            if (isEven)
            {
                bars.Add(CreateEvenBar(isLast ? metre.Length - upbeat : metre.Length, isLast));
            }
            else if (isLast)
            {
                bars.Add(PickWeighted(level.GetEndings(metre, isAllowed, upbeat), ending => ending.Weight).Durations.ToList());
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

        if (upbeat > 0)
        {
            var cells = level.GetCells(metre).Where(cell => cell.Length == upbeat && cell.Durations.All(duration => duration > 0)).ToList();
            bars.Insert(0, isEven || cells.Count == 0 ? new List<int> { upbeat } : PickWeighted(cells, cell => cell.Weight).Durations.ToList());
        }

        return bars;
    }

    /// <summary>
    /// Rytm układanki: takty się nie powtarzają, dopóki starcza rytmów poznanych w klasie.
    /// W klasie 3 na 3/8 są tylko trzy różne takty, więc w dłuższej układance któryś musi wystąpić dwa razy.
    /// </summary>
    private List<List<int>> CreateDistinctRhythm(StudyLevel level, Metre metre, int barCount)
    {
        var bars = CreateRhythm(level, metre, barCount, isEven: false, durations => true);

        // Od końca, bo ostatni takt jest zakończeniem i zostaje
        for (var index = barCount - 2; index >= 0; index--)
        {
            for (var draw = 0; draw < MaxDraws && bars.Skip(index + 1).Any(bar => bar.SequenceEqual(bars[index])); draw++)
            {
                bars[index] = CreateBar(level, metre, isFirst: index == 0, durations => true);
            }
        }

        return bars;
    }

    /// <summary>W każdym takcie ten sam rytm. Null, gdy nie udało się wylosować takiego, po którym słychać, gdzie zaczyna się takt.</summary>
    private List<List<int>>? CreateRepeatedRhythm(StudyLevel level, Metre metre, int barCount)
    {
        // Triola w takcie na dwa brzmiałaby jak 6/8
        var bar = CreateBar(level, metre, isFirst: true, durations => !durations.Any(IsTriplet));
        return bar.Select(Math.Abs).Distinct().Count() > 1 && !HasEqualHalves(bar, metre) ? Enumerable.Repeat(bar, barCount).ToList() : null;
    }

    // Takt z dwóch takich samych połówek brzmi jak dwa krótsze, więc jego metrum nie dałoby się rozpoznać
    private static bool HasEqualHalves(IReadOnlyList<int> bar, Metre metre)
    {
        var position = 0;
        var count = bar.TakeWhile(duration => (position += Math.Abs(duration)) <= metre.Length / 2).Count();
        return bar.Take(count).SequenceEqual(bar.Skip(count));
    }

    // Takie same takty układanki można zamienić miejscami, ale samych powtórzeń nie byłoby po co układać
    private static int GetDistinctCount(DictationRequest request) => request.IsRhythmOnly || request.Own is not null ? Math.Min(3, request.BarCount) : request.BarCount;

    private static List<int> CreateEvenBar(int length, bool isLast)
    {
        const int quarter = RhythmicValue.Quarter;
        var beats = length / quarter;
        return !isLast ? Enumerable.Repeat(quarter, beats).ToList()
            : beats == 4 ? new List<int> { quarter, quarter, 2 * quarter }
            : new List<int> { length };
    }

    private List<int> CreateBar(StudyLevel level, Metre metre, bool isFirst, Func<IReadOnlyList<int>, bool> isAllowed)
    {
        var cells = level.GetCells(metre).Where(cell => isAllowed(cell.Durations)).ToList();
        var bar = new List<int>();
        for (var position = 0; position < metre.Length;)
        {
            var fitting = cells.Where(cell =>
                position + cell.Length <= metre.Length
                // Dłuższa komórka w 4/4 nie przechodzi przez środek taktu
                && (cell.Length <= metre.Groups[0] || metre.Length != RhythmicValue.Whole || position % HalfNote == 0)
                && (cell.Durations[0] > 0 || (bar.Count > 0 ? bar[^1] > 0 : !isFirst))).ToList();

            // Nowe wartości z tej klasy pojawiają się częściej
            var cell = PickWeighted(fitting, item => item.FromClass == level.Number && level.Number > 1 ? item.Weight * 2 : item.Weight);
            bar.AddRange(cell.Durations);
            position += cell.Length;
        }

        return bar;
    }

    private const int EighthNote = RhythmicValue.Quarter / 2;
    private const int HalfNote = 2 * RhythmicValue.Quarter;

    private sealed record Event(int Bar, int Duration, bool IsStrong);

    private IReadOnlyList<IReadOnlyList<DictationNote>> AddPitches(
        IReadOnlyList<List<int>> rhythm, Tonality tonality, Metre metre, (int From, int To) range, int level, bool bass, int upbeat,
        IReadOnlySet<(int Bar, int Index)> ties, MinorVariant? variant = null)
    {
        var events = new List<Event>();
        for (var bar = 0; bar < rhythm.Count; bar++)
        {
            var position = bar == 0 && upbeat > 0 ? metre.Length - upbeat : 0;
            for (var index = 0; index < rhythm[bar].Count; index++)
            {
                var duration = rhythm[bar][index];
                if (duration > 0 && !IsContinuation(bar, index))
                {
                    events.Add(new Event(bar, duration, metre.IsGroupBorder(position)));
                }

                position += Math.Abs(duration);
            }
        }

        var numbers = CreateMelody(events, rhythm.Count, tonality, range, level, upbeat > 0, variant);
        var next = 0;
        return rhythm.Select((bar, barIndex) => (IReadOnlyList<DictationNote>)bar
            .Select((duration, index) => duration < 0
                ? DictationNote.CreateRest(-duration, bass)
                : CreateScaleNote(tonality, IsContinuation(barIndex, index) ? numbers[next - 1] : numbers[next++], duration, variant) with
                {
                    IsTied = ties.Contains((barIndex, index))
                })
            .ToList()).ToList();

        bool IsContinuation(int bar, int index) => ties.Contains(index > 0 ? (bar, index - 1) : bar > 0 ? (bar - 1, rhythm[bar - 1].Count - 1) : (-1, -1));
    }

    // Stopnie liczone od 0 (tonika)
    private static readonly int[] TonicChord = { 0, 2, 4 };
    private static readonly int[] SubdominantChord = { 3, 5, 0 };
    private static readonly int[] DominantChord = { 4, 6, 1 };

    private static int[] GetChord(int bar, int barCount) =>
        // Przedtakt zwykle prowadzi z dominanty na tonikę
        bar < 0 ? DominantChord
        : bar == barCount - 1 ? TonicChord
        : (bar % 4, barCount) switch
        {
            (0, _) => TonicChord,
            (1, > 2) => SubdominantChord,
            (2, _) or (3, _) => DominantChord,
            _ => TonicChord
        };

    private List<int> CreateMelody(IReadOnlyList<Event> events, int barCount, Tonality tonality, (int From, int To) range, int level,
        bool hasUpbeat, MinorVariant? variant)
    {
        var firstBar = hasUpbeat ? 1 : 0;
        var pool = Enumerable.Range(range.From, range.To - range.From + 1).ToList();
        var numbers = new List<int>();
        for (var index = 0; index < events.Count; index++)
        {
            var isLast = index == events.Count - 1;
            if (index == 0 && !isLast)
            {
                numbers.Add(PickWeighted(pool, number => (GetDegree(tonality, number), hasUpbeat) switch
                {
                    (0, false) or (4, true) => 6,
                    (4, false) or (2, false) => 3,
                    (0, true) or (2, true) => 1.5,
                    _ => 0
                }));
                continue;
            }

            if (isLast)
            {
                numbers.Add(pool.Where(number => GetDegree(tonality, number) == 0)
                    .MinBy(number => numbers.Count == 0 ? 0 : Math.Abs(number - numbers[^1])));
                continue;
            }

            var chord = GetChord(events[index].Bar - firstBar, barCount - firstBar);
            numbers.Add(PickWeighted(pool, number =>
            {
                var weight = GetWeight(tonality, numbers, number, level, variant);
                if (events[index].IsStrong && chord.Contains(GetDegree(tonality, number)))
                {
                    weight *= 3;
                }

                // Stopnie, po których poznaje się odmianę moll
                if (variant?.Degrees.Contains(GetDegree(tonality, number)) == true && numbers.All(item => GetDegree(tonality, item) != GetDegree(tonality, number)))
                {
                    weight *= 3;
                }

                // Po przedtakcie słychać mocną część taktu, najlepiej na tonice
                if (hasUpbeat && events[index].Bar == 1 && events[index - 1].Bar == 0 && chord.Contains(GetDegree(tonality, number)))
                {
                    weight *= GetDegree(tonality, number) == 0 ? 4 : 2;
                }

                // Przedostatni dźwięk prowadzi do toniki: krokiem albo z dominanty
                if (index == events.Count - 2 && GetDegree(tonality, number) is not (1 or 6 or 4 or 2))
                {
                    weight *= 0.01;
                }

                return weight;
            }));
        }

        return numbers;
    }

    private static double GetWeight(Tonality tonality, IReadOnlyList<int> previous, int number, int level, MinorVariant? variant)
    {
        var last = previous[^1];
        var from = GetDegree(tonality, last);
        var to = GetDegree(tonality, number);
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

        // W odmianach naturalnej i doryckiej są inne odległości, a wszystkie zwiększone i zmniejszone byłyby trudne do zapisania
        if (variant is { Scale: not ScaleVariant.Harmonic })
        {
            weight *= variant.IsPlain(tonality, last, number) ? 1 : 0;
        }
        else
        {
            weight *= GetHarmonicWeight(tonality, from, to, level);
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

    // Podwyższony VII stopień prowadzi do toniki i ma niewygodne sąsiedztwo
    private static double GetHarmonicWeight(Tonality tonality, int from, int to, int level)
    {
        var weight = 1.0;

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
        return !tonality.IsMajor && (from, to) is (5, 6) or (6, 5) or (2, 6) or (6, 2) or (6, 1) or (6, 3) ? 0 : weight;
    }

    private static int TonicInOctave(Tonality tonality) => tonality.CreateScale(ScaleVariant.Natural, 4)[0].NumberInOctave;

    /// <summary>Stopień gamy liczony od 0.</summary>
    internal static int GetDegree(Tonality tonality, int number) => ((number + 5) % 7 - TonicInOctave(tonality) + 7) % 7;

    /// <summary>Dźwięk gamy.</summary>
    /// <param name="variant">Odmiana w tonacji molowej; null oznacza harmoniczną.</param>
    internal static DictationNote CreateScaleNote(Tonality tonality, int number, int duration, MinorVariant? variant = null)
    {
        var isRaised = !tonality.IsMajor && (variant ?? MinorVariant.Harmonic).Raised.Contains(GetDegree(tonality, number));
        return DictationNote.Create(number, isRaised ? GetRaisedSign(tonality, number) : GetKeySign(tonality, number), duration);
    }

    /// <summary>Dźwięk ze znakiem przykluczowym, bez podwyższenia VII stopnia.</summary>
    public static string GetKeySign(Tonality tonality, int number) => tonality.KeySignFor(new MusicNote(number));

    /// <summary>Stopnie gamy molowej w podanym zakresie, które mogą być podwyższone.</summary>
    /// <param name="hasVariants">Także VI stopień, podwyższony w odmianie doryckiej.</param>
    public static IEnumerable<int> GetRaisedNotes(Tonality tonality, int from, int to, bool hasVariants)
    {
        var degrees = (hasVariants ? MinorVariant.Dorian : MinorVariant.Harmonic).Raised;
        return tonality.IsMajor ? Array.Empty<int>() : Enumerable.Range(from, to - from + 1).Where(number => degrees.Contains(GetDegree(tonality, number)));
    }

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
            request.Level, metre, request.BarCount, isEven: false, durations => durations.All(duration => duration > 0 && duration % RhythmicValue.Quarter == 0));
        var upper = AddPitches(rhythm, tonality, metre, (27, 34), request.Level.Number, bass: false, upbeat: 0, NoTies);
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
        var degree = GetDegree(tonality, candidate.Note.Number);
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

    /// <summary>Zmienia losowe takty. Null, gdy zmienić można mniej taktów niż <paramref name="atLeast"/>.</summary>
    private IReadOnlyList<IReadOnlyList<DictationNote>>? ChangeBars(Dictation dictation, StudyLevel level, int atLeast, int atMost)
    {
        var bars = dictation.Bars.ToList();
        var changed = 0;

        // Każdy takt próbujemy zmienić raz. Niektórych nie da się wcale (półnuta nie ma innego rytmu z jedną nutą),
        // a powtarzanie prób zatrzymywało program na długie minuty
        // W przedtakcie jest zwykle jedna nuta, od której wszystko się liczy
        var first = dictation.Upbeat > 0 ? 1 : 0;
        foreach (var index in Shuffle(Enumerable.Range(first, bars.Count - first).ToList()))
        {
            if (changed < atMost && ChangeBar(dictation, level, index) is { } bar)
            {
                bars[index] = bar;
                changed++;
            }
        }

        return changed >= atLeast ? bars : null;
    }

    private IReadOnlyList<DictationNote>? ChangeBar(Dictation dictation, StudyLevel level, int index)
    {
        if (dictation.IsRhythmOnly)
        {
            return ChangeRhythm(dictation, level, index);
        }

        // Błędy rytmiczne w melodii program przewiduje od klasy 4
        var changesRhythm = level.Number >= 4 && _random.Next(2) == 0;
        return (changesRhythm ? ChangeRhythm(dictation, level, index) : null) ?? ChangePitch(dictation, level, index);
    }

    private IReadOnlyList<IReadOnlyList<IReadOnlyList<DictationNote>>>? CreateVariants(Dictation dictation, StudyLevel level)
    {
        // W młodszych klasach zapisy różnią się bardziej
        var changes = level.Number <= 3 ? 2 : 1;
        var variants = new List<IReadOnlyList<IReadOnlyList<DictationNote>>> { dictation.Bars };
        string Describe(IReadOnlyList<IReadOnlyList<DictationNote>> bars) =>
            string.Join("|", bars.Select(bar => DictationNote.Describe(bar, dictation.IsRhythmOnly)));

        for (var misses = 0; misses < MaxMisses && variants.Count < VariantCount; misses++)
        {
            if (ChangeBars(dictation, level, atLeast: 1, changes) is { } variant && variants.All(item => Describe(item) != Describe(variant)))
            {
                variants.Add(variant);
                misses = 0;
            }
        }

        return variants.Count == VariantCount ? Shuffle(variants) : null;
    }

    private IReadOnlyList<DictationNote>? ChangePitch(Dictation dictation, StudyLevel level, int barIndex)
    {
        var bar = dictation.Bars[barIndex];
        // Dyktando nauczyciela może wychodzić poza zakres klasy
        var numbers = dictation.Bars.SelectMany(item => item).Where(note => !note.IsRest).Select(note => note.Note.Number).ToList();
        var range = level.GetRange(dictation.Bass);
        var (from, to) = (Math.Min(range.From, numbers.Min()), Math.Max(range.To, numbers.Max()));

        // Pierwsza nuta dyktanda jest punktem oparcia, więc zostaje poprawna
        var indexes = Enumerable.Range(0, bar.Count).Where(index => !bar[index].IsRest && !(barIndex == 0 && index == 0)).ToList();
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

    private IReadOnlyList<DictationNote>? ChangeRhythm(Dictation dictation, StudyLevel level, int index)
    {
        var bar = dictation.Bars[index];
        var original = bar.Select(note => note.IsRest ? -note.Duration : note.Duration).ToList();

        // Rytmy, w których nuty zaczynają się w tych samych chwilach, różnią się tylko pauzą, a tej różnicy prawie nie słychać
        var onsets = GetOnsets(original).ToList();
        bool SoundsDifferent(List<int> rhythm) => !GetOnsets(rhythm).SequenceEqual(onsets);
        var available = FindSimilarRhythms(original, dictation.Metre, level).Where(SoundsDifferent).ToList();

        // Zapisy samego rytmu do wyboru mogą mieć różną liczbę nut. Dwie ćwierćnuty w klasie 1 nie mają innego podziału na dwie nuty
        if (dictation.Kind == DictationKind.Choice && dictation.IsRhythmOnly && available.Count < VariantCount - 1)
        {
            available.AddRange(DrawRhythms(level, dictation.Metre, isFirst: index == 0, isLast: index == dictation.Bars.Count - 1)
                .Where(SoundsDifferent));
        }

        if (available.Count == 0)
        {
            return null;
        }

        // Rytm stoi na jednej linii, więc nuty ponad liczbę dotychczasowych mogą powtarzać ostatnią wysokość
        var notes = bar.Where(note => !note.IsRest).ToList();
        var next = 0;
        return Pick(available)
            .Select(duration => duration < 0
                ? DictationNote.CreateRest(-duration, dictation.Bass)
                : notes[Math.Min(next++, notes.Count - 1)].WithDuration(duration))
            .ToList();
    }

    /// <summary>Takty, jakie generator mógłby wstawić w to miejsce.</summary>
    private IEnumerable<List<int>> DrawRhythms(StudyLevel level, Metre metre, bool isFirst, bool isLast) => isLast
        ? level.GetEndings(metre).Select(ending => ending.Durations.ToList())
        : Enumerable.Range(0, MaxDraws / 2).Select(_ => CreateBar(level, metre, isFirst, durations => true));

    /// <summary>Chwile, w których zaczynają się nuty, liczone od początku taktu.</summary>
    private static IEnumerable<int> GetOnsets(IReadOnlyList<int> rhythm)
    {
        var position = 0;
        foreach (var duration in rhythm)
        {
            if (duration > 0)
            {
                yield return position;
            }

            position += Math.Abs(duration);
        }
    }

    /// <summary>Rytmy z tą samą liczbą nut, czasem też pierwotny: zmieniona kolejność wartości albo inny podział dwóch sąsiednich.</summary>
    private IEnumerable<List<int>> FindSimilarRhythms(IReadOnlyList<int> original, Metre metre, StudyLevel level)
    {
        var values = level.GetValues(metre).Where(value => value > 0).ToHashSet();
        var candidates = new List<List<int>>();
        for (var draw = 0; draw < MaxDraws; draw++)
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

        // Triolę najłatwiej pomylić z inną grupą trzech nut
        var threes = level.GetCells(metre)
            .Where(cell => cell.Length == RhythmicValue.Quarter && cell.Durations.Count == 3 && cell.Durations.All(duration => duration > 0))
            .Select(cell => cell.Durations)
            .ToList();
        for (var index = 0; index + 3 <= original.Count; index++)
        {
            var group = original.Skip(index).Take(3).ToList();
            var isBeat = group.All(duration => duration > 0) && group.Sum() == RhythmicValue.Quarter;
            foreach (var other in threes.Where(other => isBeat && IsTriplet(group[0]) != IsTriplet(other[0])))
            {
                candidates.Add(original.Take(index).Concat(other).Concat(original.Skip(index + 3)).ToList());
            }
        }

        return candidates.DistinctBy(item => string.Join(' ', item)).Where(item => IsReadable(item, metre, level.HasSyncopation));
    }

    private static bool IsTriplet(int duration) => RhythmicValue.FromDuration(Math.Abs(duration)) is { IsTriplet: true };

    // Wartość zaczęta poza początkiem grupy nie wychodzi z niej, oprócz synkopy. Dzięki temu triola zawsze jest cała i zaczyna się z miarą
    private static bool IsReadable(IReadOnlyList<int> bar, Metre metre, bool hasSyncopation)
    {
        // Dwie ósemki z kropką w grupie trójkowej to duola, której szkoła I stopnia nie wprowadza
        const int dottedEighth = EighthNote * 3 / 2;
        if (metre.Unit == 8 && Enumerable.Range(1, bar.Count - 1).Any(index => bar[index - 1] == dottedEighth && bar[index] == dottedEighth))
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
            var isOnBeat = position == start && (length != RhythmicValue.Quarter || metre.Length != RhythmicValue.Whole || position % HalfNote == 0
                || duration <= RhythmicValue.Quarter || metre.Length - position <= HalfNote);
            var isSyncopation = hasSyncopation && length == RhythmicValue.Quarter && position % RhythmicValue.Quarter == EighthNote
                && duration == RhythmicValue.Quarter;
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
