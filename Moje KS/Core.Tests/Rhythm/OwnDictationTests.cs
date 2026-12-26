using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Rhythm;

/// <summary>Dyktando nauczyciela: zapis w przeglądarce i w linku oraz ćwiczenia, które z niego powstają.</summary>
[DisplayName("22. Własne dyktanda")]
public sealed class OwnDictationTests : IDisposable
{
    private readonly Storage _storage = new();

    public OwnDictationTests() => WorksheetLink.PageAddress = "https://szkola.pl/ks/?a=1#stary";

    public void Dispose()
    {
        WorksheetLink.PageAddress = null;
        _storage.Dispose();
    }

    // Wszystko, co może być w dyktandzie: znaki, triola, pauza i przedtakt
    internal static OwnDictation Melody { get; } = Create("Melodia", "Es-dur", "3/4",
        "27n48|30n48 29f24 28f24 27n48|26s72 p24 27n48|31n16 30n16 29f16 28f48 27n48|25f96") with { Upbeat = 48, Tempo = 66 };

    internal static OwnDictation Plain { get; } = Create("Prosta", "C-dur", "4/4",
        "23n48 25n48 27n96|28n48 27n48 26n48 25n48|24n48 24n48 25n48 26n48|27n48 24n48 23n96");

    internal static OwnDictation Tied { get; } = Create("Z łukiem", "a-moll", "2/4", "28n48 29n48|30n48 27s48~|27s24 28n24 29n48|28n96");

    internal static OwnDictation RhythmOnly { get; } = Create("Rytm", "C-dur", "2/4", "29n48 29n24 29n24|29n72 29n24|29n24 29n24 p48|29n96") with { IsRhythmOnly = true };

    // Refren wraca, a w przedtakcie są dwie nuty
    private static OwnDictation Repeated { get; } = Create("Z refrenem", "C-dur", "2/4", "23n48 25n48|24n48 26n48|23n48 25n48|27n96");
    private static OwnDictation LongUpbeat { get; } = Create("Dwie nuty przedtaktu", "C-dur", "3/4", "27n24 26n24|25n48 26n48 27n48|24n96 25n48|23n96") with { Upbeat = 48 };

    /// <summary>Najdłuższe i najszersze, jakie program przyjmuje.</summary>
    internal static OwnDictation Longest { get; } = Create(new string('W', OwnDictation.MaxTitle), "Cis-dur", "4/4",
        string.Join('|', Enumerable.Repeat("18s12 40x12 38s24 36s12 34s12 32s12 30s12 28s24 26s24 24s48", OwnDictation.MaxBars)));

    internal static OwnDictation Create(string title, string tonality, string metre, string notes, bool bass = false)
    {
        var dictation = new OwnDictation(title, Tonality.All.First(item => item.Name == tonality), Score.GetMetre(metre), bass, OwnDictation.ParseCode(notes, bass)!);
        return dictation;
    }

    private static OwnDictation[] All => new[] { Melody, Plain, Tied, RhythmOnly, Longest };

    [Fact]
    public void Dictations_are_kept_in_the_browser()
    {
        var book = OwnDictationBook.Load();
        Assert.Empty(book.Items);
        var changes = 0;
        book.Changed += () => changes++;
        Assert.All(All, dictation => Assert.True(dictation.IsValid, dictation.Title));
        Assert.All(All, dictation => Assert.True(book.Add(dictation)));
        AssertSame(All.Reverse(), OwnDictationBook.Load().Items);

        // To samo drugi raz nie dubluje listy, a trafia na początek
        Assert.True(book.Add(Melody with { Tonality = Melody.Tonality.Relative }));
        Assert.Equal((All.Length, "c-moll"), (book.Items.Count, book.Items[0].Tonality.Name));
        Assert.True(book.Replace(book.Items[0], Melody));
        Assert.True(book.Remove(Longest));
        Assert.Equal((All.Length - 1, "Es-dur", 8), (OwnDictationBook.Load().Items.Count, OwnDictationBook.Load().Items[0].Tonality.Name, changes));

        _storage.CanWrite = false;
        Assert.False(book.Add(Plain with { Title = "Nowa" }));
        Assert.Equal("Nowa", book.Items[0].Title);
    }

    [Fact]
    public void Old_dictations_give_way_to_new_ones()
    {
        var book = OwnDictationBook.Load();
        for (var index = 0; index < OwnDictationBook.MaxCount + 2; index++)
        {
            book.Add(Plain with { Title = $"Nr {index}" });
        }

        Assert.Equal((OwnDictationBook.MaxCount, "Nr 61", "Nr 2"), (book.Items.Count, book.Items[0].Title, book.Items[^1].Title));
    }

