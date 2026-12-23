using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Losowanie pytań o interwały według KS2 (Dane.ZaladujElementy, GeneratorElementow, Ekran):
/// najpierw typ interwału, potem para nut tego typu oddalona od poprzedniego pytania.
/// </summary>
public sealed class IntervalQuestionGenerator
{
    private sealed record NotePair(MusicNote Lower, MusicNote Upper);

    private readonly Random _random = new();
    private Ks2ScreenNavigator<IntervalQuestion>? _navigator;

    public IntervalQuestion? Current => _navigator?.Current;

    public bool IsAnswerShown => _navigator?.IsAnswerShown ?? false;

    /// <summary>Liczba par nut dostępnych dla interwału przy podanych ustawieniach.</summary>
    public static int CountPairs(MusicInterval interval, NoteRangeSettings settings) => CreatePairs(interval, settings).Count;

    /// <summary>Zaczyna ćwiczenie od nowa. Gdy żaden wybrany interwał nie ma dostępnych nut, nie ma też pytania.</summary>
    public void Reset(NoteRangeSettings settings, IEnumerable<MusicInterval> intervals)
    {
        var pickers = new Dictionary<MusicInterval, Ks2ElementPicker<NotePair>>();
        foreach (var interval in intervals)
        {
            var pairs = CreatePairs(interval, settings);
            if (pairs.Count > 0)
            {
                pickers[interval] = new Ks2ElementPicker<NotePair>(ToElements("interwal", pairs), Distance);
            }
        }

        if (pickers.Count == 0)
        {
            _navigator = null;
            return;
        }

        var typePicker = CreateTypePicker(pickers);
        var clef = settings.Clef;
        var rhythmicValues = settings.SelectedRhythmicValues;
        Ks2Element<NotePair>? previous = null;

        _navigator = new Ks2ScreenNavigator<IntervalQuestion>(() =>
        {
            var interval = typePicker.PickNext().Element;
            previous = pickers[interval].PickNext(previous);

            var notes = new[] { WithRandomRhythm(previous.Element.Lower), WithRandomRhythm(previous.Element.Upper) };
            if (_random.Next(2) == 1)
            {
                Array.Reverse(notes);
            }

            return new IntervalQuestion(notes, interval, clef);
        });

        MusicNote WithRandomRhythm(MusicNote note) =>
            new(note.Number, note.ChromaticSign, rhythmicValues[_random.Next(rhythmicValues.Count)]);
    }

    public void Next(bool showAnswers) => _navigator?.Next(showAnswers);

    public void Previous(bool showAnswers) => _navigator?.Previous(showAnswers);

    // Typ występuje proporcjonalnie do liczby swoich par; typy rzadkie (do 40% najliczniejszego) są częstsze o 60%.
    private static Ks2ElementPicker<MusicInterval> CreateTypePicker(Dictionary<MusicInterval, Ks2ElementPicker<NotePair>> pickers)
    {
        var largest = pickers.Values.Max(picker => picker.Count);
        var types = new List<MusicInterval>();
        foreach (var (interval, picker) in pickers)
        {
            var weight = picker.Count <= largest * 0.4f ? 1.6f : 1f;
            types.AddRange(Enumerable.Repeat(interval, (int)Math.Ceiling(weight * picker.Count)));
        }

        return new Ks2ElementPicker<MusicInterval>(ToElements("typ_interwalu", types), (_, _) => 0);
    }

    private static List<NotePair> CreatePairs(MusicInterval interval, NoteRangeSettings settings)
    {
        var isBass = settings.Clef == "basowy";
        var from = NoteRangeSettings.NoteNumber(isBass ? settings.BassFrom : settings.TrebleFrom);
        var to = NoteRangeSettings.NoteNumber(isBass ? settings.BassTo : settings.TrebleTo);

        var pairs = new List<NotePair>();
        for (var number = from; number <= to - interval.Degrees + 1; number++)
        {
            foreach (var sign in settings.SelectedChromaticSigns)
            {
                var lower = new MusicNote(number, sign);
                var upper = interval.Above(lower);
                if (upper is not null && settings.SelectedChromaticSigns.Contains(upper.ChromaticSign))
                {
                    pairs.Add(new NotePair(lower, upper));
                }
            }
        }

        return pairs;
    }

    private static List<Ks2Element<T>> ToElements<T>(string kind, IEnumerable<T> items) =>
        items.Select((item, index) => new Ks2Element<T>(kind, index, item, item)).ToList();

    private static float Distance(NotePair left, NotePair right) =>
        left.Lower.Number == right.Lower.Number || left.Upper.Number == right.Upper.Number ? 0 : 1;
}
