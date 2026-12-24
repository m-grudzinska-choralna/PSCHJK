using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;
using static KsztalcenieSluchu.Models.HarmonicFunction;

namespace KsztalcenieSluchu.Tests.Listening;

/// <summary>Akordy funkcji i kadencji łączą się według zasad harmonii.</summary>
[DisplayName("2. Łączenie akordów")]
public sealed class ChordProgressionTests
{
    // Wszystkie przebiegi, które mogą zabrzmieć w funkcjach i kadencjach
    private static readonly HarmonicFunction[][] Progressions =
    {
        new[] { Tonic }, new[] { Subdominant, Tonic }, new[] { Dominant, Tonic }, new[] { DominantSeventh, Tonic },
        new[] { Tonic, Subdominant, Dominant, Tonic }, new[] { Tonic, Subdominant, DominantSeventh, Tonic },
        new[] { Tonic, Dominant, Tonic }, new[] { Tonic, DominantSeventh, Tonic },
        new[] { Tonic, Tonic, Dominant, Tonic }, new[] { Tonic, Tonic, DominantSeventh, Tonic },
        new[] { Tonic, Subdominant, Dominant }, new[] { Tonic, Tonic, Subdominant, Dominant }, new[] { Tonic, Tonic, Dominant },
        new[] { Tonic, Subdominant, Tonic }, new[] { Tonic, Tonic, Subdominant, Tonic },
        new[] { Tonic, Subdominant, Dominant, SixthDegree }, new[] { Tonic, Subdominant, DominantSeventh, SixthDegree },
        new[] { Tonic, Dominant, SixthDegree }, new[] { Tonic, DominantSeventh, SixthDegree }
    };

    private sealed record Example(Tonality Tonality, IReadOnlyList<HarmonicFunction> Functions, IReadOnlyList<HarmonicChord> Chords)
    {
        public override string ToString() =>
            $"{Tonality}: " + string.Join(" | ", Chords.Select(chord => string.Join(" ", GetVoices(chord).Select(note => note.FullName))));
    }

    // Układanie akordów trwa najdłużej, więc te same przykłady służą wszystkim regułom
    private static readonly Dictionary<string, IReadOnlyList<Example>> Examples = new();

    public static TheoryData<string> Keys => new(Textbook.Keys.Select(tonality => tonality.Name));

    private static IReadOnlyList<Example> GetExamples(string key)
    {
        const int repeats = 3;
        if (!Examples.TryGetValue(key, out var examples))
        {
            var random = new Random(1);
            var tonality = Textbook.GetKey(key);

            // Funkcje na liście, bo tablicę wyliczeń xUnit w przeglądarce czyta jako liczby
            Examples[key] = examples = Progressions
                .SelectMany(functions => Enumerable.Range(0, repeats)
                    .Select(_ => new Example(tonality, functions.ToList(), ChordProgression.Create(tonality, functions, random))))
                .ToList();
        }

        return examples;
    }

    /// <summary>Cztery głosy od basu.</summary>
    private static IReadOnlyList<MusicNote> GetVoices(HarmonicChord chord) => chord.Upper.Prepend(chord.Bass).ToList();

    private static IEnumerable<(HarmonicChord Previous, HarmonicChord Next)> GetConnections(Example example) =>
        example.Chords.Zip(example.Chords.Skip(1));

    private static int GetDegree(Example example, MusicNote note) => Textbook.AboveTonic(example.Tonality, note.MidiKey);

    [Theory]
    [MemberData(nameof(Keys))]
    public void Chords_have_the_right_notes(string key) => Assert.All(GetExamples(key), example =>
    {
        var expected = example.Functions.Select(function => function switch
        {
            Tonic => "T",
            Subdominant => "S",
            Dominant => "D",
            DominantSeventh => "D7",
            _ => "TVI"
        });
        var heard = example.Chords.Select(chord => Textbook.RecognizeFunction(example.Tonality, GetVoices(chord).Select(note => note.MidiKey).ToList()));
        Assert.Equal(expected, heard);
        Assert.Equal(example.Functions, example.Chords.Select(chord => chord.Function));
    });

