using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Listening;

/// <summary>
/// Dyktanda, z których korzystają ćwiczenia słuchu. Dawniej „Która melodia?” z samym rytmem potrafiła się zawiesić, a układanka rytmiczna
/// miewała same jednakowe takty.
/// </summary>
[DisplayName("Dyktanda")]
public sealed class DictationGeneratorTests
{
    private readonly DictationGenerator _generator = new(new Random(1));

    public static TheoryData<int, bool> Cases
    {
        get
        {
            var cases = new TheoryData<int, bool>();
            foreach (var classNumber in Enumerable.Range(1, 6))
            {
                cases.Add(classNumber, false);
                cases.Add(classNumber, true);
            }

            return cases;
        }
    }

    /// <summary>Po dwa dyktanda na każde metrum klasy i każdą liczbę taktów.</summary>
    private IReadOnlyList<Dictation> Create(DictationKind kind, int classNumber, bool isRhythmOnly)
    {
        const int count = 2;
        var level = Ask.Class(classNumber);
        return (
            from metre in level.Metres
            from bars in new[] { 2, 4, 8 }
            where kind != DictationKind.Puzzle || bars > 2
            from _ in Enumerable.Range(0, count)
            select _generator.Create(new DictationRequest(kind, level, Tonality: null, metre, bars, Bass: false, isRhythmOnly))).ToList();
    }

    /// <summary>To, co słychać: chwile, w których zaczynają się dźwięki, a w melodii także ich wysokości.</summary>
    private static string Listen(IEnumerable<IReadOnlyList<DictationNote>> bars, bool isRhythmOnly)
    {
        var position = 0;
        var heard = new List<string>();
        foreach (var note in bars.SelectMany(bar => bar))
        {
            if (!note.IsRest)
            {
                heard.Add(isRhythmOnly ? $"{position}" : $"{position}:{note.Note.MidiKey}");
            }

            position += note.Duration;
        }

        return string.Join(" ", heard);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Only_one_variant_sounds_like_the_dictation(int classNumber, bool isRhythmOnly) => Assert.All(
        Create(DictationKind.Choice, classNumber, isRhythmOnly),
        dictation =>
        {
            Assert.Equal(3, dictation.Variants.Count);
            Assert.Single(dictation.Variants, bars => Listen(bars, isRhythmOnly) == Listen(dictation.Bars, isRhythmOnly));
            Assert.All(dictation.Variants, bars => Assert.All(bars, bar => Assert.Equal(dictation.Metre.Length, bar.Sum(note => note.Duration))));
        });

    [Theory]
    [MemberData(nameof(Cases))]
    public void Mistakes_can_be_heard(int classNumber, bool isRhythmOnly) => Assert.All(
        Create(DictationKind.Errors, classNumber, isRhythmOnly),
        dictation =>
        {
            Assert.NotEqual(Listen(dictation.Bars, isRhythmOnly), Listen(dictation.Mistaken!, isRhythmOnly));
            Assert.Equal(dictation.Bars.Select(bar => bar.Count), dictation.Mistaken!.Select(bar => bar.Count));
        });

    [Theory]
    [MemberData(nameof(Cases))]
    public void Puzzle_has_different_bars(int classNumber, bool isRhythmOnly) => Assert.All(
        Create(DictationKind.Puzzle, classNumber, isRhythmOnly),
        dictation =>
        {
            // Rytmu jest mało, więc jeden takt może się powtórzyć
            var different = dictation.Bars.Select(bar => Listen(new[] { bar }, isRhythmOnly)).Distinct().Count();
            Assert.InRange(different, isRhythmOnly ? 3 : dictation.Bars.Count, dictation.Bars.Count);
        });
}
