using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.ViewModels;
using KsztalcenieSluchu.Tests.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Rhythm;

[DisplayName("14a. Triola: pisanie")]
public sealed class TripletWritingTests
{
    private const string Name = "triola ósemkowa";
    private const string ButtonName = "ósemka w trioli";

    private static bool HasTriplet(IReadOnlyList<DictationNote> bar) => bar.Any(note => note.Note.IsTriplet);

    /// <summary>Uczeń, który ma przed sobą dyktando z triolą. Zakres jest wąski, żeby na nią długo nie czekać.</summary>
    private static Student CreateStudent(DictationKind kind)
    {
        var student = new Student(
            Ask.Own(4, own =>
            {
                own.Rhythms = new() { "8t 8t 8t", "8 16 16" };
                own.Metres = new() { "2/4" };
            }),
            kind);
        while (!student.Screen.Dictation!.Bars.Any(HasTriplet))
        {
            student.Screen.NextCommand.Execute(null);
        }

        return student;
    }

    private static StudyAnswer GetAnswer(Student student, DictationKind kind) =>
        Assert.Single(student.Results.Get(StudyExercise.Get(kind, isRhythmOnly: false)));

    [Theory]
    [InlineData(3, "4/4", false)]
    [InlineData(4, "4/4", true)]
    [InlineData(6, "2/4", true)]
    [InlineData(6, "6/8", false)]
    public void Button_is_there_when_the_metre_needs_it(int classNumber, string metre, bool expected)
    {
        var student = new Student(Ask.Own(classNumber, own => own.Metres = new() { metre }), DictationKind.Rhythm);
        Assert.Equal(expected ? 1 : 0, student.Screen.Values.Count(value => value.IsTriplet));
        Assert.Equal(expected, student.Screen.Values.Any(value => value.Name == ButtonName));
        Assert.Equal(student.Screen.Values.Count, student.Screen.Values.Select(value => value.Name).Distinct().Count());
    }

    [Theory]
    [InlineData(DictationKind.Rhythm)]
    [InlineData(DictationKind.MelodyRhythm)]
    [InlineData(DictationKind.Memory)]
    [InlineData(DictationKind.Gaps)]
    public void Triplet_can_be_written(DictationKind kind)
    {
        var student = CreateStudent(kind);
        student.Write();
        student.Screen.CheckCommand.Execute(null);
        Assert.True(student.Screen.IsFinished);
        var answer = GetAnswer(student, kind);
        Assert.Equal(answer.Total, answer.Right);
    }

    [Fact]
    public void Other_group_of_three_is_a_mistake()
    {
        var student = CreateStudent(DictationKind.Rhythm);
        var wrong = student.Screen.Dictation!.Bars.ToList().FindIndex(HasTriplet);
        var other = RhythmicValue.Parse("8 16 16").Select(duration => DictationNote.Create(DictationNote.MiddleTreble, "none", duration)).ToList();
        student.Write((bar, notes) =>
        {
            if (bar != wrong)
            {
                return notes;
            }

            var first = notes.ToList().FindIndex(note => note.Note.IsTriplet);
            return notes.Take(first).Concat(other).Concat(notes.Skip(first + 3)).ToList();
        });
        student.Screen.CheckCommand.Execute(null);
        Assert.False(student.Screen.IsFinished);
        var answer = GetAnswer(student, DictationKind.Rhythm);
        Assert.Equal(answer.Total - 3, answer.Right);
        Assert.Equal(new[] { Name }, answer.MissedRhythms!);

        // Po poprawce zapis jest dobry
        student.Rewrite(wrong);
        student.Screen.CheckCommand.Execute(null);
        Assert.True(student.Screen.IsFinished);
    }

    // Zmiana jednej nuty przepełnia takt, a pozostałe nuty zostają na swoich miejscach
    [Fact]
    public void Notes_of_a_triplet_can_be_replaced_one_by_one()
    {
        var student = CreateStudent(DictationKind.Errors);
        var bars = student.Screen.Dictation!.Bars;
        var number = 0;
        for (var bar = 0; bar < bars.Count; bar++)
        {
            foreach (var note in bars[bar])
            {
                student.Screen.SelectNoteCommand.Execute(number++);
                student.Screen.Values.Single(value => value.Duration == note.Duration && value.IsRest == note.IsRest).SelectCommand.Execute(null);
                student.Screen.Pitches.SingleOrDefault(pitch => pitch.Note.IsSame(note.Note))?.SelectCommand.Execute(null);
            }
        }

        student.Screen.CheckCommand.Execute(null);
        Assert.True(student.Screen.IsFinished);
    }

    // Miejsce na cyfrę jest od początku, więc wpisanie trioli nie przesuwa pięciolinii
    [Fact]
    public void Writing_does_not_move_the_staff()
    {
        var student = CreateStudent(DictationKind.Rhythm);
        var before = GetHeight();
        student.Write();
        Assert.Equal(before, GetHeight(), precision: 3);

        double GetHeight()
        {
            var canvas = new SheetCanvas { FixedSpacing = 10, Rows = student.Screen.Rows, PlaceNoteCommand = student.Screen.PlaceNoteCommand };
            canvas.Measure(new Avalonia.Size(3000, double.PositiveInfinity));
            return canvas.DesiredSize.Height;
        }
    }

    // Na samej górze jest wąska cyfra, a nie belka
    [Fact]
    public void Digit_is_drawn_above_the_beam()
    {
        Assert.InRange(GetTopWidth("8t 8t 8t"), 2, 12);
        Assert.InRange(GetTopWidth("8 16 16"), 25, 200);

        static int GetTopWidth(string code) =>
            new Drawing(new RhythmGroupIcon { Rhythm = RhythmCell.All.First(cell => cell.Code == code) }, 120, 60).GetTopWidth(3);
    }

    [Fact]
    public void Digit_is_drawn_in_the_notes()
    {
        Assert.InRange(GetTopWidth("8t 8t 8t"), 2, 14);
        Assert.InRange(GetTopWidth("8 16 16"), 30, 300);

        static int GetTopWidth(string codes)
        {
            var notes = RhythmicValue.Parse(codes).Select(duration => DictationNote.Create(DictationNote.MiddleTreble, "none", duration)).ToList();
            var row = DictationSheet.CreateRow(
                Tonality.CMajor, Metre.All.First(metre => metre.ToString() == "2/4"), bass: false, isRhythmOnly: true, new[] { notes });
            return new Drawing(new SheetCanvas { FixedSpacing = 12, Rows = new SheetRow[] { row } }, 500, 150).GetTopWidth(4);
        }
    }

    [Fact]
    public void Button_shows_the_digit()
    {
        Assert.True(Count(isTriplet: true) > Count(isTriplet: false) + 20);

        static int Count(bool isTriplet) => new Drawing(new RhythmIcon { Rhythm = "osemka", IsTriplet = isTriplet }, 30, 40).Count;
    }
}
