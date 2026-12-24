using System.Collections.Generic;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests;

/// <summary>Odczytuje to, co uczeń słyszy, i to, co po odpowiedzi widzi w nutach.</summary>
internal static class Reader
{
    /// <summary>Dźwięki melodii w kolejności grania, jako klawisze MIDI.</summary>
    public static IReadOnlyList<int> GetKeys(IEnumerable<NoteSound.ScoreTone> score) =>
        score.OrderBy(tone => tone.Start).Select(tone => tone.MidiKey).ToList();

    public static IReadOnlyList<int> GetKeys(IEnumerable<SheetNote> notes) =>
        notes.Where(note => !note.IsRest).Select(note => note.Note.MidiKey).ToList();

    /// <summary>Kolejne współbrzmienia: dźwięki, które zaczynają się razem, od najniższego.</summary>
    public static IReadOnlyList<IReadOnlyList<int>> GetChords(IEnumerable<NoteSound.ScoreTone> score) => score
        .GroupBy(tone => tone.Start)
        .OrderBy(group => group.Key)
        .Select(group => (IReadOnlyList<int>)group.Select(tone => tone.MidiKey).Order().ToList())
        .ToList();

    public static IReadOnlyList<IReadOnlyList<int>> GetChords(SheetChordsRow row) => row.Chords
        .Select(chord => (IReadOnlyList<int>)chord.Upper.Prepend(chord.Bass).Select(note => note.MidiKey).Order().ToList())
        .ToList();

    /// <summary>Fragment do osobnego posłuchania, przed odpowiedzią albo po niej.</summary>
    public static IReadOnlyList<NoteSound.ScoreTone> GetPart(EarQuestion question, string label) =>
        Assert.Single(question.Parts.Concat(question.SolutionParts), part => part.Label == label).Score;

    /// <summary>Melodia albo gama z rozwiązania.</summary>
    public static SheetBarsRow GetRow(EarQuestion question, int index = 0) => Assert.IsType<SheetBarsRow>(question.Solution![index]);

    /// <summary>Akordy z rozwiązania.</summary>
    public static SheetChordsRow GetChordRow(EarQuestion question) => Assert.IsType<SheetChordsRow>(Assert.Single(question.Solution!));

    public static IReadOnlyList<SheetNote> GetNotes(SheetBarsRow row) => row.Bars.SelectMany(bar => bar.Notes).ToList();

    /// <summary>Nazwa z cyfrą zamiast indeksu górnego, np. „fis1” z „fis¹”.</summary>
    public static string ToPlainName(string name) => name.Replace('¹', '1').Replace('²', '2').Replace('³', '3').Replace('⁴', '4');

    /// <summary>Nazwa taka jak w poleceniu, np. „fis¹”, „g” albo „Fis”.</summary>
    public static string ToMarkedName(MusicNote note) =>
        Writer.GetName(note).Replace('1', '¹').Replace('2', '²').Replace('3', '³').Replace('4', '⁴');
}
