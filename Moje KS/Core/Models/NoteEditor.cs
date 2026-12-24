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

    /// <summary>Kolor następnych nut; null to kolor domyślny.</summary>
    public string? NoteColor { get; init; }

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

/// <summary>Edytor nut i interwałów według KS2 (Edytor.NacisniecieKlawisza): zmiany dotyczą zaznaczonej nuty, a bez zaznaczenia ostatniej.</summary>
public sealed class NoteEditor
{
    private const string Letters = "cdefgah";
    private static readonly string[] SignsAscending = { "double-flat", "flat", "none", "sharp", "double-sharp" };

    private sealed class Screen
    {
        public required NoteEditorSettings Settings { get; set; }
        public List<MusicNote> Notes { get; } = new();

        /// <summary>Kolory kolejnych nut z <see cref="Notes"/>.</summary>
        public List<string?> Colors { get; } = new();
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

    /// <summary>Numer zaznaczonej nuty bieżącego ekranu.</summary>
    public int? ActiveIndex { get; private set; }

    public MusicNote? ActiveNote => ActiveIndex is { } index ? Notes[index] : null;

    public string? ActiveColor => ActiveIndex is { } index ? _navigator.Current.Colors[index] : null;

    private int EditedIndex => ActiveIndex ?? Notes.Count - 1;

    /// <summary>Zaznacza nutę; null usuwa zaznaczenie.</summary>
    public void Select(int? index) => ActiveIndex = index >= 0 && index < Notes.Count ? index : null;

    /// <summary>Następny ekran, a na ostatnim nowy pusty.</summary>
    public void Next()
    {
        ActiveIndex = null;
        _navigator.Next(showAnswers: false);
    }

    public void Previous()
    {
        ActiveIndex = null;
        _navigator.Previous(showAnswers: false);
    }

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
        _navigator.Current.Colors.Add(settings.NoteColor);
    }

    /// <summary>Zamienia edytowaną nutę na najbliższą o podanej nazwie, bez znaku i z tą samą wartością.</summary>
    public void ChangeLetter(char letter)
    {
        var index = Letters.IndexOf(letter);
        if (index < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(letter));
        }

        if (Notes.Count == 0)
        {
            return;
        }

        var note = Notes[EditedIndex];
        var (from, to) = GetAvailableRange();
        var number = Enumerable.Range(from, to - from + 1)
            .Where(item => (item + 5) % 7 == index)
            .MinBy(item => Math.Abs(item - note.Number));
        ReplaceEdited(new MusicNote(number, "none", note.RhythmicValue.Name, note.IsDotted));
    }

    /// <summary>Przesuwa edytowaną nutę o stopień, w granicach najszerszego zakresu klucza.</summary>
    public void MoveStep(int step)
    {
        if (Notes.Count == 0)
        {
            return;
        }

        var note = Notes[EditedIndex];
        var number = note.Number + step;
        var (from, to) = GetAvailableRange();
        if (number >= from && number <= to)
        {
            ReplaceEdited(new MusicNote(number, note.ChromaticSign, note.RhythmicValue.Name, note.IsDotted));
        }
    }

    /// <summary>Zmienia znak edytowanej nuty o półton, od podwójnego bemola do podwójnego krzyżyka.</summary>
    public void MoveSign(int step)
    {
        if (Notes.Count == 0)
        {
            return;
        }

        var note = Notes[EditedIndex];
        var index = Array.IndexOf(SignsAscending, note.ChromaticSign) + step;
        if (index >= 0 && index < SignsAscending.Length)
        {
            ReplaceEdited(new MusicNote(note.Number, SignsAscending[index], note.RhythmicValue.Name, note.IsDotted));
        }
    }

    /// <summary>Zmienia wartość rytmiczną edytowanej nuty na podaną, bez kropki.</summary>
    public void ChangeRhythm(string rhythmicValueName)
    {
        if (Notes.Count > 0)
        {
            ReplaceEdited(Notes[EditedIndex].WithRhythm(rhythmicValueName, isDotted: false));
        }
    }

    /// <summary>Dodaje albo usuwa kropkę przy edytowanej nucie.</summary>
    public void ToggleDot()
    {
        if (Notes.Count > 0 && Notes[EditedIndex] is { RhythmicValue.CanBeDotted: true } note)
        {
            ReplaceEdited(note.WithRhythm(note.RhythmicValue.Name, !note.IsDotted));
        }
    }

    /// <summary>Zmienia kolor zaznaczonej nuty.</summary>
    public void ChangeColor(string? color)
    {
        if (ActiveIndex is { } index)
        {
            _navigator.Current.Colors[index] = color;
        }
    }

    /// <summary>Usuwa edytowaną nutę. Zaznaczenie przechodzi na poprzednią, żeby następne usunięcie nie objęło końca melodii.</summary>
    public void Remove()
    {
        if (Notes.Count == 0)
        {
            return;
        }

        var edited = EditedIndex;
        _navigator.Current.Notes.RemoveAt(edited);
        _navigator.Current.Colors.RemoveAt(edited);
        if (ActiveIndex is { } index)
        {
            Select(Math.Max(0, index - 1));
        }
    }

    /// <summary>
    /// Pierwszy i ostatni biały klawisz klawiatury: zakres z ustawień, rozszerzony tak, by obejmował w całości klawisze
    /// wszystkich nut ekranu.
    /// </summary>
    public (int From, int To) GetKeyboardRange()
    {
        var (from, to) = (Settings.From, Settings.To);
        foreach (var note in Notes)
        {
            // Decyduje klawisz, a nie numer nuty: np. his leży na klawiszu c
            while (from > 0 && new MusicNote(from).MidiKey > note.MidiKey)
            {
                from--;
            }

            while (to < NoteRangeSettings.Notes.Count - 1 && new MusicNote(to).MidiKey < note.MidiKey)
            {
                to++;
            }
        }

        return (from, to);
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
            .Select((item, index) => item with
            {
                IsHighlighted = item.Note.Number < settings.From || item.Note.Number > settings.To,
                Index = index,
                IsActive = index == ActiveIndex,
                Color = _navigator.Current.Colors[index]
            })
            .ToList();
        return intervals
            ? new SheetBarsRow(settings.Tonality, SheetBuilder.CreateBars(settings.Bass, marked, notesInInterval))
            : new SheetBarsRow(
                settings.Tonality, SheetBuilder.CreateBars(settings.Bass, marked, settings.Metre, settings.GroupNotes), settings.Metre);
    }

    private (int From, int To) GetAvailableRange()
    {
        var available = Settings.Bass ? NoteRangeSettings.BassNotes : NoteRangeSettings.TrebleNotes;
        return (NoteRangeSettings.NoteNumber(available[0]), NoteRangeSettings.NoteNumber(available[^1]));
    }

    private void ReplaceEdited(MusicNote note) => _navigator.Current.Notes[EditedIndex] = note;
}
