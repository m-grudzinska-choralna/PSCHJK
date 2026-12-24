using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Pytania „rozpoznawanie klawiszy” według KS2 (GeneratorElementow, rodzaj „klawisz”):
/// nuty uporządkowane według klawiszy, bez podwójnych znaków i bez klawiszy spoza zakresu.
/// </summary>
public sealed class KeyQuestionGenerator
{
    private Ks2ScreenNavigator<MusicNote>? _navigator;

    public MusicNote? Current => _navigator?.Current;

    public bool IsAnswerShown => _navigator?.IsAnswerShown ?? false;

    public static bool IsSupportedSign(string chromaticSign) => chromaticSign is "none" or "flat" or "sharp";

    public void Reset(NoteRangeSettings settings, bool sequential)
    {
        var notes = CreateNotes(settings);
        var elements = notes.Select((note, index) => new Ks2Element<MusicNote>("klawisz", index, note, note)).ToList();
        var picker = new Ks2ElementPicker<MusicNote>(elements, (left, right) => Math.Abs(right.Number - left.Number));
        _navigator = notes.Count == 0
            ? null
            : new Ks2ScreenNavigator<MusicNote>(() => picker.PickNext().Element, sequential ? notes : null);
    }

    public void Next(bool showAnswers) => _navigator?.Next(showAnswers);

    public void Previous(bool showAnswers) => _navigator?.Previous(showAnswers);

    internal static List<MusicNote> CreateNotes(NoteRangeSettings settings)
    {
        var from = settings.KeyboardFromNumber;
        var to = settings.KeyboardToNumber;
        return settings.SelectedChromaticSigns
            .Where(IsSupportedSign)
            .SelectMany(sign => Enumerable.Range(from, to - from + 1)
                .Where(number => (sign != "flat" || number > from) && (sign != "sharp" || number < to))
                .Select(number => new MusicNote(number, sign)))
            .OrderBy(note => note.MidiKey)
            .ThenBy(note => note.Number)
            .ToList();
    }
}
