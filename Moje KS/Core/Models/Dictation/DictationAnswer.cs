using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

public enum DictationMark
{
    None,
    Correct,
    Wrong
}

/// <summary>Zapis ucznia: takty, w których stoją nuty podane (niezmienne) i wpisane.</summary>
public sealed class DictationAnswer
{
    private sealed record Entry(DictationNote Note, bool IsLocked, DictationMark Mark = DictationMark.None);

    private sealed class Bar
    {
        public List<Entry> Entries { get; } = new();

        /// <summary>Takt podany w całości.</summary>
        public bool IsLocked { get; init; }

        public int Used => Entries.Sum(entry => entry.Note.Duration);
    }

    private readonly Dictation _dictation;
    private readonly List<Bar> _bars;
    private int? _chosenBar;

    private DictationAnswer(Dictation dictation, IEnumerable<Bar> bars)
    {
        _dictation = dictation;
        _bars = bars.ToList();
    }

    /// <summary>Puste takty, w razie potrzeby z podaną pierwszą nutą.</summary>
    public static DictationAnswer CreateEmpty(Dictation dictation, bool giveFirstNote)
    {
        var answer = new DictationAnswer(dictation, dictation.Bars.Select(_ => new Bar()));
        if (giveFirstNote)
        {
            answer._bars[0].Entries.Add(new Entry(answer.ToWritten(dictation.Bars[0][0]), IsLocked: true));
        }

        return answer;
    }

    /// <summary>Część taktów jest podana, a puste trzeba uzupełnić.</summary>
    public static DictationAnswer CreateWithGaps(Dictation dictation, IReadOnlyCollection<int> gaps)
    {
        var answer = new DictationAnswer(dictation, dictation.Bars.Select((_, index) => new Bar { IsLocked = !gaps.Contains(index) }));
        foreach (var (bar, index) in answer._bars.Select((bar, index) => (bar, index)).Where(item => item.bar.IsLocked))
        {
            bar.Entries.AddRange(dictation.Bars[index].Select(note => new Entry(answer.ToWritten(note), IsLocked: true)));
        }

        return answer;
    }

    /// <summary>Zapis z błędami, w którym można zmienić każdą nutę.</summary>
    public static DictationAnswer CreateMistaken(Dictation dictation)
    {
        var answer = new DictationAnswer(dictation, dictation.Bars.Select(_ => new Bar()));
        foreach (var (bar, notes) in answer._bars.Zip(dictation.Mistaken!))
        {
            bar.Entries.AddRange(notes.Select(note => new Entry(answer.ToWritten(note), IsLocked: false)));
        }

        return answer;
    }

    /// <summary>Numer zaznaczonej nuty, liczony przez wszystkie takty.</summary>
    public int? Selected { get; private set; }

    public DictationNote? SelectedNote => Selected is { } index && Find(index) is { } place ? _bars[place.Bar].Entries[place.Position].Note : null;

    /// <summary>Takt, do którego trafi następna nuta; null, gdy wszystkie są pełne.</summary>
    public int? TargetBar
    {
        get
        {
            bool HasSpace(int index) => !_bars[index].IsLocked && _bars[index].Used < _dictation.Metre.Length;
            if (_chosenBar is { } chosen && HasSpace(chosen))
            {
                return chosen;
            }

            var free = Enumerable.Range(0, _bars.Count).Where(HasSpace).ToList();
            return free.Count > 0 ? free[0] : null;
        }
    }

    public bool IsComplete => _bars.All(bar => bar.Used == _dictation.Metre.Length);

    public bool HasOverfullBar => _bars.Any(bar => bar.Used > _dictation.Metre.Length);

    /// <summary>Czy uczeń wpisał już choć jedną nutę.</summary>
    public bool IsStarted => _bars.Any(bar => bar.Entries.Any(entry => !entry.IsLocked));

    public IReadOnlyList<IReadOnlyList<DictationNote>> Notes =>
        _bars.Select(bar => (IReadOnlyList<DictationNote>)bar.Entries.Select(entry => entry.Note).ToList()).ToList();

