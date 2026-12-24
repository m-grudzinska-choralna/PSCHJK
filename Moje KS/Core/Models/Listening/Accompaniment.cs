using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Prosty akompaniament: bas na mocnej części taktu, a na słabych akord, żeby metrum było wyraźnie słychać.</summary>
internal static class Accompaniment
{
    // F wielkie – e małe i f małe – e razkreślne: w każdym z tych zakresów każdy stopień gamy jest dokładnie raz
    private const int BassFrom = 12;
    private const int ChordFrom = 19;
    private const int ScaleLength = 7;

    // Stopnie liczone od 0: tonika, dominanta i subdominanta
    private static readonly int[] Tonic = { 0, 2, 4 };
    private static readonly int[] Dominant = { 4, 6, 1 };
    private static readonly int[] Subdominant = { 3, 5, 0 };

    /// <param name="tempo">Liczba ćwierćnut na minutę.</param>
    public static IReadOnlyList<NoteSound.ScoreTone> Create(
        Tonality tonality, Metre metre, IReadOnlyList<IReadOnlyList<DictationNote>> bars, double tempo)
    {
        const double strongBass = 0.8;
        const double weakBass = 0.5;
        const double chordGain = 0.17;
        const double chordLength = 0.8;

        // Długości są w sześćdziesięcioczwórkach, a ćwierćnuta ma ich szesnaście
        var unit = 60 / tempo / 16;
        var beat = 64 / metre.Unit;
        var tones = new List<NoteSound.ScoreTone>();
        for (var index = 0; index < bars.Count; index++)
        {
            var chord = index == 0 || index == bars.Count - 1 ? Tonic : ChooseChord(tonality, metre, bars[index], isBeforeLast: index == bars.Count - 2);
            for (var position = 0; position < metre.Length; position += beat)
            {
                var start = (index * metre.Length + position) * unit;

                // W 6/8 bas zaznacza też początek drugiej trójki
                if (position == 0 || (metre.Unit == 8 && metre.IsGroupBorder(position)))
                {
                    tones.Add(new NoteSound.ScoreTone(
                        start, FindNotes(tonality, BassFrom, chord[0]).Single(), beat * unit, position == 0 ? strongBass : weakBass));
                }
                else
                {
                    tones.AddRange(FindNotes(tonality, ChordFrom, chord)
                        .Select(key => new NoteSound.ScoreTone(start, key, beat * unit * chordLength, chordGain)));
                }
            }
        }

        return tones;
    }

    private static IEnumerable<int> FindNotes(Tonality tonality, int from, params int[] degrees) => Enumerable.Range(from, ScaleLength)
        .Where(number => degrees.Contains(DictationGenerator.GetDegree(tonality, number)))
        .Select(number => DictationGenerator.CreateScaleNote(tonality, number, duration: 16).Note.MidiKey);

    /// <summary>Akord, z którym zgadza się najwięcej dźwięków taktu, zwłaszcza na mocnych częściach.</summary>
    private static int[] ChooseChord(Tonality tonality, Metre metre, IReadOnlyList<DictationNote> bar, bool isBeforeLast)
    {
        const int dominantBonus = 12;
        return new[] { Tonic, Dominant, Subdominant }.MaxBy(chord =>
        {
            var position = 0;
            var weight = isBeforeLast && chord == Dominant ? dominantBonus : 0;
            foreach (var note in bar)
            {
                if (!note.IsRest && chord.Contains(DictationGenerator.GetDegree(tonality, note.Note.Number)))
                {
                    weight += note.Duration * (metre.IsGroupBorder(position) ? 2 : 1);
                }

                position += note.Duration;
            }

            return weight;
        })!;
    }
}
