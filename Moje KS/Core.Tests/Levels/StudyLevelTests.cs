using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Levels;

[DisplayName("16. Zakres materiału")]
public sealed class StudyLevelTests
{
    private const string FirstRhythms = "4 | 8 8 | 2 | 2. | p4";
    private const string SecondRhythms = "4 | 8 8 | 2 | 2. | 1 | p4 | 4. 8";
    private const string ThirdRhythms = SecondRhythms + " | 16 16 16 16 | 8 16 16 | 16 16 8 | 4. | 8 8 8 | 4 8";

    private const string FourthRhythms = SecondRhythms
        + " | 16 16 16 16 | 8 16 16 | 16 16 8 | 8. 16 | 8 4 8 | 8t 8t 8t | 8 p8 | p8 8 | 4. | 8 8 8 | 4 8 | 8 4 | 8 8 p8";

    private const string FifthRhythms = SecondRhythms
        + " | 16 16 16 16 | 8 16 16 | 16 16 8 | 8. 16 | 8 4 8 | 8t 8t 8t | 8 p8 | p8 8 | 16 8 16 | 16 8."
        + " | 4. | 8 8 8 | 4 8 | 8 4 | 8 8 p8 | 8. 16 8 | 8 8 16 16";

    private const string AllRhythms = SecondRhythms
        + " | 16 16 16 16 | 8 16 16 | 16 16 8 | 8. 16 | 8 4 8 | 8t 8t 8t | 8 p8 | p8 8 | 16 8 16 | 16 8. | 8 4. | 8 p16 16 | p16 16 8"
        + " | 4. | 8 8 8 | 4 8 | 8 4 | 8 8 p8 | 8. 16 8 | 8 8 16 16 | 8 16 16 8 | p8 8 8";

    private static string Join<T>(IEnumerable<T> items) => string.Join(" ", items);

    // Materiał klas jest ustalony według programów szkół. Te teksty pilnują, żeby nie zmienił się przy okazji innych zmian
    [Theory]
    [InlineData(1, "C-dur", "2/4 3/4", "1 3> 3 5 8")]
    [InlineData(2, "C-dur G-dur F-dur", "2/4 3/4 4/4", "1 2> 2 3> 3 4 5 8")]
    [InlineData(3, "C-dur G-dur F-dur D-dur B-dur a-moll", "2/4 3/4 4/4 3/8 6/8", "1 2> 2 3> 3 4 5 6> 6 7 7< 8")]
    [InlineData(4, "C-dur G-dur F-dur D-dur B-dur a-moll e-moll d-moll h-moll g-moll", "2/4 3/4 4/4 3/8 6/8", "1 2> 2 3> 3 4 5 6> 6 7 7< 8 4<")]
    [InlineData(5, "C-dur G-dur F-dur D-dur B-dur a-moll e-moll d-moll h-moll g-moll A-dur Es-dur fis-moll c-moll", "2/4 3/4 4/4 3/8 6/8",
        "1 2> 2 3> 3 4 5 6> 6 7 7< 8 4<")]
    [InlineData(6, "C-dur G-dur F-dur D-dur B-dur a-moll e-moll d-moll h-moll g-moll A-dur Es-dur fis-moll c-moll", "2/4 3/4 4/4 3/8 6/8",
        "1 2> 2 3> 3 4 5 6> 6 7 7< 8 4<")]
    public void Class_has_its_keys_metres_and_intervals(int number, string keys, string metres, string intervals)
    {
        var level = Ask.Class(number);
        Assert.Equal(number, level.Number);
        Assert.Equal($"Klasa {number}", level.Name);
        Assert.Equal(keys, Join(level.Tonalities.Select(tonality => tonality.Name)));
        Assert.Equal(metres, Join(level.Metres));
        Assert.Equal(intervals, Join(level.Intervals.Select(interval => interval.Symbol)));
    }

    [Theory]
    [InlineData(1, "dur moll", FirstRhythms)]
    [InlineData(2, "dur moll", SecondRhythms)]
    [InlineData(3, "dur moll zm zw", ThirdRhythms)]
    [InlineData(4, "dur moll zm zw dur-1 moll-1 dur-2 moll-2", FourthRhythms)]
    [InlineData(5, "dur moll zm zw dur-1 moll-1 dur-2 moll-2 d7", FifthRhythms)]
    [InlineData(6, "dur moll zm zw dur-1 moll-1 dur-2 moll-2 d7", AllRhythms)]
    public void Class_has_its_chords_and_rhythms(int number, string chords, string rhythms)
    {
        var level = Ask.Class(number);
        Assert.Equal(chords, Join(level.Chords.Select(chord => chord.Code)));
        Assert.Equal(rhythms, string.Join(" | ", level.Rhythms.Select(cell => cell.Code)));
    }

    // Granice podane numerami, tak jak zapisuje je program: 23 to c razkreślne, a 30 to c dwukreślne
    [Theory]
    [InlineData(1, 22, 32, 19, 23)]
    [InlineData(2, 20, 34, 16, 23)]
    [InlineData(3, 20, 37, 13, 25)]
    [InlineData(4, 20, 37, 9, 26)]
    [InlineData(5, 20, 37, 9, 26)]
    [InlineData(6, 20, 37, 9, 26)]
    public void Class_has_its_notes_to_read(int number, int trebleFrom, int trebleTo, int bassFrom, int bassTo)
    {
        Assert.Equal((trebleFrom, trebleTo), Ask.Class(number).TrebleNotes);
        Assert.Equal((bassFrom, bassTo), Ask.Class(number).BassNotes);
    }

