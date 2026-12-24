using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Rozpoznawanie stopni gamy durowej i molowej harmonicznej po utrwaleniu tonacji.</summary>
public sealed class DegreeExercise : EarExercise
{
    private static readonly EarAnswer[] Degrees = new EarAnswer[]
    {
        new("1", "I", "tonika"),
        new("2", "II", "drugi stopień"),
        new("3", "III", "trzeci stopień"),
        new("4", "IV", "subdominanta"),
        new("5", "V", "dominanta"),
        new("6", "VI", "szósty stopień"),
        new("7", "VII", "dźwięk prowadzący")
    }.Select(answer => answer with { Name = $"{answer.Title} stopień" }).ToArray();

    private readonly EarDeck _deck;

    public DegreeExercise(Random? random = null) : base(random) => _deck = new EarDeck(Random);

    public override bool HasClef => true;

    public override IReadOnlyList<Tonality> GetTonalities(StudyLevel level) => EarKeys.Get(level);

    public override EarSetting GetSetting(StudyLevel level) =>
        new("Utrwalenie tonacji", KeyIntro.Items, KeyIntro.Items.First(item => item.Code == (level.Number <= 3 ? KeyIntro.Scale : KeyIntro.Triad)));

    // Najpierw stopnie trójdźwięku tonicznego, potem pierwsze pięć, a od klasy 3 cała gama
    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => Degrees
        .Select((answer, index) => new EarTopic(
            answer.Code, answer.Title, answer.Description, level.Number switch { 1 => index is 0 or 2 or 4, 2 => index <= 4, _ => true }))
        .ToList();

    public override void Reset() => _deck.Reset();

    public override EarQuestion Create(EarRequest request)
    {
        const int octave = 7;
        var tonality = request.Tonality ?? Pick(GetTonalities(request.Level));
        var scale = tonality.CreateScale(tonality.IsMajor ? ScaleVariant.Natural : ScaleVariant.Harmonic, request.Bass);
        var degree = int.Parse(_deck.Draw(request.Topics)) - 1;

        // Tonika może być dolna albo górna
        var index = degree == 0 && Random.Next(2) == 0 ? octave : degree;
        var note = scale[index];
        var path = GetPath(index, tonality.IsMajor).ToList();
        var asked = new[] { new NoteSound.ScoreTone(0, note.MidiKey, 1.4, 0.95) };
        var intro = KeyIntro.Create(tonality, request.Bass, request.Setting, Random);
        var sheet = path
            .Select((step, position) => new SheetNote(
                new MusicNote(scale[step].Number, scale[step].ChromaticSign, "polnuta"), Degrees[step % octave].Title,
                Color: position == 0 ? EarSheet.Accent : null))
            .ToList();
        var name = Degrees[degree].Description;
        return new EarQuestion(
            "Który to stopień gamy?", Degrees.Where(answer => request.Topics.Contains(answer.Code)).ToList(), Degrees[degree],
            EarScore.Join(0.6, intro, asked),
            $"To {Degrees[degree].Title} stopień{(name.EndsWith("stopień") ? string.Empty : $", {name}")}: w {tonality} jest to {note.LetterName}.")
        {
            Parts = new[] { new EarPart("Tonacja", intro), new EarPart("Sam dźwięk", asked) },
            SolutionParts = path.Count > 1
                ? new[] { new EarPart("Droga do toniki", EarScore.CreateMelody(path.Select(step => scale[step]), step: 0.5, last: 1.2)) }
                : Array.Empty<EarPart>(),
            Solution = new SheetRow[] { EarSheet.CreateRow(tonality, request.Bass, sheet) }
        };
    }

    /// <summary>
    /// Kolejne stopnie do najbliższej toniki. W gamie molowej VI stopień schodzi w dół, bo między nim a podwyższonym VII jest
    /// sekunda zwiększona.
    /// </summary>
    private static IEnumerable<int> GetPath(int index, bool isMajor) => index switch
    {
        0 or 7 => new[] { index },
        6 => new[] { 6, 7 },
        5 when isMajor => new[] { 5, 6, 7 },
        _ => Enumerable.Range(0, index + 1).Reverse()
    };
}
