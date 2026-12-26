using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Transpozycja: uczeń przepisuje krótką melodię o podany interwał albo do podanej tonacji. Podstawa programowa, s. 214: uczeń
/// „dokonuje pisemnie transpozycji”. Podział na klasy według wymagań szkoły: w klasie 4 pojęcie i proste przykłady, w 5 sekundy, w 6 tercje.
/// </summary>
public sealed class TranspositionExercise : BuildExercise
{
    private const string ToKey = "key";
    private const string OctaveCode = "8";

    /// <summary>Od tej klasy nowa tonacja może być spoza materiału klasy, a w melodii molowej jest podwyższony VII stopień.</summary>
    private const int AdvancedClass = 5;

    /// <summary>Tyle znaków najwyżej ma nowa tonacja, o ile się da.</summary>
    private const int MaxTargetSigns = 4;

    private const int MaxAttempts = 200;
    private const int MinPitches = 4;
    private const int Octave = 7;

    /// <summary>W każdym metrum wychodzi siedem nut.</summary>
    private static readonly IReadOnlyDictionary<string, int> BarCounts = new Dictionary<string, int> { ["2/4"] = 4, ["3/4"] = 3, ["4/4"] = 2 };

    /// <param name="FromClass">Od tej klasy pozycja jest na liście.</param>
    private sealed record Way(string Code, string Title, string Description, int FromClass);

    private static readonly Way[] Ways =
    {
        new(ToKey, "do tonacji", "przepisz melodię w podanej tonacji", 4),
        new(OctaveCode, "oktawa", "przepisz melodię o oktawę wyżej albo niżej", 4),
        new("2", "sekunda wielka", "przepisz melodię o sekundę wielką wyżej albo niżej", 4),
        new("2>", "sekunda mała", "przepisz melodię o sekundę małą wyżej albo niżej", 5),
        new("3", "tercja wielka", "przepisz melodię o tercję wielką wyżej albo niżej", 6),
        new("3>", "tercja mała", "przepisz melodię o tercję małą wyżej albo niżej", 6)
    };

    private readonly DictationGenerator _melodies;

    public TranspositionExercise(Random? random = null) : base(random) => _melodies = new DictationGenerator(Random);

    /// <summary>W jednym zadaniu jest siedem nut.</summary>
    public override int SeriesLength => 5;

    public override EarSetting? GetSetting(StudyLevel level) =>
        CreateSignSetting(level, level.Number >= AdvancedClass ? BuildSigns.AtClef : BuildSigns.Given);

    /// <summary>Tonacje melodii do przepisania.</summary>
    public override IReadOnlyList<Tonality> GetTonalities(StudyLevel level) =>
        EarKeys.Get(level) is { Count: > 1 } known ? known : Array.Empty<Tonality>();

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => Ways
        .Where(way => level.Number >= way.FromClass)
        .Select(way => new EarTopic(way.Code, way.Title, way.Description))
        .ToList();

    /// <summary>Nowa tonacja i przesunięcie: stopnie i półtony, ujemne w dół.</summary>
    private sealed record Shift(Tonality Target, int Steps, int Semitones);

    public override BuildTask Create(EarRequest request)
    {
        var code = DrawTopic(request.Topics);
        var interval = MusicInterval.All.FirstOrDefault(item => item.Symbol == code);
        var known = EarKeys.Get(request.Level);
        var shifts = known.Append(request.Tonality ?? known[0]).Distinct()
            .Select(source => (Source: source, Shifts: GetShifts(source, interval, known, request.Level)))
            .Where(item => item.Shifts.Count > 0)
            .ToDictionary(item => item.Source, item => item.Shifts);

        // Od tonacji wybranej w opcjach może nie być takiej transpozycji, np. o sekundę małą wyżej od As-dur
        if (request.Tonality is { } chosen ? !shifts.ContainsKey(chosen) : shifts.Count == 0)
        {
            throw new NoMaterialException($"Nie ma tonacji do transpozycji: {code}.");
        }

        var tonality = DrawTonality(request, shifts.Keys.ToList());
        var shift = Pick(shifts[tonality]);
        var (metre, notes) = CreateMelody(request, tonality, shift);
        return CreateTask(request, interval, tonality, shift, metre, notes);
    }

    // ---- Tonacje ----

