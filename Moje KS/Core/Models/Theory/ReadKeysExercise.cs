using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Rozpoznawanie tonacji: po samych znakach przykluczowych albo po melodii.</summary>
public sealed class ReadKeysExercise : ReadingExercise
{
    private const string BySigns = "signs";
    private const string ByMelody = "melody";
    private const string Mixed = "any";

    private const int MinAnswers = 3;
    private const int MaxAnswers = 6;
    private const int BarCount = 4;
    private const int MaxKeySigns = 7;

    /// <summary>Melodii molowej bez podwyższonego VII stopnia jest mało, więc zwykle udaje się pierwsza próba.</summary>
    private const int MelodyAttempts = 12;

    /// <summary>Gęstsza melodia nie mieści się w jednej linii małego okna.</summary>
    internal const int MaxMelodyNotes = 22;

    private static readonly EarSettingItem[] Clues =
    {
        new(BySigns, "znakach przy kluczu"),
        new(ByMelody, "melodii"),
        new(Mixed, "znakach albo melodii")
    };

    private readonly DictationGenerator _melodies;

    public ReadKeysExercise(Random? random = null) : base(random) => _melodies = new DictationGenerator(Random);

    public override ReviewKind Review => ReviewKind.Tonalities;

    public override EarSetting GetSetting(StudyLevel level) => new("Rozpoznaję po", Clues, Clues[level.Number >= 4 ? 2 : 0]);

