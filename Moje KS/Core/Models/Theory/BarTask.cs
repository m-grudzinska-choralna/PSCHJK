using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Co uczeń robi z rytmem.</summary>
public enum BarTaskKind
{
    /// <summary>Stawia kreski taktowe.</summary>
    Lines,

    /// <summary>Łączy i rozdziela belki.</summary>
    Beams,

    /// <summary>Dopisuje brakujące nuty albo pauzy.</summary>
    Values
}

/// <summary>Zadanie z taktami na jednej linii: kreski taktowe, belki albo brakujące wartości.</summary>
/// <param name="Bars">Dobry rytm, podzielony na takty. Nuty są ponumerowane kolejno przez wszystkie takty.</param>
/// <param name="Text">Polecenie.</param>
/// <param name="Hint">Wskazówka, jak zacząć.</param>
/// <param name="Explanation">Zasada, z której wynika rozwiązanie.</param>
public sealed record BarTask(
    BarTaskKind Kind, Metre Metre, IReadOnlyList<IReadOnlyList<DictationNote>> Bars, string Text, string Hint, string Explanation)
{
    private const int Tempo = 84;

    /// <summary>To, co sprawdza zadanie, w podsumowaniu wyników.</summary>
    public required string Asked { get; init; }

    /// <summary>Nuty połączone z następną, zanim uczeń coś zmieni.</summary>
    public IReadOnlyList<int> Joined { get; init; } = Array.Empty<int>();

    /// <summary>Nuty, których brakuje.</summary>
    public IReadOnlyList<int> Blanks { get; init; } = Array.Empty<int>();

    /// <summary>Wartości do wyboru; pauzy są ujemne.</summary>
    public IReadOnlyList<int> Values { get; init; } = Array.Empty<int>();

    public IReadOnlyList<DictationNote> Notes { get; } = Bars.SelectMany(bar => bar).ToList();

    /// <summary>Miejsca do kliknięcia: numery nut, za którymi może stać kreska albo od których może iść belka.</summary>
    public IReadOnlyList<int> Gaps => Kind switch
    {
        // Kreska nigdy nie przecina belki, więc miejsca są tylko między grupami
        BarTaskKind.Lines => Enumerable.Range(0, Notes.Count - 1).Except(BarRules.FindBeams(Bars, Metre)).ToList(),
        BarTaskKind.Beams => BarRules.FindJoinable(Bars),
        _ => Array.Empty<int>()
    };

    /// <summary>Nuty, za którymi kończy się takt, bez ostatniego.</summary>
    internal IReadOnlyList<int> BarEnds => Bars.Take(Bars.Count - 1).Select((_, index) => Bars.Take(index + 1).Sum(bar => bar.Count) - 1).ToList();

    /// <summary>Odpowiedź do podsumowania „Co już umiem”.</summary>
    public StudyAnswer CreateResult(BarCheck check) => new() { Asked = Asked, Right = check.Right, Total = check.Total };

    /// <summary>Rytm z pulsem, żeby było słychać takty.</summary>
    public IReadOnlyList<NoteSound.ScoreTone> CreateScore() =>
        DictationPlayback.Create(new[] { Bars }, Metre, Tempo, isFlat: true, countIn: false, hasPulse: true);

    /// <summary>Cały dobry zapis. Dopisane wartości są zielone.</summary>
    public IReadOnlyList<SheetRow> CreateSolution()
    {
        var work = new BarAnswer(this);
        work.Solve();
        return work.CreateRows(isEditable: false, isMarked: Kind == BarTaskKind.Values);
    }

    /// <summary>Rozwiązanie w tekście, np. „3/4: 1/8+1/8, 1/4, [1/4] | …”; plus to belka, a w nawiasie stoi dopisana wartość.</summary>
    public string Describe()
    {
        var beams = Kind == BarTaskKind.Beams ? BarRules.FindBeams(Bars, Metre).ToHashSet() : new HashSet<int>();
        var ends = BarEnds;
        return $"{Metre}: " + string.Concat(Notes.Select((note, index) =>
            (Blanks.Contains(index) ? $"[{BarRules.Describe(note)}]" : BarRules.Describe(note))
            + (index == Notes.Count - 1 ? string.Empty : beams.Contains(index) ? "+" : ends.Contains(index) ? " | " : ", ")));
    }
}

/// <summary>Pomyłka między dwiema sąsiednimi nutami.</summary>
public enum BeamMistake
{
    None,

    /// <summary>Nuty jednej miary nie mają wspólnej belki.</summary>
    Separated,

    /// <summary>Belka łączy nuty, które należą do różnych miar.</summary>
    Across,

    /// <summary>Belka przechodzi przez środek taktu na cztery.</summary>
    AcrossMiddle
}

/// <summary>
/// Zasady zapisu taktów. Podstawa programowa, s. 213: grupowanie w taktach 2/4, 3/4, 4/4, 3/8 i 6/8. Belka łączy nuty jednej miary,
/// a same ósemki w taktach ćwierćnutowych można łączyć także po kilka miar, byle nie przez środek taktu 4/4.
/// </summary>
public static class BarRules
{
    private const int Eighth = RhythmicValue.Quarter / 2;

