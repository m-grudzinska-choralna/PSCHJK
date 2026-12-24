using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Ustawienia arkusza edytora. Każdy ekran ma własne, a nowy przejmuje je z ostatniego (KS2 Edytor).</summary>
public sealed record NoteEditorSettings
{
    public bool Bass { get; init; }
    public Tonality Tonality { get; init; } = Tonality.CMajor;

    /// <summary>Metrum edytora nut. W edytorze interwałów takt to zawsze para nut.</summary>
    public Metre Metre { get; init; } = Metre.Default;

    /// <summary>Wartość rytmiczna następnych nut.</summary>
    public string RhythmicValueName { get; init; } = "cala_nuta";
    public bool IsDotted { get; init; }

    /// <summary>Krótkie nuty połączone belkami w grupy rytmiczne zamiast osobnych chorągiewek.</summary>
    public bool GroupNotes { get; init; } = true;

    /// <summary>Tempo odtwarzania: liczba ćwierćnut na minutę.</summary>
    public double Tempo { get; init; } = 90;

    public int TrebleFrom { get; init; }
    public int TrebleTo { get; init; }
    public int BassFrom { get; init; }
    public int BassTo { get; init; }

    public bool ShowNotes { get; init; } = true;
    public bool ShowFirstNotes { get; init; } = true;
    public bool ShowSecondNotes { get; init; } = true;
    public bool ShowCaptions { get; init; } = true;
    public bool ShowStaff { get; init; } = true;
    public bool ShowKeyboard { get; init; } = true;
    public KeyLabels KeyLabels { get; init; }

    public int From => Bass ? BassFrom : TrebleFrom;
    public int To => Bass ? BassTo : TrebleTo;

    public NoteEditorSettings WithRange(NoteRangeSettings range) => this with
    {
        Bass = range.Clef == "basowy",
        TrebleFrom = NoteRangeSettings.NoteNumber(range.TrebleFrom),
        TrebleTo = NoteRangeSettings.NoteNumber(range.TrebleTo),
        BassFrom = NoteRangeSettings.NoteNumber(range.BassFrom),
        BassTo = NoteRangeSettings.NoteNumber(range.BassTo)
    };
}

/// <summary>Edytor nut i interwałów według KS2 (Edytor.NacisniecieKlawisza): zmiany dotyczą zawsze ostatniej nuty.</summary>
public sealed class NoteEditor
{
    private const string Letters = "cdefgah";
    private static readonly string[] SignsAscending = { "double-flat", "flat", "none", "sharp", "double-sharp" };

    private sealed class Screen
    {
        public required NoteEditorSettings Settings { get; set; }
        public List<MusicNote> Notes { get; } = new();
    }

    private readonly Ks2ScreenNavigator<Screen> _navigator;

    public NoteEditor(NoteEditorSettings settings)
    {
        Screen? last = null;
        _navigator = new Ks2ScreenNavigator<Screen>(() => last = new Screen { Settings = last?.Settings ?? settings });
    }

    public NoteEditorSettings Settings
    {
        get => _navigator.Current.Settings;
        set => _navigator.Current.Settings = value;
    }

    public IReadOnlyList<MusicNote> Notes => _navigator.Current.Notes;

    /// <summary>Następny ekran, a na ostatnim nowy pusty.</summary>
    public void Next() => _navigator.Next(showAnswers: false);

    public void Previous() => _navigator.Previous(showAnswers: false);

    /// <summary>
    /// Dopisuje nutę o wybranej wartości w oktawie ostatniej nuty (pierwszą w oktawie środka zakresu); poza zakresem przesuwa ją
    /// o oktawę.
    /// </summary>
    public void Add(char letter)
    {
        var index = Letters.IndexOf(letter);
        if (index < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(letter));
        }

        var settings = Settings;
        var octave = (Notes.Count > 0 ? Notes[^1] : new MusicNote((settings.From + settings.To) / 2)).OctaveNumber;
        var number = octave * 7 - 5 + index;
        if (number < settings.From)
        {
            number += 7;
        }

        // Przy najniższym i bardzo wąskim zakresie oktawa niżej już nie istnieje
        if (number > settings.To && number >= 7)
        {
            number -= 7;
        }

        _navigator.Current.Notes.Add(new MusicNote(number, "none", settings.RhythmicValueName, settings.IsDotted));
    }

    /// <summary>Przesuwa ostatnią nutę o stopień, w granicach najszerszego zakresu klucza.</summary>
    public void MoveStep(int step)
    {
        if (Notes.Count == 0)
        {
            return;
        }

        var note = Notes[^1];
        var number = note.Number + step;
        var available = Settings.Bass ? NoteRangeSettings.BassNotes : NoteRangeSettings.TrebleNotes;
        if (number >= NoteRangeSettings.NoteNumber(available[0]) && number <= NoteRangeSettings.NoteNumber(available[^1]))
        {
            ReplaceLast(new MusicNote(number, note.ChromaticSign, note.RhythmicValue.Name, note.IsDotted));
        }
    }

    /// <summary>Zmienia znak ostatniej nuty o półton, od podwójnego bemola do podwójnego krzyżyka.</summary>
    public void MoveSign(int step)
    {
        if (Notes.Count == 0)
        {
            return;
        }

        var note = Notes[^1];
        var index = Array.IndexOf(SignsAscending, note.ChromaticSign) + step;
        if (index >= 0 && index < SignsAscending.Length)
        {
            ReplaceLast(new MusicNote(note.Number, SignsAscending[index], note.RhythmicValue.Name, note.IsDotted));
        }
    }

    /// <summary>Zmienia wartość rytmiczną ostatniej nuty na podaną, bez kropki.</summary>
    public void ChangeRhythm(string rhythmicValueName)
    {
        if (Notes.Count > 0)
        {
            ReplaceLast(Notes[^1].WithRhythm(rhythmicValueName, isDotted: false));
        }
    }

    /// <summary>Dodaje albo usuwa kropkę przy ostatniej nucie.</summary>
    public void ToggleDot()
    {
        if (Notes.Count > 0 && Notes[^1] is { RhythmicValue.CanBeDotted: true } note)
        {
            ReplaceLast(note.WithRhythm(note.RhythmicValue.Name, !note.IsDotted));
        }
    }

    public void RemoveLast()
    {
        if (Notes.Count > 0)
        {
            _navigator.Current.Notes.RemoveAt(Notes.Count - 1);
        }
    }

    /// <summary>Arkusz bieżącego ekranu; nuty spoza zakresu są wyróżnione.</summary>
    /// <param name="intervals">Podpisuje interwały między nutami pary zamiast nazw nut.</param>
    public SheetBarsRow CreateRow(bool intervals)
    {
        const int notesInInterval = 2;
        var settings = Settings;
        var notes = intervals
            ? SheetBuilder.CreateIntervals(Notes, settings.ShowFirstNotes, settings.ShowSecondNotes)
            : Notes.Select(note => new SheetNote(note, IsVisible: settings.ShowNotes)).ToList();
        var marked = notes
            .Select(item => item with { IsHighlighted = item.Note.Number < settings.From || item.Note.Number > settings.To })
            .ToList();
        return intervals
            ? new SheetBarsRow(settings.Tonality, SheetBuilder.CreateBars(settings.Bass, marked, notesInInterval))
            : new SheetBarsRow(
                settings.Tonality, SheetBuilder.CreateBars(settings.Bass, marked, settings.Metre, settings.GroupNotes), settings.Metre);
    }

    private void ReplaceLast(MusicNote note) => _navigator.Current.Notes[^1] = note;
}