    // Kwinty może nie być tylko w tonice, na którą rozwiązuje się dominanta
    [Theory]
    [MemberData(nameof(Keys))]
    public void First_tonic_is_complete(string key) => Assert.All(
        GetExamples(key).Where(example => example.Functions[0] == Tonic),
        example => Assert.Contains(GetVoices(example.Chords[0]), note => GetDegree(example, note) == 7));

    [Theory]
    [MemberData(nameof(Keys))]
    public void Voices_do_not_cross_and_stay_in_range(string key) => Assert.All(GetExamples(key), example => Assert.All(example.Chords, chord =>
    {
        var voices = GetVoices(chord).Select(note => note.MidiKey).ToList();
        Assert.Equal(voices.Distinct().Order(), voices);
        Assert.InRange(voices[3] - voices[1], 0, 12);

        // Bas od C wielkiego do g małego, górne głosy od g małego do g dwukreślnego. Numery nut, bo w cis-moll to g jest podwyższone
        Assert.InRange(chord.Bass.Number, 9, 20);
        Assert.All(chord.Upper, note => Assert.InRange(note.Number, 20, 34));
    }));

    [Theory]
    [MemberData(nameof(Keys))]
    public void Dominant_resolves(string key) => Assert.All(GetExamples(key), example =>
    {
        foreach (var (previous, next) in GetConnections(example).Where(pair => pair.Previous.Function is Dominant or DominantSeventh))
        {
            // Bas gra podstawy akordów, więc rozwiązanie dotyczy wyższych głosów
            foreach (var (from, to) in previous.Upper.Zip(next.Upper))
            {
                if (GetDegree(example, from) == 11)
                {
                    Assert.Equal(from.MidiKey + 1, to.MidiKey);
                }

                if (previous.Function == DominantSeventh && GetDegree(example, from) == 5)
                {
                    Assert.Equal(from.Number - 1, to.Number);
                }
            }
        }
    });

    [Theory]
    [MemberData(nameof(Keys))]
    public void Voice_leading_has_no_forbidden_steps(string key) => Assert.All(GetExamples(key), example =>
    {
        foreach (var (previous, next) in GetConnections(example))
        {
            var voices = GetVoices(previous).Zip(GetVoices(next), (from, to) => (From: from, To: to)).ToList();

            // Sekunda zwiększona to krok o jeden stopień, ale o trzy półtony
            Assert.DoesNotContain(
                voices, voice => Math.Abs(voice.To.Number - voice.From.Number) == 1 && Math.Abs(voice.To.MidiKey - voice.From.MidiKey) == 3);

            var parallels =
                from low in Enumerable.Range(0, voices.Count)
                from high in Enumerable.Range(low + 1, voices.Count - low - 1)
                let before = (voices[high].From.MidiKey - voices[low].From.MidiKey) % 12
                let after = (voices[high].To.MidiKey - voices[low].To.MidiKey) % 12
                where before == after && after is 0 or 7 && IsMoving(voices[low]) && IsMoving(voices[high])
                select (low, high);
            Assert.Empty(parallels);
        }

        static bool IsMoving((MusicNote From, MusicNote To) voice) => voice.From.MidiKey != voice.To.MidiKey;
    });

    [Theory]
    [InlineData("C-dur", "T, S, D, D7, TVI")]
    [InlineData("a-moll", "°T, °S, D, D7, °TVI")]
    public void Symbols_mark_minor_chords_with_a_circle(string key, string expected)
    {
        var functions = new[] { Tonic, Subdominant, Dominant, DominantSeventh, SixthDegree };
        Assert.Equal(expected, string.Join(", ", functions.Select(function => ChordProgression.GetSymbol(function, Textbook.GetKey(key)))));
    }

    [Fact]
    public void Notation_has_every_chord_with_its_symbol()
    {
        var tonality = Textbook.GetKey("d-moll");
        var chords = ChordProgression.Create(tonality, new[] { Tonic, Subdominant, DominantSeventh, Tonic }, new Random(1));
        var row = ChordProgression.CreateRow(tonality, chords);

        Assert.Equal(new[] { "°T", "°S", "D7", "°T" }, row.Chords.Select(chord => chord.Caption));
        Assert.Equal(chords.Select(chord => chord.Bass), row.Chords.Select(chord => chord.Bass));
        Assert.Equal(chords.SelectMany(chord => chord.Upper), row.Chords.SelectMany(chord => chord.Upper));
    }
}
