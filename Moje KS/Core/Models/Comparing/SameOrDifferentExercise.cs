using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Porównywanie dwóch akordów zagranych po sobie: tego samego rodzaju czy różnych.</summary>
public sealed class SameOrDifferentExercise : EarExercise
{
    private const string SameNote = "same";
    private const string OtherNote = "other";
    private const double Pause = 0.5;

    private static readonly EarSettingItem[] Starts =
    {
        new(SameNote, "od tej samej nuty"),
        new(OtherNote, "od innej nuty")
    };

    private readonly EarDeck _topics;
    private readonly EarCoin _outcomes;

    public SameOrDifferentExercise(Random? random = null) : base(random)
    {
        _topics = new EarDeck(Random);
        _outcomes = new EarCoin(Random);
    }

    public override bool HasClef => true;

    /// <summary>Od innej nuty jest trudniej, bo trzeba rozpoznać rodzaj akordu, a nie samą zmianę.</summary>
    public override EarSetting GetSetting(StudyLevel level) => new("Drugi akord", Starts, Starts[level.Number >= 4 ? 1 : 0]);

    /// <summary>Bez przewrotów: nie byłoby jasne, czy taki sam trójdźwięk w innej postaci to nadal „taki sam”.</summary>
    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) =>
        ExampleMaterial.Chords.GetTopics(level).Where(topic => TheoryChords.Get(topic.Code).Inversion == 0).ToList();

    public override void Reset()
    {
        _topics.Reset();
        _outcomes.Reset();
    }

    public override EarQuestion Create(EarRequest request)
    {
        var code = _topics.Draw(request.Topics);
        var isSame = _outcomes.Flip();
        var second = isSame ? code : Pick(request.Topics.Where(other => other != code).ToList());
        var isSameStart = request.Setting != OtherNote;
        var examples = isSame && isSameStart
            ? Enumerable.Repeat(ExampleMaterial.Chords.Create(Random, request, new[] { code }, isSameStart: true)[0], 2).ToList()
            : ExampleMaterial.Chords.Create(Random, request, new[] { code, second }, isSameStart);

        var same = new EarAnswer("same", "takie same", "np. oba durowe") { Name = examples[0].Topic.Name };
        var different = new EarAnswer("different", "różne", "np. durowy i molowy") { Name = string.Empty };
        var width = ExampleMaterial.Chords.Width;
        return new EarQuestion(
            "Posłuchaj dwóch akordów. Czy są tego samego rodzaju?", new[] { same, different }, isSame ? same : different,
            EarScore.Join(Pause, examples.Select(example => example.Score).ToArray()),
            isSame ? $"Oba to {examples[0].Name}." : $"Pierwszy to {examples[0].Name}, a drugi to {examples[1].Name}.")
        {
            Asked = examples[1].Topic.Name,
            Parts = new[] { new EarPart("Pierwszy", examples[0].Score), new EarPart("Drugi", examples[1].Score) },
            Solution = ExampleMaterial.Chords.CreateSheet(
                request, Tonality.CMajor,
                examples[0].CreateSlots(width, examples[0].Symbol)
                    .Concat(examples[1].CreateSlots(width, examples[1].Symbol)).ToList(),
                examples)
        };
    }
}