    private static void AssertSame(IEnumerable<OwnDictation> expected, IEnumerable<OwnDictation> actual) =>
        Assert.Equal(expected.Select(Describe), actual.Select(Describe));

    private static string Describe(OwnDictation dictation) => string.Join(";",
        dictation.Title, dictation.Tonality, dictation.Metre, dictation.Bass, dictation.IsRhythmOnly, dictation.Upbeat, dictation.Tempo, dictation.CreateCode());

    [Theory]
    [InlineData("""[{"T":"A","K":"C-dur","M":"4/4","U":0,"N":"23n96 24n48"}]""")]
    [InlineData("""[{"T":"A","K":"C-dur","M":"4/4","U":0,"N":"23n96 99n96"}]""")]
    [InlineData("""[{"T":"A","K":"C-dur","M":"4/4","U":0,"N":"23n96 23n95"}]""")]
    [InlineData("""[{"T":"A","K":"C-dur","M":"4/4","U":0,"N":"23n96 p96~"}]""")]
    [InlineData("""[{"T":"A","K":"C-dur","M":"4/4","U":0,"N":"23n96 24n96~"}]""")]
    [InlineData("""[{"T":"A","K":"H-moll","M":"4/4","U":0,"N":"23n96 24n96"}]""")]
    [InlineData("""[{"T":"A","K":"C-dur","M":"1/1","U":0,"N":"23n96 24n96"}]""")]
    [InlineData("""[{"T":"","K":"C-dur","M":"4/4","U":0,"N":"23n96 24n96"}]""")]
    [InlineData("""[{"T":"A","K":"C-dur","M":"4/4","U":-48,"N":"23n96 24n96"}]""")]
    [InlineData("""[{"T":"A","K":"C-dur","M":"4/4"}]""")]
    [InlineData("""[null]""")]
    [InlineData("""{"T":"A"}""")]
    public void Damaged_dictation_is_skipped(string text)
    {
        _storage.Saved[OwnDictationBook.Key] = text;
        Assert.Empty(OwnDictationBook.Load().Items);
    }

    // ---- Ćwiczenia ----

    [Fact]
    public void Exercises_depend_on_the_melody()
    {
        string Describe(OwnDictation dictation) => string.Join(", ", OwnDictationTask.GetAll(dictation).Select(task => task.Title));
        Assert.Equal("Zapis całości, Sam rytm, Pamięciowe, Uzupełnianka, Znajdź błędy, Układanka, Która melodia?", Describe(Plain));
        Assert.Equal("Zapis całości, Sam rytm, Pamięciowe, Uzupełnianka, Znajdź błędy, Która melodia?", Describe(Melody));
        Assert.Equal("Zapis całości, Sam rytm, Pamięciowe", Describe(Tied));
        Assert.Equal("Zapis całości, Pamięciowe, Uzupełnianka, Znajdź błędy, Układanka, Która melodia?", Describe(RhythmOnly));
        Assert.Equal("Zapis całości, Sam rytm, Pamięciowe, Uzupełnianka, Znajdź błędy", Describe(Longest));
        Assert.Equal("Zapis całości, Sam rytm, Pamięciowe, Uzupełnianka", Describe(Create("Łuk w takcie", "C-dur", "4/4", "23n96~ 23n24 24n72|23n192")));
        Assert.Equal("Zapis całości, Sam rytm, Pamięciowe", Describe(Create("Krótka", "C-dur", "4/4", "23n96 24n96")));
        Assert.EndsWith("Układanka, Która melodia?", Describe(Repeated));
        Assert.DoesNotContain("Układanka", Describe(Create("Same powtórki", "C-dur", "2/4", "23n48 25n48|27n96|23n48 25n48|27n96")));
        Assert.All(OwnDictationTask.GetAll(RhythmOnly), task => Assert.True(task.IsRhythmOnly));
        Assert.Equal(DictationKind.Rhythm, Assert.Single(OwnDictationTask.GetAll(Plain), task => task.IsRhythmOnly).Kind);
        Assert.False(OwnDictationTask.CanBe(RhythmOnly, DictationKind.Memory, isRhythmOnly: false));
        Assert.True(OwnDictationTask.CanBe(Plain, DictationKind.Memory, isRhythmOnly: true));
        Assert.False(OwnDictationTask.IsFor(DictationKind.Melody) || OwnDictationTask.IsFor(DictationKind.Singing));
    }

