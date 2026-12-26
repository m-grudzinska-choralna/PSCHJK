using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Dobór nut do zadań i pytań o zapis: takich, które uczeń klasy umie przeczytać, i dźwięków gamy.</summary>
internal static class TheoryNotes
{
    private const int Octave = 7;

    /// <summary>Najwyżej dwie linie dodane z każdej strony pięciolinii.</summary>
    public static (int From, int To) GetReadableRange(bool bass) => bass ? (9, 26) : (20, 37);

    /// <summary>Zakres melodii, które uczeń zapisuje. Węższy, żeby melodia, zapis i rozwiązanie zmieściły się razem w niskim oknie.</summary>
    public static (int From, int To) GetMelodyRange(bool bass) => bass ? (9, 23) : (21, 35);

    /// <summary>Kolejne wysokości z zakresu ze znakami. Bez znaku są częściej, tak jak w podręcznikach.</summary>
    private static IEnumerable<MusicNote> GetNotes(int from, int to) => Enumerable.Range(from, to - from + 1)
        .SelectMany(number => new[] { "none", "none", "sharp", "flat" }.Select(sign => new MusicNote(number, sign)));

    /// <summary>Zapis, który uczeń tej klasy umie przeczytać: bez podwójnych znaków, a w młodszych klasach też bez eis, his, ces i fes.</summary>
    /// <param name="extraSigns">O ile więcej znaków dopuścić, niż przewiduje klasa.</param>
    private static bool IsReadable(IReadOnlyCollection<MusicNote> notes, StudyLevel level, int extraSigns = 0) =>
        notes.Count(note => note.ChromaticSign != "none") <= level.Number switch { <= 3 => 1, 4 => 2, _ => 3 } + extraSigns
        && notes.All(note => note.ChromaticSign is "none" or "sharp" or "flat" && (level.Number >= 5 || !IsOdd(note)));

    /// <summary>Zakres czytania klasy, a gdy jest za wąski, cała pięciolinia.</summary>
    private static IEnumerable<(int From, int To)> GetRanges(EarRequest request) =>
        new[] { request.Bass ? request.Level.BassNotes : request.Level.TrebleNotes, GetReadableRange(request.Bass) };

    private static bool Fits(IEnumerable<MusicNote> notes, (int From, int To) range) =>
        notes.All(note => note.Number >= range.From && note.Number <= range.To);

    /// <summary>Eis, his, ces i fes brzmią jak sąsiednia nuta bez znaku.</summary>
    public static bool IsOdd(MusicNote note) =>
        (note.ChromaticSign == "flat" && note.DistanceToPrevious == 1) || (note.ChromaticSign == "sharp" && note.DistanceToNext == 1);

    /// <summary>
    /// Losuje jeden z układów nut, które mieszczą się w zakresie czytania klasy. Gdy zakres jest na to za wąski, bierze układy
    /// z całej pięciolinii.
    /// </summary>
    /// <param name="create">Układ od podanej nuty, null, gdy się go nie da zapisać.</param>
    /// <exception cref="NoMaterialException">Nie ma żadnego układu.</exception>
    public static IReadOnlyList<MusicNote> Pick(Random random, EarRequest request, Func<MusicNote, IReadOnlyList<MusicNote>?> create)
    {
        foreach (var range in GetRanges(request))
        {
            var candidates = GetNotes(range.From, range.To)
                .Select(create)
                .OfType<IReadOnlyList<MusicNote>>()
                .Where(notes => Fits(notes, range) && IsReadable(notes, request.Level))
                .ToList();
            if (candidates.Count > 0)
            {
                return candidates[random.Next(candidates.Count)];
            }
        }

        throw new NoMaterialException("Tego układu nut nie da się zapisać w zakresie klasy.");
    }

    /// <summary>Po jednym układzie z każdego sposobu, wszystkie od tej samej nuty. Null, gdy takiej nuty nie ma.</summary>
    public static IReadOnlyList<IReadOnlyList<MusicNote>>? PickTogether(
        Random random, EarRequest request, IReadOnlyList<Func<MusicNote, IReadOnlyList<MusicNote>?>> create)
    {
        // Np. trójdźwięków zmniejszonego i zwiększonego od jednej nuty nie da się zapisać po jednym znaku, które zna klasa 3
        const int maxExtraSigns = 2;
        for (var extraSigns = 0; extraSigns <= maxExtraSigns; extraSigns++)
        {
            foreach (var range in GetRanges(request))
            {
                var candidates = GetNotes(range.From, range.To)
                    .Select(start => create.Select(layout => layout(start)).OfType<IReadOnlyList<MusicNote>>()
                        .Where(notes => Fits(notes, range) && IsReadable(notes, request.Level, extraSigns))
                        .ToList())
                    .Where(layouts => layouts.Count == create.Count)
                    .ToList();
                if (candidates.Count > 0)
                {
                    return candidates[random.Next(candidates.Count)];
                }
            }
        }

        return null;
    }

    // ---- Dźwięki gamy ----

    /// <summary>Dźwięk gamy durowej albo molowej harmonicznej.</summary>
    public static MusicNote GetScaleNote(Tonality tonality, int number)
    {
        var note = DictationGenerator.CreateScaleNote(tonality, number, RhythmicValue.Whole).Note;
        return new MusicNote(note.Number, note.ChromaticSign);
    }

    /// <summary>Przesuwa nuty o tyle oktaw, żeby leżały jak najbliżej środka pięciolinii.</summary>
    public static int GetCentredShift(IEnumerable<int> numbers, bool bass)
    {
        var middle = bass ? 17 : 29;
        return (int)Math.Round((middle - numbers.Average()) / Octave) * Octave;
    }

    /// <summary>Numer nuty na podanym stopniu gamy w pobliżu środka pięciolinii.</summary>
    /// <param name="degree">Stopień liczony od 0.</param>
    public static int GetNumber(Tonality tonality, int degree, bool bass) =>
        Enumerable.Range(bass ? 14 : 26, Octave).First(number => DictationGenerator.GetDegree(tonality, number) == degree);

    /// <summary>Akord z dźwięków gamy, blisko środka pięciolinii, od najniższego.</summary>
    /// <param name="degree">Stopień prymy liczony od 0.</param>
    /// <param name="toneCount">Trzy nuty to trójdźwięk, a cztery akord z septymą.</param>
    /// <param name="inversion">Ile najniższych składników przenieść o oktawę w górę.</param>
    public static IReadOnlyList<MusicNote> CreateChord(Tonality tonality, int degree, bool bass, int toneCount = 3, int inversion = 0)
    {
        var root = GetNumber(tonality, degree, bass);
        var numbers = Enumerable.Range(0, toneCount).Select(tone => root + 2 * tone + (tone < inversion ? Octave : 0)).Order().ToList();
        var shift = GetCentredShift(numbers, bass);
        return numbers.Select(number => GetScaleNote(tonality, number + shift)).ToList();
    }
}
