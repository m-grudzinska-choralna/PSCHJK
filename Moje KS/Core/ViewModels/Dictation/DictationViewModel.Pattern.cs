using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>„Powtarzany rytm”: uczeń słyszy melodię, wybiera jej metrum i zapisuje jeden takt rytmu, który ciągle wraca.</summary>
public partial class DictationViewModel
{
    /// <summary>Tyle taktów wymienia program klas 5 i 6.</summary>
    private const int PatternBars = 4;

    // Melodia, którą słychać. Dyktandem jest wtedy jeden takt jej rytmu w metrum wybranym przez ucznia
    private Dictation? _pattern;

    /// <summary>Melodia do sprawdzania w testach.</summary>
    internal Dictation? Pattern => _pattern;

    public bool IsPattern => Kind.Kind == DictationKind.RhythmPattern;

    /// <summary>Metra do wyboru.</summary>
    [ObservableProperty]
    private IReadOnlyList<DictationMetreOption> _patternMetres = Array.Empty<DictationMetreOption>();

    public bool ArePatternMetresVisible => IsPattern && _pattern is not null && !IsFinished;

    /// <summary>Uczeń musi najpierw wybrać metrum, bo zależy od niego długość taktu.</summary>
    private bool NeedsMetre => _pattern is not null && _dictation is null;

    private void StartPattern(Dictation melody)
    {
        _pattern = melody;
        Rows = null;
        Fragments = Array.Empty<DictationFragment>();
        PatternMetres = DictationGenerator.PatternMetres
            .Select((metre, index) => new DictationMetreOption(metre, index + 1, SelectPatternMetre)).ToList();
        Details = DescribeBars(melody.Bars.Count);
        Message = "Posłuchaj. W każdym takcie jest ten sam rytm. Wybierz metrum i zapisz jeden takt.";
    }

    private void SelectPatternMetre(DictationMetreOption option)
    {
        if (_pattern is not { } melody || IsFinished)
        {
            return;
        }

        var written = _answer?.Notes[0] ?? Array.Empty<DictationNote>();
        var pattern = melody.Bars[0].Select(note => DictationSheet.ToMiddleLine(note, bass: false)).ToList();
        _dictation = new Dictation(Kind.Kind, melody.Tonality, option.Metre, Bass: false, IsRhythmOnly: true, new[] { pattern });
        foreach (var item in PatternMetres)
        {
            item.IsSelected = item == option;
        }

        StartWriting(_dictation, DictationAnswer.CreateEmpty(_dictation, giveFirstNote: false));

        // Zmiana metrum nie kasuje tego, co już jest zapisane
        foreach (var note in written.TakeWhile(note => _answer!.Add(note)))
        {
            _isEdited = true;
        }

        _isMarked = false;
        ShowAnswer();
    }

    private bool HasRightMetre => _dictation?.Metre == _pattern?.Metre;

    private void CheckPattern()
    {
        var answer = _answer!;
        answer.Select(null);
        var (correct, total) = answer.Check();
        var isRhythmRight = answer.IsCorrect;
        RecordFirst(() => CreatePatternResult(correct, total));
        if (HasRightMetre && isRhythmRight)
        {
            FinishPattern();
            Praise(_checks == 1 ? "Brawo, bezbłędnie!" : "Brawo, wszystko poprawione!", _checks == 1 ? StarsForFirstTry : 1);
            return;
        }

        // Przy złym metrum ocena pojedynczych nut byłaby myląca
        _isMarked = HasRightMetre;
        ShowAnswer();
        Comfort(HasRightMetre
            ? $"Metrum się zgadza. W rytmie dobrze: {correct} z {total}."
            : "Metrum jest inne. Posłuchaj, co ile uderzeń wraca niski dźwięk basu.");
    }

    private StudyAnswer CreatePatternResult(int correct, int total)
    {
        var missed = _answer!.GetMistakes().MissedRhythms;
        return new StudyAnswer
        {
            // Metrum liczy się jak jedna nuta
            Right = correct + (HasRightMetre ? 1 : 0),
            Total = total + 1,
            MissedRhythms = HasRightMetre && missed.Count > 0 ? missed.ToList() : null
        };
    }

    private void ShowPatternSolution()
    {
        if (_answer is { } answer)
        {
            answer.Select(null);
            var (correct, total) = answer.Check();
            _isMarked = HasRightMetre;
            if (_checks == 0 && _isEdited && answer.IsStarted)
            {
                Record(CreatePatternResult(correct, total));
            }
        }

        FinishPattern();
        Mood = MascotMood.Comforting;
        Message = "Posłuchaj i śledź zapis w nutach.";
        NotifyState();
    }

    private void FinishPattern()
    {
        var melody = _pattern!;
        IsFinished = true;
        SolutionRows = CreateSolution(melody);
        Details = $"{melody.Tonality} · {melody.Metre} · {DescribeBars(melody.Bars.Count)}";
        ShowAnswer();
    }

    /// <summary>Melodia z akompaniamentem, bo po samym rytmie metrum często nie słychać.</summary>
    private IReadOnlyList<NoteSound.ScoreTone> CreatePatternScore(Dictation melody) => EarScore.CreateBars(melody.Bars, melody.Metre, Tempo)
        .Concat(Accompaniment.Create(melody.Tonality, melody.Metre, melody.Bars, Tempo)).ToList();
}
