using System;
using System.Collections.Generic;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;
using Xunit;

namespace KsztalcenieSluchu.Tests.ViewModels;

/// <summary>Uczeń przy ćwiczeniu: wybiera je z menu, odpowiada i czyta to, co pokazuje ekran.</summary>
internal sealed class Student
{
    public Student(int classNumber, DictationKind kind) : this(Ask.Class(classNumber), kind)
    {
    }

    public Student(StudyLevel level, DictationKind kind)
    {
        Recordings.Load();
        Screen = new DictationViewModel(Review, results: Results) { IsSoundEnabled = false, SelectedLevel = level };
        Open(kind);
    }

    /// <summary>Uczeń przy ćwiczeniu, które ktoś już otworzył.</summary>
    public Student(DictationViewModel screen) => Screen = screen;

    public ReviewViewModel Review { get; } = new();
    public StudyResults Results { get; } = new();
    public DictationViewModel Screen { get; }

    public DictationCard RightCard => Screen.Choices.Single(card => card.Answer == Screen.Question!.Correct);
    public DictationCard WrongCard => Screen.Choices.First(card => card.Answer != Screen.Question!.Correct);

    public void Open(DictationKind kind) =>
        Screen.Kinds.Single(tile => tile.Info.Kind == kind).SelectCommand.Execute(null);

    public void Answer(bool isRight) => (isRight ? RightCard : WrongCard).SelectCommand.Execute(null);

    /// <summary>Wpisuje przyciskami wszystko, czego brakuje w zapisie nutami.</summary>
    /// <param name="change">Z numeru taktu i jego nut robi to, co wpisze uczeń, np. z błędem.</param>
    public void Write(Func<int, IReadOnlyList<DictationNote>, IReadOnlyList<DictationNote>>? change = null)
    {
        if (Screen.ArePatternMetresVisible)
        {
            ChooseMetre(Screen.Pattern!.Metre.ToString());
        }

        var bars = Screen.Dictation!.Bars;
        for (var bar = 0; bar < bars.Count; bar++)
        {
            foreach (var note in (change?.Invoke(bar, bars[bar]) ?? bars[bar]).Skip(Written.Bars[bar].Notes.Count).ToList())
            {
                Enter(note);
            }
        }
    }

    /// <summary>Wybiera metrum w „Powtarzanym rytmie”.</summary>
    public void ChooseMetre(string name) => Screen.PatternMetres.Single(option => option.Name == name).SelectCommand.Execute(null);

    /// <summary>Usuwa nuty taktu i wpisuje w ich miejsce właściwe.</summary>
    public void Rewrite(int bar)
    {
        var first = Written.Bars.Take(bar).Sum(item => item.Notes.Count);
        while (Written.Bars[bar].Notes.Count > 0)
        {
            Screen.SelectNoteCommand.Execute(first);
            Screen.RemoveCommand.Execute(null);
        }

        foreach (var note in Screen.Dictation!.Bars[bar])
        {
            Enter(note);
        }
    }

    // W dwugłosie takty z numerami ma tylko głos, który pisze uczeń
    private SheetBarsRow Written => Screen.Rows!.OfType<SheetBarsRow>().Single(row => row.Bars.All(bar => bar.Index is not null));

    private void Enter(DictationNote note)
    {
        if (Screen.AreValuesVisible)
        {
            Screen.Values.Single(value => value.Duration == note.Duration && value.IsRest == note.IsRest).SelectCommand.Execute(null);
        }

        if (Screen.ArePitchesVisible && !note.IsRest)
        {
            // Dźwięk spoza gamy wpisuje się jako dźwięk gamy, a potem podwyższa albo obniża
            var pitches = Screen.Pitches.Where(pitch => pitch.Note.Number == note.Note.Number).ToList();
            var nearest = pitches.MinBy(pitch => Math.Abs(pitch.Note.MidiKey - note.Note.MidiKey))!;
            nearest.SelectCommand.Execute(null);
            for (var change = note.Note.MidiKey - nearest.Note.MidiKey; change != 0; change -= Math.Sign(change))
            {
                Assert.True(Screen.AreSignsVisible);
                (change > 0 ? Screen.RaiseNoteCommand : Screen.LowerNoteCommand).Execute(null);
            }
        }

        if (note.IsTied)
        {
            Screen.ToggleTieCommand.Execute(null);
        }
    }

