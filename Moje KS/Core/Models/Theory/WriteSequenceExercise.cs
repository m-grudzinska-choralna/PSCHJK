using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Dopisywanie progresji: dwa ogniwa są podane, a następne dwa pisze uczeń. Progresja jest w wymaganiach klasy 6. Tylko w dur, bo w moll
/// trzeba by jeszcze wybrać odmianę gamy.
/// </summary>
public sealed class WriteSequenceExercise : BuildExercise
{
    private const int GivenLinks = 2;
    private const int Links = 4;

    /// <param name="Step">Przesunięcie motywu w stopniach.</param>
    private sealed record Distance(string Code, string Name, string Accusative, int Step);

    private static readonly Distance[] Distances = { new("2", "sekunda", "sekundę", 1), new("3", "tercja", "tercję", 2) };

    public WriteSequenceExercise(Random? random = null) : base(random)
    {
    }

    public override int SeriesLength => 5;

    public override IReadOnlyList<Tonality> GetTonalities(StudyLevel level) =>
        EarKeys.Get(level, isMajor: true) is { Count: > 1 } known ? known : Array.Empty<Tonality>();

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => Distances
        .Select(distance => new EarTopic(distance.Code, $"o {distance.Accusative}", $"motyw przesuwa się za każdym razem o {distance.Accusative} w górę albo w dół"))
        .ToList();

    public override BuildTask Create(EarRequest request)
    {
        var code = DrawTopic(request.Topics);
        var distance = Distances.First(item => item.Code == code);
        var direction = Random.Next(2) == 0 ? 1 : -1;
        var tonality = DrawTonality(request, EarKeys.Get(request.Level, isMajor: true));

        // Najpierw metrum, żeby oba trafiały się równie często
        var metre = Pick(MelodyMotif.Simple.Select(item => item.Metre).Distinct().ToList());
        var motif = Pick(MelodyMotif.Simple.Where(item => item.Metre == metre).ToList());
        var starts = motif.GetStarts(TheoryNotes.GetMelodyRange(request.Bass), direction * distance.Step, Links);
        var stable = starts.Where(number => DictationGenerator.GetDegree(tonality, number) is 0 or 2 or 4).ToList();
        var bars = motif.CreateSequence(tonality, Pick(stable), direction * distance.Step, Links);
        var perBar = motif.Notes.Count;
        return new BuildTask(
            "Dopisz dwa następne ogniwa progresji.",
            $"Sprawdź, w którą stronę i o ile przesunął się motyw. Wszystkie nuty należą do gamy {tonality}.",
            $"Motyw za każdym razem przesuwa się o {distance.Accusative} {Describe(direction)}.", tonality, request.Bass,
            bars.SelectMany((bar, link) => bar.Select((note, index) =>
            {
                var notes = new[] { new MusicNote(note.Note.Number, note.Note.ChromaticSign) };
                return new BuildSlot(notes)
                {
                    Given = link < GivenLinks ? notes : Array.Empty<MusicNote>(),
                    Duration = note.Duration,
                    EndLine = index < bar.Count - 1 ? SheetBarLine.None : link < Links - 1 ? SheetBarLine.Single : SheetBarLine.Final
                };
            })).ToList())
        {
            SlotWidth = 3.9,
            VoiceRange = TheoryNotes.GetMelodyRange(request.Bass),
            Metre = metre,
            Parts = new[]
            {
                new EarPart("Początek", BuildTask.CreateMelody(bars.Take(GivenLinks).SelectMany(bar => bar).Select(note => (note.Note, note.Duration))))
            },
            Explain = check => Explain(check, tonality, perBar),
            CreateResults = check => check.Slots.Skip(GivenLinks * perBar).Chunk(perBar)
                .Select(bar => CreateResult($"progresja o {distance.Accusative}", bar.All(slot => slot.IsRight)))
                .ToList()
        };
    }

    private static string Explain(BuildCheck check, Tonality tonality, int perBar)
    {
        var (slot, index) = check.FirstMistake!.Value;
        var bar = index / perBar + 1;
        return slot.Written[0].Number == slot.Expected[0].Number
            ? $"W takcie {bar} miejsca są dobre, a znak nie. Progresja zostaje w gamie {tonality}, więc wystarczą znaki przy kluczu."
            : $"Popraw takt {bar}. Policz, o ile stopni przesunęła się pierwsza nuta z taktu 1 do 2, i przesuwaj tak każdą nutę motywu.";
    }
}
