using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Zapis ucznia w zadaniu z poleceniem: wpisywanie, poprawianie i sprawdzanie nut. Metody, które zmieniają zapis, zwracają podpowiedź,
/// gdy zmienić się nie dało, a w innym razie null.
/// </summary>
public sealed class BuildAnswer
{
    private const string WrittenColor = "#1257A8";
    private const string ActiveBackground = "#FFF4D1";
    private const string EmptyBackground = "#F1F6FF";
    private const int MaxKeySigns = 7;
    private const int Octave = 7;

    private static readonly string[] Signs = { "double-flat", "flat", "none", "sharp", "double-sharp" };

    private readonly BuildTask _task;

    // Nuty ucznia w kolejnych miejscach, od najniższej. W jednym miejscu nie ma dwóch nut na tej samej wysokości pięciolinii
    private readonly List<MusicNote>[] _notes;

    // Oceny z ostatniego sprawdzenia. Poprawiona nuta traci kolor, a pozostałe go zachowują
    private readonly Dictionary<(int Slot, int Number, string Sign), bool> _marks = new();
    private (Tonality Key, bool IsRight)? _keyMark;
    private (int Slot, int Number)? _selected;
    private int? _active;

    public BuildAnswer(BuildTask task)
    {
        _task = task;
        _notes = task.Slots.Select(_ => new List<MusicNote>()).ToArray();
        Key = InitialKey;
        _active = FindIncomplete(null);
    }

    /// <summary>Tonacja, której znaki stoją przy kluczu.</summary>
    public Tonality Key { get; private set; }

    private Tonality InitialKey => _task.Signs == BuildSigns.Given ? _task.Tonality : Tonality.CMajor;

    /// <summary>Zaznaczona nuta ucznia.</summary>
    public MusicNote? SelectedNote => _selected is { } selected ? Find(selected) : null;

    /// <summary>Miejsce, w którym stanie następna nuta z klawiatury; null, gdy wszystkie są pełne.</summary>
    public int? ActiveSlot => _active;

    /// <summary>Uczeń wpisał już jakąś nutę.</summary>
    public bool HasNotes => _notes.Any(notes => notes.Count > 0);

    public bool IsStarted => HasNotes || Key != InitialKey;

    /// <summary>Tyle nut trzeba jeszcze wpisać.</summary>
    public int MissingCount => _notes.Select((notes, slot) => Math.Max(0, _task.Slots[slot].NeededCount - notes.Count)).Sum();

    /// <summary>Nuty kolejnych miejsc razem z podanymi, od najniższej.</summary>
    public IReadOnlyList<IReadOnlyList<MusicNote>> Notes => Enumerable.Range(0, _notes.Length).Select(GetNotes).ToList();

    /// <summary>Stawia nutę na podanej linii albo polu. W pełnym miejscu przestawia zaznaczoną.</summary>
    public string? Place(int slot, int number)
    {
        if (slot < 0 || slot >= _notes.Length || !_task.Slots[slot].IsEditable)
        {
            return "Tu wszystko jest już podane.";
        }

        number = Math.Clamp(number, _task.Range.From, _task.Range.To);
        var notes = _notes[slot];
        if (_task.Slots[slot].Given.Any(note => note.Number == number))
        {
            return "Ta nuta jest podana, więc zostaje na swoim miejscu.";
        }

        if (notes.Any(note => note.Number == number))
        {
            _selected = (slot, number);
            return null;
        }

        if (notes.Count >= _task.Slots[slot].Capacity)
        {
            var moved = _selected is { } selected && selected.Slot == slot ? selected.Number : notes.Count == 1 ? notes[0].Number : (int?)null;
            if (moved is null)
            {
                return "Wszystkie nuty już tu są. Kliknij tę, którą chcesz przestawić.";
            }

            notes.RemoveAll(note => note.Number == moved);
        }

        Put(slot, new MusicNote(number, GetSignInForce(slot, number)));
        return null;
    }

