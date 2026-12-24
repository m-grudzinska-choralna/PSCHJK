using System;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Listening;

[DisplayName("1. Gamy ze słuchu")]
public sealed class ScaleExerciseTests
{
    private const string UpAndDown = "gama w górę i w dół";
    private const string OnlyUp = "gama tylko w górę";
    private const string Melody = "melodia w tej gamie";

    private readonly ScaleExercise _exercise = new(new Random(1));

    /// <summary>Temat z listy „Pytaj o”, odpowiedź oraz odległości od pierwszego dźwięku w półtonach: w górę i w dół.</summary>
    public static TheoryData<string, string, int[], int[]> Scales => new()
    {
        { "dur", "dur", new[] { 0, 2, 4, 5, 7, 9, 11, 12 }, new[] { 11, 9, 7, 5, 4, 2, 0 } },
        { "naturalna", "moll naturalna", new[] { 0, 2, 3, 5, 7, 8, 10, 12 }, new[] { 10, 8, 7, 5, 3, 2, 0 } },
        { "harmoniczna", "moll harmoniczna", new[] { 0, 2, 3, 5, 7, 8, 11, 12 }, new[] { 11, 8, 7, 5, 3, 2, 0 } },
        { "dorycka", "moll dorycka", new[] { 0, 2, 3, 5, 7, 9, 11, 12 }, new[] { 11, 9, 7, 5, 3, 2, 0 } },
        { "melodyczna", "moll melodyczna", new[] { 0, 2, 3, 5, 7, 9, 11, 12 }, new[] { 10, 8, 7, 5, 3, 2, 0 } }
    };

    /// <summary>Droga w górę gamy z odpowiedzi.</summary>
    private static int[] GetWayUp(EarQuestion question) => (int[])Scales.Single(scale => (string)scale[1] == question.Correct.Title)[2];

    [Theory]
    [MemberData(nameof(Scales))]
    public void Scale_sounds_like_its_name(string topic, string answer, int[] up, int[] down)
    {
        foreach (var bass in new[] { false, true })
        {
            Assert.All(Ask.Questions(_exercise, 6, 40, UpAndDown, new[] { topic }, bass: bass), question =>
            {
                var keys = Reader.GetKeys(question.Score);
                var row = Reader.GetRow(question);

                Assert.Equal(answer, question.Correct.Title);
                Assert.Equal(up.Concat(down), keys.Select(key => key - keys[0]));
                Assert.Equal(0, Textbook.AboveTonic(row.Tonality, keys[0]));
                Assert.Equal(keys, Reader.GetKeys(Reader.GetNotes(row)));
                Assert.Contains(row.Tonality.Name, question.Explanation);
                Assert.All(row.Bars, bar => Assert.Equal(bass, bar.Bass));
            });
        }
    }

    [Theory]
    [MemberData(nameof(Scales))]
    public void Only_raised_degrees_are_marked(string topic, string answer, int[] up, int[] down)
    {
        // W moll VI stopień jest osiem półtonów nad toniką, a VII dziesięć
        var isRaised = up.Concat(down).Select(step => answer != "dur" && step is 9 or 11).ToList();
        Assert.All(
            Ask.Questions(_exercise, 6, 20, UpAndDown, new[] { topic }),
            question => Assert.Equal(isRaised, Reader.GetNotes(Reader.GetRow(question)).Select(note => note.Color is not null)));
    }

    // W górę odmiana melodyczna brzmi tak samo jak dorycka, więc bez drogi w dół nie da się jej rozpoznać
    [Fact]
    public void Melodic_minor_is_asked_only_with_the_way_down()
    {
        string[] GetTitles(string setting) => Ask.GetTopics(_exercise, 6, setting).Select(topic => topic.Title).ToArray();

        Assert.Equal(new[] { "dur", "naturalna", "harmoniczna", "dorycka", "melodyczna" }, GetTitles(UpAndDown));
        Assert.Equal(new[] { "dur", "naturalna", "harmoniczna", "dorycka" }, GetTitles(OnlyUp));
        Assert.Equal(new[] { "dur", "naturalna", "harmoniczna", "dorycka" }, GetTitles(Melody));
    }

    [Fact]
    public void Scale_only_up_ends_at_the_top() => Assert.All(Ask.Questions(_exercise, 6, 60, OnlyUp), question =>
    {
        var keys = Reader.GetKeys(question.Score);
        Assert.Equal(GetWayUp(question), keys.Select(key => key - keys[0]));
    });

    // O trybie decyduje tercja, a o odmianie VI i VII stopień, więc bez nich melodii nie dałoby się rozpoznać
    [Fact]
    public void Melody_uses_its_scale_and_the_degrees_that_reveal_it()
    {
        foreach (var bass in new[] { false, true })
        {
            Assert.All(Ask.Questions(_exercise, 6, 200, Melody, bass: bass), question =>
            {
                var row = Reader.GetRow(question);
                var keys = Reader.GetKeys(question.Score);
                var scale = GetWayUp(question).Select(step => step % 12).ToArray();
                var used = keys.Select(key => Textbook.AboveTonic(row.Tonality, key)).ToHashSet();

                Assert.Subset(scale.ToHashSet(), used);
                Assert.Superset(new[] { scale[2], scale[5], scale[6] }.ToHashSet(), used);
                Assert.Equal(0, Textbook.AboveTonic(row.Tonality, keys[^1]));
                Assert.Equal(keys, Reader.GetKeys(Reader.GetNotes(row)));
                Assert.All(row.Bars, bar => Assert.Equal(row.Metre!.Length, bar.Notes.Sum(note => note.Note.Duration)));
            });
        }
    }

    [Theory]
    [InlineData(3, "dur, naturalna, harmoniczna", 2, 1)]
    [InlineData(4, "dur, naturalna, harmoniczna, dorycka, melodyczna", 2, 2)]
    [InlineData(5, "dur, naturalna, harmoniczna, dorycka, melodyczna", 3, 3)]
    [InlineData(6, "dur, naturalna, harmoniczna, dorycka, melodyczna", 3, 3)]
    public void Material_grows_with_the_class(int classNumber, string topics, int majorSigns, int minorSigns)
    {
        var selected = Ask.GetTopics(_exercise, classNumber).Where(topic => topic.IsSelected).Select(topic => topic.Title);
        Assert.Equal(topics, string.Join(", ", selected));

        // Najwięcej znaków przykluczowych
        var keys = Ask.Questions(_exercise, classNumber, 200).Select(question => Reader.GetRow(question).Tonality).ToList();
        Assert.Equal(majorSigns, keys.Where(key => key.IsMajor).Max(key => key.KeySignLetters.Count));
        Assert.Equal(minorSigns, keys.Where(key => !key.IsMajor).Max(key => key.KeySignLetters.Count));
    }

    [Theory]
    [InlineData("naturalna", "To a-moll naturalna (eolska): bez podwyższonych stopni.")]
    [InlineData("harmoniczna", "To a-moll harmoniczna: podwyższony jest VII stopień (gis).")]
    [InlineData("dorycka", "To a-moll dorycka: podwyższone są VI i VII stopień (fis, gis).")]
    [InlineData("melodyczna", "To a-moll melodyczna: w górę ma fis i gis, a w dół wraca do naturalnej.")]
    public void Explanation_names_the_raised_notes(string topic, string expected)
    {
        var question = Ask.Questions(_exercise, 6, 200, UpAndDown, new[] { topic })
            .First(item => Reader.GetRow(item).Tonality.Name == "a-moll");
        Assert.Equal(expected, question.Explanation);
    }
}