    /// <summary>Tonacje zakresu, a w klasie 6 dla chętnych także pozostałe, aż do siedmiu znaków.</summary>
    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting)
    {
        var known = EarKeys.Get(level);
        if (known.Count == 1)
        {
            // We własnym zakresie bywa jedna tonacja, a pytać można najmniej o dwie
            known = new[] { known[0], known[0].Relative };
        }

        return known.Concat(Tonality.All.Where(tonality => level.Number >= 6 && !known.Contains(tonality)))
            .Select(tonality => new EarTopic(tonality.Name, tonality.Name, TheoryText.DescribeKeySigns(tonality), known.Contains(tonality)))
            .ToList();
    }

    public override EarQuestion Create(EarRequest request)
    {
        var keys = GetKeys(request);
        var name = DrawTopic(keys.Select(key => key.Name));
        var key = keys.First(item => item.Name == name);
        return request.Setting == ByMelody || (request.Setting == Mixed && Random.Next(2) == 0)
            ? CreateMelodyQuestion(request, key, keys)
            : CreateSignQuestion(request, key, keys);
    }

    private static List<Tonality> GetKeys(EarRequest request) => Tonality.All.Where(key => request.Topics.Contains(key.Name)).ToList();

    // ---- Znaki przykluczowe ----

    private static EarQuestion CreateSignQuestion(EarRequest request, Tonality key, IReadOnlyList<Tonality> keys)
    {
        var answers = GetNearest(key, keys.Where(other => other.IsMajor == key.IsMajor), request);
        return new EarQuestion(
            $"Jaka tonacja {(key.IsMajor ? "durowa" : "molowa")} ma takie znaki przy kluczu?", answers.Select(CreateAnswer).ToList(), CreateAnswer(key),
            CreateTonicScore(key, request.Bass), $"To {key}. {ExplainSigns(key)}")
        {
            Sheet = CreateChordSheet(key, request.Bass, Array.Empty<SheetNote>(), MaxKeySigns),
            Solution = CreateChordSheet(
                key, request.Bass, TheoryNotes.CreateChord(key, degree: 0, request.Bass).Select((note, index) => new SheetNote(note, Color: index == 0 ? EarSheet.Accent : null)),
                MaxKeySigns, key.Name)
        };
    }

    private static IReadOnlyList<NoteSound.ScoreTone> CreateTonicScore(Tonality key, bool bass) =>
        DictationPlayback.CreateHarmony(TheoryNotes.CreateChord(key, degree: 0, bass), HarmonyPlayback.AscendingThenTogether);

    /// <summary>Zasada, z której wynika tonacja, np. „Ostatni krzyżyk (cis) to VII stopień, więc tonika jest tuż nad nim.”</summary>
    private static string ExplainSigns(Tonality key)
    {
        var signs = TheoryText.GetKeySignNames(key);
        return !key.IsMajor ? $"Ma takie same znaki jak {key.Relative}, a jej tonika leży tercję małą niżej."
            : signs.Count == 0 ? "Nie ma znaków przy kluczu."
            : key.KeySign == "krzyzyk" ? $"Ostatni krzyżyk ({signs[^1]}) to VII stopień, więc tonika jest tuż nad nim."
            : signs.Count == 1 ? "Wśród durowych tylko ona ma jeden bemol."
            : $"Przedostatni bemol ({signs[^2]}) to tonika.";
    }

    // ---- Melodia ----

    private EarQuestion CreateMelodyQuestion(EarRequest request, Tonality key, IReadOnlyList<Tonality> keys)
    {
        var melody = CreateMelody(request, key);
        var answers = GetNearest(key, keys.Append(key.Relative), request);
        var notes = melody.Bars.SelectMany(bar => bar).ToList();
        var last = notes.FindLastIndex(note => !note.IsRest);
        var raised = notes.FirstOrDefault(note => !note.IsRest && !EarKeys.Contains(key, note.Note));
        return new EarQuestion(
            "W jakiej tonacji jest ta melodia?", answers.Select(CreateAnswer).ToList(), CreateAnswer(key),
            EarScore.CreateBars(melody.Bars, melody.Metre, request.Level.DefaultTempo),
            $"To {key}: przy kluczu {TheoryText.DescribeKeySigns(key)}, a melodia kończy się na {key.Name.Split('-')[0].ToLowerInvariant()}."
                + (raised is null ? string.Empty : $" {TheoryText.Capitalize(raised.Note.LetterName)} to podwyższony VII stopień."))
        {
            Sheet = new[] { EarSheet.CreateRow(key, melody.Metre, request.Bass, melody.Bars) },
            Solution = new[]
            {
                EarSheet.CreateRow(key, melody.Metre, request.Bass, melody.Bars, (note, index) =>
                    index == last || (!note.IsRest && !EarKeys.Contains(key, note.Note)) ? note with { Color = EarSheet.Accent } : note)
            },
            IsWide = true
        };
    }

    private Dictation CreateMelody(EarRequest request, Tonality key)
    {
        var melody = Create();
        for (var attempt = 1; attempt < MelodyAttempts && !IsSuitable(); attempt++)
        {
            melody = Create();
        }

        return melody;

        Dictation Create() => _melodies.Create(new DictationRequest(
            DictationKind.MelodyRhythm, request.Level, key, Metre: null, BarCount, request.Bass, IsRhythmOnly: false));

        // W melodii molowej trzeba choć raz zobaczyć podwyższony VII stopień
        bool IsSuitable()
        {
            var notes = melody.Bars.SelectMany(bar => bar).ToList();
            return notes.Count <= MaxMelodyNotes && (key.IsMajor || !notes.All(IsPlain));
        }

        bool IsPlain(DictationNote note) => note.IsRest || EarKeys.Contains(key, note.Note);
    }

    // ---- Odpowiedzi ----

    private static EarAnswer CreateAnswer(Tonality key) => new(key.Name, key.Name, string.Empty);

    /// <summary>Karty z tonacjami, które najłatwiej pomylić z podaną: o najbliższej liczbie znaków. Stoją od bemoli do krzyżyków.</summary>
    private static List<Tonality> GetNearest(Tonality key, IEnumerable<Tonality> chosen, EarRequest request)
    {
        var answers = SortBySimilarity(key, chosen.Append(key).Distinct()).Take(MaxAnswers).ToList();

        // Z samych zaznaczonych bywa jedna odpowiedź, np. gdy tylko jedna jest molowa
        var spare = SortBySimilarity(key, EarKeys.Get(request.Level, key.IsMajor)).Concat(SortBySimilarity(key, Tonality.All.Where(other => other.IsMajor == key.IsMajor)));
        answers.AddRange(spare.Distinct().Where(other => !answers.Contains(other)).Take(MinAnswers - answers.Count).ToList());
        return Tonality.All.Where(answers.Contains).ToList();
    }

    private static IEnumerable<Tonality> SortBySimilarity(Tonality key, IEnumerable<Tonality> source) => source
        .OrderBy(other => Math.Abs(GetPlace(other) - GetPlace(key)))
        .ThenBy(other => other.IsMajor == key.IsMajor ? 0 : 1);

    /// <summary>Miejsce na kole kwintowym: krzyżyki dodatnie, a bemole ujemne.</summary>
    private static int GetPlace(Tonality key) => key.KeySign == "krzyzyk" ? key.KeySignLetters.Count : -key.KeySignLetters.Count;

    /// <summary>Karty dotyczą samych znaków przykluczowych.</summary>
    public override IReadOnlyList<ReviewCard> CreateCards(EarRequest request)
    {
        var keys = GetKeys(request);
        return keys.Select(key => CreateCard(
            request, key.Name, key.KeySignLetters.Count, CreateAnswer(key),
            SortBySimilarity(key, keys.Where(other => other.IsMajor == key.IsMajor)).Select(CreateAnswer),
            SortBySimilarity(key, Tonality.All.Where(other => other.IsMajor == key.IsMajor)).Select(CreateAnswer),
            () => CreateSignQuestion(request, key, keys))).ToList();
    }
}
