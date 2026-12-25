using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Epoka rozpoznawana ze słuchu, na nagraniach. Podstawa programowa, wiedza o muzyce, s. 219: „przyporządkowuje utwór do epoki”. W klasie 5
/// są trzy pierwsze epoki, tak jak w wymaganiach edukacyjnych szkoły, a w klasie 6 wszystkie.
/// </summary>
public sealed class EpochSoundsExercise : EarExercise
{
    private readonly EarDeck _epochs;
    private readonly Dictionary<string, EarDeck> _recordings = new();

    public EpochSoundsExercise(Random? random = null) : base(random) => _epochs = new EarDeck(Random);

    public override bool HasFixedTempo => true;

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) =>
        Epoch.All.Where(epoch => epoch.FromClass <= level.Number).Select(epoch => new EarTopic(epoch.Name, epoch.Name, ToDescription(epoch.Years))).ToList();

    private static string ToDescription(string years) => char.ToUpperInvariant(years[0]) + years[1..];

    // Kolejność nagrań zostaje na następną serię, żeby najpierw zabrzmiały te, których jeszcze nie było
    public override void Reset() => _epochs.Reset();

    public override EarQuestion Create(EarRequest request)
    {
        var answers = Epoch.All.Where(epoch => request.Topics.Contains(epoch.Name))
            .Select(epoch => new EarAnswer(epoch.Name, epoch.Name, string.Empty, epoch.Picture)).ToList();
        var chosen = Epoch.Get(_epochs.Draw(answers.Select(answer => answer.Code)));
        var recording = Draw(chosen);
        return new EarQuestion(
            "Z jakiej epoki jest ta muzyka?", answers, answers.First(answer => answer.Code == chosen.Name), recording.CreateScore(), $"To {chosen.Name}: {chosen.Sound}.")
        {
            Source = recording
        };
    }

    private Recording Draw(Epoch epoch)
    {
        if (!_recordings.TryGetValue(epoch.Name, out var deck))
        {
            _recordings[epoch.Name] = deck = new EarDeck(Random);
        }

        var recordings = EpochRecordings.Get(epoch);
        var name = deck.Draw(recordings.Select(recording => recording.Name));
        return recordings.First(recording => recording.Name == name);
    }
}
