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

    // Takt, który ostatnio dopisana nuta wypełniła do końca. Miejsce wpisywania jest już wtedy gdzie indziej, np. po poprawce ostatniego taktu z błędem
    private int? _filledBar;

    private DictationAnswer(Dictation dictation, IEnumerable<Bar> bars)
    {
        _dictation = dictation;
        _bars = bars.ToList();
    }

    /// <summary>Zapis na początku dyktanda: pusty, z lukami albo z błędami.</summary>
    /// <param name="giveFirstNote">Dotyczy tylko pustego zapisu.</param>
    public static DictationAnswer Create(Dictation dictation, bool giveFirstNote, Random random) => dictation.Kind switch
    {
        DictationKind.Errors => CreateMistaken(dictation),
        DictationKind.Gaps => CreateWithGaps(dictation, ChooseGaps(dictation.Bars.Count, random)),
        DictationKind.FinishMelody => CreateConsequent(dictation, giveStart: false),
        _ => CreateEmpty(dictation, giveFirstNote)
    };

    // Na przemian podane i puste takty; w dwóch taktach pusty jest drugi
    private static IReadOnlyCollection<int> ChooseGaps(int count, Random random) =>
        Enumerable.Range(0, count / 2).Select(pair => pair * 2 + (pair == 0 ? 1 : random.Next(2))).ToHashSet();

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

    /// <summary>Podany jest poprzednik, a następnik uczeń układa sam.</summary>
    /// <param name="giveStart">Podany jest też pierwszy takt następnika.</param>
    public static DictationAnswer CreateConsequent(Dictation dictation, bool giveStart)
    {
        var first = dictation.ConsequentStart + (giveStart ? 1 : 0);
        return CreateWithGaps(dictation, Enumerable.Range(first, dictation.Bars.Count - first).ToHashSet());
    }

    /// <summary>Ocena następnika; null w dyktandach, w których jest jedna dobra odpowiedź.</summary>
    public ConsequentCheck? CheckConsequent() =>
        _dictation.Kind == DictationKind.FinishMelody ? ConsequentCheck.Create(_dictation, Notes, _bars.FindIndex(bar => !bar.IsLocked)) : null;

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
            bool HasSpace(int index) => !_bars[index].IsLocked && _bars[index].Used < _dictation.GetLength(index);
            if (_chosenBar is { } chosen && HasSpace(chosen))
            {
                return chosen;
            }

            var free = Enumerable.Range(0, _bars.Count).Where(HasSpace).ToList();
            return free.Count > 0 ? free[0] : null;
        }
    }

    public bool IsComplete => _bars.Select((bar, index) => bar.Used == _dictation.GetLength(index)).All(isFull => isFull);

    public bool HasOverfullBar => Enumerable.Range(0, _bars.Count).Any(IsOverfull);

    private bool IsOverfull(int index) => _bars[index].Used > _dictation.GetLength(index);

    /// <summary>Czy uczeń wpisał już choć jedną nutę.</summary>
    public bool IsStarted => _bars.Any(bar => bar.Entries.Any(entry => !entry.IsLocked));

    public IReadOnlyList<IReadOnlyList<DictationNote>> Notes =>
        _bars.Select(bar => (IReadOnlyList<DictationNote>)bar.Entries.Select(entry => entry.Note).ToList()).ToList();

    /// <summary>Takt, który uczeń właśnie zapisuje albo poprawia.</summary>
    public int? ActiveBar => Selected is { } index ? Find(index)?.Bar : TargetBar;

    /// <summary>Ostatnia nuta przed miejscem wpisywania, od której liczy się najbliższa oktawa.</summary>
    public DictationNote? LastNote => _bars.Take((TargetBar ?? _bars.Count - 1) + 1)
        .SelectMany(bar => bar.Entries).Select(entry => entry.Note).LastOrDefault(note => !note.IsRest);

    /// <summary>Zaznacza nutę; podanej nie można zaznaczyć.</summary>
    public void Select(int? index)
    {
        Selected = index is { } value && Find(value) is { } place && !_bars[place.Bar].Entries[place.Position].IsLocked ? value : null;
        if (Selected is not null)
        {
            _filledBar = null;
        }
    }

    public void ChooseBar(int index) => _chosenBar = index;

    /// <summary>Długość następnej nuty, gdy rytm jest podany i zapisuje się same wysokości.</summary>
    public int? NextGivenDuration =>
        TargetBar is { } bar && _bars[bar].Entries.Count < _dictation.Bars[bar].Count ? _dictation.Bars[bar][_bars[bar].Entries.Count].Duration : null;

    /// <summary>Dopisuje nutę na końcu taktu. Zwraca false, gdy się nie mieści.</summary>
    public bool Add(DictationNote note)
    {
        if (TargetBar is not { } index || _bars[index].Used + note.Duration > _dictation.GetLength(index))
        {
            return false;
        }

        ClearMarks();
        _chosenBar = index;
        _filledBar = null;
        _bars[index].Entries.Add(new Entry(ToWritten(note), IsLocked: false));
        if (_bars[index].Used == _dictation.GetLength(index))
        {
            _chosenBar = null;
            _filledBar = index;
        }

        return true;
    }

    /// <summary>Zamienia zaznaczoną nutę. Takt może się przy tym chwilowo przepełnić.</summary>
    public void ReplaceSelected(DictationNote note)
    {
        if (Selected is { } index && Find(index) is { } place)
        {
            ClearMarks();
            var isTied = !note.IsRest && _bars[place.Bar].Entries[place.Position].Note.IsTied;
            _bars[place.Bar].Entries[place.Position] = new Entry(ToWritten(note) with { IsTied = isTied }, IsLocked: false);
        }
    }

    private (int Bar, int Position)? TiePlace => Selected is { } index ? Find(index) : FindLastWritten();

    /// <summary>Nuta, od której uczeń może poprowadzić łuk: zaznaczona, a bez zaznaczenia ostatnia.</summary>
    public DictationNote? TieNote => TiePlace is { } place ? _bars[place.Bar].Entries[place.Position].Note : null;

    /// <summary>Dodaje łuk do następnej nuty albo go usuwa. Zwraca false, gdy nie ma nuty, od której mógłby prowadzić.</summary>
    public bool ToggleTie()
    {
        if (TiePlace is not { } place || TieNote is not { IsRest: false } note)
        {
            return false;
        }

        ClearMarks();
        _bars[place.Bar].Entries[place.Position] = new Entry(note with { IsTied = !note.IsTied }, IsLocked: false);
        return true;
    }

    /// <summary>Któryś łuk prowadzi do nuty o innej wysokości, do pauzy albo donikąd.</summary>
    public bool HasBrokenTie => DictationSound.Find(_dictation, Notes).Any(sound => sound.IsBroken);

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
        _filledBar = null;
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
        _filledBar = null;
    }

    /// <summary>Przesuwa zaznaczenie o jedną nutę, z pominięciem podanych. Bez zaznaczenia w lewo jest ostatnio wpisana nuta.</summary>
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
            Selected = step > 0 ? editable[0]
                : FindLastWritten() is { } last ? _bars.Take(last.Bar).Sum(bar => bar.Entries.Count) + last.Position
                : editable[^1];
            return;
        }

        // Za ostatnią nutą zaznaczenie znika i znowu można dopisywać
        var next = editable.IndexOf(selected) + step;
        Selected = next < 0 ? editable[0] : next < editable.Count ? editable[next] : null;
    }

    /// <summary>
    /// Oznacza nuty jako dobre i złe. Nuta jest dobra, gdy w tym samym miejscu taktu jest taka sama w dyktandzie. Nuty połączone łukiem
    /// to jeden dźwięk, więc są dobre albo złe razem.
    /// </summary>
    /// <returns>Liczba dobrych dźwięków i wszystkich dźwięków dyktanda, bez podanych uczniowi.</returns>
    public (int Correct, int Total) Check()
    {
        if (CheckConsequent() is { } check)
        {
            MarkConsequent(check);
            return (check.Right, check.Total);
        }

        var expected = DictationSound.Find(_dictation, _dictation.Bars).ToDictionary(sound => (sound.Bar, sound.Position));
        var correct = 0;
        var total = expected.Count;
        foreach (var sound in DictationSound.Find(_dictation, Notes))
        {
            var isCorrect = expected.TryGetValue((sound.Bar, sound.Position), out var pattern) && sound.Matches(pattern, _dictation.IsRhythmOnly);
            if (_bars[sound.Bar].Entries[sound.Parts[0].Index].IsLocked)
            {
                total--;
            }
            else
            {
                correct += isCorrect ? 1 : 0;
            }

            foreach (var (bar, index) in sound.Parts.Where(part => !_bars[part.Bar].Entries[part.Index].IsLocked))
            {
                _bars[bar].Entries[index] = _bars[bar].Entries[index] with { Mark = isCorrect ? DictationMark.Correct : DictationMark.Wrong };
            }
        }

        return (correct, total);
    }

    // Zła jest nuta spoza gamy i ostatnia, która nie jest toniką
    private void MarkConsequent(ConsequentCheck check)
    {
        for (var bar = check.FirstWritten; bar < _bars.Count; bar++)
        {
            var entries = _bars[bar].Entries;
            var last = bar == _bars.Count - 1 ? entries.FindLastIndex(entry => !entry.Note.IsRest) : -1;
            for (var index = 0; index < entries.Count; index++)
            {
                var isWrong = check.ForeignNotes.Contains((bar, index)) || (index == last && !ConsequentCheck.IsTonic(_dictation.Tonality, entries[index].Note.Note));
                entries[index] = entries[index] with { Mark = isWrong ? DictationMark.Wrong : DictationMark.Correct };
            }
        }
    }

    /// <summary>Ile taktów zapisu do poprawienia ma błąd; 0 w innych dyktandach.</summary>
    public static int CountMistakenBars(Dictation dictation) => dictation.Mistaken is null ? 0 : CreateMistaken(dictation).GetWrongBars().Count;

    /// <summary>Wynik do zapamiętania: ile jest dobrze i jakie są błędy.</summary>
    public StudyAnswer CreateResult()
    {
        var (correct, total) = Check();
        if (_dictation.Kind == DictationKind.FinishMelody)
        {
            return new StudyAnswer { Right = correct, Total = total };
        }

        var (rhythm, pitch, missed) = GetMistakes();
        var isMixed = !_dictation.IsRhythmOnly && _dictation.Kind != DictationKind.Melody;

        // W „Znajdź błędy” prawie wszystkie nuty są dobre od początku, więc liczą się poprawione takty
        var mistaken = CountMistakenBars(_dictation);
        return new StudyAnswer
        {
            Right = mistaken > 0 ? Math.Max(0, mistaken - GetWrongBars().Count) : correct,
            Total = mistaken > 0 ? mistaken : total,
            RhythmMistakes = isMixed ? rhythm : 0,
            PitchMistakes = isMixed ? pitch : 0,
            MissedRhythms = missed.Count > 0 ? missed.ToList() : null
        };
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
        var written = DictationSound.Find(_dictation, Notes).ToDictionary(sound => (sound.Bar, sound.Position));
        foreach (var bar in DictationSound.Find(_dictation, _dictation.Bars).GroupBy(sound => sound.Bar).Where(bar => !_bars[bar.Key].IsLocked))
        {
            var wrong = new List<DictationSound>();
            foreach (var sound in bar)
            {
                if (!written.TryGetValue((sound.Bar, sound.Position), out var own) || !own.HasSameRhythm(sound))
                {
                    wrong.Add(sound);
                }
                else if (!own.Matches(sound, _dictation.IsRhythmOnly))
                {
                    pitch++;
                }
            }

            // W dyktandzie melodycznym rytm jest podany, więc brakuje najwyżej wysokości
            if (_dictation.Kind == DictationKind.Melody)
            {
                pitch += wrong.Count;
                continue;
            }

            rhythm += wrong.Count;
            if (wrong.Count > 0 && GetName(wrong[0]) is { } name)
            {
                missed.Add(name);
            }
        }

        return (rhythm, pitch, missed);

        string? GetName(DictationSound sound) => sound.Parts.Count > 1
            ? DictationFeature.Tie.Name
            : RhythmCell.Split(_dictation.Bars[sound.Bar], _dictation.Metre)
                .FirstOrDefault(item => sound.Position >= item.Start && sound.Position < item.End).Cell is { IsBasic: false } cell
                ? cell.Name
                : null;
    }

    public bool IsCorrect => CheckConsequent()?.IsRight ?? (IsComplete && _dictation.IsSame(Notes));

    /// <summary>Numery taktów różniących się od dyktanda, a w następniku tych, które nie spełniają zasad.</summary>
    public IReadOnlyList<int> GetWrongBars()
    {
        if (CheckConsequent() is { } check)
        {
            return check.WrongBars;
        }

        var expected = DictationSound.Find(_dictation, _dictation.Bars);
        var written = DictationSound.Find(_dictation, Notes);
        return Enumerable.Range(0, _bars.Count)
            .Where(bar => !DictationSound.AreSame(GetSounds(expected, bar), GetSounds(written, bar), _dictation.IsRhythmOnly))
            .ToList();

        // Dźwięk przedłużony przez kreskę taktową należy do obu taktów
        static IEnumerable<DictationSound> GetSounds(IEnumerable<DictationSound> sounds, int bar) =>
            sounds.Where(sound => sound.Parts.Any(part => part.Bar == bar));
    }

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
        DictationNote? previous = null;
        var sheet = new List<SheetBar>();
        for (var index = 0; index < _bars.Count; index++)
        {
            var bar = _bars[index];
            var notes = bar.Entries.Select(entry =>
            {
                var current = number++;
                var note = DictationSheet.CreateNote(entry.Note, previous, _dictation.IsRhythmOnly);
                previous = entry.Note;
                return note with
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
            sheet.Add(DictationSheet.CreateBar(_dictation.Bass, notes, _dictation.Metre, index, _bars.Count, _dictation.Upbeat) with
            {
                Index = index,
                Number = _dictation.GetNumber(index),
                Background = wrongBars.Contains(index) || IsOverfull(index) ? wrongBackground
                    : isEditable && Selected is null && index == TargetBar ? activeBackground
                    : null
            });
        }

        return sheet;
    }

    // W samym rytmie wszystkie nuty leżą na jednej linii
    private DictationNote ToWritten(DictationNote note) =>
        note.IsRest ? DictationNote.CreateRest(note.Duration, _dictation.Bass)
        : _dictation.IsRhythmOnly ? DictationSheet.ToMiddleLine(note, _dictation.Bass)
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
        for (var bar = (_chosenBar is null ? _filledBar : null) ?? TargetBar ?? _bars.Count - 1; bar >= 0; bar--)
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

    /// <summary>Nuta samego rytmu, który stoi na środkowej linii.</summary>
    public static DictationNote ToMiddleLine(DictationNote note, bool bass) =>
        DictationNote.Create(bass ? DictationNote.MiddleBass : DictationNote.MiddleTreble, "none", note.Duration, note.IsRest) with { IsTied = note.IsTied };

    /// <param name="previous">Poprzednia nuta, od której może prowadzić łuk.</param>
    public static SheetNote CreateNote(DictationNote note, DictationNote? previous = null, bool rhythmOnly = false) =>
        // Pusty podpis, bo null oznacza nazwę nuty i miejsce na nią
        new(note.Note, Caption: string.Empty, IsRest: note.IsRest,
            IsTiedFromPrevious: previous is { IsTied: true } && previous.CanBeTiedTo(note, rhythmOnly), IsTiedToNext: note.IsTied);

    /// <param name="upbeat">Długość przedtaktu, zobacz <see cref="Dictation.Upbeat"/>.</param>
    public static SheetBar CreateBar(bool bass, IReadOnlyList<SheetNote> notes, Metre metre, int index, int count, int upbeat = 0)
    {
        var missing = Dictation.GetLength(metre, upbeat, index, count) - notes.Sum(note => note.Note.Duration);
        var start = upbeat > 0 && index == 0 ? metre.Length - upbeat : 0;
        return new SheetBar(
            bass, RhythmicGrouping.CreateBar(notes, metre, start), StartsClef: index == 0, index == count - 1 ? SheetBarLine.Final : SheetBarLine.Single)
        {
            FreeSpace = Math.Max(0, missing) * QuarterWidth / RhythmicValue.Quarter
        };
    }

    /// <summary>Gotowy zapis, bez możliwości zmian.</summary>
    /// <param name="offset">Numer pierwszego taktu; null oznacza takty bez numerów.</param>
    public static SheetBarsRow CreateRow(
        Tonality tonality, Metre metre, bool bass, bool isRhythmOnly, IReadOnlyList<IReadOnlyList<DictationNote>> bars, int? offset = null,
        int upbeat = 0)
    {
        DictationNote? previous = null;
        var sheet = new List<SheetBar>();
        foreach (var bar in bars)
        {
            var notes = new List<SheetNote>();
            foreach (var note in bar.Select(note => isRhythmOnly && !note.IsRest ? ToMiddleLine(note, bass) : note))
            {
                notes.Add(CreateNote(note, previous, isRhythmOnly));
                previous = note;
            }

            var index = sheet.Count;
            sheet.Add(CreateBar(bass, notes, metre, index, bars.Count, upbeat) with
            {
                Index = offset + index,
                Number = offset + Dictation.GetNumber(upbeat, index)
            });
        }

        // Na jednej linii znaki tonacji nie obowiązują, inaczej przed nutą stanąłby kasownik
        return new SheetBarsRow(isRhythmOnly ? Tonality.CMajor : tonality, sheet, metre, isRhythmOnly);
    }
}