    /// <param name="interval">Null oznacza transpozycję do podanej tonacji.</param>
    private static IReadOnlyList<Shift> GetShifts(Tonality source, MusicInterval? interval, IReadOnlyList<Tonality> known, StudyLevel level)
    {
        var tonic = GetTonic(source);
        if (interval is null)
        {
            // Najkrótszą drogą, żeby obie melodie leżały blisko siebie
            return known
                .Where(target => target != source && target.IsMajor == source.IsMajor)
                .Select(target => (Target: target, Tonic: GetTonic(target)))
                .Select(item => (item.Target, Steps: GetNearest(item.Tonic.Number - tonic.Number), Semitones: item.Tonic.MidiKey - tonic.MidiKey))
                .Select(item => new Shift(item.Target, item.Steps, GetSemitones(item.Semitones, item.Steps)))
                .ToList();
        }

        var shifts = new[] { interval.Above(tonic), interval.Below(tonic) }
            .OfType<MusicNote>()
            .Select(note => (Note: note, Target: Tonality.All.FirstOrDefault(key => key.IsMajor == source.IsMajor && GetTonic(key).LetterName == note.LetterName)))
            .Where(item => item.Target is not null)
            .Select(item => new Shift(item.Target!, item.Note.Number - tonic.Number, item.Note.MidiKey - tonic.MidiKey))
            .ToList();
        var easy = shifts
            .Where(shift => known.Contains(shift.Target) || (level.Number >= AdvancedClass && shift.Target.KeySignLetters.Count <= MaxTargetSigns))
            .ToList();
        return easy.Count > 0 ? easy : level.IsOwn ? shifts : Array.Empty<Shift>();
    }

    private static MusicNote GetTonic(Tonality tonality) => tonality.CreateScale(ScaleVariant.Natural, bass: false)[0];

    // Np. sześć stopni w górę to ta sama tonacja co jeden w dół
    private static int GetNearest(int distance) => (distance + 2 * Octave + Octave / 2) % Octave - Octave / 2;

    // Tonika leży w dowolnej oktawie, a półtonów ma być tyle, ile pasuje do liczby stopni. Oktawa to siedem stopni i dwanaście półtonów
    private static int GetSemitones(int distance, int steps)
    {
        const int octave = 12;
        return new[] { -2, -1, 0, 1, 2 }.Select(octaves => distance + octaves * octave).MinBy(semitones => Math.Abs(semitones * Octave - steps * octave));
    }

    // ---- Melodia ----

    private (Metre Metre, IReadOnlyList<(int Bar, DictationNote Note)> Notes) CreateMelody(EarRequest request, Tonality tonality, Shift shift)
    {
        var metres = DictationGenerator.GetMetres(DictationKind.Melody, request.Level).Where(metre => BarCounts.ContainsKey(metre.ToString())).ToList();
        var range = TheoryNotes.GetMelodyRange(request.Bass);
        for (var attempt = 0; attempt < MaxAttempts; attempt++)
        {
            var metre = metres.Count > 0 ? Pick(metres) : Metre.All.First(item => BarCounts.ContainsKey(item.ToString()));
            var melody = _melodies.Create(new DictationRequest(
                DictationKind.Melody, metres.Count > 0 ? request.Level : StudyLevel.Classes[0], tonality, metre, BarCounts[metre.ToString()], request.Bass, IsRhythmOnly: false));
            var notes = melody.Bars.SelectMany((bar, index) => bar.Select(note => (Bar: index, Note: note))).ToList();
            var numbers = notes.Select(item => item.Note.Note.Number).ToList();
            if (numbers.Distinct().Count() < MinPitches
                || (request.Level.Number < AdvancedClass && notes.Any(item => !EarKeys.Contains(tonality, item.Note.Note))))
            {
                continue;
            }

            foreach (var octaves in new[] { 0, -Octave, Octave })
            {
                if (Fits(numbers.Min() + octaves) && Fits(numbers.Max() + octaves)
                    && Fits(numbers.Min() + octaves + shift.Steps) && Fits(numbers.Max() + octaves + shift.Steps))
                {
                    return (metre, notes
                        .Select(item => (item.Bar, DictationNote.Create(item.Note.Note.Number + octaves, item.Note.Note.ChromaticSign, item.Note.Duration)))
                        .ToList());
                }
            }
        }

        throw new NoMaterialException("Nie udało się ułożyć melodii do transpozycji.");

        bool Fits(int number) => number >= range.From && number <= range.To;
    }

    // ---- Zadanie ----

