using System;
using System.Collections.Generic;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests;

/// <summary>Pisze na pięciolinii tak jak uczeń myszą: stawia nutę w miejscu, a potem dodaje znak.</summary>
internal static class Writer
{
    /// <summary>Wpisuje rozwiązanie zadania.</summary>
    /// <param name="change">Z numeru miejsca i nut do wpisania robi to, co wpisze uczeń, np. z błędem.</param>
    public static BuildAnswer Write(BuildTask task, Func<int, IReadOnlyList<MusicNote>, IReadOnlyList<MusicNote>>? change = null)
    {
        var answer = new BuildAnswer(task);
        Fill(answer, task, change);
        return answer;
    }

    /// <summary>To samo w pustym zapisie, który już jest, np. w próbnym teście.</summary>
    public static void Fill(BuildAnswer answer, BuildTask task, Func<int, IReadOnlyList<MusicNote>, IReadOnlyList<MusicNote>>? change = null)
    {
        SetKey(answer, task.SolutionKey);
        for (var slot = 0; slot < task.Slots.Count; slot++)
        {
            if (task.Slots[slot].Symbol is { } symbol)
            {
                Sign(answer, slot, symbol);
            }

            var needed = GetNeeded(task, slot);
            if (needed.Count == 0)
            {
                continue;
            }

            foreach (var note in change?.Invoke(slot, needed) ?? needed)
            {
                Put(answer, slot, note);
            }
        }
    }

    /// <summary>Nuty, które w tym miejscu musi wpisać uczeń.</summary>
    public static IReadOnlyList<MusicNote> GetNeeded(BuildTask task, int slot) =>
        task.Slots[slot].Notes.Where(note => !task.Slots[slot].Given.Any(note.IsSame)).ToList();

    /// <summary>Dopisuje przy kluczu znaki tonacji, jeden po drugim.</summary>
    public static void SetKey(BuildAnswer answer, Tonality tonality)
    {
        var (count, step) = (tonality.KeySignLetters.Count, tonality.KeySign == "krzyzyk" ? 1 : -1);
        for (var press = 0; press < count && answer.Key.KeySignLetters.Count < count; press++)
        {
            Assert.Null(answer.ChangeKey(step));
        }

        Assert.Equal((tonality.KeySign, count), (answer.Key.KeySign, answer.Key.KeySignLetters.Count));
    }

    /// <summary>Podpisuje akord funkcją.</summary>
    public static void Sign(BuildAnswer answer, int slot, string symbol)
    {
        Assert.Null(answer.Place(slot, 0));
        Assert.Null(answer.SetSymbol(symbol));
        Assert.Equal(symbol, answer.GetSymbol(slot));
    }

    public static void Put(BuildAnswer answer, int slot, MusicNote note)
    {
        Assert.Null(answer.Place(slot, note.Number));
        if (answer.SelectedNote!.ChromaticSign != note.ChromaticSign)
        {
            Assert.Null(answer.SetSign(note.ChromaticSign));
        }

        Assert.True(note.IsSame(answer.SelectedNote), $"Jest {answer.SelectedNote.FullName}, a miało być {note.FullName}");
    }

    /// <summary>Np. „fis1”: nazwa literowa z numerem oktawy, tak jak w podręczniku; oktawa mała bez numeru, a wielka z wielkiej litery.</summary>
    public static string GetName(MusicNote note) => note.OctaveNumber switch
    {
        2 => char.ToUpperInvariant(note.LetterName[0]) + note.LetterName[1..],
        3 => note.LetterName,
        var octave => $"{note.LetterName}{octave - 3}"
    };

    public static string GetNames(IEnumerable<MusicNote> notes) => string.Join(" ", notes.Select(GetName));

    /// <summary>Same litery ze znakami, bez oktawy.</summary>
    public static string GetLetters(IEnumerable<MusicNote> notes) => string.Join(" ", notes.Select(note => note.LetterName));
}
