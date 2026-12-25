using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Nuta albo pauza dyktanda; przy pauzie liczy się tylko jej długość.</summary>
/// <param name="IsTied">Łuk łączy nutę z następną, która ją przedłuża.</param>
public sealed record DictationNote(MusicNote Note, bool IsRest = false, bool IsTied = false)
{
    /// <summary>Numer nuty na środkowej linii: tam stoi rytm bez wysokości, a pauzy nie rozszerzają pięciolinii.</summary>
    public const int MiddleTreble = 29;
    public const int MiddleBass = 17;

    public int Duration => Note.Duration;

    public static DictationNote Create(int number, string sign, int duration, bool isRest = false)
    {
        var (value, isDotted, isTriplet) = RhythmicValue.FromDuration(duration)
            ?? throw new System.ArgumentOutOfRangeException(nameof(duration));
        return new DictationNote(new MusicNote(number, sign, value.Name, isDotted, isTriplet), isRest);
    }

    public static DictationNote CreateRest(int duration, bool bass) =>
        Create(bass ? MiddleBass : MiddleTreble, "none", duration, isRest: true);

    public DictationNote WithDuration(int duration) => Create(Note.Number, Note.ChromaticSign, duration, IsRest) with { IsTied = IsTied };

    /// <summary>Ta sama nuta na pięciolinii. Pauzy i nuty samego rytmu nie mają wysokości, więc nie mogą się nią różnić.</summary>
    public bool HasSamePitch(DictationNote other, bool rhythmOnly) =>
        IsRest || rhythmOnly || (Note.Number == other.Note.Number && Note.MidiKey == other.Note.MidiKey);

    /// <summary>Taka sama w zapisie, bez łuku.</summary>
    public bool Matches(DictationNote other, bool rhythmOnly) =>
        IsRest == other.IsRest && Duration == other.Duration && HasSamePitch(other, rhythmOnly);

    /// <summary>Łuk przedłuża tylko nutę, za którą stoi druga taka sama.</summary>
    public bool CanBeTiedTo(DictationNote next, bool rhythmOnly) => !IsRest && !next.IsRest && HasSamePitch(next, rhythmOnly);

    /// <summary>Zapis taktu do porównywania.</summary>
    public static string Describe(IEnumerable<DictationNote> bar, bool rhythmOnly) => string.Join(" ", bar.Select(note =>
        (note.IsRest ? "p" : rhythmOnly ? "n" : $"{note.Note.Number}/{note.Note.MidiKey}") + ":" + note.Duration + (note.IsTied ? "~" : string.Empty)));
}

/// <summary>Głos podany uczniowi w dyktandzie dwugłosowym.</summary>
public sealed record DictationVoice(bool Bass, bool IsUpper, IReadOnlyList<IReadOnlyList<DictationNote>> Bars);

/// <summary>Wylosowane dyktando: melodia podzielona na takty. Niepełne są tylko przedtakt i dopełniający go ostatni takt.</summary>
/// <param name="IsRhythmOnly">Zapisuje się tylko rytm. Nuty mają mimo to wysokości, żeby można było zagrać melodię.</param>
public sealed record Dictation(
    DictationKind Kind,
    Tonality Tonality,
    Metre Metre,
    bool Bass,
    bool IsRhythmOnly,
    IReadOnlyList<IReadOnlyList<DictationNote>> Bars)
{
    /// <summary>Długość przedtaktu, czyli niepełnego taktu na początku; 0, gdy melodia zaczyna się od pełnego.</summary>
    public int Upbeat { get; init; }

    /// <summary>Odmiana moll, którą da się poznać po dźwiękach melodii; null w dur i wtedy, gdy melodia nie ma tych stopni.</summary>
    public MinorVariant? Variant { get; init; }

    /// <summary>Liczba taktów bez przedtaktu, tak jak się je numeruje.</summary>
    public int NumberedBars => Upbeat > 0 ? Bars.Count - 1 : Bars.Count;

    public int GetLength(int bar) => GetLength(Metre, Upbeat, bar, Bars.Count);

    /// <summary>Długość taktu; ostatni jest krótszy o przedtakt.</summary>
    public static int GetLength(Metre metre, int upbeat, int bar, int count) =>
        upbeat == 0 ? metre.Length : bar == 0 ? upbeat : bar == count - 1 ? metre.Length - upbeat : metre.Length;

    /// <summary>Numer taktu od 1; null dla przedtaktu, którego się nie numeruje.</summary>
    public int? GetNumber(int bar) => GetNumber(Upbeat, bar);

    public static int? GetNumber(int upbeat, int bar) => upbeat == 0 ? bar + 1 : bar == 0 ? null : bar;

    /// <summary>W „Dokończ melodię” takt, od którego zaczyna się następnik. Wcześniejsze są podane, a dalsze to tylko przykład.</summary>
    public int ConsequentStart => Kind == DictationKind.FinishMelody ? Bars.Count / 2 : 0;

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

    /// <summary>Brzmi tak samo. Ta sama długość może być zapisana jedną nutą albo dwiema połączonymi łukiem.</summary>
    public bool IsSame(IReadOnlyList<IReadOnlyList<DictationNote>> other) =>
        other.Count == Bars.Count && DictationSound.AreSame(DictationSound.Find(this, Bars), DictationSound.Find(this, other), IsRhythmOnly);
}
