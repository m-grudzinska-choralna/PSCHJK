using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Rozpoznawanie instrumentów i ich grup po brzmieniu. Każdy gra krótki motyw w swoim naturalnym rejestrze i w typowy dla siebie sposób.
/// </summary>
public sealed class InstrumentExercise : EarExercise
{
    private const string AskName = "name";
    private const string AskGroup = "group";

    private static readonly EarSettingItem[] Subjects =
    {
        new(AskName, "nazwę instrumentu"),
        new(AskGroup, "grupę instrumentów")
    };

    private enum Style
    {
        Singing,
        Fanfare,
        Deep,
        Keyboard,
        Plucked,
        Mallets,
        Bells,
        Timpani,
        SnareDrum
    }

    /// <param name="Kind">Nazwa w zdaniu, np. „instrument dęty blaszany”.</param>
    private sealed record Group(string Code, string Title, string Kind, string Picture);

    /// <param name="Tonic">Klawisz MIDI toniki motywu; losowo przesuwa się o parę półtonów.</param>
    private sealed record Instrument(string Code, string Title, Group Group, NoteTimbre Timbre, int FromClass, int Tonic, Style Style);

    private static readonly Group Bowed = new("smyczkowe", "smyczkowe", "instrument strunowy smyczkowy", "skrzypce");
    private static readonly Group PluckedStrings = new("szarpane", "szarpane", "instrument strunowy szarpany", "gitara");
    private static readonly Group Woodwind = new("drewniane", "dęte drewniane", "instrument dęty drewniany", "klarnet");
    private static readonly Group Brass = new("blaszane", "dęte blaszane", "instrument dęty blaszany", "trabka");
    private static readonly Group Keyboards = new("klawiszowe", "klawiszowe", "instrument klawiszowy", "fortepian");
    private static readonly Group Percussion = new("perkusyjne", "perkusyjne", "instrument perkusyjny", "werbel");
    private static readonly Group[] AllGroups = { Bowed, PluckedStrings, Woodwind, Brass, Keyboards, Percussion };

    // W kolejności poznawania; każda klasa zna też instrumenty z poprzednich
    private static readonly Instrument[] Instruments =
    {
        new("fortepian", "fortepian", Keyboards, NoteTimbre.Piano, 1, 65, Style.Keyboard),
        new("organy", "organy", Keyboards, NoteTimbre.Organ, 1, 65, Style.Keyboard),
        new("skrzypce", "skrzypce", Bowed, NoteTimbre.Violin, 1, 74, Style.Singing),
        new("gitara", "gitara", PluckedStrings, NoteTimbre.Guitar, 1, 52, Style.Plucked),
        new("flet", "flet", Woodwind, NoteTimbre.Flute, 1, 77, Style.Singing),
        new("trabka", "trąbka", Brass, NoteTimbre.Trumpet, 1, 69, Style.Fanfare),
        new("klarnet", "klarnet", Woodwind, NoteTimbre.Clarinet, 2, 64, Style.Singing),
        new("werbel", "werbel", Percussion, NoteTimbre.SnareDrum, 2, 60, Style.SnareDrum),
        new("kotly", "kotły", Percussion, NoteTimbre.Timpani, 3, 48, Style.Timpani),
        new("ksylofon", "ksylofon", Percussion, NoteTimbre.Xylophone, 3, 76, Style.Mallets),
        new("klawesyn", "klawesyn", Keyboards, NoteTimbre.Harpsichord, 4, 65, Style.Keyboard),
        new("wiolonczela", "wiolonczela", Bowed, NoteTimbre.Cello, 4, 50, Style.Singing),
        new("oboj", "obój", Woodwind, NoteTimbre.Oboe, 4, 69, Style.Singing),
        new("waltornia", "waltornia", Brass, NoteTimbre.Horn, 4, 60, Style.Fanfare),
        new("puzon", "puzon", Brass, NoteTimbre.Trombone, 4, 52, Style.Fanfare),
        new("kontrabas", "kontrabas", Bowed, NoteTimbre.DoubleBass, 5, 37, Style.Deep),
        new("saksofon", "saksofon", Woodwind, NoteTimbre.Saxophone, 5, 62, Style.Singing),
        new("harfa", "harfa", PluckedStrings, NoteTimbre.Harp, 5, 60, Style.Plucked),
        new("marimba", "marimba", Percussion, NoteTimbre.Marimba, 5, 57, Style.Mallets),
        new("wibrafon", "wibrafon", Percussion, NoteTimbre.Vibraphone, 6, 65, Style.Mallets),
        new("dzwony", "dzwony rurowe", Percussion, NoteTimbre.Bells, 6, 67, Style.Bells),
        new("fagot", "fagot", Woodwind, NoteTimbre.Bassoon, 6, 46, Style.Deep),
        new("tuba", "tuba", Brass, NoteTimbre.Tuba, 6, 38, Style.Deep),
        new("akordeon", "akordeon", Keyboards, NoteTimbre.Accordion, 6, 65, Style.Keyboard)
    };

