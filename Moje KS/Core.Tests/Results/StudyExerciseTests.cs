using System;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Results;

[DisplayName("20. Co już umiem: lista ćwiczeń")]
public sealed class StudyExerciseTests
{
    // Pod tymi kodami są zapisane wyniki uczniów, więc nie mogą się zmieniać. Nowe ćwiczenia dopisuje się na końcu
    [Fact]
    public void Codes_stay_the_same()
    {
        var codes = new[]
        {
            "Nauka|Notes", "Nauka|Keys", "Nauka|Symbols", "Nauka|Intervals", "Choice", "Puzzle", "Gaps", "Rhythm", "Melody", "MelodyRhythm", "Errors",
            "Song", "Memory", "TwoVoices", "Intervals", "Chords", "Degrees", "MelodyFeatures", "Instruments", "IntervalChain", "IntervalSearch", "Scales",
            "Functions", "MelodyEnds", "Cadences", "Choice|rytm", "Puzzle|rytm", "Gaps|rytm", "Errors|rytm", "Memory|rytm",
            "WriteNotes", "WriteScale", "BuildInterval", "KeyChords", "BuildChord", "ResolvedIntervals",
            "ReadChords", "ReadKeys", "ReadFunctions", "ReadScales", "Nauka|Chords", "Nauka|Functions", "Nauka|Tonalities", "Nauka|Scales",
            "TrueOrFalse", "WhichNotation", "SoundOrder", "SameOrDifferent", "HowMany",
            "RhythmPattern", "Performance", "Signs", "Terms", "Nauka|Signs", "Nauka|Terms",
            "Works", "WorkElements", "Nauka|WorkElements", "Dances", "Voices", "Epochs", "EpochSounds", "Nauka|Epochs",
            "WriteCadence", "CircleOfFifths", "Nauka|Circle", "BarOrder", "FinishMelody", "Transposition", "WriteSequence", "ReadSequences", "Singing", "Tapping", "FolkInstruments"
        };
        Assert.Empty(codes.Except(StudyExercise.All.Select(exercise => exercise.Code)));
        Assert.Equal(StudyExercise.All.Count, StudyExercise.All.DistinctBy(exercise => exercise.Code).Count());
        Assert.Equal(StudyExercise.All.Count, StudyExercise.All.DistinctBy(exercise => exercise.Title).Count());
    }

    [Fact]
    public void Every_exercise_has_its_own_results()
    {
        foreach (var info in DictationKindInfo.All)
        {
            var normal = StudyExercise.Get(info.Kind, isRhythmOnly: false);
            var rhythm = StudyExercise.Get(info.Kind, isRhythmOnly: true);
            Assert.Equal((info, false), (normal.Kind, normal.IsRhythmOnly));
            Assert.Equal(info.Kind, rhythm.Kind!.Kind);

            // „Rytmiczne” to zawsze sam rytm, więc nie ma drugiego wariantu
            Assert.Equal(info.IsMelodyOrRhythm, normal != rhythm);
            Assert.Equal(info.IsMelodyOrRhythm ? StudyArea.Rhythm : info.Area, rhythm.Area);
        }

        foreach (var kind in Enum.GetValues<ReviewKind>())
        {
            Assert.Equal(kind, StudyExercise.Get(kind).Review);
        }
    }
}
