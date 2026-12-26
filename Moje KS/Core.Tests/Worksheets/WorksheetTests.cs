using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Worksheets;

/// <summary>Zestaw nauczyciela: przykłady zależą tylko od zestawu i numeru ucznia.</summary>
[DisplayName("21. Zestawy dla uczniów: przykłady")]
public sealed class WorksheetTests
{
    public static IEnumerable<object[]> Kinds => WorksheetTask.Kinds.Select(info => new object[] { info.Kind });

    [Theory]
    [MemberData(nameof(Kinds))]
    public void The_same_pupil_always_gets_the_same_examples(DictationKind kind)
    {
        var info = DictationKindInfo.All.First(item => item.Kind == kind);
        var sheet = Sheets.Create(Math.Max(4, info.FromClass), (kind, 5));
        var examples = Sheets.GetExamples(sheet, 7);
        Assert.Equal(5, examples.Count);
        Assert.Equal(examples, Sheets.GetExamples(sheet, 7));
        Assert.NotEqual(examples, Sheets.GetExamples(sheet, 8));
    }

    /// <summary>
    /// Wzorzec losowania. Gdy któreś ćwiczenie się nie zgadza, stare linki i klucze przestały pasować: trzeba zwiększyć
    /// <see cref="Worksheet.CurrentVersion"/> i wpisać tu nowy wzorzec z komunikatu. Nowe ćwiczenie dopisuje się bez zmiany wersji.
    /// </summary>
    private const string Pattern = """
        Gaps 50F15080
        Rhythm 966BB4A9
        Melody 224A7D1C
        MelodyRhythm DB997603
        Errors EB31C0EE
        TwoVoices BF507F34
        WriteCadence 74FC1B43
        Intervals 792889D3
        Chords 7A64B069
        Degrees FFDFA075
        MelodyFeatures B1CE5928
        Instruments CD069B77
        Voices F2C8F927
        Performance 6967C488
        Scales 4EA8C0DA
        Functions 363FA09C
        MelodyEnds 490AA7FF
        Cadences 57C70E6A
        Works FEC3BE1B
        Dances F44875AD
        EpochSounds 6E93AAAE
        FolkInstruments D2D3BC5F
        TrueOrFalse 48D7AA76
        WhichNotation 726EABFC
        SoundOrder ED844F44
        SameOrDifferent 38A900CD
        HowMany ABD0BCDC
        WriteNotes A95CD22F
        WriteScale 2B777367
        BuildInterval 4B67CADC
        KeyChords 0EC3679A
        BuildChord DDA37974
        ResolvedIntervals 6A1E7FA1
        BarOrder 9F6635FF
        FinishMelody E3F430FA
        Transposition 965850D6
        WriteSequence FA2519E0
        ReadChords C2623264
        ReadKeys AF40096A
        ReadFunctions 23A429FD
        ReadScales 2454E26D
        ReadSequences 3E25AD17
        Signs 545FC03C
        Terms 5D92E338
        CircleOfFifths F25BB075
        WorkElements 7D4A39D2
        Epochs 961AD6DE
        """;

    [Fact]
    public void Changed_examples_need_a_new_version()
    {
        var lines = WorksheetTask.Kinds.Select(info =>
        {
            var text = new StringBuilder();
            for (var number = info.FromClass; number <= 6; number++)
            {
                text.AppendJoin('\n', Sheets.GetExamples(Sheets.Create(number, (info.Kind, 3)), pupil: 5));
            }

            return $"{info.Kind} {WorksheetLink.Hash(Encoding.UTF8.GetBytes(text.ToString())):X8}";
        }).ToList();
        Assert.Equal(1, Worksheet.CurrentVersion);
        Assert.True(Pattern.Replace("\r", "") == string.Join("\n", lines), "Nowy wzorzec:\n" + string.Join("\n", lines));
    }

    [Fact]
    public void Only_exercises_with_points_are_offered()
    {
        var kinds = WorksheetTask.Kinds.Select(info => info.Kind).ToList();
        Assert.Equal(47, kinds.Count);
        foreach (var kind in new[]
        {
            DictationKind.Memory, DictationKind.Song, DictationKind.Puzzle, DictationKind.Choice, DictationKind.RhythmPattern, DictationKind.IntervalChain, DictationKind.IntervalSearch
        })
        {
            Assert.DoesNotContain(kind, kinds);
        }
    }