    /// <summary>
    /// Motywy: „stopień od toniki:długość w ósemkach”, a w akordzie stopnie oddzielone „+”. Druga część, po „/”, to lewa ręka oktawę niżej.
    /// </summary>
    /// <param name="Eighth">Długość ósemki w sekundach.</param>
    /// <param name="Ring">Najkrótszy czas wybrzmiewania: szarpanych strun i dzwonów nikt od razu nie tłumi.</param>
    private sealed record Playing(double Eighth, double Ring, params string[] Phrases);

    private static readonly Dictionary<Style, Playing> Playings = new()
    {
        [Style.Singing] = new(0.24, 0,
            "4:2 7:3 6:1 5:2 4:2 3:1 2:1 1:2 0:5",
            "0:1 1:1 2:1 3:1 4:3 5:1 4:2 2:2 0:5",
            "2:3 3:1 4:2 7:2 6:1 5:1 4:2 0:5"),
        [Style.Fanfare] = new(0.2, 0,
            "-3:1 -3:1 0:2 0:1 0:1 2:2 0:1 2:1 4:5",
            "0:3 0:1 2:2 4:2 2:1 2:1 4:1 2:1 0:5",
            "4:1 4:1 4:2 2:1 4:1 7:4 4:2 7:5"),
        [Style.Deep] = new(0.27, 0,
            "0:2 -3:2 0:2 -3:2 0:1 1:1 2:1 1:1 0:5",
            "0:2 2:2 4:2 2:2 3:1 2:1 1:1 -1:1 0:5",
            "4:3 3:1 2:2 1:2 0:2 -3:2 0:5"),
        [Style.Keyboard] = new(0.23, 0,
            "4:1 2:1 4:1 7:1 5:2 4:2 3:1 2:1 1:1 -1:1 0:5 / 0+2+4:4 3+5+7:2 0+2+4:2 -3+1+3:4 0+2+4:5",
            "2:2 3:2 4:4 5:2 4:2 1:1 2:1 1:2 0:5 / 0+4:2 1+3:2 0+2:4 3+5:2 0+2:2 -3+1:4 0+2+4:5",
            "7:1 4:1 2:1 4:1 7:1 5:1 3:1 5:1 6:1 4:1 1:1 4:1 7:5 / 0:4 3:4 -3:4 0+4:5"),
        [Style.Plucked] = new(0.2, 1.3,
            "0:1 4:1 7:1 9:1 11:1 9:1 7:1 4:1 -3:1 1:1 4:1 6:1 0:0.2 4:0.2 7:0.2 9:5",
            "0:1 2:1 4:1 7:1 3:1 5:1 7:1 10:1 4:1 6:1 8:1 11:1 0:0.2 4:0.2 7:0.2 9:5",
            "7:1 4:1 2:1 4:1 7:1 5:1 3:1 5:1 8:1 6:1 4:1 6:1 0:0.2 4:0.2 7:0.2 9:5"),
        [Style.Mallets] = new(0.16, 0.3,
            "0:1 2:1 4:1 2:1 7:1 4:1 2:1 4:1 5:1 4:1 3:1 1:1 0:2 0:1 0:1 0:4",
            "7:1 7:1 6:1 7:1 4:2 2:2 0:1 1:1 2:1 3:1 4:1 5:1 6:1 7:5",
            "4:1 4:1 5:1 4:1 7:2 6:2 4:1 4:1 5:1 4:1 8:2 7:5"),
        [Style.Bells] = new(0.22, 2.2,
            "2:3 0:3 1:3 -3:6 -3:3 1:3 2:3 0:6",
            "4:3 2:3 0:3 2:3 1:3 -3:3 0:6",
            "0:3 4:3 2:3 0:3 1:3 4:3 0:6"),
        [Style.Timpani] = new(0.2, 0.5,
            "0:2 0:1 0:1 -3:2 -3:2 0:1 0:1 -3:1 -3:1 0:5",
            "-3:1 -3:1 0:2 -3:1 -3:1 0:2 0:0.5 0:0.5 0:0.5 0:0.5 0:0.5 0:0.5 0:0.5 0:0.5 0:5",
            "0:3 -3:1 0:3 -3:1 0:1 -3:1 0:1 -3:1 0:5"),
        [Style.SnareDrum] = new(0.2, 0.2,
            "0:2 0:1 0:1 0:2 0:2 0:1 0:1 0:1 0:1 0:4",
            "0:1 0:0.5 0:0.5 0:1 0:0.5 0:0.5 0:1 0:1 0:2 0:0.25 0:0.25 0:0.25 0:0.25 0:0.25 0:0.25 0:0.25 0:0.25 0:4",
            "0:1 0:1 0:0.5 0:0.5 0:1 0:1 0:1 0:2 0:1 0:0.5 0:0.5 0:1 0:1 0:4")
    };

