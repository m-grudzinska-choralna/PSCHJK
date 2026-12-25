using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Wypełnia takty nutami według ich długości i łączy krótkie nuty belkami w grupy rytmiczne.
/// Zasady: Marek Pluta, „Zasady muzyki i notacja muzyczna”, Wydawnictwa AGH, rozdz. 1.2.
/// </summary>
public static class RhythmicGrouping
{
    // Belki sześćdziesięcioczwórek
    private const int MaxBeams = 4;

    private const int TripletNotes = 3;

    private static readonly IReadOnlyList<int> SingleNoteDurations = RhythmicValue.All
        .SelectMany(value => value.CanBeDotted ? new[] { value.Duration, value.Duration * 3 / 2 } : new[] { value.Duration })
        .OrderByDescending(duration => duration)
        .ToList();

    private sealed record TimedNote(SheetNote Item, int Start)
    {
        public int Duration => Item.Note.Duration;
        public int Flags => Item.IsRest ? 0 : Item.Note.RhythmicValue.Flags;
    }

    /// <summary>Kolejne takty; nuta, która nie mieści się w takcie, przechodzi pod łukiem do następnego.</summary>
    public static IReadOnlyList<IReadOnlyList<SheetNote>> CreateBars(IReadOnlyList<SheetNote> notes, Metre metre, bool addBeams)
    {
        var bars = new List<List<TimedNote>>();
        var position = metre.Length;
        foreach (var item in notes)
        {
            var remaining = item.Note.Duration;
            while (remaining > 0)
            {
                if (position == metre.Length)
                {
                    bars.Add(new List<TimedNote>());
                    position = 0;
                }

                // Nuta mieszcząca się w takcie zostaje zapisana tak, jak ją wpisano, więc synkopa nie jest dzielona
                var length = Math.Min(remaining, metre.Length - position);
                var values = length == item.Note.Duration ? new[] { length } : Divide(position, length, metre);
                foreach (var value in values)
                {
                    bars[^1].Add(new TimedNote(CreatePart(item, value, remaining), position));
                    remaining -= value;
                    position += value;
                }
            }
        }

        return bars.Select(bar => addBeams ? AddBeams(bar, metre) : bar.Select(note => note.Item).ToList()).ToList();
    }

    /// <summary>Jeden takt, także niepełny. Nuty, które się w nim nie mieszczą, zostają za jego końcem bez belek.</summary>
    /// <param name="start">Miejsce w takcie, w którym zaczyna się przedtakt.</param>
    public static IReadOnlyList<SheetNote> CreateBar(IReadOnlyList<SheetNote> notes, Metre metre, int start = 0)
    {
        var bar = new List<TimedNote>();
        var position = start;
        foreach (var item in notes)
        {
            bar.Add(new TimedNote(item, position));
            position += item.Note.Duration;
        }

        return AddBeams(bar, metre);
    }

    private static SheetNote CreatePart(SheetNote item, int duration, int remaining)
    {
        var isFirst = remaining == item.Note.Duration;
        var isLast = remaining == duration;
        if (isFirst && isLast)
        {
            return item;
        }

        var (value, isDotted, _) = RhythmicValue.FromDuration(duration)!.Value;
        return item with
        {
            Note = item.Note.WithRhythm(value.Name, isDotted),
            Caption = isFirst ? item.Caption : string.Empty,
            IsTiedFromPrevious = !isFirst,
            IsTiedToNext = !isLast
        };
    }

    /// <summary>Wartości zapisujące część nuty przeciętej kreską taktową tak, żeby było widać grupy główne.</summary>
    private static IEnumerable<int> Divide(int position, int length, Metre metre)
    {
        var end = position + length;
        while (position < end)
        {
            var (groupStart, groupLength) = metre.GetGroup(position);
            var groupEnd = groupStart + groupLength;
            var values = position > groupStart
                // Najpierw do końca zaczętej grupy, od najkrótszej wartości
                ? GetValues(Math.Min(end, groupEnd) - position)
                : end < groupEnd
                    ? GetValues(end - position).Reverse()
                    : new[] { GetLongestValue(position, end - position, metre) };
            foreach (var value in values)
            {
                yield return value;
                position += value;
            }
        }
    }

