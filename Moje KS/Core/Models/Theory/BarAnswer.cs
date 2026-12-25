using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Wynik sprawdzenia zadania z taktami.</summary>
/// <param name="Right">Ile miejsc jest dobrze z <paramref name="Total"/>.</param>
/// <param name="Advice">Wyjaśnienie pierwszej pomyłki; puste, gdy wszystko jest dobrze.</param>
public sealed record BarCheck(int Right, int Total, string Advice)
{
    public bool IsRight => Right == Total;
}

/// <summary>Zapis ucznia w zadaniu z taktami.</summary>
public sealed class BarAnswer
{
    private const string Written = "#1257A8";
    private const string RightColor = "#1F7A3D";
    private const string WrongColor = "#D32F2F";

    private readonly BarTask _task;

    // Nuty, za którymi stoi kreska albo od których idzie belka
    private readonly HashSet<int> _marks;
    private readonly Dictionary<int, int> _values = new();

    public BarAnswer(BarTask task)
    {
        _task = task;
        _marks = task.Joined.ToHashSet();
        Selected = FindEmpty();
    }

    /// <summary>Miejsce, do którego trafi wybrana wartość; null, gdy żadne nie jest zaznaczone.</summary>
    public int? Selected { get; private set; }

    /// <summary>Uczeń już coś zmienił.</summary>
    public bool IsStarted => _values.Count > 0 || !_marks.SetEquals(_task.Joined);

    /// <summary>Ile wartości trzeba jeszcze dopisać.</summary>
    public int MissingCount => _task.Blanks.Count - _values.Count;

    private int? FindEmpty() => _task.Blanks.Where(blank => !_values.ContainsKey(blank)).Select(blank => (int?)blank).FirstOrDefault();

    /// <summary>Stawia albo usuwa kreskę lub belkę.</summary>
    public void Toggle(int gap)
    {
        if (_task.Gaps.Contains(gap) && !_marks.Remove(gap))
        {
            _marks.Add(gap);
        }
    }

    /// <summary>Wybiera miejsce na wartość. Kliknięcie w wybrane zostawia je wybrane.</summary>
    public void Select(int? blank)
    {
        if (blank is { } index && _task.Blanks.Contains(index))
        {
            Selected = index;
        }
    }

    public void MoveSelection(int step)
    {
        var index = _task.Blanks.ToList().IndexOf(Selected ?? -1);
        if (_task.Blanks.Count > 0)
        {
            Selected = _task.Blanks[Math.Clamp(index < 0 ? step > 0 ? 0 : _task.Blanks.Count - 1 : index + step, 0, _task.Blanks.Count - 1)];
        }
    }

    /// <summary>Wpisuje wartość w wybrane miejsce i przechodzi do następnego pustego.</summary>
    /// <param name="value">Długość, ujemna dla pauzy.</param>
    public void SetValue(int value)
    {
        if (Selected is { } blank)
        {
            _values[blank] = value;
            Selected = FindEmpty() ?? blank;
        }
    }

    public void Clear()
    {
        _values.Clear();
        _marks.Clear();
        _marks.UnionWith(_task.Joined);
        Selected = FindEmpty();
    }

    /// <summary>Wpisuje dobre rozwiązanie.</summary>
    internal void Solve()
    {
        _marks.Clear();
        _marks.UnionWith(_task.Kind switch
        {
            BarTaskKind.Lines => _task.BarEnds,
            BarTaskKind.Beams => BarRules.FindBeams(_task.Bars, _task.Metre),
            _ => Array.Empty<int>()
        });
        foreach (var blank in _task.Blanks)
        {
            _values[blank] = GetExpected(blank);
        }

        Selected = null;
    }

    private int GetExpected(int blank) => _task.Notes[blank] is { IsRest: true } rest ? -rest.Duration : _task.Notes[blank].Duration;

    // ---- Sprawdzanie ----

    public BarCheck Check() => _task.Kind switch
    {
        BarTaskKind.Lines => CheckLines(),
        BarTaskKind.Beams => CheckBeams(),
        _ => CheckValues()
    };

