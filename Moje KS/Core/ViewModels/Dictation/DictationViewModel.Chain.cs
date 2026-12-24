using System;
using System.Collections.Generic;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Łańcuszek interwałów: uczeń zapisuje symbolami odległości między kolejnymi dźwiękami.</summary>
public partial class DictationViewModel
{
    private readonly IntervalChainGenerator _chains = new();
    private IntervalChain? _chain;

    /// <summary>Łańcuszek do odgadnięcia. Ekran go nie pokazuje, ale testy muszą go znać.</summary>
    internal IntervalChain? Chain => _chain;

    /// <summary>Miejsca na kolejne interwały.</summary>
    [ObservableProperty]
    private IReadOnlyList<IntervalSlot> _slots = Array.Empty<IntervalSlot>();

    [ObservableProperty]
    private IReadOnlyList<IntervalKeyPair> _intervalKeys = Array.Empty<IntervalKeyPair>();

    private void StartChain()
    {
        IntervalChain chain;
        try
        {
            chain = _chains.Create(ExerciseLevel, SelectedChainLength ?? IntervalChainGenerator.GetDefaultLength(ExerciseLevel), IsBass);
        }
        catch (NoMaterialException)
        {
            ShowNoMaterial();
            return;
        }

        _chain = chain;
        Slots = Enumerable.Range(0, chain.Steps.Count).Select(index => new IntervalSlot(index, SelectSlot)).ToList();
        Slots[0].IsSelected = true;
        IntervalKeys = IntervalChainGenerator.GetPalette(ExerciseLevel)
            .GroupBy(step => step.Interval, step => new IntervalKey(step, EnterInterval))
            .Select(keys => new IntervalKeyPair(keys.First(), keys.Skip(1).FirstOrDefault()))
            .ToList();
        Fragments = Enumerable.Range(0, chain.Steps.Count)
            .Select(index => new DictationFragment(
                $"▶ {index + 1}", () => _ = PlayForRecognition(CreateChainScore(chain.Notes.Skip(index).Take(2)))))
            .ToList();
        Details = $"{chain.Tonality} · {DescribeIntervals(chain.Steps.Count)}";
        Message = $"Posłuchaj i zapisz kolejne interwały. Pierwszy dźwięk to {chain.Notes[0].FullName}.";
        ShowChain();
        NotifyState();
    }

    private static string DescribeIntervals(int count) => count switch { 1 => "1 interwał", 2 or 3 or 4 => $"{count} interwały", _ => $"{count} interwałów" };

    private static IReadOnlyList<NoteSound.ScoreTone> CreateChainScore(IEnumerable<MusicNote> notes) => EarScore.CreateMelody(notes, step: 0.85, last: 1.4);

    private void SelectSlot(IntervalSlot slot)
    {
        if (IsFinished)
        {
            return;
        }

        foreach (var other in Slots)
        {
            other.IsSelected = other == slot;
        }

        NotifyState();
    }

    private void EnterInterval(IntervalStep step)
    {
        if (IsFinished || Slots.FirstOrDefault(slot => slot.IsSelected) is not { } current)
        {
            return;
        }

        current.Enter(step);

        // Dalej jest następne puste miejsce, a po sprawdzeniu następny błąd
        var next = Slots.Skip(current.Index + 1).Concat(Slots).FirstOrDefault(slot => slot.Step is null || slot.IsMistake) ?? current;
        OnChainEdited();
        SelectSlot(next);
    }

    private void OnChainEdited()
    {
        if (Mood != MascotMood.Asking)
        {
            Mood = MascotMood.Asking;
            Message = "Pisz dalej, a potem kliknij „Sprawdź”.";
        }

        ShowChain();
    }

    private void RemoveInterval()
    {
        var selected = Slots.FirstOrDefault(slot => slot.IsSelected);
        var removed = selected is { Step: not null } ? selected : Slots.LastOrDefault(slot => slot.Step is not null && slot.Index < (selected?.Index ?? Slots.Count));
        if ((removed ?? Slots.LastOrDefault(slot => slot.Step is not null)) is { } slot)
        {
            slot.Enter(null);
            OnChainEdited();
            SelectSlot(slot);
        }
    }