    /// <summary>Ostatnia nuta przed miejscem wpisywania, od której liczy się najbliższa oktawa.</summary>
    public DictationNote? LastNote => _bars.Take((TargetBar ?? _bars.Count - 1) + 1)
        .SelectMany(bar => bar.Entries).Select(entry => entry.Note).LastOrDefault(note => !note.IsRest);

    /// <summary>Zaznacza nutę; podanej nie można zaznaczyć.</summary>
    public void Select(int? index) =>
        Selected = index is { } value && Find(value) is { } place && !_bars[place.Bar].Entries[place.Position].IsLocked ? value : null;

    public void ChooseBar(int index) => _chosenBar = index;

    /// <summary>Długość następnej nuty, gdy rytm jest podany i zapisuje się same wysokości.</summary>
    public int? NextGivenDuration =>
        TargetBar is { } bar && _bars[bar].Entries.Count < _dictation.Bars[bar].Count ? _dictation.Bars[bar][_bars[bar].Entries.Count].Duration : null;

    /// <summary>Dopisuje nutę na końcu taktu. Zwraca false, gdy się nie mieści.</summary>
    public bool Add(DictationNote note)
    {
        if (TargetBar is not { } index || _bars[index].Used + note.Duration > _dictation.Metre.Length)
        {
            return false;
        }

        ClearMarks();
        _chosenBar = index;
        _bars[index].Entries.Add(new Entry(ToWritten(note), IsLocked: false));
        if (_bars[index].Used == _dictation.Metre.Length)
        {
            _chosenBar = null;
        }

        return true;
    }

    /// <summary>Zamienia zaznaczoną nutę. Takt może się przy tym chwilowo przepełnić.</summary>
    public void ReplaceSelected(DictationNote note)
    {
        if (Selected is { } index && Find(index) is { } place)
        {
            ClearMarks();
            _bars[place.Bar].Entries[place.Position] = new Entry(ToWritten(note), IsLocked: false);
        }
    }

    /// <summary>Usuwa zaznaczoną nutę, a bez zaznaczenia ostatnią wpisaną przed miejscem wpisywania.</summary>
    public void Remove()
    {
        var place = Selected is { } index ? Find(index) : FindLastWritten();
        if (place is not { } found)
        {
            return;
        }

        ClearMarks();
        var entries = _bars[found.Bar].Entries;
        entries.RemoveAt(found.Position);
        if (_dictation.Kind == DictationKind.Melody)
        {
            // Rytm jest podany, więc następne nuty przejmują wartości wcześniejszych
            for (var position = found.Position; position < entries.Count; position++)
            {
                entries[position] = entries[position] with
                {
                    Note = entries[position].Note.WithDuration(_dictation.Bars[found.Bar][position].Duration)
                };
            }
        }

        _chosenBar = found.Bar;
        Selected = null;
    }

    public void Clear()
    {
        foreach (var bar in _bars)
        {
            bar.Entries.RemoveAll(entry => !entry.IsLocked);
        }

        ClearMarks();
        Selected = null;
        _chosenBar = null;
    }

    /// <summary>Przesuwa zaznaczenie o jedną nutę, z pominięciem podanych.</summary>
    public void MoveSelection(int step)
    {
        var editable = Enumerable.Range(0, _bars.Sum(bar => bar.Entries.Count))
            .Where(index => Find(index) is { } place && !_bars[place.Bar].Entries[place.Position].IsLocked)
            .ToList();
        if (editable.Count == 0)
        {
            return;
        }

        if (Selected is not { } selected)
        {
            Selected = step < 0 ? editable[^1] : editable[0];
            return;
        }

        // Za ostatnią nutą zaznaczenie znika i znowu można dopisywać
        var next = editable.IndexOf(selected) + step;
        Selected = next < 0 ? editable[0] : next < editable.Count ? editable[next] : null;
    }

