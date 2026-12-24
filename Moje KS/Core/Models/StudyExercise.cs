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
    Music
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

        foreach (var info in DictationKindInfo.All.Where(info => info.IsMelodyOrRhythm))
        {
            yield return new StudyExercise($"{info.Kind}|rytm", $"{info.Title} (sam rytm)", StudyArea.Rhythm, info.FromClass) { Kind = info, IsRhythmOnly = true };
        }
    }

    private static StudyExercise CreateReview(ReviewKind kind, string title, StudyArea area) =>
        new($"Nauka|{kind}", $"Nauka z sową: {title}", area, FromClass: 1) { Review = kind };
}
