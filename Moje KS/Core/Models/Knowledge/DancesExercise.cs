using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Polskie tańce narodowe ze słuchu, na melodiach układanych przez program. Podstawa programowa, wiedza o muzyce, s. 217–219.</summary>
public sealed class DancesExercise : EarExercise
{
    private const int FromClass = 5;
    private const double Gain = 0.62;
    private const double AccentGain = 0.9;

    private readonly WorkComposer _composer;
    private readonly EarDeck _deck;

    public DancesExercise(Random? random = null) : base(random)
    {
        _composer = new WorkComposer(Random);
        _deck = new EarDeck(Random);
    }

    public override bool HasFixedTempo => true;

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => level.Number < FromClass
        ? Array.Empty<EarTopic>()
        : Dance.All.Select(dance => new EarTopic(dance.Name, dance.Name, dance.Features)).ToList();

    public override void Reset() => _deck.Reset();

    public override EarQuestion Create(EarRequest request)
    {
        // Bez cech na kartach: metrum i tempo trzeba usłyszeć
        var answers = Dance.All.Where(dance => request.Topics.Contains(dance.Name)).Select(dance => new EarAnswer(dance.Name, dance.Name, string.Empty)).ToList();
        var name = _deck.Draw(request.Topics);
        var dance = Dance.Get(name);
        var tune = Compose(dance);
        return new EarQuestion("Jaki to taniec?", answers, answers.First(answer => answer.Code == name), Play(dance, tune), $"To {name}: {dance.Features}.")
        {
            SolutionParts = new EarPart[]
            {
                new("Melodia", PlayMelody(dance, tune with { Bars = tune.Bars.Take(8).ToList() })),
                new("Towarzyszenie", PlayAccompaniment(dance, tune with { Bars = tune.Bars.Take(4).ToList() }))
            },
            Solution = new[] { CreateSheet(dance, tune) }
        };
    }

    /// <summary>Taniec do posłuchania po pytaniu o jego nazwę.</summary>
    internal IReadOnlyList<NoteSound.ScoreTone> CreateScore(string name) => Play(Dance.Get(name), Compose(Dance.Get(name)));

    // ---- Melodia ----

    private Phrase Compose(Dance dance)
    {
        var key = _composer.DrawKey();
        key = dance.IsMinor ? key.Relative : key;
        var periods = Enumerable.Range(0, dance.Periods).Select(_ => ComposePeriod(dance, key)).ToList();
        return periods[0].Then(periods.Skip(1).ToArray());
    }

    // Typowy rytm jest co drugi takt, a oba zdania zaczynają się tak samo
    private Phrase ComposePeriod(Dance dance, Tonality key)
    {
        var other = dance.Others[Random.Next(dance.Others.Length)];
        var rhythms = new[] { dance.Typical, other, dance.Typical, dance.Ending };
        var first = _composer.CreatePhrase(key, dance.Beats, new[] { 0, 3, 0, 4 }, rhythms, dance.Unit);
        while (true)
        {
            var end = _composer.CreatePhrase(key, dance.Beats, new[] { 0, 3, 4, 0 }, rhythms, dance.Unit);
            if (Math.Abs(first.Bars[1].Notes[^1].Number - end.Bars[2].Notes[0].Number) <= 3)
            {
                return first.Then(first with { Bars = first.Bars.Take(2).Concat(end.Bars.Skip(2)).ToList() });
            }
        }
    }

    // ---- Granie i zapis ----

    private static Performance GetPerformance(Dance dance) => new(dance.Tempo, Gain) { Share = dance.Share };

    private static IReadOnlyList<NoteSound.ScoreTone> Play(Dance dance, Phrase tune) =>
        PlayMelody(dance, tune).Concat(PlayAccompaniment(dance, tune)).OrderBy(tone => tone.Start).ToList();

    private static IReadOnlyList<NoteSound.ScoreTone> PlayAccompaniment(Dance dance, Phrase tune) => WorkComposer.Play(
        tune with { Bars = tune.Bars.Select(bar => bar with { Notes = Array.Empty<(int, double)>() }).ToList() }, GetPerformance(dance), dance.Accompaniment);

    private static IReadOnlyList<NoteSound.ScoreTone> PlayMelody(Dance dance, Phrase tune)
    {
        var starts = tune.Bars.SelectMany(bar => bar.Notes.Select((_, index) => bar.Notes.Take(index).Sum(note => note.Beats)));
        return WorkComposer.Play(tune, GetPerformance(dance) with { Timbre = NoteTimbre.Violin }, Array.Empty<AccompanimentTone>())
            .Zip(starts, (tone, start) => tone with { Gain = dance.Accents.Contains(start) ? AccentGain : Gain }).ToList();
    }

    /// <summary>Pierwsze cztery takty; typowy rytm ma inny kolor.</summary>
    private static SheetRow CreateSheet(Dance dance, Phrase phrase)
    {
        var bars = phrase.Bars.Take(4).Select(bar => (IReadOnlyList<DictationNote>)bar.Notes
            .Select(note => DictationGenerator.CreateScaleNote(phrase.Key, note.Number, (int)(note.Beats * RhythmicValue.Quarter))).ToList()).ToList();
        var typical = bars.SelectMany((bar, index) => bar.Select(_ => index is 0 or 2)).ToList();
        return EarSheet.CreateRow(
            phrase.Key, dance.Metre, bass: false, bars, (note, index) => typical[index] ? note with { Color = EarSheet.Accent } : note);
    }
}
