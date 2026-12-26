using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Dział na ekranie „Co już umiem”.</summary>
public enum StudyArea
{
    Notes,
    Intervals,
    Chords,
    Scales,
    Rhythm,
    Melody,
    Music,
    Comparing,

    /// <summary>Tu uczeń ocenia się sam.</summary>
    Singing
}

/// <summary>Ćwiczenie, z którego program zapisuje wyniki.</summary>
/// <param name="Code">Stały kod, pod którym są zapisane wyniki.</param>
/// <param name="FromClass">Klasa, od której program przewiduje to ćwiczenie.</param>
public sealed record StudyExercise(string Code, string Title, StudyArea Area, int FromClass)
{
    /// <summary>Kafelek z „Dyktand” albo „Teorii”; null oznacza „Naukę z sową”.</summary>
    public DictationKindInfo? Kind { get; init; }

    /// <summary>Dyktando z melodią albo rytmem, zrobione na sam rytm.</summary>
    public bool IsRhythmOnly { get; init; }

    /// <summary>Dział „Nauki z sową”; null oznacza kafelek z „Dyktand” albo „Teorii”.</summary>
    public ReviewKind? Review { get; init; }

    /// <summary>Kafelek z „Teorii”, w którym jest ta „Nauka z sową”; null oznacza ćwiczenia z menu „Rozpoznawanie”.</summary>
    public DictationKindInfo? ReviewSource { get; init; }

    public static IReadOnlyList<StudyExercise> All { get; } = CreateAll().ToList();

    public static StudyExercise Get(DictationKind kind, bool isRhythmOnly) =>
        All.First(exercise => exercise.Kind?.Kind == kind && (exercise.IsRhythmOnly == isRhythmOnly || !exercise.Kind.IsMelodyOrRhythm));

    public static StudyExercise Get(ReviewKind kind) => All.First(exercise => exercise.Review == kind);

    private static IEnumerable<StudyExercise> CreateAll()
    {
        yield return CreateReview(ReviewKind.Notes, "nuty", StudyArea.Notes);
        yield return CreateReview(ReviewKind.Keys, "klawisze", StudyArea.Notes);
        yield return CreateReview(ReviewKind.Symbols, "symbole", StudyArea.Notes);
        yield return CreateReview(ReviewKind.Intervals, "interwały", StudyArea.Intervals);
        foreach (var info in DictationKindInfo.All)
        {
            yield return new StudyExercise(info.Kind.ToString(), info.Title, info.Area, info.FromClass) { Kind = info };
        }

        // Po ćwiczeniach, bo sowa poleca pierwsze nowe, a nowy materiał poznaje się w serii pytań z wyjaśnieniami
        yield return CreateReview(ReviewKind.Chords, "trójdźwięki", DictationKind.ReadChords);
        yield return CreateReview(ReviewKind.Functions, "funkcje", DictationKind.ReadFunctions);
        yield return CreateReview(ReviewKind.Tonalities, "tonacje", DictationKind.ReadKeys);
        yield return CreateReview(ReviewKind.Scales, "gamy", DictationKind.ReadScales);
        yield return CreateReview(ReviewKind.Signs, "znaki", DictationKind.Signs);
        yield return CreateReview(ReviewKind.Terms, "określenia", DictationKind.Terms);
        yield return CreateReview(ReviewKind.WorkElements, "elementy i formy", DictationKind.WorkElements);
        yield return CreateReview(ReviewKind.Epochs, "epoki", DictationKind.Epochs);
        yield return CreateReview(ReviewKind.Circle, "koło kwintowe", DictationKind.CircleOfFifths);
        foreach (var info in DictationKindInfo.All.Where(info => info.IsMelodyOrRhythm))
        {
            yield return new StudyExercise($"{info.Kind}|rytm", $"{info.Title} (sam rytm)", StudyArea.Rhythm, info.FromClass) { Kind = info, IsRhythmOnly = true };
        }
    }

    private static StudyExercise CreateReview(ReviewKind kind, string title, StudyArea area) =>
        new($"Nauka|{kind}", $"Nauka z sową: {title}", area, FromClass: 1) { Review = kind };

    private static StudyExercise CreateReview(ReviewKind kind, string title, DictationKind source)
    {
        var info = DictationKindInfo.All.First(item => item.Kind == source);
        return CreateReview(kind, title, info.Area) with { FromClass = info.FromClass, ReviewSource = info };
    }
}
