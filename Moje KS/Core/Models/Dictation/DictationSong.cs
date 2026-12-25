using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Znana melodia (ludowa albo dawna), którą uczeń zapisuje z pamięci. Zapis stopniami pozwala zagrać ją w każdej tonacji durowej.</summary>
public sealed class DictationSong
{
    private readonly IReadOnlyList<IReadOnlyList<(int Step, int Duration)>> _bars;

    /// <param name="notes">Takty oddzielone „|”; nuta to stopień od toniki (0 = tonika) i wartość: w, h, q, e, s, z kropką po literze.</param>
    private DictationSong(string title, int fromClass, string metre, string notes)
    {
        Title = title;
        FromClass = fromClass;
        Metre = Metre.All.First(item => item.ToString() == metre);
        _bars = notes.Split('|')
            .Select(bar => (IReadOnlyList<(int, int)>)bar.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Parse).ToList())
            .ToList();
        Upbeat = _bars[0].Sum(note => note.Duration) is var length && length < Metre.Length ? length : 0;
    }

    public static IReadOnlyList<DictationSong> All { get; } = new DictationSong[]
    {
        new("Wlazł kotek na płotek", 1, "3/4",
            "4q 2q 2q|3q 1q 1q|0e 2e 4h|4q 2q 2q|3q 1q 1q|0e 2e 0h"),
        new("Panie Janie", 1, "4/4",
            "0q 1q 2q 0q|0q 1q 2q 0q|2q 3q 4h|2q 3q 4h|4e 5e 4e 3e 2q 0q|4e 5e 4e 3e 2q 0q|0q -3q 0h|0q -3q 0h"),
        new("Temat z wariacji Mozarta („Gwiazdko, gwiazdko”)", 1, "2/4",
            "0q 0q|4q 4q|5q 5q|4h|3q 3q|2q 2q|1q 1q|0h"),
        new("Oda do radości (L. van Beethoven)", 2, "4/4",
            "2q 2q 3q 4q|4q 3q 2q 1q|0q 0q 1q 2q|2q. 1e 1h|2q 2q 3q 4q|4q 3q 2q 1q|0q 0q 1q 2q|1q. 0e 0h"),
        new("Dzwonią dzwonki sań (refren)", 2, "4/4",
            "2q 2q 2h|2q 2q 2h|2q 4q 0q. 1e|2w"),
        new("Cicha noc (początek)", 3, "3/4",
            "4q. 5e 4q|2h.|4q. 5e 4q|2h.|8h 8q|6h.|7h 7q|4h."),
        new("Happy Birthday", 4, "3/4",
            "4e 4e|5q 4q 7q|6h 4e 4e|5q 4q 8q|7h 4e 4e|11q 9q 7q|6q 5q 10e 10e|9q 7q 8q|7h")
    };

    public string Title { get; }
    public int FromClass { get; }
    public Metre Metre { get; }

    /// <summary>Długość przedtaktu, zobacz <see cref="Dictation.Upbeat"/>.</summary>
    public int Upbeat { get; }

    /// <summary>Piosenki, których rytm jest w zakresie.</summary>
    /// <param name="classNumber">Klasa, dla której są piosenki; bez niej klasa zakresu.</param>
    public static IReadOnlyList<DictationSong> GetFor(StudyLevel level, int? classNumber = null) => All
        .Where(song => song.FromClass <= (classNumber ?? level.Number) && (song.Upbeat == 0 || level.Features.Contains(DictationFeature.Upbeat)))
        .ToList();

    public IReadOnlyList<IReadOnlyList<DictationNote>> CreateBars(Tonality tonality, bool bass)
    {
        var steps = _bars.SelectMany(bar => bar).Select(note => note.Step).ToList();
        var center = (bass ? DictationNote.MiddleBass : DictationNote.MiddleTreble) - 1;
        var tonicInOctave = tonality.CreateScale(ScaleVariant.Natural, bass)[0].NumberInOctave;

        // Oktawa, w której melodia leży najbliżej środka pięciolinii
        var tonic = Enumerable.Range(0, 8)
            .Select(octave => octave * 7 - 5 + tonicInOctave)
            .Where(number => number + steps.Min() >= 0)
            .MinBy(number => Math.Abs(number + (steps.Min() + steps.Max()) / 2.0 - center));
        return _bars
            .Select(bar => (IReadOnlyList<DictationNote>)bar
                .Select(note => DictationGenerator.CreateScaleNote(tonality, tonic + note.Step, note.Duration))
                .ToList())
            .ToList();
    }

    private static (int Step, int Duration) Parse(string text)
    {
        var isDotted = text[^1] == '.';
        var letter = text[isDotted ? ^2 : ^1];
        var value = letter switch { 'w' => "1", 'h' => "2", 'q' => "4", 'e' => "8", 's' => "16", _ => throw new FormatException(text) };
        var step = int.Parse(text[..^(isDotted ? 2 : 1)], System.Globalization.CultureInfo.InvariantCulture);
        return (step, RhythmicValue.Parse(isDotted ? value + "." : value)[0]);
    }

    public override string ToString() => Title;
}
