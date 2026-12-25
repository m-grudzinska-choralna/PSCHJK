using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Rhythm;

/// <summary>Długości nut, belki, układanie dyktand i odtwarzanie.</summary>
[DisplayName("14a. Triola")]
public sealed class TripletTests
{
    private const string Triplet = "8t 8t 8t";

    private static readonly DictationKind[] RhythmKinds =
    {
        DictationKind.Rhythm, DictationKind.MelodyRhythm, DictationKind.Memory, DictationKind.Gaps, DictationKind.Errors, DictationKind.Choice,
        DictationKind.Puzzle
    };

    private static Metre GetMetre(string name) => Metre.All.First(metre => metre.ToString() == name);

    private static IReadOnlyList<DictationNote> CreateBar(string codes) => RhythmicValue.Parse(codes)
        .Select(duration => DictationNote.Create(DictationNote.MiddleTreble, "none", Math.Abs(duration), duration < 0))
        .ToList();

    /// <summary>Zapis taktu kodami nut, czyli odwrotność <see cref="CreateBar"/>.</summary>
    private static string Describe(IEnumerable<DictationNote> bar) => string.Join(" ", bar.Select(note =>
        (note.IsRest ? "p" : string.Empty) + (int)note.Note.RhythmicValue.ReciprocalLength + (note.Note.IsDotted ? "." : note.Note.IsTriplet ? "t" : string.Empty)));

    /// <summary>Dyktanda wszystkich rodzajów i metrów klasy, w których zapisuje się rytm.</summary>
    private static IReadOnlyList<Dictation> CreateDictations(int classNumber, params DictationKind[] kinds)
    {
        const int count = 6;
        var generator = new DictationGenerator(new Random(classNumber));
        var level = Ask.Class(classNumber);
        return (
            from kind in kinds
            from isRhythmOnly in new[] { false, true }
            where kind != DictationKind.TwoVoices || !isRhythmOnly
            from metre in DictationGenerator.GetMetres(kind, level)
            from _ in Enumerable.Range(0, count)
            select generator.Create(new DictationRequest(kind, level, Tonality: null, metre, 4, Bass: false, isRhythmOnly))).ToList();
    }

    /// <summary>Wszystko, co uczeń może zobaczyć: dyktando, zapis z błędami i zapisy do wyboru.</summary>
    private static IEnumerable<IReadOnlyList<DictationNote>> GetAllBars(Dictation dictation) =>
        dictation.Bars.Concat(dictation.Mistaken ?? dictation.Bars).Concat(dictation.Variants.SelectMany(bars => bars));

    [Theory]
    [InlineData("4", 48)]
    [InlineData("8", 24)]
    [InlineData("8t", 16)]
    [InlineData("8.", 36)]
    [InlineData("4t", 32)]
    [InlineData("64", 3)]
    [InlineData("64t", 2)]
    [InlineData("1", 192)]
    [InlineData("p8", -24)]
    public void Length_of_a_code(string code, int expected)
    {
        var duration = Assert.Single(RhythmicValue.Parse(code));
        Assert.Equal(expected, duration);
        Assert.Equal(code, Describe(CreateBar(code)));
    }

    [Fact]
    public void Every_length_is_a_whole_number_and_means_one_note()
    {
        var lengths = new HashSet<int>();
        foreach (var value in RhythmicValue.All)
        {
            // Dokładnie, bez zaokrąglania ułamków
            Assert.Equal(RhythmicValue.Whole, value.Duration * (int)value.ReciprocalLength);
            Assert.Equal(2 * value.Duration, 3 * value.GetDuration(isDotted: false, isTriplet: true));
            foreach (var (isDotted, isTriplet) in new[] { (false, false), (true, false), (false, true) })
            {
                if (!isDotted || value.CanBeDotted)
                {
                    var length = value.GetDuration(isDotted, isTriplet);
                    Assert.True(lengths.Add(length), $"{length} oznacza dwie różne nuty");
                    Assert.Equal((value, isDotted, isTriplet), RhythmicValue.FromDuration(length));
                    Assert.Equal(length, new MusicNote(29, "none", value.Name, isDotted, isTriplet).Duration);
                }
            }
        }

        Assert.All(Enumerable.Range(-5, 250).Where(length => !lengths.Contains(length)), length => Assert.Null(RhythmicValue.FromDuration(length)));
    }