    private void ClearChain()
    {
        foreach (var slot in Slots)
        {
            slot.Enter(null);
        }

        OnChainEdited();
        SelectSlot(Slots[0]);
    }

    /// <summary>Dźwięki wynikające z wpisanych interwałów, aż do pierwszego pustego miejsca.</summary>
    private IReadOnlyList<MusicNote> GetEnteredNotes(IntervalChain chain)
    {
        var notes = new List<MusicNote> { chain.Notes[0] };
        foreach (var slot in Slots)
        {
            if (slot.Step?.MoveFrom(notes[^1], chain.Tonality) is not { } next)
            {
                break;
            }

            notes.Add(next);
        }

        return notes;
    }

    private void ShowChain()
    {
        const string written = "#1257A8";
        if (_chain is not { } chain)
        {
            return;
        }

        // Brakujące nuty zajmują miejsce, więc wpisywanie kolejnych niczego nie przesuwa
        var entered = GetEnteredNotes(chain);
        var notes = chain.Notes.Select((note, index) => index < entered.Count
            ? new SheetNote(
                entered[index], index + 1 < entered.Count ? IntervalStep.Between(entered[index], entered[index + 1])!.WrittenText : string.Empty,
                Color: index == 0 ? null : Slots[index - 1].IsRight ? EarSheet.Right : Slots[index - 1].IsMistake ? EarSheet.Wrong : written,
                IsCaptionBetween: true)
            : new SheetNote(note, string.Empty, IsVisible: false)).ToList();
        Rows = new SheetRow[] { EarSheet.CreateRow(chain.Tonality, chain.Bass, notes) with { ReservedNotes = GetRangeEnds(chain.Bass) } };
    }

    private void CheckChain()
    {
        if (_chain is not { } chain)
        {
            return;
        }

        foreach (var slot in Slots)
        {
            slot.IsSelected = false;
            slot.Mark(slot.Step?.SoundsLike(chain.Steps[slot.Index]) == true);
        }

        if (_checks == 1)
        {
            RecordChain(chain);
        }

        var correct = Slots.Count(slot => slot.IsRight);
        if (correct == Slots.Count)
        {
            IsFinished = true;
            ShowChain();
            Praise(_checks == 1 ? "Brawo, bezbłędnie!" : "Brawo, wszystko poprawione!", _checks == 1 ? StarsForFirstTry : 1);
            return;
        }

        ShowChain();
        SelectSlot(Slots.First(slot => slot.IsMistake));
        Comfort($"Dobrze: {correct} z {Slots.Count}. Popraw interwały zaznaczone na czerwono.");
    }

    // Każdy wpisany interwał to osobna odpowiedź
    private void RecordChain(IntervalChain chain) => Record(Slots
        .Where(slot => slot.Step is not null)
        .Select(slot => (Asked: chain.Steps[slot.Index], Given: slot.Step!))
        .Select(pair => StudyAnswer.Create(pair.Asked.Name, pair.Given.SoundsLike(pair.Asked) ? null : pair.Given.Name))
        .ToArray());

    private void ShowChainSolution()
    {
        if (_chain is not { } chain)
        {
            return;
        }

        if (_checks == 0)
        {
            RecordChain(chain);
        }

        foreach (var slot in Slots)
        {
            slot.IsSelected = false;
            slot.Mark(slot.Step?.SoundsLike(chain.Steps[slot.Index]) == true);
        }

        IsFinished = true;
        ShowChain();
        var notes = chain.Notes
            .Select((note, index) => new SheetNote(note, index < chain.Steps.Count ? chain.Steps[index].WrittenText : string.Empty, IsCaptionBetween: true))
            .ToList();
        SolutionRows = new SheetRow[] { EarSheet.CreateRow(chain.Tonality, chain.Bass, notes) };
        Mood = MascotMood.Comforting;
        Message = "Posłuchaj i śledź zapis w nutach.";
    }
}
