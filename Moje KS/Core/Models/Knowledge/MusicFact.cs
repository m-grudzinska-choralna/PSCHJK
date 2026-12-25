using System;
using System.Collections.Generic;

namespace KsztalcenieSluchu.Models;

/// <summary>Pojęcie z wiedzy o muzyce i jego krótkie wyjaśnienie.</summary>
/// <param name="Family">Pojęcia bliskie znaczeniem. Nie stoją obok siebie na kartach, bo dobrych odpowiedzi byłoby kilka.</param>
public sealed record MusicFact(string Name, int FromClass, FactGroup Group, string Meaning, string Family)
{
    /// <summary>Przykłady, po których też trzeba poznać pojęcie, np. „staccato” przy artykulacji.</summary>
    public IReadOnlyList<string> Examples { get; init; } = Array.Empty<string>();

    /// <summary>Co zagrać po odpowiedzi: temat i odpowiedź z ćwiczenia <see cref="WorkExercise"/>, taniec albo nagranie; null, gdy nie ma przykładu.</summary>
    public (string Topic, string Answer)? Sound { get; init; }
}

/// <summary>Rodzaj pojęć, czyli pozycja listy „Pytaj o”.</summary>
public sealed record FactGroup(string Code, string Title, string Description);
