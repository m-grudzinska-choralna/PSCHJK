using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Rozpoznawanie zapisanych akordów w tonacji: triada harmoniczna, D7 i trójdźwięki na pozostałych stopniach gamy.</summary>
public sealed class ReadFunctionsExercise : ReadingExercise
{
    private const string Root = "root";
    private const string Inverted = "inverted";
    private const string Seventh = "d7";
    private const int MaxKeySigns = 3;

    /// <summary>W tonacji znak przy nucie ma najwyżej podwyższony VII stopień.</summary>
    private const double Width = 7;

    /// <param name="Degree">Stopień prymy liczony od 0.</param>
    /// <param name="Function">Null oznacza trójdźwięk poboczny, który ma nazwę od stopnia.</param>
    private sealed record KeyChord(string Code, int Degree, string Name, int FromClass, HarmonicFunction? Function = null)
    {
        public string GetSymbol(Tonality tonality) => Function is { } function ? ChordProgression.GetSymbol(function, tonality) : TheoryText.GetNumeral(Degree);
    }

    private static readonly KeyChord[] Chords =
    {
        new("t", 0, "tonika", 1, HarmonicFunction.Tonic),
        new("s", 3, "subdominanta", 1, HarmonicFunction.Subdominant),
        new("d", 4, "dominanta", 1, HarmonicFunction.Dominant),
        new(Seventh, 4, "dominanta septymowa", 5, HarmonicFunction.DominantSeventh),
        new("ii", 1, "trójdźwięk na II stopniu", 6),
        new("iii", 2, "trójdźwięk na III stopniu", 6),
        new("vi", 5, "trójdźwięk na VI stopniu", 6),
        new("vii", 6, "trójdźwięk na VII stopniu", 6)
    };

    private static readonly EarSettingItem[] Forms =
    {
        new(Root, "zasadnicza"),
        new(Inverted, "także przewroty")
    };

    private readonly EarDeck _keys;

    public ReadFunctionsExercise(Random? random = null) : base(random) => _keys = new EarDeck(Random);

    public override ReviewKind Review => ReviewKind.Functions;

    public override void Reset()
    {
        base.Reset();
        _keys.Reset();
    }

    /// <summary>Przewroty poznaje się w klasie 4.</summary>
    public override EarSetting? GetSetting(StudyLevel level) =>
        level.Number < 4 ? null : new EarSetting("Postać akordu", Forms, Forms[level.Number >= 6 ? 1 : 0]);

    public override IReadOnlyList<Tonality> GetTonalities(StudyLevel level) => EarKeys.Get(level);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => Chords
        .Where(chord => chord.FromClass <= level.Number)
        .Select(chord => new EarTopic(chord.Code, chord.GetSymbol(Tonality.CMajor), chord.Name))
        .ToList();

    public override EarQuestion Create(EarRequest request)
    {
        var chords = GetChords(request);
        var code = DrawTopic(chords.Select(chord => chord.Code));
        return Create(request, chords.First(chord => chord.Code == code), DrawTonality(request), chords);
    }

    private static List<KeyChord> GetChords(EarRequest request) => Chords.Where(chord => request.Topics.Contains(chord.Code)).ToList();

    private Tonality DrawTonality(EarRequest request)
    {
        if (request.Tonality is { } chosen)
        {
            return chosen;
        }

        var keys = GetTonalities(request.Level);
        var name = _keys.Draw(keys.Select(key => key.Name));
        return keys.First(key => key.Name == name);
    }

    private EarQuestion Create(EarRequest request, KeyChord chord, Tonality tonality, IReadOnlyList<KeyChord> chords)
    {
        var toneCount = chord.Code == Seventh ? 4 : 3;
        var inversion = request.Setting == Inverted ? Random.Next(toneCount) : 0;
        var notes = TheoryNotes.CreateChord(tonality, chord.Degree, request.Bass, toneCount, inversion);
        var answers = chords.Select(item => CreateAnswer(item, tonality)).ToList();
        var symbol = chord.GetSymbol(tonality);
        return new EarQuestion(
            chords.All(item => item.Function is not null) ? $"Jaką funkcję ma ten akord w {tonality}?" : $"Jaki to akord w {tonality}?",
            answers, answers[chords.ToList().IndexOf(chord)], DictationPlayback.CreateHarmony(notes, HarmonyPlayback.AscendingThenTogether),
            Explain(chord, tonality, notes, inversion))
        {
            Sheet = CreateChordSheet(tonality, request.Bass, notes.Select(note => new SheetNote(note)), MaxKeySigns, width: Width),
            Solution = CreateChordSheet(
                tonality, request.Bass,
                notes.Select((note, index) => new SheetNote(note, Color: index == GetRootIndex(toneCount, inversion) ? EarSheet.Accent : null)),
                MaxKeySigns, symbol, Width)
        };
    }

    /// <summary>Miejsce prymy wśród nut od najniższej.</summary>
    private static int GetRootIndex(int toneCount, int inversion) => (toneCount - inversion) % toneCount;

    private static EarAnswer CreateAnswer(KeyChord chord, Tonality tonality) => new(
        chord.Code, chord.GetSymbol(tonality), chord.Function is null ? $"na {TheoryText.GetNumeral(chord.Degree)} stopniu" : chord.Name)
    {
        Name = chord.Name
    };

    /// <summary>Np. „To subdominanta (S) w G-dur: c–e–g. Pryma c to IV stopień gamy.”</summary>
    private static string Explain(KeyChord chord, Tonality tonality, IReadOnlyList<MusicNote> notes, int inversion)
    {
        var symbol = chord.Function is null ? string.Empty : $" ({chord.GetSymbol(tonality)})";
        var form = inversion == 0 ? string.Empty : $" w {TheoryText.GetNumeral(inversion - 1)} przewrocie";
        var root = notes[GetRootIndex(notes.Count, inversion)].LetterName;
        return $"To {chord.Name}{symbol}{form} w {tonality}: {JoinLetters(notes)}. Pryma {root} to {TheoryText.GetNumeral(chord.Degree)} stopień gamy.";
    }

    public override IReadOnlyList<ReviewCard> CreateCards(EarRequest request)
    {
        var chords = GetChords(request);
        var keys = request.Tonality is { } chosen ? new[] { chosen } : GetTonalities(request.Level);
        return keys.SelectMany(key => chords.Select(chord => CreateCard(
            request, $"{key.Name}|{chord.Code}", chord.FromClass + key.KeySignLetters.Count, CreateAnswer(chord, key),
            Shuffle(chords, key), Shuffle(Chords, key), () => Create(request, chord, key, chords)))).ToList();

        IEnumerable<EarAnswer> Shuffle(IEnumerable<KeyChord> source, Tonality key) =>
            source.OrderBy(_ => Random.Next()).Select(chord => CreateAnswer(chord, key));
    }
}