    /// <summary>Pisze rozwiązanie zadania z działu „Teoria”: klika miejsca na pięciolinii i przyciski znaków.</summary>
    /// <param name="change">Z numeru miejsca i nut do wpisania robi to, co wpisze uczeń, np. z błędem.</param>
    public void Build(Func<int, IReadOnlyList<MusicNote>, IReadOnlyList<MusicNote>>? change = null)
    {
        var task = Screen.Assignment!;
        var isSharp = task.SolutionKey.KeySign == "krzyzyk";
        while (Screen.Work!.Key.KeySignLetters.Count != task.SolutionKey.KeySignLetters.Count)
        {
            (isSharp ? Screen.AddKeySharpCommand : Screen.AddKeyFlatCommand).Execute(null);
        }

        for (var slot = 0; slot < task.Slots.Count; slot++)
        {
            if (task.Slots[slot].Symbol is { } symbol)
            {
                Screen.PlaceNoteCommand.Execute(new SheetPlace(slot, 0));
                Screen.SymbolKeys.Single(key => key.Symbol.Text == symbol).EnterCommand.Execute(null);
            }

            var needed = Writer.GetNeeded(task, slot);
            foreach (var note in needed.Count == 0 ? needed : change?.Invoke(slot, needed) ?? needed)
            {
                Put(slot, note);
            }
        }
    }

    /// <summary>Rozwiązuje „Porządek w takcie”: klika miejsca między nutami i przyciski wartości.</summary>
    public void Arrange()
    {
        var task = Screen.BarAssignment!;
        var marks = Screen.Rows!.OfType<SheetBarsRow>().Single().Bars.SelectMany(bar => bar.Notes)
            .Where(note => note.Gap is { IsSet: true }).Select(note => note.Gap!.Index!.Value).ToHashSet();
        var right = task.Kind == BarTaskKind.Lines ? task.BarEnds : BarRules.FindBeams(task.Bars, task.Metre).Intersect(task.Gaps);
        foreach (var gap in task.Kind == BarTaskKind.Values ? Enumerable.Empty<int>() : right.Except(marks).Concat(marks.Except(right)).ToList())
        {
            Screen.ToggleGapCommand.Execute(gap);
        }

        foreach (var blank in task.Blanks)
        {
            Screen.SelectNoteCommand.Execute(blank);
            Screen.BarValues.Single(value => value.Duration == task.Notes[blank].Duration && value.IsRest == task.Notes[blank].IsRest).SelectCommand.Execute(null);
        }
    }

    public void Put(int slot, MusicNote note)
    {
        Screen.PlaceNoteCommand.Execute(new SheetPlace(slot, note.Number));
        if (Screen.SelectedSign != note.ChromaticSign)
        {
            Screen.SetSignCommand.Execute(note.ChromaticSign);
        }
    }

    public void Choose(string setting) => Screen.SelectedSetting = Screen.Setting!.Items.Single(item => item.Name == setting);

    /// <summary>Zostawia na liście „Pytaj o” tylko podane pozycje.</summary>
    public void Select(params string[] topics)
    {
        // Najpierw zaznaczenie, bo bez żadnej pozycji nie ma o co pytać
        foreach (var isSelected in new[] { true, false })
        {
            foreach (var topic in Screen.Topics.Where(topic => topics.Contains(topic.Topic.Title) == isSelected))
            {
                topic.IsSelected = isSelected;
            }
        }
    }
}
