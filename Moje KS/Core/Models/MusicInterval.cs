using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Odpowiednik KS2 Interwal: liczba stopni, liczba półtonów i symbol wyświetlany jako odpowiedź.</summary>
/// <param name="Column">Kolumna na siatce wyboru interwałów (KS2 lp).</param>
public sealed record MusicInterval(string Name, string Quality, int Degrees, int Semitones, string Symbol, int Column)
{
    public static IReadOnlyList<MusicInterval> All { get; } = new MusicInterval[]
    {
        new("pryma", "czysta", 1, 0, "1", 3),
        new("pryma", "zwiększona", 1, 1, "1<", 4),

        new("sekunda", "zmniejszona", 2, 0, "2>>", 1),
        new("sekunda", "mała", 2, 1, "2>", 2),
        new("sekunda", "wielka", 2, 2, "2", 3),
        new("sekunda", "zwiększona", 2, 3, "2<", 4),

        new("tercja", "zmniejszona", 3, 2, "3>>", 1),
        new("tercja", "mała", 3, 3, "3>", 2),
        new("tercja", "wielka", 3, 4, "3", 3),
        new("tercja", "zwiększona", 3, 5, "3<", 4),

        new("kwarta", "zmniejszona", 4, 4, "4>", 1),
        new("kwarta", "czysta", 4, 5, "4", 2),
        new("kwarta", "zwiększona", 4, 6, "4<", 3),

        new("kwinta", "zmniejszona", 5, 6, "5>", 2),
        new("kwinta", "czysta", 5, 7, "5", 3),
        new("kwinta", "zwiększona", 5, 8, "5<", 4),

        new("seksta", "zmniejszona", 6, 7, "6>>", 1),
        new("seksta", "mała", 6, 8, "6>", 2),
        new("seksta", "wielka", 6, 9, "6", 3),
        new("seksta", "zwiększona", 6, 10, "6<", 4),

        new("septyma", "zmniejszona", 7, 9, "7>", 1),
        new("septyma", "mała", 7, 10, "7", 2),
        new("septyma", "wielka", 7, 11, "7<", 3),
        new("septyma", "zwiększona", 7, 12, "7<<", 4),

        new("oktawa", "zmniejszona", 8, 11, "8>", 2),
        new("oktawa", "czysta", 8, 12, "8", 3),
        new("oktawa", "zwiększona", 8, 13, "8<", 4)
    };

    public string Code => $"{Degrees}_{Semitones}";

    public string FullName => $"{Name} {Quality}";

    /// <summary>
    /// Symbol interwału ze strzałką kierunku od pierwszej nuty do drugiej albo „?”, gdy nie ma takiego interwału
    /// (KS2 Nuta.InterwalDoNuty i Interwal.nazwa_wyswietlana).
    /// </summary>
    /// <param name="showDirection">Bez strzałki, gdy obie nuty brzmią razem.</param>
    public static string DescribeBetween(MusicNote first, MusicNote second, bool showDirection = true) =>
        FindBetween(first, second) is var (interval, direction)
            ? interval.Symbol + (showDirection ? direction : 0) switch { 1 => "↑", -1 => "↓", _ => string.Empty }
            : "?";

    /// <summary>Interwał od pierwszej nuty do drugiej z kierunkiem: 1 w górę, -1 w dół, 0 w prymie. Null, gdy nie ma takiego interwału.</summary>
    public static (MusicInterval Interval, int Direction)? FindBetween(MusicNote first, MusicNote second)
    {
        var steps = second.Number - first.Number;
        var semitones = second.MidiKey - first.MidiKey;
        var direction = steps != 0 ? Math.Sign(steps) : Math.Sign(semitones);
        return All.FirstOrDefault(item => item.Degrees == Math.Abs(steps) + 1 && item.Semitones == semitones * direction) is { } interval
            ? (interval, direction)
            : null;
    }

    /// <summary>
    /// Nuta leżąca o ten interwał wyżej (KS2 Nuta.PrzesunOInterwal) albo null,
    /// gdy wymagałaby więcej niż podwójnego znaku chromatycznego lub wychodziłaby poza skalę programu.
    /// </summary>
    public MusicNote? Above(MusicNote note) => Move(note, 1);

    /// <summary>Nuta leżąca o ten interwał niżej albo null, jak w <see cref="Above"/>.</summary>
    public MusicNote? Below(MusicNote note) => Move(note, -1);

    private MusicNote? Move(MusicNote note, int direction)
    {
        var number = note.Number + direction * (Degrees - 1);
        if (number < 0 || number >= NoteRangeSettings.Notes.Count)
        {
            return null;
        }

        var alteration = note.MidiKey + direction * Semitones - new MusicNote(number).MidiKey;
        var sign = alteration switch
        {
            0 => "none",
            1 => "sharp",
            2 => "double-sharp",
            -1 => "flat",
            -2 => "double-flat",
            _ => null
        };

        return sign is null ? null : new MusicNote(number, sign);
    }
}
