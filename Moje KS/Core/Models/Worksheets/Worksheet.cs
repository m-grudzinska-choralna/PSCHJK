using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Jedno ćwiczenie w zestawie.</summary>
public sealed class WorksheetTask
{
    /// <summary>Ćwiczenia, z których da się ułożyć zestaw: takie, po których program sam liczy punkty.</summary>
    public static IReadOnlyList<DictationKindInfo> Kinds { get; } = DictationKindInfo.All.Where(info => info.Mode switch
    {
        DictationMode.Series or DictationMode.Order or DictationMode.Reading or DictationMode.Construction
            or DictationMode.ChordWriting or DictationMode.Bars => true,
        DictationMode.Writing => info.Kind is DictationKind.Rhythm or DictationKind.Melody or DictationKind.MelodyRhythm
            or DictationKind.Gaps or DictationKind.Errors or DictationKind.TwoVoices or DictationKind.FinishMelody,
        _ => false
    }).ToList();

    /// <summary>Nazwa z <see cref="DictationKind"/>.</summary>
    public string Kind { get; set; } = string.Empty;

    /// <summary>Liczba przykładów.</summary>
    public int Count { get; set; }

    /// <summary>Kod dodatkowej opcji; null oznacza domyślną.</summary>
    public string? Setting { get; set; }

    /// <summary>Kody pozycji listy „Pytaj o”; null oznacza te, które przewiduje klasa.</summary>
    public List<string>? Topics { get; set; }

    /// <summary>Nazwa zrozumiała bez kafelka, np. „Dyktando rytmiczne”.</summary>
    public static string GetTitle(DictationKindInfo info) =>
        info.Kind is DictationKind.Rhythm or DictationKind.Melody or DictationKind.MelodyRhythm or DictationKind.TwoVoices
            ? $"Dyktando {info.Title.ToLowerInvariant()}"
            : info.Title;

    internal DictationKindInfo? Info => Kinds.FirstOrDefault(info => info.Kind.ToString() == Kind);

    /// <param name="isLimited">Odsłuchów jest tyle, ile na teście, a bez tego dowolnie wiele.</param>
    internal ExamTask CreateTask(bool isLimited)
    {
        var info = Info!;
        var (points, plays) = info.Mode switch
        {
            // Punkt za każdy z dwóch taktów i za koniec na tonice
            _ when info.Kind == DictationKind.FinishMelody => (3, 6),
            DictationMode.Writing => (4, 6),
            DictationMode.Construction or DictationMode.Bars => (2, 0),
            DictationMode.ChordWriting => (3, 6),
            DictationMode.Order => (3, 5),
            DictationMode.Reading => (1, 0),
            DictationMode.Series when TopicExercise.Create(info.Kind).IsRead(Setting) => (1, 0),
            _ => (1, 2)
        };
        return new ExamTask(info.Kind, Count, points, plays == 0 || isLimited ? plays : ExamTask.Unlimited) { Topics = Topics, Setting = Setting };
    }
}

/// <summary>Zestaw zadań od nauczyciela. Każdy uczeń dostaje inne przykłady, a zależą one tylko od zestawu i numeru ucznia.</summary>
public sealed class Worksheet
{
    /// <summary>
    /// Zmienia się razem z losowaniem: po takiej zmianie ten sam numer daje inne przykłady, więc stare linki i klucze przestają pasować.
    /// Pilnuje tego test ze wzorcem przykładów.
    /// </summary>
    public const int CurrentVersion = 1;

    public const int MaxPupils = 40;
    public const int MaxTasks = 8;
    public const int MaxCount = 10;

    public int Version { get; set; } = CurrentVersion;

    /// <summary>Numer losowania.</summary>
    public int Number { get; set; }

    /// <summary>Klasa 1–6; przy własnym zakresie ta, od której on wychodzi.</summary>
    public int Class { get; set; } = 1;

    public OwnLevel? Own { get; set; }

    public List<WorksheetTask> Tasks { get; set; } = new();

    /// <summary>Słuchać można tylko kilka razy.</summary>
    public bool IsLimited { get; set; }

    /// <summary>Liczba uczniów. Od niej nie zależą ani przykłady, ani kody.</summary>
    public int Pupils { get; set; }

    // ---- Tylko u nauczyciela, bez miejsca w linku ----

    public DateOnly Day { get; set; }

    /// <summary>Punkty za kolejne zadania według numeru ucznia, odczytane z kodów.</summary>
    public Dictionary<int, List<int>> Results { get; set; } = new();

    internal StudyLevel CreateLevel() => Own is null ? StudyLevel.Classes[Class - 1] : StudyLevel.Create(Own);

    internal ExamPlan CreatePlan() => new(Minutes: 0, Tasks.Select(task => task.CreateTask(IsLimited)).ToList(), IsFree: true);

    /// <summary>Przykłady jednego ucznia.</summary>
    internal ExamSession CreateSession(int pupil) => new(CreatePlan(), unchecked((Number * 100) + pupil), CreateLevel());

    /// <summary>Czy z zapisu da się ułożyć zestaw. Link mógł się uciąć albo ktoś go zmienił.</summary>
    internal bool IsValid =>
        Class is >= 1 and <= 6
        && Number >= 0
        && (Own is null || Own is { Code: not null, Name: not null, Tonalities: not null, Metres: not null, Intervals: not null, Chords: not null, Rhythms: not null, Features: not null })
        && Tasks is { Count: >= 1 and <= MaxTasks }
        && Tasks.All(task => task is { Info: not null, Count: >= 1 and <= MaxCount, Topics: null or { Count: > 0 } })
        && Results is not null && Results.Values.All(points => points is not null && points.Count == Tasks.Count);
}
