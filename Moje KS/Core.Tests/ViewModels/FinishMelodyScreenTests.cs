using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.Worksheets;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.ViewModels;

/// <summary>Uczeń dopisuje następnik.</summary>
[DisplayName("13. Dokończ melodię: na ekranie")]
public sealed class FinishMelodyScreenTests
{
    private readonly Student _student = new(4, DictationKind.FinishMelody);

    private DictationViewModel Screen => _student.Screen;

    private IReadOnlyList<StudyAnswer> Results => _student.Results.Get(StudyExercise.Get(DictationKind.FinishMelody, isRhythmOnly: false));

    private static IReadOnlyList<int> GetMelody(IEnumerable<NoteSound.ScoreTone> score) =>
        score.Where(tone => tone.Timbre != NoteTimbre.Xylophone).Select(tone => tone.MidiKey).ToList();

    private static IReadOnlyList<int> GetKeys(IEnumerable<IReadOnlyList<DictationNote>> bars) =>
        bars.SelectMany(bar => bar).Where(note => !note.IsRest).Select(note => note.Note.MidiKey).ToList();

    private void ChooseKey(string name) => Screen.SelectedTonality = Screen.Tonalities.Single(option => option.Name == name);

    /// <summary>Kończy obok toniki: o stopień wyżej, a gdy to już najwyższy przycisk, o stopień niżej.</summary>
    private void WriteWrongEnding() => _student.Write((bar, notes) => bar < Screen.Dictation!.Bars.Count - 1 ? notes : notes
        .Select((note, index) => index == notes.ToList().FindLastIndex(item => !item.IsRest) ? Move(note) : note).ToList());

    private DictationNote Move(DictationNote note)
    {
        var number = note.Note.Number + (Screen.Pitches.Any(pitch => pitch.Note.Number == note.Note.Number + 1) ? 1 : -1);
        return DictationNote.Create(number, DictationGenerator.GetKeySign(Screen.Dictation!.Tonality, number), note.Duration);
    }

    [Fact]
    public void Exercise_is_among_things_to_build()
    {
        var info = Screen.Kind;
        Assert.Equal((ExerciseGroup.Building, ExerciseSection.Theory, 4, StudyArea.Melody), (info.Group, info.Group.Section, info.FromClass, info.Area));
        Assert.True(Screen.IsPaletteVisible && Screen.AreValuesVisible && Screen.ArePitchesVisible && Screen.IsTonicVisible && Screen.IsMetreVisible);
        Assert.False(Screen.IsFirstNoteVisible || Screen.IsVariantVisible || Screen.IsTieVisible || Screen.IsTheory);
        Assert.Equal("Dopisz następnik: takty 3–4. Skończ na tonice i użyj co najmniej 3 różnych dźwięków.", Screen.Message);
        Assert.Equal(("Pokaż przykład", "Przykładowe zakończenie"), (Screen.SolutionButtonText, Screen.SolutionTitle));
        _student.Open(DictationKind.Gaps);
        Assert.Equal(("Pokaż rozwiązanie", "Rozwiązanie", false), (Screen.SolutionButtonText, Screen.SolutionTitle, Screen.IsConsequent));
    }

    [Theory]
    [InlineData(1, 4)]
    [InlineData(4, 4)]
    [InlineData(5, 8)]
    [InlineData(6, 8)]
    public void Older_classes_write_four_bars(int classNumber, int bars)
    {
        Screen.SelectedLevel = Ask.Class(classNumber);
        Assert.Equal((bars, bars), (Screen.SelectedBarCount, Screen.Dictation!.Bars.Count));
        Assert.Equal(new[] { 4, 8 }, Screen.BarCounts);
        Assert.Contains($"takty {bars / 2 + 1}–{bars}.", Screen.Message);
    }

    // Przykład zdradzałby jedno z rozwiązań, więc najpierw słychać tylko poprzednik
    [Fact]
    public void Only_the_antecedent_plays_until_the_end()
    {
        var dictation = Screen.Dictation!;
        Assert.Equal("▶  Poprzednik", Screen.PlayButtonText);
        Assert.False(Screen.HasOwnPlayback);
        Assert.Empty(Screen.Fragments);
        Screen.TogglePlaybackCommand.Execute(null);
        Assert.Equal(GetKeys(dictation.Bars.Take(2)), GetMelody(Screen.LastScore!));

        Screen.StopPlayback();
        _student.Write();
        Assert.True(Screen.HasOwnPlayback);
        Screen.PlayOwnCommand.Execute(null);
        Assert.Equal(GetKeys(dictation.Bars), GetMelody(Screen.LastScore!));
        Screen.StopPlayback();
        Screen.ClearCommand.Execute(null);
        Assert.False(Screen.HasOwnPlayback);

        Screen.ShowSolutionCommand.Execute(null);
        Assert.Equal("▶  Przykład", Screen.PlayButtonText);
        Screen.TogglePlaybackCommand.Execute(null);
        Assert.Equal(GetKeys(dictation.Bars), GetMelody(Screen.LastScore!));
        Screen.StopPlayback();
    }

