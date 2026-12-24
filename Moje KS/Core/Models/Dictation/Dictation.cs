using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Nuta albo pauza dyktanda; przy pauzie liczy się tylko jej długość.</summary>
public sealed record DictationNote(MusicNote Note, bool IsRest = false)
{
    /// <summary>Numer nuty na środkowej linii: tam stoi rytm bez wysokości, a pauzy nie rozszerzają pięciolinii.</summary>
    public const int MiddleTreble = 29;
    public const int MiddleBass = 17;

    /// <summary>Długość w sześćdziesięcioczwórkach.</summary>
    public int Duration => Note.Duration;

    public static DictationNote Create(int number, string sign, int duration, bool isRest = false)
    {
        var (value, isDotted) = RhythmicValue.FromDuration(duration)
            ?? throw new System.ArgumentOutOfRangeException(nameof(duration));
        return new DictationNote(new MusicNote(number, sign, value.Name, isDotted), isRest);
    }

    public static DictationNote CreateRest(int duration, bool bass) =>
        Create(bass ? MiddleBass : MiddleTreble, "none", duration, isRest: true);

    public DictationNote WithDuration(int duration) => Create(Note.Number, Note.ChromaticSign, duration, IsRest);

    public bool Matches(DictationNote other, bool rhythmOnly) =>
        IsRest == other.IsRest && Duration == other.Duration
        && (IsRest || rhythmOnly || (Note.Number == other.Note.Number && Note.MidiKey == other.Note.MidiKey));

    /// <summary>Zapis taktu do porównywania.</summary>
    public static string Describe(IEnumerable<DictationNote> bar, bool rhythmOnly) => string.Join(" ", bar.Select(note =>
        (note.IsRest ? "p" : rhythmOnly ? "n" : $"{note.Note.Number}/{note.Note.MidiKey}") + ":" + note.Duration));
}

/// <summary>Głos podany uczniowi w dyktandzie dwugłosowym.</summary>
public sealed record DictationVoice(bool Bass, bool IsUpper, IReadOnlyList<IReadOnlyList<DictationNote>> Bars);

/// <summary>Wylosowane dyktando: melodia podzielona na pełne takty.</summary>
/// <param name="IsRhythmOnly">Zapisuje się tylko rytm. Nuty mają mimo to wysokości, żeby można było zagrać melodię.</param>
public sealed record Dictation(
    DictationKind Kind,
    Tonality Tonality,
    Metre Metre,
    bool Bass,
    bool IsRhythmOnly,
    IReadOnlyList<IReadOnlyList<DictationNote>> Bars)
{
    public DictationVoice? GivenVoice { get; init; }

    /// <summary>Tytuł znanej piosenki.</summary>
    public string? Title { get; init; }

    /// <summary>Błędny zapis do poprawienia; ma w każdym takcie tyle samo nut co <see cref="Bars"/>.</summary>
    public IReadOnlyList<IReadOnlyList<DictationNote>>? Mistaken { get; init; }

    /// <summary>Zapisy do wyboru, w tym jeden właściwy.</summary>
    public IReadOnlyList<IReadOnlyList<IReadOnlyList<DictationNote>>> Variants { get; init; } =
        System.Array.Empty<IReadOnlyList<IReadOnlyList<DictationNote>>>();

    public bool IsSameBar(IReadOnlyList<DictationNote> first, IReadOnlyList<DictationNote> second) =>
        DictationNote.Describe(first, IsRhythmOnly) == DictationNote.Describe(second, IsRhythmOnly);

    public bool IsSame(IReadOnlyList<IReadOnlyList<DictationNote>> other) =>
        other.Count == Bars.Count && Bars.Zip(other).All(pair => IsSameBar(pair.First, pair.Second));
}
