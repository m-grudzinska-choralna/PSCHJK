using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Polskie instrumenty ludowe: ze słuchu, z rysunku i z opisu. Sześć z nich wymienia podstawa programowa z 2026 r., s. 218–219;
/// siódma jest trombita, żeby na nagraniach był też instrument dęty.
/// </summary>
public sealed class FolkExercise : EarExercise
{
    private const int FromClass = 5;
    private const int AnswerCount = 4;
    private const string Listen = "sound";
    private const string Look = "picture";
    private const string Describe = "clue";

    private static readonly EarSettingItem[] Ways = { new(Listen, "ze słuchu"), new(Look, "z rysunku"), new(Describe, "z opisu") };

    /// <param name="Picture">Nazwa rysunku i początek nazw plików z nagraniami.</param>
    /// <param name="Meaning">Budowa i sposób gry.</param>
    /// <param name="Place">Zdanie o tym, gdzie się na nim gra.</param>
    /// <param name="Clues">Opisy, z których pasuje tylko ten jeden instrument.</param>
    private sealed record Instrument(string Name, string Picture, string Meaning, string Place, params string[] Clues)
    {
        /// <summary>Krótka nazwa, bo pełna nie mieści się na przycisku „Pytaj o”.</summary>
        public string Title { get; init; } = Name;

        public bool IsPlural { get; init; }
    }

    private static readonly Instrument[] Instruments =
    {
        new("dudy", "dudy", "skórzany worek z powietrzem i piszczałki", "Gra się na nich w górach i w Wielkopolsce.",
            "skórzany worek z powietrzem i piszczałki", "muzyk ściska ramieniem worek z powietrzem") { IsPlural = true },
        new("lira korbowa", "lira", "struny pociera koło obracane korbą", "Grali na niej wędrowni śpiewacy.",
            "struny pociera koło obracane korbą", "jedna ręka kręci korbą, a druga naciska klawisze"),
        new("cymbały", "cymbaly", "wiele strun, w które uderza się pałeczkami", "Gra się na nich w okolicach Rzeszowa.",
            "dwie pałeczki uderzają w struny", "płaskie pudło z wieloma strunami i dwie pałeczki") { IsPlural = true },
        new("burczybas", "burczybas", "beczułka z pękiem włosia, które pociera się mokrymi dłońmi", "Pochodzi z Kaszub.",
            "beczułka, z której wystaje pęk włosia", "mokre dłonie pocierają pęk włosia"),
        new("ligawka", "ligawka", "drewniany, lekko wygięty róg", "Na Mazowszu i Podlasiu gra się na niej w adwencie.",
            "drewniany róg, na którym gra się w adwencie", "drewniany róg z Mazowsza i Podlasia"),
        new("diabelskie skrzypce", "diabelskie", "kij ze strunami i dzwonkami, którym stuka się o ziemię", "Pochodzą z Kaszub.",
            "kij ze strunami i dzwonkami, którym stuka się o ziemię", "struny na kiju, w które uderza się drugim, karbowanym kijem") { Title = "diabelskie", IsPlural = true },
        new("trombita", "trombita", "prosta drewniana trąba, długa nawet na 4 metry", "Grali na niej pasterze w Beskidach.",
            "drewniana trąba, długa nawet na 4 metry", "bardzo długa trąba pasterzy z Beskidów")
    };

    private readonly EarDeck _deck;
    private readonly Dictionary<string, EarDeck> _recordings = new();
    private readonly Dictionary<string, EarDeck> _clues = new();

    public FolkExercise(Random? random = null) : base(random) => _deck = new EarDeck(Random);

    public override bool HasFixedTempo => true;

    public override EarSetting GetSetting(StudyLevel level) => new("Zgaduj", Ways, Ways[0]);

    public override bool IsRead(string? setting) => setting is Look or Describe;

    // Ligawki i diabelskich skrzypiec nie ma wśród nagrań
    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => level.Number < FromClass
        ? Array.Empty<EarTopic>()
        : Instruments.Where(instrument => IsRead(setting) || GetRecordings(instrument).Count > 0)
            .Select(instrument => new EarTopic(instrument.Name, instrument.Title, instrument.Title == instrument.Name ? instrument.Meaning : $"{instrument.Name}: {instrument.Meaning}"))
            .ToList();

    // Kolejność nagrań i opisów zostaje na następną serię, żeby najpierw były te, których jeszcze nie było
    public override void Reset() => _deck.Reset();

    public override EarQuestion Create(EarRequest request)
    {
        var chosen = Instruments.Where(instrument => request.Topics.Contains(instrument.Name)).ToList();
        var name = _deck.Draw(chosen.Select(instrument => instrument.Name));
        var asked = chosen.First(instrument => instrument.Name == name);
        var shown = IsRead(request.Setting) ? ChooseCards(asked) : chosen;
        var answers = shown.Select((instrument, index) => CreateAnswer(instrument, index, request.Setting)).ToList();
        var recording = DrawRecording(asked);
        return new EarQuestion(
            CreateText(asked, request.Setting), answers, answers.First(answer => answer.Code == name),
            recording?.CreateScore() ?? Array.Empty<NoteSound.ScoreTone>(), $"To {asked.Name}: {asked.Meaning}. {asked.Place}")
        {
            Source = recording, IsRead = IsRead(request.Setting)
        };
    }

    private string CreateText(Instrument asked, string? setting) => setting switch
    {
        Look => $"Na którym rysunku {(asked.IsPlural ? "są" : "jest")} {asked.Name}?",
        Describe => $"Który to instrument: {Draw(_clues, asked, asked.Clues)}?",
        _ => "Co to za instrument?"
    };

    // Nazwa pod rysunkiem zdradzałaby odpowiedź, więc pojawia się dopiero po niej
    private static EarAnswer CreateAnswer(Instrument instrument, int index, string? setting) => setting switch
    {
        Look => new EarAnswer(instrument.Name, ((char)('A' + index)).ToString(), string.Empty, instrument.Picture) { Name = instrument.Name, SolvedTitle = instrument.Name },
        Describe => new EarAnswer(instrument.Name, instrument.Name, string.Empty),
        _ => new EarAnswer(instrument.Name, instrument.Name, string.Empty, instrument.Picture)
    };

    /// <summary>Instrument z pytania i trzy inne, także spoza zaznaczonych, bo dwa rysunki to za łatwy wybór.</summary>
    private List<Instrument> ChooseCards(Instrument asked) => Instruments.Where(instrument => instrument != asked)
        .OrderBy(_ => Random.Next()).Take(AnswerCount - 1).Append(asked).OrderBy(_ => Random.Next()).ToList();

    // Każde nagranie i każdy opis trafia się równie często, a ten sam nie wraca zaraz po sobie
    private string Draw(Dictionary<string, EarDeck> decks, Instrument instrument, IEnumerable<string> codes)
    {
        if (!decks.TryGetValue(instrument.Name, out var deck))
        {
            decks[instrument.Name] = deck = new EarDeck(Random);
        }

        return deck.Draw(codes);
    }

    private Recording? DrawRecording(Instrument instrument)
    {
        var recordings = GetRecordings(instrument);
        if (recordings.Count == 0)
        {
            return null;
        }

        var name = Draw(_recordings, instrument, recordings.Select(recording => recording.Name));
        return recordings.First(recording => recording.Name == name);
    }

    private static List<Recording> GetRecordings(Instrument instrument) =>
        FolkRecordings.All.Where(recording => recording.Name.StartsWith(instrument.Picture + "-", StringComparison.Ordinal)).ToList();
}