    /// <summary>
    /// Litera z klawiatury: najbliższy dźwięk o tej nazwie. Gdy nie ma już pustych miejsc, zmienia zaznaczoną nutę, a ta sama litera
    /// przenosi ją kolejno do wszystkich oktaw.
    /// </summary>
    public string? Enter(char letter)
    {
        if ((FindIncomplete(_active) ?? _selected?.Slot) is not { } slot)
        {
            return "Wszystkie nuty już są. Kliknij „Sprawdź” albo popraw wybraną nutę.";
        }

        var (from, to) = _task.Range;
        var previous = (_selected is { } selected && selected.Slot == slot ? SelectedNote : null)
            ?? GetNotes(slot).FirstOrDefault()
            ?? Enumerable.Range(0, slot).Reverse().SelectMany(GetNotes).FirstOrDefault();
        var start = previous?.Number ?? (from + to) / 2;
        var numbers = Enumerable.Range(from, to - from + 1)
            .Where(number => new MusicNote(number).BaseLetterName[0] == letter && GetNotes(slot).All(note => note.Number != number));
        if (_notes[slot].Count == _task.Slots[slot].Capacity && previous?.BaseLetterName[0] == letter)
        {
            // Następna oktawa w jedną stronę, a za ostatnią pierwsza z drugiej strony
            var step = _task.Direction > 0 ? 1 : -1;
            return Place(slot, numbers.OrderBy(number => Math.Sign(number - start) != step).ThenBy(number => number * step).First());
        }

        return Place(slot, numbers
            .OrderBy(number => Math.Sign(number - start) == -_task.Direction)
            .ThenBy(number => Math.Abs(number - start))
            .ThenByDescending(number => number)
            .First());
    }

    /// <summary>Dodaje znak do zaznaczonej nuty, a znak, który już przy niej stoi, usuwa.</summary>
    public string? SetSign(string sign)
    {
        if (FindTarget() is not { } target || Find(target) is not { } note)
        {
            return HasNotes ? "Najpierw kliknij nutę, a potem znak." : "Najpierw postaw nutę, a potem dodaj przy niej znak.";
        }

        var inForce = GetSignInForce(target.Slot, target.Number);
        if (note.ChromaticSign == sign)
        {
            if (sign == inForce)
            {
                return sign != GetKeySign(Key, target.Number) ? "Ten znak obowiązuje już od poprzedniej nuty."
                    : sign == "none" ? "Ta nuta nie ma znaku, więc kasownik nic tu nie zmieni."
                    : "Ten znak stoi już przy kluczu.";
            }

            sign = inForce;
        }

        Replace(target, new MusicNote(target.Number, sign));
        return null;
    }

    /// <summary>Przesuwa zaznaczoną nutę o stopień; na nowym miejscu ma ona znak z klucza.</summary>
    public string? Move(int step)
    {
        if (FindTarget() is not { } target)
        {
            return ExplainNoTarget();
        }

        var number = target.Number + step;
        while (GetNotes(target.Slot).Any(note => note.Number == number))
        {
            number += step;
        }

        if (number < _task.Range.From || number > _task.Range.To)
        {
            return "Dalej nie ma już miejsca na nutę.";
        }

        Replace(target, new MusicNote(number, GetSignInForce(target.Slot, number)));
        return null;
    }

    private string ExplainNoTarget() => HasNotes ? "Najpierw kliknij nutę, którą chcesz zmienić." : "Najpierw postaw nutę na pięciolinii.";

    /// <summary>Podwyższa albo obniża zaznaczoną nutę o półton, bez zmiany miejsca.</summary>
    public string? ChangeSign(int step)
    {
        if (FindTarget() is not { } target || Find(target) is not { } note)
        {
            return ExplainNoTarget();
        }

        var index = Array.IndexOf(Signs, note.ChromaticSign) + step;
        var margin = _task.HasDoubleSigns ? 0 : 1;
        if (index < margin || index >= Signs.Length - margin)
        {
            return margin > 0 ? "Podwójne znaki nie są tu potrzebne." : "Dalej nie ma już znaków.";
        }

        Replace(target, new MusicNote(note.Number, Signs[index]));
        return null;
    }

