using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Ocena następnika, który uczeń sam ułożył. Nie ma jednej dobrej odpowiedzi, więc liczą się tylko zasady: pełne takty, dźwięki z gamy,
/// koniec na tonice i melodia, która nie stoi w miejscu. Urody program nie ocenia.
/// </summary>
/// <param name="FirstWritten">Pierwszy takt, który pisał uczeń.</param>
/// <param name="UnfilledBars">Takty za krótkie albo za długie.</param>
/// <param name="SilentBars">Pełne takty z samych pauz.</param>
/// <param name="ForeignNotes">Dźwięki spoza gamy.</param>
/// <param name="EndsOnTonic">Ostatni takt jest pełny, a ostatni dźwięk to tonika.</param>
/// <param name="HasMovement">Następnik ma co najmniej tyle różnych dźwięków, ile podaje <see cref="LeastPitches"/>.</param>
public sealed record ConsequentCheck(
    int FirstWritten,
    int BarCount,
    IReadOnlyList<int> UnfilledBars,
    IReadOnlyList<int> SilentBars,
    IReadOnlyList<(int Bar, int Index)> ForeignNotes,
    bool EndsOnTonic,
    bool HasMovement)
{
    /// <summary>Same powtórzone toniki spełniałyby pozostałe zasady, a melodii by nie było.</summary>
    public const int LeastPitches = 3;

    private const int Sixth = 5;
    private const int Seventh = 6;

    /// <param name="bars">Cała melodia, razem z poprzednikiem.</param>
    public static ConsequentCheck Create(Dictation dictation, IReadOnlyList<IReadOnlyList<DictationNote>> bars, int firstWritten)
    {
        var written = Enumerable.Range(firstWritten, bars.Count - firstWritten).ToList();
        var unfilled = written.Where(bar => bars[bar].Sum(note => note.Duration) != dictation.GetLength(bar)).ToList();
        var consequent = bars.Skip(dictation.ConsequentStart).SelectMany(bar => bar).Where(note => !note.IsRest).ToList();
        return new ConsequentCheck(
            firstWritten, bars.Count, unfilled,
            written.Except(unfilled).Where(bar => bars[bar].All(note => note.IsRest)).ToList(),
            written.SelectMany(bar => Enumerable.Range(0, bars[bar].Count).Select(index => (bar, index)))
                .Where(place => bars[place.bar][place.index] is { IsRest: false } note && !IsInKey(dictation.Tonality, note.Note)).ToList(),
            !unfilled.Contains(bars.Count - 1) && bars[^1].LastOrDefault(note => !note.IsRest) is { } last && IsTonic(dictation.Tonality, last.Note),
            consequent.Select(note => note.Note.MidiKey).Distinct().Count() >= LeastPitches);
    }

    public bool IsRight => WrongBars.Count == 0 && HasMovement;

    /// <summary>Takty do poprawienia. Zły koniec należy do ostatniego.</summary>
    public IReadOnlyList<int> WrongBars => BadBars.Concat(EndsOnTonic ? Array.Empty<int>() : new[] { BarCount - 1 }).Distinct().OrderBy(bar => bar).ToList();

    private IEnumerable<int> BadBars => UnfilledBars.Concat(SilentBars).Concat(ForeignNotes.Select(note => note.Bar)).Distinct();

    /// <summary>Punkt za każdy dobry takt i za koniec na tonice.</summary>
    public int Total => BarCount - FirstWritten + 1;

    /// <summary>Melodia, która stoi w miejscu, nie dostaje wszystkich punktów nawet wtedy, gdy reszta jest dobra.</summary>
    public int Right => Math.Min(HasMovement ? Total : Total - 1, Total - BadBars.Count() - (EndsOnTonic ? 0 : 1));

    /// <summary>W moll stopnie VI i VII mogą być podwyższone albo nie, bo uczeń sam wybiera odmianę.</summary>
    internal static bool IsInKey(Tonality tonality, MusicNote note)
    {
        var degree = DictationGenerator.GetDegree(tonality, note.Number);
        return HasSign(DictationGenerator.GetKeySign(tonality, note.Number))
            || (!tonality.IsMajor && degree is Sixth or Seventh && HasSign(DictationGenerator.GetRaisedSign(tonality, note.Number)));

        bool HasSign(string sign) => new MusicNote(note.Number, sign).IsSame(note);
    }

    internal static bool IsTonic(Tonality tonality, MusicNote note) =>
        DictationGenerator.GetDegree(tonality, note.Number) == 0 && IsInKey(tonality, note);

    /// <summary>Najważniejsza rzecz do poprawienia, pełnym zdaniem.</summary>
    public string Explain(Dictation dictation)
    {
        if (UnfilledBars.Count > 0)
        {
            var (beats, unit) = (dictation.Metre.Beats, dictation.Metre.Unit);
            var length = unit == 8 ? PolishText.Count(beats, "ósemka", "ósemki", "ósemek") : PolishText.Count(beats, "ćwierćnuta", "ćwierćnuty", "ćwierćnut");
            return (UnfilledBars.Count == 1
                    ? $"Takt {dictation.GetNumber(UnfilledBars[0])} ma złą długość."
                    : $"Takty {PolishText.List(UnfilledBars.Select(bar => $"{dictation.GetNumber(bar)}").ToList())} mają złą długość.")
                + $" W metrum {dictation.Metre} takt trwa tyle co {length}.";
        }

        if (ForeignNotes.Count > 0)
        {
            return $"W takcie {dictation.GetNumber(ForeignNotes[0].Bar)} jest dźwięk, którego nie ma w gamie {dictation.Tonality}.";
        }

        if (!EndsOnTonic)
        {
            return $"Koniec ma być na tonice, czyli na pierwszym stopniu gamy {dictation.Tonality}.";
        }

        return SilentBars.Count > 0
            ? $"W takcie {dictation.GetNumber(SilentBars[0])} są same pauzy. Dopisz tam melodię."
            : "Melodia stoi w miejscu. Użyj co najmniej trzech różnych dźwięków.";
    }

    /// <summary>Rada albo pochwała po dobrym następniku. Nie wpływa na wynik.</summary>
    public static string Advise(Dictation dictation, IReadOnlyList<IReadOnlyList<DictationNote>> bars)
    {
        var notes = bars.SelectMany(bar => bar).Where(note => !note.IsRest).ToList();
        for (var index = bars.Take(dictation.ConsequentStart).Sum(bar => bar.Count(note => !note.IsRest)); index < notes.Count; index++)
        {
            if (IsHardToSing(notes[index - 1].Note, notes[index].Note))
            {
                return $"Przejście z {GetName(notes[index - 1].Note)} na {GetName(notes[index].Note)} trudno zaśpiewać. Spróbuj bliższych dźwięków.";
            }
        }

        if (notes[^1].Duration < RhythmicValue.Quarter)
        {
            return "Dłuższa nuta na końcu lepiej zamyka melodię.";
        }

        return DictationNote.Describe(bars[0], rhythmOnly: false) == DictationNote.Describe(bars[dictation.ConsequentStart], rhythmOnly: false)
            ? "Następnik zaczyna się jak poprzednik, więc obie części do siebie pasują."
            : "Następnik często zaczyna się tak samo jak poprzednik. Możesz tego kiedyś spróbować.";
    }

    /// <summary>Interwał większy od oktawy, zwiększony albo zmniejszony.</summary>
    private static bool IsHardToSing(MusicNote first, MusicNote second)
    {
        var steps = Math.Abs(first.Number - second.Number);
        var semitones = Math.Abs(first.MidiKey - second.MidiKey);
        return !(steps switch
        {
            0 => semitones <= 1,
            1 => semitones is 1 or 2,
            2 => semitones is 3 or 4,
            3 => semitones == 5,
            4 => semitones == 7,
            5 => semitones is 8 or 9,
            6 => semitones is 10 or 11,
            7 => semitones == 12,
            _ => false
        });
    }

    private static string GetName(MusicNote note) => NoteRangeSettings.ToDisplayName(NoteRangeSettings.Notes[note.Number], note.ChromaticSign);
}
