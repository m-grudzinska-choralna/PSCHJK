using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Głosy ludzkie i zespoły ze słuchu, na nagraniach prawdziwych wykonawców. Podstawa programowa, wiedza o muzyce, s. 217–219.</summary>
public sealed class VoicesExercise : EarExercise
{
    private const int FromClass = 4;
    private const string AskVoice = "voice";
    private const string AskEnsemble = "ensemble";

    private static readonly EarSettingItem[] Subjects = { new(AskVoice, "głos"), new(AskEnsemble, "zespół") };

    /// <summary>Głos albo zespół; <paramref name="Picture"/> to też początek nazw plików z nagraniami.</summary>
    private sealed record Performer(string Subject, string Name, string Meaning, string Picture)
    {
        /// <summary>Krótka nazwa zespołu, bo pełna nie mieści się na przycisku „Pytaj o”.</summary>
        public string Title { get; init; } = Name;

        public string Description { get; init; } = Meaning;
    }

    // Głosy od najwyższego
    private static readonly Performer[] Performers =
    {
        new(AskVoice, "sopran", "wysoki głos żeński", "sopran"),
        new(AskVoice, "mezzosopran", "średni głos żeński", "mezzosopran"),
        new(AskVoice, "alt", "niski głos żeński", "alt"),
        new(AskVoice, "tenor", "wysoki głos męski", "tenor"),
        new(AskVoice, "baryton", "średni głos męski", "baryton"),
        new(AskVoice, "bas", "niski głos męski", "bas"),
        new(AskEnsemble, "kwartet smyczkowy", "dwoje skrzypiec, altówka i wiolonczela", "kwartet") { Title = "kwartet", Description = "kwartet smyczkowy: dwoje skrzypiec, altówka i wiolonczela" },
        new(AskEnsemble, "kwintet dęty", "flet, obój, klarnet, fagot i waltornia", "kwintet"),
        new(AskEnsemble, "trio fortepianowe", "fortepian, skrzypce i wiolonczela", "trio") { Title = "trio", Description = "trio fortepianowe: fortepian, skrzypce i wiolonczela" },
        new(AskEnsemble, "orkiestra", "smyczki, instrumenty dęte i perkusja", "orkiestra"),
        new(AskEnsemble, "chór", "zespół śpiewaków", "chor")
    };

    private readonly EarDeck _deck;
    private readonly Dictionary<string, EarDeck> _recordings = new();

    public VoicesExercise(Random? random = null) : base(random) => _deck = new EarDeck(Random);

    public override bool HasFixedTempo => true;

    public override EarSetting GetSetting(StudyLevel level) => new("Zgaduj", Subjects, Subjects[0]);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => level.Number < FromClass
        ? Array.Empty<EarTopic>()
        : Performers.Where(performer => performer.Subject == (setting ?? AskVoice))
            .Select(performer => new EarTopic(performer.Name, performer.Title, performer.Description)).ToList();

    // Kolejność nagrań zostaje na następną serię, żeby najpierw zabrzmiały te, których jeszcze nie było
    public override void Reset() => _deck.Reset();

    public override EarQuestion Create(EarRequest request)
    {
        var answers = Performers.Where(performer => request.Topics.Contains(performer.Name))
            .Select(performer => new EarAnswer(performer.Name, performer.Name, string.Empty, performer.Picture)).ToList();
        var name = _deck.Draw(answers.Select(answer => answer.Code));
        var performer = Get(name);
        var recording = Draw(performer);
        return new EarQuestion(
            performer.Subject == AskVoice ? "Jaki to głos?" : "Co to za zespół?", answers, answers.First(answer => answer.Code == name),
            recording.CreateScore(), performer.Subject == AskVoice ? $"To {name}, {performer.Meaning}." : $"To {name}: {performer.Meaning}.")
        {
            Source = recording
        };
    }

    /// <summary>Nagranie do posłuchania po pytaniu o nazwę głosu albo zespołu.</summary>
    internal Recording Draw(string name) => Draw(Get(name));

    private static Performer Get(string name) => Performers.First(performer => performer.Name == name);

    // Każde nagranie głosu trafia się równie często, a to samo nie wraca zaraz po sobie
    private Recording Draw(Performer performer)
    {
        if (!_recordings.TryGetValue(performer.Name, out var deck))
        {
            _recordings[performer.Name] = deck = new EarDeck(Random);
        }

        var recordings = GetRecordings(performer.Picture);
        var name = deck.Draw(recordings.Select(recording => recording.Name));
        return recordings.First(recording => recording.Name == name);
    }

    private static List<Recording> GetRecordings(string prefix) =>
        VoiceRecordings.All.Where(recording => recording.Name.StartsWith(prefix + "-", StringComparison.Ordinal)).ToList();
}