    [Fact]
    public void Good_consequent_wins_three_stars_and_can_be_compared()
    {
        _student.Write();
        Screen.CheckCommand.Execute(null);
        Assert.True(Screen.IsFinished && Screen.HasSolution && Screen.HasOwnPlayback);
        Assert.StartsWith("Brawo, melodia jest gotowa! ", Screen.Message);

        // Obok własnego zapisu wystarczy sam przykładowy następnik
        var example = Assert.IsType<SheetBarsRow>(Assert.Single(Screen.SolutionRows!)).Bars;
        Assert.Equal(new int?[] { 3, 4 }, example.Select(bar => bar.Number));
        Assert.Equal(GetKeys(Screen.Dictation!.Bars.Skip(2)), example.SelectMany(bar => bar.Notes).Where(note => !note.IsRest).Select(note => note.Note.MidiKey));
        Assert.Contains("Gwiazdki: +3.", Screen.Message);
        var result = Assert.Single(Results);
        Assert.Equal((3, 3), (result.Right, result.Total));
    }

    [Fact]
    public void Own_melody_different_from_the_example_is_good()
    {
        ChooseKey("C-dur");
        Screen.SelectedMetre = Screen.Metres.Single(option => option.Name == "2/4");

        // e¹ g¹ | d¹ c¹ albo g¹ e¹ | d¹ c¹: to, czego nie ma w przykładzie
        var own = new[] { new[] { 25, 27, 24, 23 }, new[] { 27, 25, 24, 23 } }
            .First(melody => !GetKeys(Screen.Dictation!.Bars.Skip(2)).SequenceEqual(melody.Select(number => new MusicNote(number).MidiKey)));
        Screen.Values.Single(value => value is { Duration: RhythmicValue.Quarter, IsRest: false }).SelectCommand.Execute(null);
        foreach (var number in own)
        {
            Screen.Pitches.Single(pitch => pitch.Note.Number == number).SelectCommand.Execute(null);
        }

        Screen.CheckCommand.Execute(null);
        Assert.Contains("Gwiazdki: +3.", Screen.Message);
        Screen.PlayOwnCommand.Execute(null);
        Assert.Equal(own.Select(number => new MusicNote(number).MidiKey), GetMelody(Screen.LastScore!).TakeLast(4));
        Screen.StopPlayback();
    }

    [Fact]
    public void Mistake_is_explained_and_can_be_corrected()
    {
        WriteWrongEnding();
        Screen.CheckCommand.Execute(null);
        Assert.False(Screen.IsFinished || Screen.HasSolution);
        Assert.Equal($"Koniec ma być na tonice, czyli na pierwszym stopniu gamy {Screen.Dictation!.Tonality}.", Screen.Message);
        Assert.Equal("▶  Poprzednik", Screen.PlayButtonText);

        _student.Rewrite(3);
        Screen.CheckCommand.Execute(null);
        Assert.Contains("Gwiazdki: +1.", Screen.Message);

        // Do wyników liczy się pierwsze sprawdzenie
        var result = Assert.Single(Results);
        Assert.Equal((2, 3), (result.Right, result.Total));
    }

    [Fact]
    public void Example_without_writing_does_not_count()
    {
        Screen.ShowSolutionCommand.Execute(null);
        Assert.True(Screen.IsFinished && Screen.HasSolution);
        Assert.Equal("Tak można skończyć tę melodię, ale dobrych zakończeń jest wiele.", Screen.Message);
        Assert.Empty(Results);

        Screen.NextCommand.Execute(null);
        WriteWrongEnding();
        Screen.ShowSolutionCommand.Execute(null);
        Assert.Equal(2, Assert.Single(Results).Right);
    }

    [Fact]
    public void First_bar_can_be_given()
    {
        Screen.GiveStart = true;
        var bars = Screen.Rows!.OfType<SheetBarsRow>().Single().Bars;
        Assert.Equal(bars[0].Notes.Select(note => note.Note.Number), bars[2].Notes.Select(note => note.Note.Number));
        Assert.Empty(bars[3].Notes);
        _student.Write();
        Screen.CheckCommand.Execute(null);
        Assert.True(Screen.IsFinished);
        Assert.Equal((2, 2), (Results[0].Right, Results[0].Total));
    }