    [Fact]
    public void Three_notes_last_as_long_as_two_eighths()
    {
        Assert.Equal(RhythmicValue.Parse("8 8").Sum(), RhythmicValue.Parse(Triplet).Sum());
        Assert.Equal(RhythmicValue.Quarter, RhythmCell.All.Single(cell => cell.IsTriplet).Length);
        Assert.Throws<ArgumentException>(() => new MusicNote(29, "none", "osemka", isDotted: true, isTriplet: true));
    }

    /// <summary>Liczba belek do następnej nuty przy każdej nucie taktu.</summary>
    [Theory]
    [InlineData("2/4", "8t 8t 8t 4", "1 1 0 0")]
    [InlineData("2/4", "8 8 8t 8t 8t", "1 0 1 1 0")]
    [InlineData("2/4", "8t 8t 8t 8 8", "1 1 0 1 0")]
    [InlineData("2/4", "8t 8t 8t 8t 8t 8t", "1 1 0 1 1 0")]
    [InlineData("2/4", "16 16 16 16 8t 8t 8t", "2 2 2 0 1 1 0")]
    [InlineData("3/4", "4 8t 8t 8t 8. 16", "0 1 1 0 1 0")]
    [InlineData("4/4", "2 8t 8t 8t 4", "0 1 1 0 0")]
    // Zapis w trakcie pisania albo z błędem: triola zaczęta w środku miary i niedokończona
    [InlineData("2/4", "8t", "0")]
    [InlineData("2/4", "8t 8t", "1 0")]
    [InlineData("2/4", "8 8t 8t 8t 8", "0 1 1 0 0")]
    [InlineData("2/4", "8t 8t 8 8", "1 0 0 0")]
    [InlineData("2/4", "8 8t 16 16 8t", "0 0 0 0 0")]
    [InlineData("3/4", "4 8t 8t 4 8t", "0 1 0 0 0")]
    public void Beams_join_three_notes(string metre, string codes, string expected)
    {
        var bar = CreateBar(codes);
        var sheet = RhythmicGrouping.CreateBar(bar.Select(note => DictationSheet.CreateNote(note)).ToList(), GetMetre(metre));
        Assert.Equal(expected, string.Join(" ", sheet.Select(note => note.BeamsToNext)));
        Assert.Equal(bar.Select(note => note.Note), sheet.Select(note => note.Note));
    }

