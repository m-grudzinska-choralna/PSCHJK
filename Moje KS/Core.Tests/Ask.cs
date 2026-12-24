using System;
using System.Collections.Generic;
using System.Linq;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Tests;

/// <summary>Zadaje pytania tak, jak robi to ekran ćwiczenia. Ustawienia i tematy podaje się nazwami z panelu „Opcje”.</summary>
internal static class Ask
{
    public static StudyLevel Class(int number) => StudyLevel.Classes[number - 1];

    /// <summary>Własny zakres, który od klasy różni się tylko podanymi zmianami.</summary>
    public static StudyLevel Own(int classNumber, Action<OwnLevel> change)
    {
        var own = Class(classNumber).ToOwn("w1", "Mój zakres");
        change(own);
        return StudyLevel.Create(own);
    }

    /// <summary>Tematy z listy „Pytaj o” w podanej klasie.</summary>
    public static IReadOnlyList<EarTopic> GetTopics(TopicExercise exercise, int classNumber, string? setting = null) =>
        exercise.GetTopics(Class(classNumber), GetCode(exercise, classNumber, setting));

    /// <param name="setting">Null oznacza pozycję domyślną.</param>
    /// <param name="topics">Null oznacza tematy zaznaczone od razu po wejściu do ćwiczenia.</param>
    public static IReadOnlyList<EarQuestion> Questions(
        EarExercise exercise, int classNumber, int count, string? setting = null, IReadOnlyList<string>? topics = null,
        Tonality? tonality = null, bool bass = false)
    {
        var request = CreateRequest(exercise, classNumber, setting, topics, tonality, bass);
        return Enumerable.Range(0, count).Select(_ => exercise.Create(request)).ToList();
    }

    /// <summary>Zadania z działu „Teoria”; parametry jak w <see cref="Questions"/>.</summary>
    public static IReadOnlyList<BuildTask> Tasks(
        BuildExercise exercise, int classNumber, int count, string? setting = null, IReadOnlyList<string>? topics = null,
        Tonality? tonality = null, bool bass = false)
    {
        var request = CreateRequest(exercise, classNumber, setting, topics, tonality, bass);
        return Enumerable.Range(0, count).Select(_ => exercise.Create(request)).ToList();
    }

    internal static EarRequest CreateRequest(
        TopicExercise exercise, int classNumber, string? setting, IReadOnlyList<string>? topics, Tonality? tonality, bool bass)
    {
        var codes = GetTopics(exercise, classNumber, setting)
            .Where(topic => topics?.Contains(topic.Title) ?? topic.IsSelected)
            .Select(topic => topic.Code)
            .ToList();
        return new EarRequest(Class(classNumber), codes, GetCode(exercise, classNumber, setting), tonality, bass);
    }

    private static string? GetCode(TopicExercise exercise, int classNumber, string? setting)
    {
        var options = exercise.GetSetting(Class(classNumber));
        return setting is null ? options?.Default.Code : options!.Items.Single(item => item.Name == setting).Code;
    }
}