    private readonly EarDeck _deck;
    private readonly Dictionary<string, EarDeck> _groupDecks = new();

    public InstrumentExercise(Random? random = null) : base(random) => _deck = new EarDeck(Random);

    public override bool NeedsRecordings => true;

    public override EarSetting GetSetting(DictationLevel level) => new("Zgaduj", Subjects, Subjects[0]);

    public override IReadOnlyList<EarTopic> GetTopics(DictationLevel level, string? setting)
    {
        var instruments = GetInstruments(level);
        return setting == AskGroup
            ? AllGroups
                .Where(group => instruments.Any(instrument => instrument.Group == group))
                .Select(group => new EarTopic(
                    group.Code, group.Title, string.Join(", ", instruments.Where(item => item.Group == group).Select(item => item.Title))))
                .ToList()
            : instruments.Select(instrument => new EarTopic(instrument.Code, instrument.Title, instrument.Group.Kind)).ToList();
    }

    private static IReadOnlyList<Instrument> GetInstruments(DictationLevel level) =>
        Instruments.Where(instrument => instrument.FromClass <= level.Number).ToList();

    public override void Reset()
    {
        _deck.Reset();
        _groupDecks.Clear();
    }

    public override EarQuestion Create(EarRequest request)
    {
        var code = _deck.Draw(request.Topics);
        var available = GetInstruments(request.Level);
        var isGroup = request.Setting == AskGroup;
        var instrument = isGroup ? DrawFromGroup(code, available) : available.First(item => item.Code == code);
        var answers = isGroup
            ? AllGroups.Where(group => request.Topics.Contains(group.Code)).Select(group => new EarAnswer(group.Code, group.Title, string.Empty, group.Picture)).ToList()
            : ChooseInstruments(available.Where(item => request.Topics.Contains(item.Code)).ToList(), instrument)
                .Select(item => new EarAnswer(item.Code, item.Title, string.Empty, item.Code)).ToList();
        return new EarQuestion(
            isGroup ? "Do jakiej grupy należy ten instrument?" : "Jaki to instrument?", answers, answers.First(answer => answer.Code == code),
            CreateScore(instrument), $"To {instrument.Title}, {instrument.Group.Kind}.");
    }

    private Instrument DrawFromGroup(string group, IReadOnlyList<Instrument> available)
    {
        if (!_groupDecks.TryGetValue(group, out var deck))
        {
            _groupDecks[group] = deck = new EarDeck(Random);
        }

        var code = deck.Draw(available.Where(item => item.Group.Code == group).Select(item => item.Code));
        return available.First(item => item.Code == code);
    }

    /// <summary>Właściwy instrument i kilka innych, w stałej kolejności, tak żeby karty zmieściły się w jednym rzędzie.</summary>
    private IReadOnlyList<Instrument> ChooseInstruments(IReadOnlyList<Instrument> selected, Instrument correct)
    {
        const int count = 6;
        var others = selected.Where(item => item != correct).ToArray();
        Random.Shuffle(others);
        var chosen = others.Take(count - 1).Append(correct).ToHashSet();
        return selected.Where(chosen.Contains).ToList();
    }

    private IReadOnlyList<NoteSound.ScoreTone> CreateScore(Instrument instrument)
    {
        const int spread = 2;
        var playing = Playings[instrument.Style];
        var tonic = instrument.Tonic + Random.Next(-spread, spread + 1);
        var hands = Pick(playing.Phrases).Split('/');
        var melodyGain = hands.Length > 1 ? 0.7 : 0.9;
        return CreateTones(instrument.Timbre, playing, hands[0], tonic, melodyGain)
            .Concat(hands.Skip(1).SelectMany(hand => CreateTones(instrument.Timbre, playing, hand, tonic - 12, melodyGain / 2)))
            .ToList();
    }

    private static IEnumerable<NoteSound.ScoreTone> CreateTones(NoteTimbre timbre, Playing playing, string phrase, int tonic, double gain)
    {
        var start = 0d;
        foreach (var item in phrase.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = item.Split(':');
            var length = double.Parse(parts[1], CultureInfo.InvariantCulture) * playing.Eighth;
            var steps = parts[0].Split('+').Select(int.Parse).ToList();
            foreach (var step in steps)
            {
                yield return new NoteSound.ScoreTone(
                    start, tonic + GetSemitones(step), Math.Max(length, playing.Ring), gain / Math.Sqrt(steps.Count), timbre);
            }

            start += length;
        }
    }

    /// <summary>Odległość stopnia gamy durowej od toniki; ujemne stopnie leżą pod nią.</summary>
    private static int GetSemitones(int step)
    {
        var major = new[] { 0, 2, 4, 5, 7, 9, 11 };
        var octave = (int)Math.Floor(step / (double)major.Length);
        return octave * 12 + major[step - octave * major.Length];
    }
}