    /// <summary>Dopisuje przy kluczu następny krzyżyk (1) albo bemol (-1). Najpierw znikają znaki przeciwne.</summary>
    public string? ChangeKey(int step)
    {
        var count = CountSigns(Key) + step;
        if (Math.Abs(count) > MaxKeySigns)
        {
            return "Przy kluczu nie ma więcej niż siedmiu znaków.";
        }

        var next = FindKey(count);
        foreach (var notes in _notes)
        {
            for (var index = 0; index < notes.Count; index++)
            {
                // Nuta bez własnego znaku słucha się klucza
                var note = notes[index];
                if (note.ChromaticSign == GetKeySign(Key, note.Number))
                {
                    notes[index] = new MusicNote(note.Number, GetKeySign(next, note.Number));
                }
            }
        }

        Key = next;
        _selected = null;
        return null;
    }

    /// <summary>Usuwa zaznaczoną nutę, a bez zaznaczenia ostatnią.</summary>
    public void Remove()
    {
        var target = _selected;
        if (target is null && Array.FindLastIndex(_notes, notes => notes.Count > 0) is >= 0 and var last)
        {
            target = (last, _notes[last][^1].Number);
        }

        if (target is { } removed)
        {
            _notes[removed.Slot].RemoveAll(note => note.Number == removed.Number);
            _selected = null;
            _active = removed.Slot;
        }
    }

    public void Clear()
    {
        foreach (var notes in _notes)
        {
            notes.Clear();
        }

        Key = InitialKey;
        _marks.Clear();
        _keyMark = null;
        _selected = null;
        _active = FindIncomplete(null);
    }

    public void Deselect() => _selected = null;

    /// <summary>Zaznacza następną (1) albo poprzednią (-1) nutę ucznia.</summary>
    public void MoveSelection(int step)
    {
        var all = _notes.SelectMany((notes, slot) => notes.Select(note => (Slot: slot, note.Number))).ToList();
        if (all.Count == 0)
        {
            return;
        }

        var index = _selected is { } selected ? all.IndexOf(selected) + step : step > 0 ? 0 : all.Count - 1;
        _selected = all[Math.Clamp(index, 0, all.Count - 1)];
    }

    /// <summary>Porównuje zapis z rozwiązaniem. Tam, gdzie wolno wybrać oktawę, liczy się ta, do której zapis pasuje najlepiej.</summary>
    public BuildCheck Check()
    {
        var shifts = _task.Octaves == BuildOctaves.Exact ? new[] { 0 } : new[] { 0, -Octave, Octave, -2 * Octave, 2 * Octave };
        var common = _task.Octaves == BuildOctaves.AnyTogether ? FindShift(Enumerable.Range(0, _notes.Length)) : (int?)null;
        var slots = _task.Slots.Select((slot, index) =>
        {
            var shift = common ?? FindShift(new[] { index });
            var allowed = Shift(slot.Notes.Concat(slot.Optional), shift);
            return new BuildSlotCheck(
                Shift(slot.Notes, shift), GetNotes(index), _notes[index].Where(note => !allowed.Any(note.IsSame)).ToList());
        }).ToList();
        var isKeyRight = _task.Signs != BuildSigns.AtClef || CountSigns(Key) == CountSigns(_task.Tonality);

        _marks.Clear();
        for (var slot = 0; slot < slots.Count; slot++)
        {
            foreach (var note in _notes[slot])
            {
                _marks[(slot, note.Number, note.ChromaticSign)] = !slots[slot].Wrong.Contains(note);
            }
        }

        _keyMark = _task.Signs == BuildSigns.AtClef ? (Key, isKeyRight) : null;
        _selected = null;
        return new BuildCheck(isKeyRight, slots);

        // Najwięcej dobrych nut, a gdy żadna nie pasuje, oktawa najbliższa zapisowi
        int FindShift(IEnumerable<int> indexes)
        {
            var written = indexes.Where(index => _notes[index].Count > 0).ToList();
            return shifts
                .OrderByDescending(shift => written.Sum(index =>
                {
                    var allowed = Shift(_task.Slots[index].Notes.Concat(_task.Slots[index].Optional), shift);
                    return _notes[index].Count(note => allowed.Any(note.IsSame));
                }))
                .ThenBy(shift => written.Sum(index =>
                    Math.Abs(_notes[index].Average(note => note.Number) - _task.Slots[index].Notes.Average(note => note.Number) - shift)))
                .First();
        }
    }