    /// <summary>
    /// Oznacza nuty jako dobre i złe. Nuta jest dobra, gdy w tym samym miejscu taktu jest taka sama w dyktandzie.
    /// </summary>
    /// <returns>Liczba dobrych nut i wszystkich nut dyktanda, bez podanych uczniowi.</returns>
    public (int Correct, int Total) Check()
    {
        var correct = 0;
        var total = 0;
        for (var index = 0; index < _bars.Count; index++)
        {
            var bar = _bars[index];
            var expected = GetStarts(_dictation.Bars[index]);
            var position = 0;
            for (var note = 0; note < bar.Entries.Count; note++)
            {
                var entry = bar.Entries[note];
                var isCorrect = expected.TryGetValue(position, out var pattern) && entry.Note.Matches(pattern, _dictation.IsRhythmOnly);
                position += entry.Note.Duration;
                if (!entry.IsLocked)
                {
                    bar.Entries[note] = entry with { Mark = isCorrect ? DictationMark.Correct : DictationMark.Wrong };
                    correct += isCorrect ? 1 : 0;
                }
            }

            total += expected.Count - bar.Entries.Count(entry => entry.IsLocked);
        }

        return (correct, total);
    }

    /// <summary>
    /// Dzieli błędy na rytm i wysokość dźwięków, bez nut podanych uczniowi. Z grup rytmicznych taktu liczy się tylko pierwsza zła, bo dalsze
    /// mogą być jedynie przesunięte.
    /// </summary>
    public (int Rhythm, int Pitch, IReadOnlyList<string> MissedRhythms) GetMistakes()
    {
        var rhythm = 0;
        var pitch = 0;
        var missed = new List<string>();
        foreach (var (bar, expected) in _bars.Zip(_dictation.Bars).Where(pair => !pair.First.IsLocked))
        {
            var written = GetStarts(bar.Entries.Select(entry => entry.Note).ToList());
            var wrongRhythms = new HashSet<int>();
            foreach (var (position, note) in GetStarts(expected))
            {
                if (!written.TryGetValue(position, out var own) || own.Duration != note.Duration || own.IsRest != note.IsRest)
                {
                    wrongRhythms.Add(position);
                }
                else if (!own.Matches(note, _dictation.IsRhythmOnly))
                {
                    pitch++;
                }
            }

            // W dyktandzie melodycznym rytm jest podany, więc brakuje najwyżej wysokości
            if (_dictation.Kind == DictationKind.Melody)
            {
                pitch += wrongRhythms.Count;
                continue;
            }

            rhythm += wrongRhythms.Count;
            var group = RhythmCell.Split(expected, _dictation.Metre)
                .FirstOrDefault(item => wrongRhythms.Any(position => position >= item.Start && position < item.End));
            if (group.Cell is { IsBasic: false } cell)
            {
                missed.Add(cell.Name);
            }
        }

        return (rhythm, pitch, missed);
    }

    public bool IsCorrect => IsComplete && _dictation.IsSame(Notes);

    /// <summary>Numery taktów różniących się od dyktanda.</summary>
    public IReadOnlyList<int> GetWrongBars() =>
        Enumerable.Range(0, _bars.Count).Where(index => !_dictation.IsSameBar(_dictation.Bars[index], Notes[index])).ToList();

    /// <summary>Takty do narysowania: podane nuty czarne, wpisane niebieskie, a po sprawdzeniu zielone i czerwone.</summary>
    public IReadOnlyList<SheetBar> CreateSheet(bool isEditable, bool isMarked)
    {
        const string written = "#1257A8";
        const string correct = "#1F7A3D";
        const string wrong = "#D32F2F";
        const string activeBackground = "#FFF4D1";
        const string wrongBackground = "#FFE3E3";

        var wrongBars = isMarked ? GetWrongBars() : Array.Empty<int>();
        var number = 0;
        var sheet = new List<SheetBar>();
        for (var index = 0; index < _bars.Count; index++)
        {
            var bar = _bars[index];
            var notes = bar.Entries.Select(entry =>
            {
                var current = number++;
                return DictationSheet.CreateNote(entry.Note) with
                {
                    Index = isEditable && !entry.IsLocked ? current : null,
                    IsActive = isEditable && current == Selected,
                    Color = entry.IsLocked ? null : entry.Mark switch
                    {
                        DictationMark.Correct => correct,
                        DictationMark.Wrong => wrong,
                        _ => written
                    }
                };
            }).ToList();
            sheet.Add(DictationSheet.CreateBar(_dictation.Bass, notes, _dictation.Metre, index, _bars.Count) with
            {
                Index = index,
                Background = wrongBars.Contains(index) || bar.Used > _dictation.Metre.Length ? wrongBackground
                    : isEditable && Selected is null && index == TargetBar ? activeBackground
                    : null
            });
        }

        return sheet;
    }

