using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Jedno zadanie testu: kilka przykładów z tego samego ćwiczenia.</summary>
/// <param name="Count">Liczba przykładów.</param>
/// <param name="Points">Punkty za jeden przykład.</param>
/// <param name="Plays">Ile razy można posłuchać przykładu; 0 oznacza zadanie bez dźwięku.</param>
public sealed record ExamTask(DictationKind Kind, int Count, int Points, int Plays = 0)
{
    /// <summary>Tyle odsłuchów, że nie trzeba ich liczyć.</summary>
    public const int Unlimited = 1000;

    public bool IsListening => Plays > 0;

    public bool IsLimited => Plays is > 0 and < Unlimited;

    /// <summary>Zaznaczone pozycje listy „Pytaj o”; null oznacza te, które przewiduje klasa.</summary>
    public IReadOnlyList<string>? Topics { get; init; }

    /// <summary>Dodatkowa opcja ćwiczenia; null oznacza domyślną.</summary>
    public string? Setting { get; init; }

    public int MaxPoints => Count * Points;

    public DictationKindInfo Info { get; } = DictationKindInfo.All.First(info => info.Kind == Kind);
}

/// <summary>
/// Układ próbnego testu CEA dla klasy 6: najpierw zadania ze słuchu, potem teoria. W roku szkolnym 2024/25 prawdziwy test miał 14 zadań:
/// 8 z kształcenia słuchu i 6 z wiedzy o muzyce. Arkuszy z poprzednich lat nie ma, więc rodzaje zadań i liczby odtworzeń są wzięte
/// z testów szkół w Odolanowie i Skawinie z 2020 r. oraz ze zbioru zadań dla nauczycieli z 2017 r.
/// </summary>
/// <param name="Minutes">Zero oznacza zestaw bez zegara.</param>
/// <param name="IsFree">Można wracać do każdego zadania, także ze słuchu.</param>
public sealed record ExamPlan(int Minutes, IReadOnlyList<ExamTask> Tasks, bool IsFree = false)
{
    /// <summary>Test trwa 60 minut, ale razem z rozdaniem i zebraniem arkuszy.</summary>
    public const int DefaultMinutes = 45;

    public int MaxPoints => Tasks.Sum(task => task.MaxPoints);

    /// <summary>Losuje rodzaje zadań. Interwały, trójdźwięki, gamy i korekta zapisu są zawsze.</summary>
    /// <param name="hasInstruments">Wczytały się brzmienia instrumentów, więc można pytać, co gra.</param>
    public static ExamPlan Create(Random random, bool hasInstruments = true)
    {
        ExamTask Pick(params ExamTask[] tasks) => tasks[random.Next(tasks.Length)];

        var voices = new ExamTask(DictationKind.Voices, 3, 1, Plays: 2);
        return new ExamPlan(DefaultMinutes, new[]
        {
            new ExamTask(DictationKind.Intervals, 5, 1, Plays: 2),
            new ExamTask(DictationKind.Chords, 5, 1, Plays: 2),
            new ExamTask(DictationKind.Scales, 3, 1, Plays: 2),
            Pick(
                new ExamTask(DictationKind.Cadences, 3, 1, Plays: 2),
                new ExamTask(DictationKind.Functions, 3, 1, Plays: 2),
                new ExamTask(DictationKind.WriteCadence, 1, 3, Plays: 6),
                new ExamTask(DictationKind.MelodyEnds, 3, 1, Plays: 2),
                new ExamTask(DictationKind.MelodyFeatures, 3, 1, Plays: 2)),
            Pick(
                new ExamTask(DictationKind.TrueOrFalse, 3, 1, Plays: 2),
                new ExamTask(DictationKind.WhichNotation, 3, 1, Plays: 2),
                new ExamTask(DictationKind.HowMany, 3, 1, Plays: 2),
                new ExamTask(DictationKind.SoundOrder, 1, 3, Plays: 5)),
            Pick(new ExamTask(DictationKind.Gaps, 1, 4, Plays: 6), new ExamTask(DictationKind.MelodyRhythm, 1, 4, Plays: 6)),
            new ExamTask(DictationKind.Errors, 1, 4, Plays: 6),
            hasInstruments ? Pick(new ExamTask(DictationKind.Instruments, 3, 1, Plays: 2), voices) : voices,
            Pick(
                new ExamTask(DictationKind.Works, 3, 1, Plays: 2),
                new ExamTask(DictationKind.Dances, 3, 1, Plays: 2),
                new ExamTask(DictationKind.EpochSounds, 3, 1, Plays: 2)),
            Pick(
                new ExamTask(DictationKind.BuildInterval, 3, 2),
                new ExamTask(DictationKind.BuildChord, 3, 2),
                new ExamTask(DictationKind.KeyChords, 3, 2),
                new ExamTask(DictationKind.WriteScale, 3, 2),
                new ExamTask(DictationKind.ResolvedIntervals, 3, 2),
                new ExamTask(DictationKind.BarOrder, 3, 2),
                new ExamTask(DictationKind.FinishMelody, 1, 6),
                new ExamTask(DictationKind.Transposition, 1, 6)),
            Pick(
                new ExamTask(DictationKind.ReadKeys, 3, 1),
                new ExamTask(DictationKind.CircleOfFifths, 3, 1),
                new ExamTask(DictationKind.ReadChords, 3, 1),
                new ExamTask(DictationKind.ReadFunctions, 3, 1),
                new ExamTask(DictationKind.ReadScales, 3, 1),
                new ExamTask(DictationKind.ReadSequences, 3, 1)),
            Pick(new ExamTask(DictationKind.Terms, 2, 1), new ExamTask(DictationKind.Signs, 2, 1)),
            new ExamTask(DictationKind.WorkElements, 3, 1),
            new ExamTask(DictationKind.Epochs, 3, 1)
        });
    }
}
