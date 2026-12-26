using System;
using System.Collections.Generic;

namespace KsztalcenieSluchu.Models;

/// <summary>Pozycja listy „Pytaj o”.</summary>
/// <param name="IsSelected">Zaznaczona od razu po wejściu do ćwiczenia; reszta jest dla chętnych.</param>
public sealed record EarTopic(string Code, string Title, string Description, bool IsSelected = true);

/// <summary>Dodatkowa opcja ćwiczenia, np. sposób grania.</summary>
public sealed record EarSetting(string Title, IReadOnlyList<EarSettingItem> Items, EarSettingItem Default);

public sealed record EarSettingItem(string Code, string Name)
{
    public override string ToString() => Name;
}

/// <param name="Topics">Kody zaznaczonych pozycji z <see cref="TopicExercise.GetTopics"/>.</param>
/// <param name="Setting">Kod wybranej pozycji z <see cref="TopicExercise.GetSetting"/>.</param>
/// <param name="Tonality">Null oznacza losową z zakresu klasy.</param>
public sealed record EarRequest(StudyLevel Level, IReadOnlyList<string> Topics, string? Setting, Tonality? Tonality, bool Bass);

/// <summary>Ćwiczenie w serii pytań o pozycje zaznaczone na liście „Pytaj o”.</summary>
public abstract class TopicExercise
{
    protected TopicExercise(Random? random) => Random = random ?? new Random();

    protected Random Random { get; }

    /// <summary>Ćwiczenie podanego rodzaju. Z tym samym losowaniem układa te same pytania.</summary>
    public static TopicExercise Create(DictationKind kind, Random? random = null) => kind switch
    {
        DictationKind.Intervals => new HarmonyExercise(isChords: false, random),
        DictationKind.Chords => new HarmonyExercise(isChords: true, random),
        DictationKind.Scales => new ScaleExercise(random),
        DictationKind.Degrees => new DegreeExercise(random),
        DictationKind.Functions => new FunctionExercise(random),
        DictationKind.Cadences => new CadenceExercise(random),
        DictationKind.WriteCadence => new WriteCadenceExercise(random),
        DictationKind.MelodyFeatures => new MelodyFeatureExercise(random),
        DictationKind.MelodyEnds => new MelodyEndsExercise(random),
        DictationKind.Instruments => new InstrumentExercise(random),
        DictationKind.WriteNotes => new WriteNotesExercise(random),
        DictationKind.WriteScale => new WriteScaleExercise(random),
        DictationKind.BuildInterval => new BuildIntervalExercise(random),
        DictationKind.KeyChords => new KeyChordsExercise(random),
        DictationKind.BuildChord => new BuildChordExercise(random),
        DictationKind.ResolvedIntervals => new ResolvedIntervalsExercise(random),
        DictationKind.ReadChords => new ReadChordsExercise(random),
        DictationKind.ReadKeys => new ReadKeysExercise(random),
        DictationKind.ReadFunctions => new ReadFunctionsExercise(random),
        DictationKind.ReadScales => new ReadScalesExercise(random),
        DictationKind.TrueOrFalse => new TrueOrFalseExercise(random),
        DictationKind.WhichNotation => new WhichNotationExercise(random),
        DictationKind.SoundOrder => new SoundOrderExercise(random),
        DictationKind.SameOrDifferent => new SameOrDifferentExercise(random),
        DictationKind.HowMany => new HowManyExercise(random),
        DictationKind.Performance => new PerformanceExercise(random),
        DictationKind.Signs => new SignsExercise(random),
        DictationKind.Terms => new TermsExercise(random),
        DictationKind.Dances => new DancesExercise(random),
        DictationKind.Voices => new VoicesExercise(random),
        DictationKind.FolkInstruments => new FolkExercise(random),
        DictationKind.EpochSounds => new EpochSoundsExercise(random),
        DictationKind.Epochs => new EpochsExercise(random),
        DictationKind.Works => new WorkExercise(random),
        DictationKind.WorkElements => new WorkElementsExercise(random),
        DictationKind.CircleOfFifths => new CircleExercise(random),
        DictationKind.BarOrder => new BarExercise(random),
        DictationKind.Transposition => new TranspositionExercise(random),
        DictationKind.WriteSequence => new WriteSequenceExercise(random),
        DictationKind.ReadSequences => new ReadSequencesExercise(random),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    /// <summary>To, o co można pytać. Zależy też od ustawienia, bo np. gamy granej tylko w górę nie da się rozpoznać jako melodycznej.</summary>
    public abstract IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting);

    /// <summary>Tyle pozycji trzeba zaznaczyć, żeby było o co pytać.</summary>
    public abstract int MinTopics { get; }

    public virtual EarSetting? GetSetting(StudyLevel level) => null;

    /// <summary>Tonacje do wyboru w opcjach; pusta lista, gdy wybór nic by nie dawał.</summary>
    public virtual IReadOnlyList<Tonality> GetTonalities(StudyLevel level) => Array.Empty<Tonality>();

    /// <summary>Czy w opcjach można wybrać klucz basowy.</summary>
    public virtual bool HasClef => false;

    /// <summary>Bez nagrań instrumentów pytanie nie miałoby sensu.</summary>
    public virtual bool NeedsRecordings => false;

    /// <summary>Tempo jest częścią zagadki albo brzmią nagrania, więc nie można grać wolniej.</summary>
    public virtual bool HasFixedTempo => NeedsRecordings;

    /// <summary>Uczeń patrzy albo czyta, a dźwięk zdradziłby odpowiedź, więc posłuchać można dopiero po niej.</summary>
    public virtual bool IsRead(string? setting) => false;

    /// <summary>Liczba pytań w serii.</summary>
    public virtual int SeriesLength => 10;

    /// <summary>Nowa seria: losowanie zaczyna się od początku.</summary>
    public abstract void Reset();

    protected T Pick<T>(IReadOnlyList<T> items) => items[Random.Next(items.Count)];
}