    /// <summary>
    /// Najdłuższa wartość od początku grupy, która kończy się razem z którąś grupą. Bez trójdzielnych grup może to być też cała
    /// długość, np. ćwierćnuta z kropką w 4/4.
    /// </summary>
    private static int GetLongestValue(int position, int length, Metre metre) => SingleNoteDurations.First(value =>
        value <= length
        && (metre.IsGroupBorder(position + value) || (value == length && metre.Groups.All(group => !IsTernary(group)))));

    /// <summary>Najmniejsza liczba wartości o podanej łącznej długości, od najkrótszej, np. 7 = 3 + 4.</summary>
    private static IEnumerable<int> GetValues(int length)
    {
        for (var unit = RhythmicValue.All[^1].Duration; length > 0; unit *= 2)
        {
            if (length / unit % 2 != 0)
            {
                // Dwie sąsiednie wartości to jedna z kropką
                var value = length / unit % 4 == 3 ? 3 * unit : unit;
                yield return value;
                length -= value;
            }
        }
    }

    /// <summary>
    /// Dzieli takt na grupy łączone belkami. Triola to zawsze trzy kolejne nuty, także wtedy, gdy uczeń zaczął ją w złym miejscu, a z innymi
    /// nutami się nie łączy.
    /// </summary>
    private static IEnumerable<(int Start, int Length, IReadOnlyList<TimedNote> Notes)> Split(IReadOnlyList<TimedNote> bar, Metre metre)
    {
        for (var index = 0; index < bar.Count;)
        {
            var first = bar[index];
            var (start, length) = first.Item.Note.IsTriplet ? (first.Start, TripletNotes * first.Duration)
                : first.Start < metre.Length ? metre.GetGroup(first.Start)
                : (first.Start, first.Duration);
            var notes = bar.Skip(index)
                .TakeWhile(note => note.Item.Note.IsTriplet == first.Item.Note.IsTriplet && note.Start < start + length)
                .ToList();
            yield return (start, length, notes);
            index += notes.Count;
        }
    }

    private static IReadOnlyList<SheetNote> AddBeams(IReadOnlyList<TimedNote> bar, Metre metre)
    {
        var result = new List<SheetNote>();
        foreach (var (start, length, notes) in Split(bar, metre))
        {
            var beamsFromPrevious = 0;
            for (var index = 0; index < notes.Count; index++)
            {
                var note = notes[index];
                var beamsToNext = index == notes.Count - 1
                    ? 0
                    : Math.Min(
                        Math.Min(note.Flags, notes[index + 1].Flags),
                        notes[0].Item.Note.IsTriplet ? MaxBeams : GetBeamLimit(notes, start, length, notes[index + 1].Start));

                // Belka bez pary wystaje w stronę nuty, z którą ta tworzy dłuższą wartość, np. szesnastka w stronę ósemki z kropką
                var pairLength = RhythmicValue.Quarter >> Math.Max(beamsFromPrevious, beamsToNext);
                result.Add(note.Item with
                {
                    BeamsToNext = beamsToNext,
                    HookLeft = (note.Start - start) % pairLength != 0
                });
                beamsFromPrevious = beamsToNext;
            }
        }

        return result;
    }

    /// <summary>
    /// Liczba belek, które mogą przejść przez podane miejsce grupy. Grupa z krótszymi nutami dzieli się na podgrupy połączone
    /// jedną belką (szesnastki w ćwierćnucie z kropką po dwie, trzydziestodwójki po cztery), a sześćdziesięcioczwórki
    /// wewnątrz ósemki po cztery z dwiema belkami.
    /// </summary>
    private static int GetBeamLimit(IReadOnlyList<TimedNote> notes, int start, int length, int position)
    {
        while (true)
        {
            var shortest = notes.Where(note => note.Start >= start && note.Start < start + length).Min(note => note.Duration);
            if (!IsTernary(length) && shortest >= length / 4)
            {
                return MaxBeams;
            }

            var partLength = length / (IsTernary(length) ? 3 : 2);
            if ((position - start) % partLength == 0)
            {
                return Math.Max(1, RhythmicValue.FromDuration(partLength)!.Value.Value.Flags);
            }

            start += (position - start) / partLength * partLength;
            length = partLength;
        }
    }

    // Grupa trójdzielna trwa tyle co nuta z kropką
    private static bool IsTernary(int length) => RhythmicValue.FromDuration(length) is { IsDotted: true };
}
