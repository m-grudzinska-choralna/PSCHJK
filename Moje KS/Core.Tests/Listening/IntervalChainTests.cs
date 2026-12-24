using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Listening;

/// <summary>Interwały zapisywane symbolami i układanie z nich łańcuszka.</summary>
[DisplayName("5. Łańcuszek interwałów")]
public sealed class IntervalChainTests
{
    private readonly IntervalChainGenerator _generator = new(new Random(1));

    /// <summary>Każda klasa, od której jest to ćwiczenie, z każdą długością łańcuszka.</summary>
    public static TheoryData<int, int> Cases
    {
        get
        {
            var cases = new TheoryData<int, int>();
            foreach (var classNumber in Enumerable.Range(2, 5))
            {
                foreach (var length in IntervalChainGenerator.Lengths)
                {
                    cases.Add(classNumber, length);
                }
            }

            return cases;
        }
    }

    private IReadOnlyList<IntervalChain> CreateChains(int classNumber, int length) => new[] { false, true }
        .SelectMany(bass => Enumerable.Range(0, 20).Select(_ => _generator.Create(Ask.Class(classNumber), length, bass)))
        .ToList();

    [Theory]
    [MemberData(nameof(Cases))]
    public void Steps_are_the_intervals_between_the_notes(int classNumber, int length) => Assert.All(CreateChains(classNumber, length), chain =>
    {
        Assert.Equal(length, chain.Steps.Count);
        Assert.Equal(length + 1, chain.Notes.Count);
        for (var index = 0; index < length; index++)
        {
            var (from, to, step) = (chain.Notes[index], chain.Notes[index + 1], chain.Steps[index]);
            Assert.Equal(step.Direction * step.Interval.Semitones, to.MidiKey - from.MidiKey);
            Assert.Equal(step.Direction * (step.Interval.Degrees - 1), to.Number - from.Number);

            // Uczeń, który wybierze ten interwał, zobaczy w nutach właśnie ten dźwięk
            Assert.Equal(to.FullName, step.MoveFrom(from, chain.Tonality)?.FullName);
        }
    });

    [Theory]
    [MemberData(nameof(Cases))]
    public void Chain_stays_in_the_key_and_in_the_range(int classNumber, int length) => Assert.All(CreateChains(classNumber, length), chain =>
    {
        var level = Ask.Class(classNumber);
        var (lowest, highest) = level.GetRange(chain.Bass);
        Assert.All(chain.Notes, note =>
        {
            Assert.InRange(note.Number, lowest, highest);
            Assert.Contains(Textbook.AboveTonic(chain.Tonality, note.MidiKey), Textbook.GetNaturalScale(chain.Tonality));
        });
        Assert.All(chain.Steps, step => Assert.Contains(IntervalChainGenerator.GetPalette(level), key => key.SoundsLike(step)));
    });

    [Theory]
    [MemberData(nameof(Cases))]
    public void Chain_can_be_sung(int classNumber, int length) => Assert.All(CreateChains(classNumber, length), chain =>
    {
        // Pryma najwyżej raz, a po skoku o kwartę lub więcej nie ma drugiego takiego skoku w tę samą stronę
        const int leap = 4;
        Assert.True(chain.Steps.Count(step => step.Direction == 0) <= 1);
        Assert.DoesNotContain(
            chain.Steps.Zip(chain.Steps.Skip(1)),
            pair => pair.First.Interval.Degrees >= leap && pair.Second.Interval.Degrees >= leap && pair.First.Direction == pair.Second.Direction);
    });

    [Theory]
    [InlineData(2, 3)]
    [InlineData(3, 4)]
    [InlineData(4, 5)]
    [InlineData(5, 6)]
    [InlineData(6, 6)]
    public void Length_grows_with_the_class(int classNumber, int expected) =>
        Assert.Equal(expected, IntervalChainGenerator.GetDefaultLength(Ask.Class(classNumber)));

    [Theory]
    [InlineData(2, "1 2>↑ 2↑ 3>↑ 3↑ 4↑ 5↑ 8↑ 2>↓ 2↓ 3>↓ 3↓ 4↓ 5↓ 8↓")]
    [InlineData(6, "1 2>↑ 2↑ 3>↑ 3↑ 4↑ 5↑ 6>↑ 6↑ 7↑ 7<↑ 8↑ 4< 5>↑ 2>↓ 2↓ 3>↓ 3↓ 4↓ 5↓ 6>↓ 6↓ 7↓ 7<↓ 8↓ 4< 5>↓")]
    public void Every_interval_has_both_directions(int classNumber, string expected) =>
        Assert.Equal(expected, string.Join(" ", IntervalChainGenerator.GetPalette(Ask.Class(classNumber)).Select(step => step.Text)));

    // Numery nut: 23 to c razkreślne, a każdy następny stopień jest o jeden wyżej
    [Theory]
    [InlineData(26, 29, "4<↑", "tryton w górę")]
    [InlineData(29, 26, "4<↓", "tryton w dół")]
    [InlineData(29, 33, "5>↑", "kwinta zmniejszona w górę")]
    [InlineData(23, 25, "3↑", "tercja wielka w górę")]
    [InlineData(25, 23, "3↓", "tercja wielka w dół")]
    [InlineData(23, 23, "1", "pryma czysta")]
    public void Symbol_follows_the_notation(int from, int to, string symbol, string name)
    {
        var step = IntervalStep.Between(new MusicNote(from), new MusicNote(to))!;
        Assert.Equal(symbol, step.WrittenText);
        Assert.Equal(name, step.Name);
    }

    // Ze słuchu nie wiadomo, jak zapisano tryton, więc jeden przycisk musi pasować do obu zapisów
    [Theory]
    [InlineData(26, "C-dur", "h razkreślne")]
    [InlineData(29, "C-dur", "f dwukreślne")]
    [InlineData(27, "D-dur", "cis dwukreślne")]
    public void Tritone_is_spelled_as_the_key_requires(int from, string key, string expected)
    {
        var tritone = IntervalChainGenerator.GetPalette(Ask.Class(6)).Single(step => step.Text == "4< 5>↑");
        var note = tritone.MoveFrom(new MusicNote(from), Textbook.GetKey(key))!;
        Assert.Equal(expected, note.FullName);
        Assert.True(tritone.SoundsLike(IntervalStep.Between(new MusicNote(from), note)!));
    }

    [Fact]
    public void Direction_matters()
    {
        var up = IntervalStep.Between(new MusicNote(23), new MusicNote(27))!;
        var down = IntervalStep.Between(new MusicNote(27), new MusicNote(23))!;
        Assert.False(up.SoundsLike(down));
        Assert.True(up.SoundsLike(IntervalStep.Between(new MusicNote(24), new MusicNote(28))!));
    }
}
