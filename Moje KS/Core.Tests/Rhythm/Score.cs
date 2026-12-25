using System;
using System.Collections.Generic;
using System.Linq;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Tests.Rhythm;

/// <summary>Krótki zapis taktów: „8 8 | 2~ | 4 p4”, gdzie „~” to łuk do następnej nuty, a „a” po wartości oznacza dźwięk o stopień wyższy.</summary>
internal static class Score
{
    public static Metre GetMetre(string name) => Metre.All.First(metre => metre.ToString() == name);

    public static IReadOnlyList<IReadOnlyList<DictationNote>> Read(string text) => text.Split('|')
        .Select(bar => (IReadOnlyList<DictationNote>)bar.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(ReadNote).ToList())
        .ToList();

    private static DictationNote ReadNote(string text)
    {
        var duration = RhythmicValue.Parse(text.TrimEnd('~', 'a'))[0];
        return DictationNote.Create(DictationNote.MiddleTreble + (text.Contains('a') ? 1 : 0), "none", Math.Abs(duration), duration < 0) with
        {
            IsTied = text.EndsWith('~')
        };
    }

    /// <summary>Dyktando o podanych taktach. Przedtakt poznaje się po niepełnym pierwszym takcie.</summary>
    public static Dictation CreateDictation(string metre, string text, bool isRhythmOnly = true, DictationKind kind = DictationKind.MelodyRhythm)
    {
        var bars = Read(text);
        var length = bars[0].Sum(note => note.Duration);
        return new Dictation(kind, Tonality.CMajor, GetMetre(metre), Bass: false, isRhythmOnly, bars)
        {
            Upbeat = length < GetMetre(metre).Length ? length : 0
        };
    }

    /// <summary>Wpisuje takty po kolei, tak jak uczeń.</summary>
    public static DictationAnswer Write(Dictation dictation, string text)
    {
        var answer = DictationAnswer.CreateEmpty(dictation, giveFirstNote: false);
        foreach (var note in Read(text).SelectMany(bar => bar))
        {
            Xunit.Assert.True(answer.Add(note with { IsTied = false }), text);
            if (note.IsTied)
            {
                Xunit.Assert.True(answer.ToggleTie());
            }
        }

        return answer;
    }
}