    private static BuildTask CreateTask(
        EarRequest request, MusicInterval? interval, Tonality source, Shift shift, Metre metre, IReadOnlyList<(int Bar, DictationNote Note)> melody)
    {
        var signs = GetSigns(request.Setting);
        var pattern = melody.Select(item => new MusicNote(item.Note.Note.Number, item.Note.Note.ChromaticSign)).ToList();
        var written = pattern.Select(note => note.Move(shift.Steps, shift.Semitones)!).ToList();
        var name = interval is null ? null : interval.Symbol == OctaveCode ? "oktawę" : TheoryText.GetAccusative(interval);
        var asked = name is null ? "transpozycja do tonacji" : $"transpozycja o {name}";
        return new BuildTask(
            name is null ? $"Przetransponuj melodię z {source} do {shift.Target}." : $"Przetransponuj melodię o {name} {Describe(shift.Steps)}.",
            name is null
                ? $"{DescribeSigns(signs)}Kroki i skoki zostają takie same, a oktawa może być dowolna."
                : $"Melodia jest w {source}. {(shift.Target == source ? "Tonacja i jej znaki się nie zmieniają. " : DescribeNewSigns(signs))}Każdą nutę przesuń tak samo.",
            shift.Target == source
                ? $"Melodia nadal jest w {source}, tylko o oktawę {(shift.Steps > 0 ? "wyżej" : "niżej")}."
                : $"Melodia jest teraz w {shift.Target}, a kroki i skoki ma takie same.",
            shift.Target, request.Bass,
            written.Select((note, index) => new BuildSlot(new[] { note })
            {
                Duration = melody[index].Note.Duration,
                EndLine = index == melody.Count - 1 ? SheetBarLine.Final
                    : melody[index + 1].Bar != melody[index].Bar ? SheetBarLine.Single
                    : SheetBarLine.None
            }).ToList())
        {
            Signs = signs,
            Octaves = interval is null ? BuildOctaves.AnyTogether : BuildOctaves.Exact,
            SlotWidth = 5.4,
            VoiceRange = TheoryNotes.GetMelodyRange(request.Bass),
            Metre = metre,
            Pattern = new BuildPattern(source, pattern),
            Parts = new[] { new EarPart("Melodia", BuildTask.CreateMelody(pattern.Zip(melody, (note, item) => (note, item.Note.Duration)))) },
            Explain = check => Explain(check, interval, source, shift, signs, pattern),
            CreateResults = check => CreateResults(check, asked, signs, melody.Select(item => item.Bar).ToList())
        };
    }

    // Nowej tonacji polecenie nie podaje, bo trzeba ją znaleźć
    private static string DescribeNewSigns(BuildSigns signs) => signs switch
    {
        BuildSigns.AtClef => "Znajdź nową tonację i dopisz jej znaki. ",
        BuildSigns.AtNotes => "Znajdź nową tonację, a jej znaki pisz przy nutach. ",
        _ => "Znaki nowej tonacji już są przy kluczu. "
    };

    /// <summary>Osobno każdy takt i znaki przy kluczu, żeby jedna pomyłka nie zabierała całego zadania.</summary>
    private static IReadOnlyList<StudyAnswer> CreateResults(BuildCheck check, string asked, BuildSigns signs, IReadOnlyList<int> bars)
    {
        var results = check.Slots
            .Select((slot, index) => (Slot: slot, Bar: bars[index]))
            .GroupBy(item => item.Bar, item => item.Slot.IsRight)
            .Select(bar => CreateResult(asked, bar.All(isRight => isRight)))
            .ToList();
        if (signs == BuildSigns.AtClef)
        {
            results.Add(CreateResult("znaki nowej tonacji", check.IsKeyRight));
        }

        return results;
    }

    private static string Explain(
        BuildCheck check, MusicInterval? interval, Tonality source, Shift shift, BuildSigns signs, IReadOnlyList<MusicNote> pattern)
    {
        if (!check.IsKeyRight)
        {
            return $"{(shift.Target == source ? "Melodia nadal jest w" : "Nowa tonacja to")} {shift.Target}. {ExplainKey(shift.Target)}";
        }

        var (slot, index) = check.FirstMistake!.Value;
        var original = pattern[index];
        if (slot.Written[0].Number == slot.Expected[0].Number)
        {
            return $"Nuta {index + 1} jest na dobrym miejscu, ale ma zły znak. " + (
                !EarKeys.Contains(source, original) ? "W melodii podwyższony jest tu VII stopień, więc po transpozycji też."
                : signs == BuildSigns.AtNotes ? ExplainSigns(shift.Target)
                : "Tu wystarczą znaki przy kluczu.");
        }

        var differences = check.Slots.Select(item => item.Written[0].Number - item.Expected[0].Number).Distinct().ToList();
        var start = differences.Count > 1 ? $"Sprawdź nutę {index + 1}. "
            : interval is not null && Math.Sign(shift.Steps + differences[0]) == -Math.Sign(shift.Steps) ? "Melodia ma iść w drugą stronę. "
            : "Kroki i skoki są dobre, ale cała melodia ma być gdzie indziej. ";
        if (interval is null)
        {
            var degree = TheoryText.GetNumeral(DictationGenerator.GetDegree(source, original.Number));
            return $"{start}{(differences.Count > 1 ? "W melodii to" : "Pierwsza nuta to")} {degree} stopień gamy, więc tutaj też ma nim być.";
        }

        return $"{start}{TheoryText.Capitalize(interval.Name)} {Describe(shift.Steps)} od {TheoryText.GetMarkedName(original)} to: "
            + $"{TheoryText.CountSteps(original, slot.Expected[0])}.";
    }
}