    [Fact]
    public void Description_is_short()
    {
        Assert.Equal("Es-dur · 3/4 · 4 takty z przedtaktem", Melody.Description);
        Assert.Equal("sam rytm · 2/4 · 4 takty", RhythmOnly.Description);
        Assert.Equal("C-dur · 4/4 · 1 takt · klucz basowy", Create("A", "C-dur", "4/4", "12n96 13n96", bass: true).Description);
    }

    /// <summary>Każde ćwiczenie w każdej klasie gra melodię nauczyciela bez zmian.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    [InlineData(6)]
    public void Exercises_keep_the_melody(int classNumber)
    {
        var generator = new DictationGenerator(new Random(classNumber));
        foreach (var task in All.Append(Repeated).Append(LongUpbeat).SelectMany(OwnDictationTask.GetAll))
        {
            for (var attempt = 0; attempt < 8; attempt++)
            {
                var dictation = generator.Create(new DictationRequest(task.Kind, Ask.Class(classNumber), Tonality: null, Metre: null, 4, Bass: false, task.IsRhythmOnly)
                {
                    Own = task.Dictation
                });
                Assert.Same(task.Dictation.Bars, dictation.Bars);
                Assert.Equal((task.Kind, task.Dictation.Upbeat, task.Dictation.Tonality, task.Dictation.Metre, task.IsRhythmOnly),
                    (dictation.Kind, dictation.Upbeat, dictation.Tonality, dictation.Metre, dictation.IsRhythmOnly));
                if (dictation.Mistaken is { } mistaken)
                {
                    AssertChanged(dictation, mistaken, Math.Max(1, dictation.Bars.Count / 2));
                }

                Assert.Equal(task.Kind == DictationKind.Choice ? 3 : 0, dictation.Variants.Count);
                Assert.All(dictation.Variants.Where(variant => variant != dictation.Bars), variant => AssertChanged(dictation, variant, atLeast: 1));
            }
        }
    }

    // Zmienione takty są pełne i brzmią inaczej, a przedtakt zostaje
    private static void AssertChanged(Dictation dictation, IReadOnlyList<IReadOnlyList<DictationNote>> bars, int atLeast)
    {
        Assert.True(bars.Where((bar, index) => !dictation.IsSameBar(bar, dictation.Bars[index])).Count() >= atLeast);
        Assert.True((dictation with { Bars = dictation.Bars }).IsSame(dictation.Bars) && !dictation.IsSame(bars));
        Assert.All(bars.Select((bar, index) => (bar, index)), item => Assert.Equal(dictation.GetLength(item.index), item.bar.Sum(note => note.Duration)));
        if (dictation.Upbeat > 0)
        {
            Assert.Same(dictation.Bars[0], bars[0]);
        }
    }

    // ---- Linki ----

    [Fact]
    public void Link_opens_the_same_exercise()
    {
        foreach (var task in All.SelectMany(OwnDictationTask.GetAll).Append(new OwnDictationTask(Plain, DictationKind.Gaps, IsRhythmOnly: true)))
        {
            var link = OwnDictationLink.Create(task.Dictation, task.Kind, task.IsRhythmOnly);
            Assert.StartsWith("https://szkola.pl/ks/#dyktando=", link);
            Assert.Matches("^[-_A-Za-z0-9]+K$", link.Split('=')[1]);
            Assert.True(link.Length < 1000, $"{link.Length}");
            var (isLink, read) = OwnDictationLink.Read(link + "\n");
            Assert.True(isLink);
            Assert.Equal((task.Kind, task.IsRhythmOnly, Describe(task.Dictation)), (read!.Kind, read.IsRhythmOnly, Describe(read.Dictation)));
        }
    }

    [Fact]
    public void Broken_link_is_recognised()
    {
        var link = OwnDictationLink.Create(Plain, DictationKind.MelodyRhythm, isRhythmOnly: false);
        Assert.Equal((false, null), OwnDictationLink.Read(null));
        Assert.Equal((false, null), OwnDictationLink.Read("https://szkola.pl/ks/#zestaw=abcK"));
        Assert.Equal((true, null), OwnDictationLink.Read(link[..^1]));
        Assert.Equal((true, null), OwnDictationLink.Read(link[..^9] + "K"));
        Assert.Equal((true, null), OwnDictationLink.Read("https://szkola.pl/ks/#dyktando="));

        // Ćwiczenie, którego z tej melodii nie da się zrobić
        Assert.Equal((true, null), OwnDictationLink.Read(OwnDictationLink.Create(Tied, DictationKind.Puzzle, isRhythmOnly: false)));
        Assert.Equal((true, null), OwnDictationLink.Read(OwnDictationLink.Create(Tied, DictationKind.Intervals, isRhythmOnly: false)));
        Assert.Equal(WorksheetLinkState.None, WorksheetLink.Read(link).State);
    }
}