    [Theory]
    [InlineData(DictationKind.Intervals, 1, 2)]
    [InlineData(DictationKind.ReadKeys, 1, 0)]
    [InlineData(DictationKind.BuildChord, 2, 0)]
    [InlineData(DictationKind.WriteCadence, 3, 6)]
    [InlineData(DictationKind.SoundOrder, 3, 5)]
    [InlineData(DictationKind.Rhythm, 4, 6)]
    [InlineData(DictationKind.FinishMelody, 3, 6)]
    public void Points_and_plays_depend_on_the_kind(DictationKind kind, int points, int plays)
    {
        var sheet = Sheets.Create(Math.Max(4, DictationKindInfo.All.First(info => info.Kind == kind).FromClass), (kind, 3));
        sheet.IsLimited = true;
        var task = Assert.Single(sheet.CreatePlan().Tasks);
        Assert.Equal((points, plays, 3 * points), (task.Points, task.Plays, task.MaxPoints));
        Assert.Equal(plays > 0, task.IsLimited);

        sheet.IsLimited = false;
        task = Assert.Single(sheet.CreatePlan().Tasks);
        Assert.Equal((plays > 0, false), (task.IsListening, task.IsLimited));
        Assert.True(sheet.CreatePlan().IsFree);
    }

    [Fact]
    public void Chosen_topics_and_setting_are_used()
    {
        var sheet = Sheets.Create(4, (DictationKind.Intervals, 10));
        var exercise = TopicExercise.Create(DictationKind.Intervals);
        var setting = exercise.GetSetting(Ask.Class(4))!;
        var other = setting.Items.First(item => item != setting.Default);
        sheet.Tasks[0].Setting = other.Code;
        sheet.Tasks[0].Topics = exercise.GetTopics(Ask.Class(4), other.Code).Take(2).Select(topic => topic.Code).ToList();
        var session = sheet.CreateSession(1);
        var questions = Enumerable.Range(0, 10).Select(index => Assert.IsType<CardExample>(session.Get(0, index)).Question).ToList();
        Assert.Equal(2, questions.Select(question => question.Correct.Code).Distinct().Count());
        Assert.All(questions, question => Assert.Equal(2, question.Answers.Count));

        sheet.Tasks[0].Setting = null;
        var usual = sheet.CreateSession(1);
        Assert.NotEqual(
            questions.Select(question => question.Score.Count + question.Score[0].Seconds + question.Score[^1].Start),
            Enumerable.Range(0, 10).Select(index => ((CardExample)usual.Get(0, index)).Question).Select(question => question.Score.Count + question.Score[0].Seconds + question.Score[^1].Start));
    }

    [Fact]
    public void Rhythm_dictation_has_no_pitches_and_fits_the_class()
    {
        foreach (var number in new[] { 1, 6 })
        {
            var writing = Assert.IsType<WritingExample>(Sheets.Create(number, (DictationKind.Rhythm, 1)).CreateSession(1).Get(0, 0));
            Assert.True(writing.Dictation.IsRhythmOnly);
            Assert.Equal(Ask.Class(number).DefaultBars, writing.Dictation.NumberedBars);
            Assert.False(writing.IsAnswered);
        }

        Assert.False(Assert.IsType<WritingExample>(Sheets.Create(1, (DictationKind.Melody, 1)).CreateSession(1).Get(0, 0)).Dictation.IsRhythmOnly);
    }

    /// <summary>
    /// Oktawa kończąca melodię na tonice G-dur nie mieści się w zakresie głosu klasy 4. Nie może to przerwać zestawu, w którym są też
    /// inne interwały.
    /// </summary>
    [Fact]
    public void Topic_without_material_is_skipped()
    {
        var level = Ask.Own(4, own => (own.Tonalities, own.Intervals) = (new() { "G-dur" }, new() { "5", "8" }));
        var sheet = Sheets.Create(4, (DictationKind.MelodyEnds, 10));
        sheet.Own = level.ToOwn("w1", "Mój zakres");
        sheet.Tasks[0].Setting = new MelodyEndsExercise().GetSetting(level)!.Items.Single(item => item.Name == "tylko koniec").Code;
        for (var pupil = 1; pupil <= 5; pupil++)
        {
            Assert.Equal(10, Sheets.GetExamples(sheet, pupil).Count);
        }
    }
}