    private static List<MusicNote> Shift(IEnumerable<MusicNote> notes, int shift) => notes
        .Where(note => note.Number + shift >= 0 && note.Number + shift < NoteRangeSettings.Notes.Count)
        .Select(note => new MusicNote(note.Number + shift, note.ChromaticSign))
        .ToList();

    /// <param name="isEditable">Pokazuje miejsca do pisania i zaznaczenie.</param>
    public IReadOnlyList<SheetRow> CreateRows(bool isEditable)
    {
        var slots = _task.Slots.Select((slot, index) =>
        {
            var notes = slot.Given.Select(note => new SheetNote(note))
                .Concat(_notes[index].Select(note => new SheetNote(
                    note,
                    Color: _marks.TryGetValue((index, note.Number, note.ChromaticSign), out var isRight)
                        ? isRight ? EarSheet.Right : EarSheet.Wrong
                        : WrittenColor,
                    IsActive: isEditable && _selected == (index, note.Number))))
                .OrderBy(note => note.Note.Number)
                .ToList();
            return new SheetSlot(notes, _task.SlotWidth, slot.Caption)
            {
                Index = isEditable && slot.IsEditable ? index : null,
                Background = !isEditable || !slot.IsEditable ? null : index == _active ? ActiveBackground : EmptyBackground,
                EndLine = slot.EndLine
            };
        }).ToList();
        var keyColor = _keyMark is { } mark && mark.Key == Key ? mark.IsRight ? EarSheet.Right : EarSheet.Wrong
            : _task.Signs == BuildSigns.AtClef ? WrittenColor
            : null;
        return _task.CreateRows(Key, slots, keyColor);
    }

    private IReadOnlyList<MusicNote> GetNotes(int slot) =>
        _task.Slots[slot].Given.Concat(_notes[slot]).OrderBy(note => note.Number).ToList();

    private void Put(int slot, MusicNote note)
    {
        _notes[slot].Add(note);
        _notes[slot].Sort((left, right) => left.Number.CompareTo(right.Number));
        _selected = (slot, note.Number);
        _active = _notes[slot].Count < _task.Slots[slot].NeededCount ? slot : FindIncomplete(null);
    }

    private void Replace((int Slot, int Number) target, MusicNote note)
    {
        _notes[target.Slot].RemoveAll(item => item.Number == target.Number);
        Put(target.Slot, note);
    }

    // Jedyną nutę można poprawiać bez zaznaczania
    private (int Slot, int Number)? FindTarget() => _selected ?? (_notes.Sum(notes => notes.Count) == 1
        ? _notes.Select((notes, slot) => (slot, notes)).Where(item => item.notes.Count == 1).Select(item => (item.slot, item.notes[0].Number)).Single()
        : null);

    private MusicNote? Find((int Slot, int Number) target) => _notes[target.Slot].Find(note => note.Number == target.Number);

    /// <summary>Pierwsze niepełne miejsce, od podanego począwszy.</summary>
    private int? FindIncomplete(int? first) => Enumerable.Range(0, _notes.Length)
        .OrderBy(slot => slot < (first ?? 0))
        .Where(slot => _notes[slot].Count < _task.Slots[slot].NeededCount)
        .Select(slot => (int?)slot)
        .FirstOrDefault();

    // Znak obowiązujący w tym miejscu: z klucza albo od wcześniejszej nuty tego samego taktu
    private string GetSignInForce(int slot, int number)
    {
        for (var index = slot - 1; index >= 0 && _task.Slots[index].EndLine == SheetBarLine.None; index--)
        {
            if (GetNotes(index).FirstOrDefault(note => note.Number == number) is { } earlier)
            {
                return earlier.ChromaticSign;
            }
        }

        return GetKeySign(Key, number);
    }

    private static string GetKeySign(Tonality key, int number) => new MusicNote(number, key.KeySignFor(new MusicNote(number))).ChromaticSign;

    /// <summary>Liczba krzyżyków, a dla bemoli liczba ujemna.</summary>
    private static int CountSigns(Tonality key) => key.KeySign == "krzyzyk" ? key.KeySignLetters.Count : -key.KeySignLetters.Count;

    private static Tonality FindKey(int signs) => Tonality.All.First(key => key.IsMajor && CountSigns(key) == signs);
}