    private BarCheck CheckLines()
    {
        var expected = _task.BarEnds;
        return new BarCheck(expected.Count(_marks.Contains), expected.Union(_marks).Count(), ExplainLength(SplitByLines()));
    }

    /// <summary>Długości taktów, które wychodzą z kresek ucznia.</summary>
    private IEnumerable<int> SplitByLines()
    {
        var length = 0;
        for (var index = 0; index < _task.Notes.Count; index++)
        {
            length += _task.Notes[index].Duration;
            if (_marks.Contains(index) || index == _task.Notes.Count - 1)
            {
                yield return length;
                length = 0;
            }
        }
    }

    private string ExplainLength(IEnumerable<int> lengths) => lengths
        .Select((length, index) => (Length: length, Number: index + 1))
        .Where(bar => bar.Length != _task.Metre.Length)
        .Select(bar => $"Takt {bar.Number} trwa {BarRules.Compare(bar.Length, _task.Metre)}.")
        .FirstOrDefault(string.Empty);

    /// <summary>Oceny wszystkich miejsc między nutami; na granicy taktu nie ma czego oceniać.</summary>
    private IReadOnlyList<(int Index, int Bar, BeamMistake Mistake)> FindBeamMistakes(ISet<int> marks)
    {
        var result = new List<(int, int, BeamMistake)>();
        var start = 0;
        for (var bar = 0; bar < _task.Bars.Count; bar++)
        {
            var first = start;

            // Belki trioli rysują się same
            var beams = BarRules.FindBeams(new[] { _task.Bars[bar] }, _task.Metre).Where(index => _task.Bars[bar][index].Note.IsTriplet).ToHashSet();
            result.AddRange(BarRules.CheckBeams(_task.Bars[bar], _task.Metre, index => beams.Contains(index) || marks.Contains(first + index))
                .Select((mistake, index) => (first + index, bar, mistake)).Where(item => item.mistake != BeamMistake.None));
            start += _task.Bars[bar].Count;
        }

        return result;
    }

    private BarCheck CheckBeams()
    {
        var wrong = FindBeamMistakes(_marks);

        // To, co od początku było dobrze i takie zostało, nie jest zasługą ucznia
        var total = FindBeamMistakes(_task.Joined.ToHashSet()).Select(item => item.Index).Union(wrong.Select(item => item.Index)).Count();
        var group = _task.Metre.Unit == 4 ? "miary" : "grupy";
        return new BarCheck(total - wrong.Count, total, wrong.Count == 0 ? string.Empty : $"Takt {wrong[0].Bar + 1}: " + wrong[0].Mistake switch
        {
            BeamMistake.Separated => $"nuty jednej {group} mają wspólną belkę. Połącz je.",
            BeamMistake.AcrossMiddle => "belka nie może przechodzić przez środek taktu. Rozdziel ją.",
            _ => $"belka łączy nuty z dwóch różnych {(_task.Metre.Unit == 4 ? "miar" : "grup")}. Rozdziel je."
        });
    }

    private BarCheck CheckValues() => new(
        _task.Blanks.Count(IsRight), _task.Blanks.Count,
        ExplainLength(GetBars().Select(bar => bar.Sum(item => item.Note?.Duration ?? 0)).ToList()));

    private bool IsRight(int blank) => _values.TryGetValue(blank, out var value) && value == GetExpected(blank);

    /// <summary>Takty z wartościami ucznia; brakująca ma null.</summary>
    private IEnumerable<IReadOnlyList<(int Index, DictationNote? Note)>> GetBars()
    {
        var start = 0;
        foreach (var bar in _task.Bars)
        {
            var first = start;
            yield return bar.Select((note, index) => (first + index,
                !_task.Blanks.Contains(first + index) ? note
                : _values.TryGetValue(first + index, out var value) ? CreateNote(value)
                : (DictationNote?)null)).ToList();
            start += bar.Count;
        }
    }

