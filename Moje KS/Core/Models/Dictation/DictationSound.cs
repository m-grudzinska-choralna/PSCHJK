using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Jeden dźwięk albo pauza: nuta razem z tymi, które przedłużają ją pod łukiem.</summary>
/// <param name="Bar">Takt, w którym się zaczyna.</param>
/// <param name="Position">Miejsce w tym takcie.</param>
/// <param name="Parts">Numery taktów i nut, z których się składa.</param>
/// <param name="IsBroken">Łuk prowadzi do nuty o innej wysokości, do pauzy albo donikąd, więc niczego nie przedłuża.</param>
public sealed record DictationSound(int Bar, int Position, int Length, DictationNote Note, IReadOnlyList<(int Bar, int Index)> Parts, bool IsBroken)
{
    /// <summary>Dźwięki kolejnych taktów. Zapis ucznia może być niepełny albo mieć za dużo nut w takcie.</summary>
    public static IReadOnlyList<DictationSound> Find(Dictation dictation, IReadOnlyList<IReadOnlyList<DictationNote>> bars)
    {
        var notes = new List<(int Bar, int Index, int Position, DictationNote Note)>();
        for (var bar = 0; bar < bars.Count; bar++)
        {
            var position = 0;
            for (var index = 0; index < bars[bar].Count; index++)
            {
                notes.Add((bar, index, position, bars[bar][index]));
                position += bars[bar][index].Duration;
            }
        }

        var sounds = new List<DictationSound>();
        for (var index = 0; index < notes.Count; index++)
        {
            var (bar, _, position, note) = notes[index];
            var start = index;
            while (notes[index].Note.IsTied && index + 1 < notes.Count && IsContinued(notes[index], notes[index + 1]))
            {
                index++;
            }

            var parts = notes.GetRange(start, index - start + 1);
            sounds.Add(new DictationSound(
                bar, position, parts.Sum(part => part.Note.Duration), note, parts.Select(part => (part.Bar, part.Index)).ToList(), notes[index].Note.IsTied));
        }

        return sounds;

        bool IsContinued(
            (int Bar, int Index, int Position, DictationNote Note) note, (int Bar, int Index, int Position, DictationNote Note) next) =>
            note.Note.CanBeTiedTo(next.Note, dictation.IsRhythmOnly)
            && (next.Bar == note.Bar || (next.Bar == note.Bar + 1 && note.Position + note.Note.Duration == dictation.GetLength(note.Bar)));
    }

    /// <summary>Zaczyna się w tym samym miejscu, trwa tyle samo i, poza samym rytmem, ma tę samą wysokość.</summary>
    public bool Matches(DictationSound other, bool rhythmOnly) => HasSameRhythm(other) && Note.HasSamePitch(other.Note, rhythmOnly);

    public bool HasSameRhythm(DictationSound other) =>
        (Bar, Position, Length, Note.IsRest, IsBroken) == (other.Bar, other.Position, other.Length, other.Note.IsRest, other.IsBroken);

    public static bool AreSame(IEnumerable<DictationSound> first, IEnumerable<DictationSound> second, bool rhythmOnly)
    {
        var (left, right) = (first.ToList(), second.ToList());
        return left.Count == right.Count && left.Zip(right).All(pair => pair.First.Matches(pair.Second, rhythmOnly));
    }
}
