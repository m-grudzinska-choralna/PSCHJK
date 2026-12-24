using System;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.Listening;
using Xunit;

namespace KsztalcenieSluchu.Tests.ViewModels;

/// <summary>Nagrania wczytują się już po starcie programu.</summary>
[DisplayName("6. Nagrania instrumentów")]
public sealed class RecordingsTests
{
    [Fact]
    public void Instruments_start_by_themselves_when_the_recordings_are_ready()
    {
        var student = new Student(1, DictationKind.Intervals);
        SampledInstruments.Unload();
        student.Open(DictationKind.Instruments);
        Assert.Equal("Wczytuję nagrania instrumentów. Zaraz zaczniemy!", student.Screen.Message);
        Assert.Empty(student.Screen.Choices);
        Assert.False(student.Screen.TogglePlaybackCommand.CanExecute(null));

        Recordings.Load();
        Assert.Equal("Jaki to instrument?", student.Screen.Message);
        Assert.Equal(6, student.Screen.Choices.Count);
        Assert.True(student.Screen.TogglePlaybackCommand.CanExecute(null));
    }

    [Fact]
    public void Failure_is_explained()
    {
        var student = new Student(1, DictationKind.Intervals);
        SampledInstruments.Unload();
        student.Open(DictationKind.Instruments);
        SampledInstruments.ReportFailure();
        Assert.Equal("Nie udało się wczytać nagrań instrumentów. Odśwież stronę i spróbuj jeszcze raz.", student.Screen.Message);
        Assert.Empty(student.Screen.Choices);
    }

    // Pozostałe ćwiczenia grają też dźwiękiem syntetycznym
    [Fact]
    public void Other_exercises_do_not_need_recordings()
    {
        var student = new Student(6, DictationKind.Scales);
        SampledInstruments.Unload();
        student.Open(DictationKind.Cadences);
        Assert.NotNull(student.Screen.Question);
    }

    [Fact]
    public void Every_instrument_has_its_own_recording()
    {
        Recordings.Load();
        var sounds = InstrumentExerciseTests.Instruments
            .Select(item => (Name: (string)item[0], Samples: SampledInstruments.Render((NoteTimbre)item[2], midiKey: 60, seconds: 0.3, volume: 0.5)))
            .ToList();
        Assert.All(sounds, sound =>
        {
            Assert.NotNull(sound.Samples);

            // Program wyrównuje głośność do szczytu, więc połowa zakresu oznacza, że coś słychać
            Assert.InRange(sound.Samples.Max(sample => Math.Abs((int)sample)), 0.45 * short.MaxValue, 0.55 * short.MaxValue);
        });

        // Dwa instrumenty z tym samym numerem brzmienia miałyby jednakowe próbki
        Assert.Equal(sounds.Count, sounds.Select(sound => string.Join(",", sound.Samples!.Take(4000))).Distinct().Count());
    }
}