    private static DictationNote CreateNote(int value) =>
        value < 0 ? DictationNote.CreateRest(-value, bass: false) : DictationNote.Create(DictationNote.MiddleTreble, "none", value);

    // ---- Rysowanie ----

    /// <param name="isMarked">Widać, co jest dobrze, a co źle.</param>
    public IReadOnlyList<SheetRow> CreateRows(bool isEditable, bool isMarked)
    {
        var bars = _task.Kind switch
        {
            BarTaskKind.Lines => CreateLineBars(isEditable, isMarked),
            BarTaskKind.Beams => CreateBeamBars(isEditable, isMarked),
            _ => CreateValueBars(isEditable, isMarked)
        };
        return new SheetRow[] { new SheetBarsRow(Tonality.CMajor, bars, _task.Metre, IsRhythmOnly: true) };
    }

    private static IReadOnlyList<SheetBar> CreateBars(IReadOnlyList<IReadOnlyList<SheetNote>> bars) => bars
        .Select((notes, index) => new SheetBar(false, notes, StartsClef: index == 0, index == bars.Count - 1 ? SheetBarLine.Final : SheetBarLine.Single))
        .ToList();

    // Cały rytm jest jednym długim taktem, a kreski ucznia stoją między nutami
    private IReadOnlyList<SheetBar> CreateLineBars(bool isEditable, bool isMarked)
    {
        var gaps = _task.Gaps.ToHashSet();
        var ends = _task.BarEnds;
        return CreateBars(new[]
        {
            _task.Bars.SelectMany(bar => BarRules.Group(bar, _task.Metre)).Select((note, index) => !gaps.Contains(index) ? note : note with
            {
                Gap = new SheetGap(isEditable ? index : null, SheetGapKind.Line, _marks.Contains(index))
                {
                    Color = !isMarked ? Written : ends.Contains(index) ? RightColor : WrongColor
                }
            }).ToList()
        });
    }

    private IReadOnlyList<SheetBar> CreateBeamBars(bool isEditable, bool isMarked)
    {
        var gaps = _task.Gaps.ToHashSet();
        var wrong = isMarked ? FindBeamMistakes(_marks).Select(item => item.Index).ToHashSet() : new HashSet<int>();
        var bars = new List<IReadOnlyList<SheetNote>>();
        var start = 0;
        foreach (var bar in _task.Bars)
        {
            var first = start;
            bars.Add(BarRules.Group(bar, _task.Metre).Select((note, index) => !gaps.Contains(first + index) ? note : note with
            {
                BeamsToNext = !_marks.Contains(first + index) ? 0
                    : note.BeamsToNext > 0 ? note.BeamsToNext
                    : Math.Min(note.Note.RhythmicValue.Flags, bar[index + 1].Note.RhythmicValue.Flags),
                Gap = new SheetGap(isEditable ? first + index : null, SheetGapKind.Beam, _marks.Contains(first + index)) { IsWrong = wrong.Contains(first + index) }
            }).ToList());
            start += bar.Count;
        }

        return CreateBars(bars);
    }

    private IReadOnlyList<SheetBar> CreateValueBars(bool isEditable, bool isMarked) => CreateBars(GetBars().Select(bar =>
    {
        // Puste miejsce trwa tyle, ile brakująca wartość, żeby belki reszty taktu były dobre
        var grouped = BarRules.Group(bar.Select(item => item.Note ?? DictationNote.CreateRest(_task.Notes[item.Index].Duration, bass: false)), _task.Metre);
        return (IReadOnlyList<SheetNote>)grouped.Select((note, index) => !_task.Blanks.Contains(bar[index].Index) ? note : note with
        {
            Index = isEditable ? bar[index].Index : null,
            IsActive = isEditable && bar[index].Index == Selected,
            IsBlank = bar[index].Note is null,
            Color = !isMarked ? Written : IsRight(bar[index].Index) ? RightColor : WrongColor
        }).ToList();
    }).ToList());
}