    [Theory]
    [InlineData(1, false)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    [InlineData(4, true)]
    [InlineData(5, true)]
    [InlineData(6, true)]
    public void Triplet_comes_in_class_four(int classNumber, bool expected)
    {
        var dictations = CreateDictations(classNumber, RhythmKinds);
        var bars = dictations.SelectMany(GetAllBars).ToList();
        var withTriplet = bars.Count(bar => bar.Any(note => note.Note.IsTriplet));
        if (!expected)
        {
            Assert.Equal(0, withTriplet);
            return;
        }

        // Nie za rzadko i nie w każdym takcie
        Assert.InRange(withTriplet / (double)bars.Count, 0.05, 0.4);

        // Zawsze trzy nuty od początku miary, także w zapisach z błędem
        foreach (var dictation in dictations)
        {
            foreach (var bar in GetAllBars(dictation).Where(bar => bar.Any(note => note.Note.IsTriplet)))
            {
                Assert.Equal(4, dictation.Metre.Unit);
                Assert.Equal(dictation.Metre.Length, bar.Sum(note => note.Duration));
                var position = 0;
                for (var index = 0; index < bar.Count;)
                {
                    var count = bar[index].Note.IsTriplet ? 3 : 1;
                    var group = bar.Skip(index).Take(count).ToList();
                    if (count == 3)
                    {
                        Assert.True(position % RhythmicValue.Quarter == 0 && group.Count == 3, Describe(bar));
                        Assert.All(group, note => Assert.True(note.Note.IsTriplet && !note.IsRest, Describe(bar)));
                    }

                    position += group.Sum(note => note.Duration);
                    index += count;
                }
            }
        }
    }

    [Fact]
    public void Equal_values_have_no_triplet() => Assert.All(
        CreateDictations(6, DictationKind.Melody, DictationKind.TwoVoices).SelectMany(dictation => dictation.Bars.Concat(dictation.GivenVoice?.Bars ?? dictation.Bars)),
        bar => Assert.DoesNotContain(bar, note => note.Note.IsTriplet));

    // Uczeń ma odróżnić triolę od ósemki i dwóch szesnastek, więc błędny zapis czasem zamienia jedno na drugie
    [Theory]
    [InlineData(DictationKind.Errors)]
    [InlineData(DictationKind.Choice)]
    public void Triplet_is_confused_with_other_groups_of_three(DictationKind kind)
    {
        var level = Ask.Own(4, own =>
        {
            own.Rhythms = new List<string> { Triplet, "8 16 16", "16 16 8" };
            own.Metres = new List<string> { "2/4" };
        });
        var generator = new DictationGenerator(new Random(4));
        var pairs = Enumerable.Range(0, 60)
            .Select(_ => generator.Create(new DictationRequest(kind, level, Tonality: null, Metre: null, 4, Bass: false, IsRhythmOnly: true)))
            .SelectMany(dictation => (kind == DictationKind.Errors ? new[] { dictation.Mistaken! } : dictation.Variants)
                .SelectMany(bars => dictation.Bars.Zip(bars, (right, wrong) => (Right: right, Wrong: wrong))))
            .Where(pair => pair.Right.Count == pair.Wrong.Count && Describe(pair.Right) != Describe(pair.Wrong))
            .ToList();
        Assert.Contains(pairs, pair => HasTriplet(pair.Right) && !HasTriplet(pair.Wrong));
        Assert.Contains(pairs, pair => !HasTriplet(pair.Right) && HasTriplet(pair.Wrong));

        static bool HasTriplet(IReadOnlyList<DictationNote> bar) => bar.Any(note => note.Note.IsTriplet);
    }

    // Pauza nie może się zgubić przy zamianie grupy na triolę, bo takt byłby za krótki
    [Fact]
    public void Mistaken_bars_with_rests_are_full()
    {
        var level = Ask.Own(6, own =>
        {
            own.Rhythms = new List<string> { Triplet, "8 p8", "p8 8", "8 p16 16", "p16 16 8", "8 16 16" };
            own.Metres = new List<string> { "3/4" };
        });
        var generator = new DictationGenerator(new Random(6));
        Assert.All(
            Enumerable.Range(0, 150).Select(_ => generator.Create(
                new DictationRequest(DictationKind.Choice, level, Tonality: null, Metre: null, 4, Bass: false, IsRhythmOnly: true))),
            dictation => Assert.All(GetAllBars(dictation), bar => Assert.Equal(dictation.Metre.Length, bar.Sum(note => note.Duration))));
    }

    [Fact]
    public void Three_notes_sound_evenly_in_one_beat()
    {
        // Przy 60 ćwierćnutach na minutę miara trwa sekundę
        var bars = new[] { CreateBar("8t 8t 8t 4"), CreateBar("4 4") };
        var tones = DictationPlayback.Create(new[] { bars }, GetMetre("2/4"), tempo: 60, isFlat: true, countIn: false, hasPulse: false);
        var expected = new[] { (0, 1 / 3.0), (1 / 3.0, 1 / 3.0), (2 / 3.0, 1 / 3.0), (1, 1), (2, 1), (3, 1) };
        Assert.Equal(expected.Length, tones.Count);
        foreach (var ((start, seconds), tone) in expected.Zip(tones))
        {
            Assert.Equal(start, tone.Start, precision: 9);
            Assert.Equal(seconds, tone.Seconds, precision: 9);
        }
    }
}