    // W samym rytmie wszystkie nuty leżą na jednej linii
    private DictationNote ToWritten(DictationNote note) =>
        note.IsRest ? DictationNote.CreateRest(note.Duration, _dictation.Bass)
        : _dictation.IsRhythmOnly
            ? DictationNote.Create(_dictation.Bass ? DictationNote.MiddleBass : DictationNote.MiddleTreble, "none", note.Duration)
            : note;

    private void ClearMarks()
    {
        foreach (var bar in _bars)
        {
            for (var index = 0; index < bar.Entries.Count; index++)
            {
                bar.Entries[index] = bar.Entries[index] with { Mark = DictationMark.None };
            }
        }
    }

    private static Dictionary<int, DictationNote> GetStarts(IReadOnlyList<DictationNote> bar)
    {
        var starts = new Dictionary<int, DictationNote>();
        var position = 0;
        foreach (var note in bar)
        {
            starts.Add(position, note);
            position += note.Duration;
        }

        return starts;
    }

    private (int Bar, int Position)? Find(int index)
    {
        for (var bar = 0; bar < _bars.Count; bar++)
        {
            if (index < _bars[bar].Entries.Count)
            {
                return index < 0 ? null : (bar, index);
            }

            index -= _bars[bar].Entries.Count;
        }

        return null;
    }

    private (int Bar, int Position)? FindLastWritten()
    {
        for (var bar = TargetBar ?? _bars.Count - 1; bar >= 0; bar--)
        {
            if (_bars[bar].Entries.Count > 0 && !_bars[bar].Entries[^1].IsLocked)
            {
                return (bar, _bars[bar].Entries.Count - 1);
            }
        }

        return null;
    }
}

/// <summary>Zamienia takty dyktanda na wiersze arkusza.</summary>
public static class DictationSheet
{
    // Mniej więcej tyle miejsca zajmuje ćwierćnuta z odstępem
    private const double QuarterWidth = 3.6;

    // Pusty podpis, bo null oznacza nazwę nuty i miejsce na nią
    public static SheetNote CreateNote(DictationNote note) => new(note.Note, Caption: string.Empty, IsRest: note.IsRest);

    public static SheetBar CreateBar(bool bass, IReadOnlyList<SheetNote> notes, Metre metre, int index, int count)
    {
        var missing = metre.Length - notes.Sum(note => note.Note.Duration);
        return new SheetBar(
            bass, RhythmicGrouping.CreateBar(notes, metre), StartsClef: index == 0, index == count - 1 ? SheetBarLine.Final : SheetBarLine.Single)
        {
            FreeSpace = Math.Max(0, missing) * QuarterWidth / RhythmicValue.Quarter
        };
    }

    /// <summary>Gotowy zapis, bez możliwości zmian.</summary>
    /// <param name="offset">Numer pierwszego taktu; null oznacza takty bez numerów.</param>
    public static SheetBarsRow CreateRow(
        Tonality tonality, Metre metre, bool bass, bool isRhythmOnly, IReadOnlyList<IReadOnlyList<DictationNote>> bars, int? offset = null)
    {
        var middle = bass ? DictationNote.MiddleBass : DictationNote.MiddleTreble;
        var sheet = bars.Select((bar, index) => CreateBar(
            bass,
            bar.Select(note => CreateNote(isRhythmOnly && !note.IsRest ? DictationNote.Create(middle, "none", note.Duration) : note)).ToList(),
            metre, index, bars.Count) with
        {
            Index = offset + index
        }).ToList();

        // Na jednej linii znaki tonacji nie obowiązują, inaczej przed nutą stanąłby kasownik
        return new SheetBarsRow(isRhythmOnly ? Tonality.CMajor : tonality, sheet, metre, isRhythmOnly);
    }
}