    // Zapisane zakresy znają rytmy po kodach, więc dwa rytmy nie mogą mieć tego samego
    [Fact]
    public void Rhythm_codes_are_different()
    {
        var codes = RhythmCell.All.Select(cell => cell.Code).ToList();
        Assert.Equal(codes.Distinct(), codes);
        Assert.All(RhythmCell.All, cell => Assert.NotEmpty(cell.Name));
        Assert.Equal(new[] { "4", "4." }, RhythmCell.All.Where(cell => cell.IsBasic).Select(cell => cell.Code));
    }

    [Fact]
    public void Own_range_of_a_class_is_the_same_as_the_class()
    {
        Assert.All(StudyLevel.Classes, level =>
        {
            var own = StudyLevel.Create(level.ToOwn("w1", "Piąta a"));
            Assert.True(own.IsOwn);
            Assert.Equal("w1", own.Code);
            Assert.Equal("Piąta a", own.ToString());
            Assert.Equal(level.Number, own.Number);
            Assert.Equal(level.Tonalities.OrderBy(item => item.Name), own.Tonalities.OrderBy(item => item.Name));
            Assert.Equal(level.Metres, own.Metres);
            Assert.Equal(level.Intervals.OrderBy(item => item.Symbol), own.Intervals.OrderBy(item => item.Symbol));
            Assert.Equal(level.Chords, own.Chords);

            // Miara taktów ósemkowych jest w każdym zakresie, także zanim klasa pozna te takty
            Assert.Equal(RhythmCell.All.Where(cell => cell.IsBasic || level.Rhythms.Contains(cell)), own.Rhythms);
            Assert.Equal(
                (level.TrebleNotes, level.BassNotes, level.Range, level.DefaultBars, level.DefaultTempo),
                (own.TrebleNotes, own.BassNotes, own.Range, own.DefaultBars, own.DefaultTempo));
        });
    }

    [Fact]
    public void Own_range_has_exactly_the_chosen_material()
    {
        var level = Ask.Own(4, own =>
        {
            own.Tonalities = new List<string> { "E-dur", "f-moll" };
            own.Metres = new List<string> { "6/8" };
            own.Intervals = new List<string> { "3>", "4<" };
            own.Chords = new List<string> { "d7", "moll-2" };
            own.Rhythms = new List<string> { "8 8 8", "8. 16" };
            (own.TrebleFrom, own.TrebleTo, own.BassFrom, own.BassTo) = (23, 27, 5, 12);
        });
        Assert.Equal("E-dur f-moll", Join(level.Tonalities.Select(tonality => tonality.Name)));
        Assert.Equal("6/8", Join(level.Metres));
        Assert.Equal("3> 4<", Join(level.Intervals.Select(interval => interval.Symbol)));
        Assert.Equal("moll-2 d7", Join(level.Chords.Select(chord => chord.Code)));
        Assert.Equal("4 | 8. 16 | 4. | 8 8 8", string.Join(" | ", level.Rhythms.Select(cell => cell.Code)));
        Assert.Equal(((23, 27), (5, 12)), (level.TrebleNotes, level.BassNotes));
    }

    // Zapis mógł zrobić inna wersja programu
    [Fact]
    public void Unknown_or_missing_items_do_not_break_a_range()
    {
        var level = Ask.Own(3, own =>
        {
            own.Class = 99;
            own.Tonalities = new List<string> { "Xyz-dur" };
            own.Metres = new List<string>();
            own.Intervals = new List<string> { "9", "3" };
            own.Chords = new List<string> { "d9" };
            own.Rhythms = new List<string> { "64 64" };
            (own.TrebleFrom, own.TrebleTo, own.BassFrom, own.BassTo) = (30, 30, -5, 400);
        });
        Assert.Equal(6, level.Number);
        Assert.Equal(Ask.Class(6).Tonalities, level.Tonalities);
        Assert.Equal(Ask.Class(6).Metres, level.Metres);
        Assert.Equal("3", Join(level.Intervals.Select(interval => interval.Symbol)));
        Assert.Empty(level.Chords);
        Assert.All(level.Rhythms, cell => Assert.True(cell.IsBasic));
        Assert.Equal((Ask.Class(6).TrebleNotes, Ask.Class(6).BassNotes), (level.TrebleNotes, level.BassNotes));
    }

    [Fact]
    public void Every_metre_has_an_ending_even_without_long_notes()
    {
        var level = Ask.Own(6, own => own.Rhythms.Clear());
        var expected = new Dictionary<string, string> { ["2/4"] = "4 4", ["3/4"] = "4 4 4", ["4/4"] = "4 4 4 4", ["3/8"] = "4.", ["6/8"] = "4. 4." };
        Assert.Equal(expected, level.Metres.ToDictionary(metre => metre.ToString(), metre => Assert.Single(level.GetEndings(metre)).Code));
        Assert.All(level.Metres, metre => Assert.All(level.GetValues(metre), value => Assert.Contains(value, RhythmicValue.Parse("4 4."))));
    }

    // Dwugłos nie używa ósemek, a jedyne znane zakończenie mogłoby je mieć
    [Fact]
    public void Forbidden_endings_are_replaced_with_equal_beats()
    {
        var level = Ask.Own(6, own => own.Rhythms = new List<string> { "8 8 8" });
        var metre = level.Metres.Single(item => item.ToString() == "6/8");
        Assert.Equal(new[] { "4. 4.", "8 8 8 4." }, level.GetEndings(metre).Select(ending => ending.Code));
        Assert.Equal("4. 4.", Assert.Single(level.GetEndings(metre, durations => durations.Count == 0)).Code);
    }
}