    // Uczeń sam wybiera odmianę moll, więc ma obie postacie VI i VII stopnia, a w dur nie ma czego podwyższać
    [Fact]
    public void Minor_has_both_forms_of_two_degrees()
    {
        ChooseKey("a-moll");
        var names = Screen.Pitches.Select(pitch => pitch.Note.BaseLetterName + pitch.Note.ChromaticSign).ToHashSet();
        Assert.Superset(new HashSet<string> { "fnone", "fsharp", "gnone", "gsharp" }, names);
        Assert.True(Screen.AreSignsVisible);
        ChooseKey("G-dur");
        Assert.False(Screen.AreSignsVisible);
        Assert.Equal(Screen.Pitches.Count, Screen.Pitches.DistinctBy(pitch => pitch.Note.Number).Count());
    }

    [Fact]
    public void In_the_exam_nothing_plays_and_the_example_waits()
    {
        Recordings.Load();
        Screen.SelectedLevel = Ask.Class(6);
        Screen.ShowGalleryCommand.Execute(null);
        Screen.OpenExamCommand.Execute(null);
        Screen.Exam.NextNumber = Enumerable.Range(1, 500).First(number => ExamPlan.Create(new Random(number)).Tasks.Any(item => item.Kind == DictationKind.FinishMelody));
        Screen.Exam.StartCommand.Execute(null);
        var session = Screen.Exam.Session!;
        var task = session.Plan.Tasks.ToList().FindIndex(item => item.Kind == DictationKind.FinishMelody);
        Assert.Equal((9, 1, 6, 0), (task, session.Plan.Tasks[task].Count, session.Plan.Tasks[task].Points, session.Plan.Tasks[task].Plays));
        while (session.TaskIndex < task)
        {
            Screen.NextCommand.Execute(null);
        }

        Assert.True(Screen.IsConsequent && Screen.IsPaletteVisible);
        Assert.False(Screen.IsPlayVisible || Screen.IsTonicVisible || Screen.HasOwnPlayback || Screen.HasSolution);
        Assert.Empty(Screen.Fragments);
        Assert.Contains("Dopisz następnik: takty 3–4.", Screen.Message);

        WriteWrongEnding();
        Assert.Equal((true, 4, false), (session.Current.IsAnswered, session.Current.Points, session.Current.IsRight));
        Assert.False(Screen.HasSolution || Screen.HasOwnPlayback);
        _student.Rewrite(3);
        Assert.Equal((6, true, true), (session.Current.Points, session.Current.IsRight, session.Current.IsComplete));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Worksheet_plays_the_antecedent_and_the_key_has_an_example(bool isKey)
    {
        var sheet = Sheets.Create(5, (DictationKind.FinishMelody, 1));
        var task = Assert.Single(sheet.CreatePlan().Tasks);
        Assert.Equal((3, true, false), (task.Points, task.IsListening, task.IsLimited));
        Screen.OpenSheet(sheet, 3, isKey);
        if (!isKey)
        {
            Screen.Exam.StartCommand.Execute(null);
        }

        var dictation = Screen.Dictation!;
        Assert.Equal(isKey, Screen.HasSolution);
        Assert.Equal(isKey ? "▶  Przykład" : "▶  Poprzednik", Screen.PlayButtonText);
        Screen.TogglePlaybackCommand.Execute(null);
        Assert.Equal(GetKeys(isKey ? dictation.Bars : dictation.Bars.Take(2)), GetMelody(Screen.LastScore!));
        Screen.StopPlayback();
        Assert.StartsWith("Poprzednik to takty 1–2, a dalej jest przykładowy następnik. ", Sheets.GetExamples(sheet, 3)[0]);
        if (isKey)
        {
            Assert.Equal("Na dole jest przykładowe zakończenie, ale dobrych jest wiele.", Screen.Message);
            return;
        }

        WriteWrongEnding();
        while (!Screen.Exam.IsFinished)
        {
            Screen.NextCommand.Execute(null);
        }

        // Po teście widać przykład i to, co było źle
        Screen.Exam.Rows[0].OpenCommand.Execute(null);
        Assert.Equal((true, "Częściowo dobrze: 2 z 3. Koniec ma być na tonice, czyli na pierwszym stopniu gamy " + dictation.Tonality + "."), (Screen.HasSolution, Screen.Message));
        Assert.True(Screen.HasOwnPlayback);
    }
}