    /// <summary>Nuty jednego rytmu, bez wysokości.</summary>
    internal static SheetNote ToSheet(DictationNote note) => DictationSheet.CreateNote(DictationSheet.ToMiddleLine(note, bass: false), rhythmOnly: true);

    /// <summary>Nuty taktu z belkami według zasad.</summary>
    internal static IReadOnlyList<SheetNote> Group(IEnumerable<DictationNote> bar, Metre metre) => RhythmicGrouping.CreateBar(bar.Select(ToSheet).ToList(), metre);

    /// <summary>Numery nut, od których belka idzie do następnej.</summary>
    public static IReadOnlyList<int> FindBeams(IReadOnlyList<IReadOnlyList<DictationNote>> bars, Metre metre) => bars
        .SelectMany(bar => Group(bar, metre))
        .Select((note, index) => (note, index)).Where(item => item.note.BeamsToNext > 0).Select(item => item.index)
        .ToList();

    /// <summary>Numery nut, które da się połączyć z następną w takcie. Nuty trioli są połączone zawsze, więc się ich nie zmienia.</summary>
    public static IReadOnlyList<int> FindJoinable(IReadOnlyList<IReadOnlyList<DictationNote>> bars)
    {
        var result = new List<int>();
        var start = 0;
        foreach (var bar in bars)
        {
            result.AddRange(Enumerable.Range(0, bar.Count - 1).Where(index => CanBeam(bar[index]) && CanBeam(bar[index + 1])).Select(index => start + index));
            start += bar.Count;
        }

        return result;
    }

    private static bool CanBeam(DictationNote note) => note is { IsRest: false, Note: { IsTriplet: false, RhythmicValue.Flags: > 0 } };

    /// <summary>Sprawdza belki jednego taktu.</summary>
    /// <param name="isJoined">Czy nuta o tym numerze jest połączona z następną.</param>
    /// <returns>Po jednej ocenie na każde miejsce między nutami.</returns>
    public static IReadOnlyList<BeamMistake> CheckBeams(IReadOnlyList<DictationNote> bar, Metre metre, Func<int, bool> isJoined)
    {
        var standard = Group(bar, metre);
        return Enumerable.Range(0, bar.Count - 1).Select(index =>
            standard[index].BeamsToNext > 0 ? isJoined(index) ? BeamMistake.None : BeamMistake.Separated
            : isJoined(index) ? CheckLongBeam(bar, metre, isJoined, index)
            : BeamMistake.None).ToList();
    }

    // Belka dłuższa niż jedna miara
    private static BeamMistake CheckLongBeam(IReadOnlyList<DictationNote> bar, Metre metre, Func<int, bool> isJoined, int index)
    {
        var first = index;
        while (first > 0 && isJoined(first - 1))
        {
            first--;
        }

        var last = index + 1;
        while (last < bar.Count - 1 && isJoined(last))
        {
            last++;
        }

        var start = bar.Take(first).Sum(note => note.Duration);
        var end = bar.Take(last + 1).Sum(note => note.Duration);
        if (metre.Unit != 4 || !metre.IsGroupBorder(start) || !metre.IsGroupBorder(end)
            || bar.Skip(first).Take(last - first + 1).Any(note => note.Duration != Eighth))
        {
            return BeamMistake.Across;
        }

        const int middle = RhythmicValue.Whole / 2;
        return metre.Length == RhythmicValue.Whole && start < middle && end > middle ? BeamMistake.AcrossMiddle : BeamMistake.None;
    }

    // ---- Opisy ----

    /// <summary>Wartość w tekście, np. „1/4.” albo „p 1/8”.</summary>
    public static string Describe(DictationNote note)
    {
        var (value, isDotted, isTriplet) = RhythmicValue.FromDuration(note.Duration)!.Value;
        return (note.IsRest ? "p " : string.Empty)
            + (value.ReciprocalLength > 1 ? $"1/{value.ReciprocalLength}" : "1") + (isDotted ? "." : string.Empty) + (isTriplet ? "t" : string.Empty);
    }

    /// <summary>Porównuje długość taktu z metrum w tych samych wartościach, np. „tyle co 5 ósemek, a w metrum 2/4 powinien trwać tyle co 4”.</summary>
    public static string Compare(int length, Metre metre)
    {
        var names = new[]
        {
            (Length: RhythmicValue.Quarter, One: "ćwierćnuta", Few: "ćwierćnuty", Many: "ćwierćnut"),
            (Length: Eighth, One: "ósemka", Few: "ósemki", Many: "ósemek"),
            (Length: Eighth / 2, One: "szesnastka", Few: "szesnastki", Many: "szesnastek")
        };
        var unit = names.First(name => name.Length <= metre.Beat && length % name.Length == 0 && metre.Length % name.Length == 0);
        return $"tyle co {PolishText.Count(length / unit.Length, unit.One, unit.Few, unit.Many)}, a w metrum {metre} powinien trwać tyle co {metre.Length / unit.Length}";
    }
}
