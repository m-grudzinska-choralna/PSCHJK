using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Ćwiczenie, w którym uczeń pisze na pięciolinii to, co każe polecenie. Zakres według podstawy programowej, część „zapisuje”.</summary>
public abstract class BuildExercise : TopicExercise
{
    protected const string Up = "up";
    protected const string Down = "down";
    protected const string UpAndDown = "up-down";

    private static readonly EarSettingItem[] Directions =
    {
        new(Up, "w górę"),
        new(Down, "w dół"),
        new(UpAndDown, "raz w górę, raz w dół")
    };

    private static readonly EarSettingItem[] SignPlaces =
    {
        new(nameof(BuildSigns.Given), "są przy kluczu"),
        new(nameof(BuildSigns.AtClef), "piszę przy kluczu"),
        new(nameof(BuildSigns.AtNotes), "piszę przy nutach")
    };

    private readonly EarDeck _topics;

    // Osobne talie, bo zadania w dur i w moll przeplatają się
    private readonly EarDeck _keys;
    private readonly EarDeck _minorKeys;

    protected BuildExercise(Random? random) : base(random)
    {
        _topics = new EarDeck(Random);
        _keys = new EarDeck(Random);
        _minorKeys = new EarDeck(Random);
    }

    public override bool HasClef => true;

    public override int MinTopics => 1;

    /// <exception cref="NoMaterialException">Z tego tematu i materiału nie da się ułożyć zadania.</exception>
    public abstract BuildTask Create(EarRequest request);

    public override void Reset()
    {
        _topics.Reset();
        _keys.Reset();
        _minorKeys.Reset();
    }

    /// <summary>Następny temat z zaznaczonych.</summary>
    protected string DrawTopic(IEnumerable<string> codes) => _topics.Draw(codes);

    /// <summary>Tonacja wybrana w opcjach albo następna z podanych.</summary>
    protected Tonality DrawTonality(EarRequest request, IReadOnlyList<Tonality> keys)
    {
        if (request.Tonality is { } chosen)
        {
            return chosen;
        }

        var name = (keys.Any(key => key.IsMajor) ? _keys : _minorKeys).Draw(keys.Select(key => key.Name));
        return keys.First(key => key.Name == name);
    }

    // ---- Kierunek budowania ----

    protected static EarSetting CreateDirectionSetting(string initial) =>
        new("Od podanej nuty", Directions, Directions.First(item => item.Code == initial));

    /// <returns>1 w górę, -1 w dół.</returns>
    protected int GetDirection(string? setting) => setting switch
    {
        Up => 1,
        Down => -1,
        _ => Random.Next(2) == 0 ? 1 : -1
    };

    protected static string Describe(int direction) => direction > 0 ? "w górę" : "w dół";

    // ---- Znaki tonacji ----

    /// <summary>Null, gdy żadna tonacja zakresu nie ma znaków.</summary>
    protected static EarSetting? CreateSignSetting(StudyLevel level, BuildSigns initial) =>
        EarKeys.Get(level).All(tonality => tonality.KeySignLetters.Count == 0) ? null
            : new EarSetting("Znaki tonacji", SignPlaces, SignPlaces.First(item => item.Code == initial.ToString()));

    protected static BuildSigns GetSigns(string? setting) => setting is null ? BuildSigns.Given : Enum.Parse<BuildSigns>(setting);

    /// <summary>Początek podpowiedzi o tym, co zrobić ze znakami tonacji.</summary>
    protected static string DescribeSigns(BuildSigns signs) => signs switch
    {
        BuildSigns.AtClef => "Dopisz znaki przy kluczu, jeśli ta tonacja je ma. ",
        BuildSigns.AtNotes => "Znaki tonacji pisz przy nutach. ",
        _ => string.Empty
    };

    /// <summary>Zasada, z której wynikają znaki przy kluczu. Nie podaje ich nazw.</summary>
    protected static string ExplainKey(Tonality tonality)
    {
        var count = tonality.KeySignLetters.Count;
        return "Popraw znaki przy kluczu. " + (
            !tonality.IsMajor ? $"Tonacja {tonality} ma takie same jak {tonality.Relative}."
            : count == 0 ? $"Tonacja {tonality} ich nie ma."
            : tonality.KeySign == "krzyzyk" ? "Ostatni krzyżyk to VII stopień gamy durowej."
            : count == 1 ? $"Tonacja {tonality} ma jeden bemol."
            : "Przedostatni bemol to tonika gamy durowej.");
    }

    /// <summary>Znaki dźwięków gamy durowej albo molowej harmonicznej.</summary>
    protected static string ExplainSigns(Tonality tonality) =>
        $"Gama {tonality} {(tonality.KeySignLetters.Count == 0 ? string.Empty : "ma ")}{TheoryText.DescribeKeySigns(tonality)}"
        + (tonality.IsMajor ? "." : ", a w odmianie harmonicznej podwyższa się VII stopień.");

    /// <param name="given">To, co wyszło uczniowi; null, gdy nie ma to nazwy.</param>
    protected static StudyAnswer CreateResult(string asked, bool isRight, string? given = null) =>
        isRight ? StudyAnswer.Create(asked, given: null)
        : given is not null && given != asked ? StudyAnswer.Create(asked, given)
        : new StudyAnswer { Asked = asked, Total = 1 };
}
