using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Cechy usłyszanej melodii: kierunek, powtórzenie, metrum i tryb, a w klasach 5–6 także dźwięki chromatycznie zmienione
/// i progresje, które podstawa programowa każe rozpoznawać ze słuchu.
/// </summary>
public sealed class MelodyFeatureExercise : EarExercise
{
    private const int Quarter = RhythmicValue.Quarter;

    /// <param name="FromClass">Klasa, od której cecha jest na liście.</param>
    /// <param name="SelectedFrom">Klasy, w których jest od razu zaznaczona.</param>
    private sealed record Feature(
        string Code, string Title, string Description, int FromClass, int SelectedFrom, int SelectedTo, Func<StudyLevel, EarQuestion> Create);

    private readonly IReadOnlyList<Feature> _features;
    private readonly DictationGenerator _melodies;
    private readonly EarDeck _deck;

    // Każda cecha ma własną talię, żeby w serii odpowiedzi rozkładały się równo
    private readonly Dictionary<string, EarDeck> _answerDecks = new();

    public MelodyFeatureExercise(Random? random = null) : base(random)
    {
        _melodies = new DictationGenerator(Random);
        _deck = new EarDeck(Random);
        _features = new Feature[]
        {
            new("direction", "kierunek", "Melodia idzie w górę czy w dół?", 1, 1, 4, CreateDirection),
            new("same", "takie same?", "Dwie melodie są takie same czy różne?", 1, 1, 6, CreateSame),
            new("metre", "metrum", "Melodia jest na dwa czy na trzy?", 1, 1, 6, CreateMetre),
            new("mode", "tryb", "Melodia jest durowa czy molowa?", 3, 3, 6, CreateMode),
            new("foreign", "obcy dźwięk", "Czy w melodii jest dźwięk spoza gamy?", 5, 5, 6, CreateForeign),
            new("sequence", "progresja", "Czy motyw powtarza się coraz wyżej albo coraz niżej?", 5, 6, 6, CreateSequence)
        };
    }

    public override int MinTopics => 1;

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => _features
        .Where(feature => feature.FromClass <= level.Number)
        .Select(feature => new EarTopic(
            feature.Code, feature.Title, feature.Description, level.Number >= feature.SelectedFrom && level.Number <= feature.SelectedTo))
        .ToList();

    public override void Reset()
    {
        _deck.Reset();
        _answerDecks.Clear();
    }

    public override EarQuestion Create(EarRequest request)
    {
        var code = _deck.Draw(request.Topics);
        return _features.First(feature => feature.Code == code).Create(request.Level);
    }

    private EarAnswer DrawAnswer(string feature, IReadOnlyList<EarAnswer> answers)
    {
        if (!_answerDecks.TryGetValue(feature, out var deck))
        {
            _answerDecks[feature] = deck = new EarDeck(Random);
        }

        var code = deck.Draw(answers.Select(answer => answer.Code));
        return answers.First(answer => answer.Code == code);
    }

    private static StudyLevel GetLevel(int number) => StudyLevel.Classes[number - 1];

    // Rytm klas 5 i 6 odwracałby uwagę od tego, o co pyta ćwiczenie, ale własny zakres ma taki, jaki wybrał nauczyciel
    private static StudyLevel GetCalmRhythm(StudyLevel level) => level.IsOwn ? level : GetLevel(Math.Min(level.Number, 4));

    private Tonality PickMajor(StudyLevel level) => Pick(EarKeys.Get(level, isMajor: true));

    /// <summary>Melodia, która spełnia warunek.</summary>
    /// <param name="rhythm">Klasa, od której zależy rytm.</param>
    private Dictation CreateMelody(StudyLevel rhythm, Tonality? tonality, Metre? metre, int bars, Func<Dictation, bool> isGood, DictationKind kind)
    {
        const int maxAttempts = 500;
        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var melody = _melodies.Create(new DictationRequest(kind, rhythm, tonality, metre, bars, Bass: false, IsRhythmOnly: false));
            if (isGood(melody))
            {
                return melody;
            }
        }

