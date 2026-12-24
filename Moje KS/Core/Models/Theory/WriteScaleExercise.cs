using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Zapisywanie gam durowych i odmian gamy molowej.</summary>
public sealed class WriteScaleExercise : BuildExercise
{
    public WriteScaleExercise(Random? random = null) : base(random)
    {
    }

    public override int SeriesLength => 5;

    public override EarSetting? GetSetting(StudyLevel level) => CreateSignSetting(level, BuildSigns.AtClef);

    public override IReadOnlyList<Tonality> GetTonalities(StudyLevel level) =>
        EarKeys.Get(level) is { Count: > 1 } known ? known : Array.Empty<Tonality>();

    // Odmiana melodyczna jest dla chętnych, bo podstawa programowa jej nie wymaga
    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => ScaleKind.All
        .Where(kind => EarKeys.Get(level).Any(tonality => tonality.IsMajor == kind.IsMajor))
        .Select(kind => kind.CreateTopic(isSelected: kind.Variant != ScaleVariant.Melodic))
        .ToList();

    public override BuildTask Create(EarRequest request)
    {
        // Tonacja wybrana w opcjach jest ważniejsza niż lista: gdy do a-moll zaznaczono samo „dur”, zostają zwykłe odmiany moll
        var fitting = ScaleKind.All.Where(kind => request.Tonality is not { } key || key.IsMajor == kind.IsMajor).ToList();
        var kinds = fitting.Where(kind => request.Topics.Contains(kind.Answer.Code)).ToList();
        if (kinds.Count == 0)
        {
            kinds = fitting.Where(kind => kind.Variant != ScaleVariant.Melodic).ToList();
        }

        var kind = ScaleKind.Get(DrawTopic(kinds.Select(item => item.Answer.Code)));
        var tonality = DrawTonality(request, EarKeys.Get(request.Level, kind.IsMajor));
        var signs = GetSigns(request.Setting);
        var notes = tonality.CreateScale(kind.Variant, request.Bass);
        return new BuildTask(
            $"Zapisz gamę {tonality}{GetAccusative(kind)}.",
            $"{DescribeSigns(signs)}Pierwsza nuta jest podana. Klikaj następne po kolei.",
            Describe(tonality, kind), tonality, request.Bass,
            notes.Select((note, index) => new BuildSlot(new[] { note })
            {
                Given = index == 0 ? new[] { note } : Array.Empty<MusicNote>(),
                EndLine = index == notes.Count - 1 ? SheetBarLine.Final : index == ScaleKind.Octave - 1 ? SheetBarLine.Single : SheetBarLine.None
            }).ToList())
        {
            Signs = signs,

            // Gama w górę i w dół stoi w jednym rzędzie, więc jej nuty są bliżej siebie
            SlotWidth = notes.Count > ScaleKind.Octave ? 4 : 5.4,
            Explain = check => Explain(check, tonality, kind),
            CreateResults = check => new[] { CreateResult(kind.IsMajor ? tonality.Name : $"{tonality} {kind.ShortTitle}", check.IsRight) }
        };
    }

    /// <summary>Np. „ harmoniczną”. Melodyczna w dół jest inna, więc trzeba ją zapisać w obie strony.</summary>
    private static string GetAccusative(ScaleKind kind) => kind.IsMajor ? string.Empty
        : $" {kind.ShortTitle[..^1]}ą{(kind.Variant == ScaleVariant.Melodic ? " w górę i w dół" : string.Empty)}";

    private static string Describe(Tonality tonality, ScaleKind kind)
    {
        if (kind.IsMajor)
        {
            return ExplainSigns(tonality);
        }

        var raised = kind.GetRaised(tonality);
        return kind.Variant switch
        {
            ScaleVariant.Natural => $"Gama {tonality} naturalna nie ma podwyższonych stopni.",
            ScaleVariant.Harmonic => $"W gamie {tonality} harmonicznej podwyższony jest VII stopień: {raised[0]}.",
            ScaleVariant.Dorian => $"W gamie {tonality} doryckiej podwyższone są VI i VII stopień: {raised[0]} i {raised[1]}.",
            _ => $"Gama {tonality} melodyczna w górę ma {raised[0]} i {raised[1]}, a w dół wraca do naturalnej."
        };
    }

    private static string Explain(BuildCheck check, Tonality tonality, ScaleKind kind)
    {
        if (!check.IsKeyRight)
        {
            return ExplainKey(tonality);
        }

        // Zły znak wynika z pomylonych półtonów, a złe miejsce z przeskoczonego stopnia
        var isInOrder = check.Slots.All(slot => slot.Written[0].Number == slot.Expected[0].Number);
        return !isInOrder ? "Gama idzie po kolei: raz linia, raz pole, bez przeskakiwania." : kind.Variant switch
        {
            ScaleVariant.Natural when kind.IsMajor => "Miejsca są dobre, a znaki nie. W gamie durowej półtony są między 3. i 4. oraz 7. i 8. dźwiękiem.",
            ScaleVariant.Natural => "Miejsca są dobre, a znaki nie. W odmianie naturalnej półtony są między 2. i 3. oraz 5. i 6. dźwiękiem.",
            ScaleVariant.Harmonic => "Miejsca są dobre, a znaki nie. W odmianie harmonicznej podwyższa się tylko VII stopień.",
            ScaleVariant.Dorian => "Miejsca są dobre, a znaki nie. W odmianie doryckiej podwyższa się VI i VII stopień.",
            _ => "Miejsca są dobre, a znaki nie. W górę podwyższa się VI i VII stopień, a w dół gama wraca do naturalnej."
        };
    }
}