        throw new NoMaterialException("Nie udało się ułożyć melodii.");
    }

    // ---- Kierunek ----

    private static readonly EarAnswer Up = new("up", "w górę", string.Empty, "kierunek-gora");
    private static readonly EarAnswer Down = new("down", "w dół", string.Empty, "kierunek-dol");
    private static readonly EarAnswer Flat = new("flat", "w miejscu", string.Empty, "kierunek-rowno");
    private static readonly EarAnswer Arch = new("arch", "w górę i w dół", string.Empty, "kierunek-luk") { Name = "w górę, potem w dół" };
    private static readonly EarAnswer Valley = new("valley", "w dół i w górę", string.Empty, "kierunek-dolina") { Name = "w dół, potem w górę" };

    private EarQuestion CreateDirection(StudyLevel level)
    {
        var answers = level.Number == 1 ? new[] { Up, Down, Flat } : new[] { Up, Down, Arch, Valley };
        var answer = DrawAnswer("direction", answers);
        var tonality = PickMajor(level);
        var numbers = CreateContour(answer, tonality);
        var notes = numbers
            .Select((number, index) => DictationGenerator.CreateScaleNote(tonality, number, index == numbers.Count - 1 ? 2 * Quarter : Quarter).Note)
            .ToList();
        return new EarQuestion(
            "Dokąd idzie melodia?", answers, answer, EarScore.CreateMelody(notes, step: 0.5, last: 1.1),
            answer == Flat ? "Melodia stoi w miejscu: cały czas powtarza się ten sam dźwięk." : $"Melodia idzie {answer.Title}.")
        {
            Solution = new SheetRow[] { EarSheet.CreateRow(tonality, bass: false, notes.Select(note => new SheetNote(note, Caption: string.Empty)).ToList()) }
        };
    }

    /// <summary>Numery nut o podanym kształcie, od dźwięku do dźwięku trójdźwięku tonicznego.</summary>
    private IReadOnlyList<int> CreateContour(EarAnswer answer, Tonality tonality)
    {
        // C razkreślne – e dwukreślne
        const int from = 23;
        const int to = 32;
        const int noteCount = 5;
        bool IsStable(int number) => DictationGenerator.GetDegree(tonality, number) is 0 or 2 or 4;
        while (true)
        {
            var steps = answer == Flat ? Enumerable.Repeat(0, noteCount - 1).ToList()
                : answer == Up || answer == Down ? CreateSteps(noteCount - 1, answer == Up ? 1 : -1).ToList()
                : CreateSteps(3, answer == Arch ? 1 : -1).Concat(CreateSteps(3, answer == Arch ? -1 : 1)).ToList();
            var numbers = new List<int> { Random.Next(from, to + 1) };
            foreach (var step in steps)
            {
                numbers.Add(numbers[^1] + step);
            }

            if (numbers.Min() >= from && numbers.Max() <= to && IsStable(numbers[0]) && IsStable(numbers[^1]))
            {
                return numbers;
            }
        }
    }

    // Same kroki i tercje, więc kierunek nie budzi wątpliwości
    private IEnumerable<int> CreateSteps(int count, int direction) => Enumerable.Range(0, count).Select(_ => direction * (Random.Next(3) == 0 ? 2 : 1));

    // ---- Takie same czy różne ----

    private static readonly EarAnswer Same = new("same", "takie same", string.Empty, "takie-same");
    private static readonly EarAnswer Different = new("different", "różne", string.Empty, "rozne");

    private EarQuestion CreateSame(StudyLevel level)
    {
        var answers = new[] { Same, Different };
        var answer = DrawAnswer("same", answers);

        // Zmianę dłuższej melodii trudniej zauważyć, dlatego w klasie 1 inny dźwięk jest dalej od właściwego
        var smallest = level.Number switch { 1 => 3, <= 4 => 2, _ => 1 };
        var melody = CreateMelody(level, tonality: null, metre: null, bars: 2, item => FindChanges(item).All(change => change >= smallest), DictationKind.Errors);
        var second = answer == Same ? melody.Bars : melody.Mistaken!;
        var tempo = level.DefaultTempo + 24;
        var first = EarScore.CreateBars(melody.Bars, melody.Metre, tempo);
        var repeated = EarScore.CreateBars(second, melody.Metre, tempo);
        var changed = melody.Bars.SelectMany(bar => bar).Zip(second.SelectMany(bar => bar), (before, after) => !before.Matches(after, rhythmOnly: false)).ToList();
        var bar = melody.Bars.Zip(second).TakeWhile(pair => melody.IsSameBar(pair.First, pair.Second)).Count() + 1;
        var rows = new List<SheetRow> { EarSheet.CreateRow(melody.Tonality, melody.Metre, bass: false, melody.Bars) };
        if (answer == Different)
        {
            rows.Add(EarSheet.CreateRow(
                melody.Tonality, melody.Metre, bass: false, second, (note, index) => changed[index] ? note with { Color = EarSheet.Accent } : note));
        }

        return new EarQuestion(
            "Czy obie melodie są takie same?", answers, answer, EarScore.Join(0.9, first, repeated),
            answer == Same ? "Obie melodie są takie same." : $"Melodie są różne: druga zmienia się w takcie {bar}.")
        {
            Parts = new[] { new EarPart("Pierwsza", first), new EarPart("Druga", repeated) },
            Solution = rows
        };
    }

    /// <summary>Odległości w półtonach między dobrymi a zmienionymi dźwiękami; zmiana rytmu liczy się jako duża.</summary>
    private static IEnumerable<int> FindChanges(Dictation melody)
    {
        const int rhythmChange = 12;
        return melody.Bars.SelectMany(bar => bar).Zip(melody.Mistaken!.SelectMany(bar => bar))
            .Where(pair => !pair.First.Matches(pair.Second, rhythmOnly: false))
            .Select(pair => pair.First.IsRest || pair.Second.IsRest || pair.First.Duration != pair.Second.Duration
                ? rhythmChange
                : Math.Abs(pair.First.Note.MidiKey - pair.Second.Note.MidiKey));
    }

    // ---- Metrum ----

    private static readonly EarAnswer Duple = new("2", "na dwa", "np. 2/4", "metrum-2");
    private static readonly EarAnswer Triple = new("3", "na trzy", "np. 3/4", "metrum-3");
    private static readonly EarAnswer Sextuple = new("6", "na sześć", "np. 6/8", "metrum-6");

    private EarQuestion CreateMetre(StudyLevel level)
    {
        // Takt 4/4 brzmi jak dwa takty 2/4, więc nie ma go wśród odpowiedzi
        var answers = level.Number <= 3 ? new[] { Duple, Triple } : new[] { Duple, Triple, Sextuple };
        var answer = DrawAnswer("metre", answers);
        var (name, tempo) = answer == Duple ? ("2/4", 100) : answer == Triple ? ("3/4", 126) : ("6/8", 104);
        var metre = Metre.All.First(item => item.ToString() == name);

        // Prosty rytm bez synkop, żeby akcenty nie przeczyły metrum
        var rhythm = GetLevel(metre.Unit == 8 ? 3 : Math.Min(level.Number, 2));
        var melody = CreateMelody(rhythm, PickMajor(level), metre, bars: 4, IsMetreClear, DictationKind.MelodyRhythm);
        return new EarQuestion(
            answers.Length == 2 ? "Melodia jest na dwa czy na trzy?" : "Na ile liczysz tę melodię?", answers, answer,
            EarScore.CreateBars(melody.Bars, metre, tempo).Concat(Accompaniment.Create(melody.Tonality, metre, melody.Bars, tempo)).ToList(),
            $"Ta melodia jest {answer.Title}, w takcie {metre}.")
        {
            Solution = new SheetRow[] { EarSheet.CreateRow(melody.Tonality, metre, bass: false, melody.Bars) }
        };
    }

    // Ósemki po dwie albo po trzy pokazują, jak dzieli się miara
    private static bool IsMetreClear(Dictation melody) =>
        melody.Bars.SelectMany(bar => bar).All(note => !note.IsRest)
        && melody.Bars.SelectMany(bar => bar).Count(note => note.Duration == Quarter / 2) >= (melody.Metre.Unit == 8 ? 3 : 2);

    // ---- Tryb ----

    private static readonly EarAnswer Major = new("major", "dur", "wesoło, jasno", "dur");
    private static readonly EarAnswer Minor = new("minor", "moll", "smutno, łagodnie", "moll");

    private EarQuestion CreateMode(StudyLevel level)
    {
        var answers = new[] { Major, Minor };
        var answer = DrawAnswer("mode", answers);
        var tonality = Pick(EarKeys.Get(level, answer == Major));
        var melody = CreateMelody(GetCalmRhythm(level), tonality, metre: null, bars: 4, HasClearThird, DictationKind.MelodyRhythm);
        return new EarQuestion(
            "Dur czy moll?", answers, answer, EarScore.CreateBars(melody.Bars, melody.Metre, level.DefaultTempo + 24),
            $"To melodia {(answer == Major ? "durowa" : "molowa")}, w tonacji {tonality}.")
        {
            Parts = new[]
            {
                new EarPart("Akord toniczny", DictationPlayback.CreateHarmony(
                    new[] { 0, 2, 4 }.Select(index => tonality.CreateScale(ScaleVariant.Natural, bass: false)[index]).ToList(), HarmonyPlayback.Together))
            },
            Solution = new SheetRow[] { EarSheet.CreateRow(tonality, melody.Metre, bass: false, melody.Bars) }
        };
    }

    /// <summary>O trybie decyduje tercja, więc musi trwać wystarczająco długo i trafić się co najmniej dwa razy.</summary>
    private static bool HasClearThird(Dictation melody) => melody.Bars.SelectMany(bar => bar)
        .Count(note => !note.IsRest && note.Duration >= Quarter / 2 && DictationGenerator.GetDegree(melody.Tonality, note.Note.Number) == 2) >= 2;

    // ---- Dźwięk obcy ----

    private static readonly EarAnswer Pure = new("pure", "tylko dźwięki gamy", "żaden nie jest zmieniony", "sama-gama");
    private static readonly EarAnswer Foreign = new("foreign", "jest obcy dźwięk", "podwyższony albo obniżony", "obcy-dzwiek");

    private EarQuestion CreateForeign(StudyLevel level)
    {
        var answers = new[] { Pure, Foreign };
        var answer = DrawAnswer("foreign", answers);

        // W tonacji molowej podwyższony VII stopień też jest zmieniony, a nie jest obcy, więc zostają durowe
        var tonality = PickMajor(level);
        var melody = CreateMelody(GetLevel(4), tonality, metre: null, bars: 4, item => FindAlterations(item).Count > 0, DictationKind.MelodyRhythm);
        var alteration = Pick(FindAlterations(melody));
        var bars = answer == Pure ? melody.Bars : Replace(melody.Bars, alteration.Index, alteration.Note);
        var score = EarScore.CreateBars(bars, melody.Metre, level.DefaultTempo + 16);
        var original = melody.Bars.SelectMany(bar => bar).ElementAt(alteration.Index).Note;
        return new EarQuestion(
            "Czy wszystkie dźwięki należą do gamy?", answers, answer, score,
            answer == Pure
                ? $"Wszystkie dźwięki należą do gamy {tonality}."
                : $"Obcy dźwięk to {alteration.Note.Note.LetterName}: w {tonality} jest {original.LetterName}.")
        {
            Parts = new[] { new EarPart("Tonacja", DictationPlayback.CreateTonic(tonality, bass: false)) },
            Solution = new SheetRow[]
            {
                EarSheet.CreateRow(tonality, melody.Metre, bass: false, bars, (note, index) => answer == Foreign && index == alteration.Index
                    ? note with { Color = EarSheet.Accent, Caption = note.Note.LetterName }
                    : note)
            }
        };
    }

    private static IReadOnlyList<IReadOnlyList<DictationNote>> Replace(IReadOnlyList<IReadOnlyList<DictationNote>> bars, int index, DictationNote note)
    {
        var next = 0;
        return bars.Select(bar => (IReadOnlyList<DictationNote>)bar.Select(item => next++ == index ? note : item).ToList()).ToList();
    }

    /// <summary>
    /// Możliwe zmiany chromatyczne: dźwięk przejściowy między dwoma stopniami odległymi o cały ton. Taki półton nie należy do gamy
    /// i prowadzi do następnej nuty, więc brzmi naturalnie, ale jest słyszalny.
    /// </summary>
    private static IReadOnlyList<(int Index, DictationNote Note)> FindAlterations(Dictation melody)
    {
        var notes = melody.Bars.SelectMany(bar => bar).ToList();
        var result = new List<(int, DictationNote)>();
        for (var index = 1; index + 1 < notes.Count; index++)
        {
            var (previous, note, next) = (notes[index - 1], notes[index], notes[index + 1]);
            var step = next.Note.Number - note.Note.Number;
            if (previous.IsRest || note.IsRest || next.IsRest || note.Duration < Quarter / 2
                || Math.Abs(step) != 1 || Math.Abs(next.Note.MidiKey - note.Note.MidiKey) != 2
                || Math.Abs(previous.Note.Number - note.Note.Number) > 2)
            {
                continue;
            }

            // Podwójne znaki byłyby w tej szkole za trudne
            var sign = (note.Note.ChromaticSign, step) switch
            {
                ("none", 1) => "sharp",
                ("none", -1) => "flat",
                ("flat", 1) or ("sharp", -1) => "none",
                _ => null
            };
            var altered = sign is null ? null : DictationNote.Create(note.Note.Number, sign, note.Duration);
            if (altered is not null && altered.Note.MidiKey != previous.Note.MidiKey)
            {
                result.Add((index, altered));
            }
        }

        return result;
    }

    // ---- Progresja ----

    private static readonly EarAnswer Rising = new("rising", "progresja w górę", "motyw coraz wyżej", "progresja-gora");
    private static readonly EarAnswer Falling = new("falling", "progresja w dół", "motyw coraz niżej", "progresja-dol");
    private static readonly EarAnswer Repeated = new("repeated", "powtórzenie", "motyw bez zmian", "powtorzenie");

    // Odległości od pierwszego dźwięku motywu w stopniach gamy i długości
    private static readonly (string Metre, string[] Motifs)[] Motifs =
    {
        ("2/4", new[] { "0:8 1:8 2:8 0:8", "0:16 2:8 1:8", "0:8 2:8 1:16", "2:8 1:8 0:16", "0:16 1:8 2:8", "2:8 0:8 1:16", "0:8 1:8 2:16" }),
        ("3/4", new[] { "0:16 1:16 2:16", "0:32 1:8 2:8", "2:16 1:16 0:16", "0:16 2:16 1:16", "0:8 1:8 2:16 0:16" })
    };

    private EarQuestion CreateSequence(StudyLevel level)
    {
        // Każde powtórzenie motywu ma swój kolor
        var colors = new[] { "#1257A8", EarSheet.Accent, "#7B2CBF" };
        var answers = new[] { Rising, Falling, Repeated };
        var answer = DrawAnswer("sequence", answers);
        var tonality = PickMajor(level);
        var (name, motifs) = Pick(Motifs);
        var metre = Metre.All.First(item => item.ToString() == name);
        var motif = Pick(motifs).Split(' ').Select(item => item.Split(':').Select(int.Parse).ToArray()).ToList();
        var step = answer == Rising ? 1 : answer == Falling ? -1 : 0;

        // W górę od toniki, w dół od dominanty, a powtarzanie od dowolnej z nich
        var startDegree = answer == Rising ? 0 : answer == Falling ? 4 : Pick(new[] { 0, 2, 4 });
        var start = Enumerable.Range(23, 7).First(number => DictationGenerator.GetDegree(tonality, number) == startDegree);
        var bars = Enumerable.Range(0, colors.Length)
            .Select(repeat => (IReadOnlyList<DictationNote>)motif
                .Select(item => DictationGenerator.CreateScaleNote(tonality, start + repeat * step + item[0], item[1])).ToList())
            .ToList();
        var last = bars[^1][^1].Note.Number;
        var tonic = Enumerable.Range(18, 21).Where(number => DictationGenerator.GetDegree(tonality, number) == 0).MinBy(number => Math.Abs(number - last));
        bars.Add(new[] { DictationGenerator.CreateScaleNote(tonality, tonic, metre.Length) });
        return new EarQuestion(
            "Co dzieje się z motywem?", answers, answer, EarScore.CreateBars(bars, metre, tempo: 100),
            answer == Repeated ? "Motyw powtarza się na tej samej wysokości, więc to nie jest progresja."
                : $"To {answer.Title}: motyw powtarza się za każdym razem o stopień {(answer == Rising ? "wyżej" : "niżej")}.")
        {
            Parts = new[] { new EarPart("Sam motyw", EarScore.CreateBars(bars.Take(1).ToList(), metre, tempo: 100)) },
            Solution = new SheetRow[]
            {
                EarSheet.CreateRow(tonality, metre, bass: false, bars, (note, index) => index / motif.Count < colors.Length
                    ? note with { Color = colors[index / motif.Count] }
                    : note)
            }
        };
    }
}
