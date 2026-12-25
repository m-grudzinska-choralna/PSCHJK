using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;

namespace KsztalcenieSluchu.Models;

public sealed record NoteOctave(int Number, string Name, string NoteName);

public sealed record RhythmicValue(string Name, float ReciprocalLength, float Length)
{
    /// <summary>
    /// Długość ćwierćnuty. W całym programie długości są liczone w jednostkach, z których trzy tworzą sześćdziesięcioczwórkę, więc także
    /// nuta trioli ma długość całkowitą.
    /// </summary>
    public const int Quarter = 48;

    public const int Whole = 4 * Quarter;

    /// <summary>Wszystkie wartości od najdłuższej do najkrótszej.</summary>
    public static IReadOnlyList<RhythmicValue> All { get; } = new RhythmicValue[]
    {
        new("cala_nuta", 1, 1),
        new("polnuta", 2, 0.5f),
        new("cwiercnuta", 4, 0.25f),
        new("osemka", 8, 0.125f),
        new("szesnastka", 16, 1 / 16.0f),
        new("trzydziestodwojka", 32, 1 / 32.0f),
        new("szescdziesiecioczworka", 64, 1 / 64.0f)
    };

    public static IReadOnlyDictionary<string, RhythmicValue> Values { get; } =
        All.ToDictionary(value => value.Name, StringComparer.Ordinal);

    private static readonly IReadOnlyDictionary<int, (RhythmicValue Value, bool IsDotted, bool IsTriplet)> ByDuration = All
        .SelectMany(value => new (RhythmicValue Value, bool IsDotted, bool IsTriplet)[] { (value, false, false), (value, true, false), (value, false, true) })
        .Where(item => !item.IsDotted || item.Value.CanBeDotted)
        .ToDictionary(item => item.Value.GetDuration(item.IsDotted, item.IsTriplet));

    /// <summary>Długość bez kropki.</summary>
    public int Duration => (int)(Whole / ReciprocalLength);

    /// <summary>Liczba chorągiewek, a w grupie rytmicznej belek.</summary>
    public int Flags => Math.Max(0, BitOperations.Log2((uint)ReciprocalLength) - 2);

    /// <summary>Kropka przy sześćdziesięcioczwórce wymagałaby wartości krótszej od niej.</summary>
    public bool CanBeDotted => ReciprocalLength < 64;

    /// <summary>Długość nuty z kropką, która przedłuża ją o połowę, albo w trioli, w której trzy nuty trwają tyle co dwie zwykłe.</summary>
    public int GetDuration(bool isDotted, bool isTriplet) => isDotted ? Duration * 3 / 2 : isTriplet ? Duration * 2 / 3 : Duration;

    /// <summary>Wartość o podanej długości, także z kropką albo w trioli. Null, gdy taką długość zapisuje się kilkoma nutami.</summary>
    public static (RhythmicValue Value, bool IsDotted, bool IsTriplet)? FromDuration(int duration) =>
        ByDuration.TryGetValue(duration, out var found) ? found : null;

    /// <summary>
    /// Długości z zapisu w rodzaju „8. 16”, „8 p8” albo „8t 8t 8t”: p to pauza, a t nuta trioli. Pauzy mają długości ujemne.
    /// Zapamiętany zakres materiału poznaje po tym zapisie grupy rytmiczne, więc nie może się on zmienić.
    /// </summary>
    public static int[] Parse(string codes) => codes.Split(' ').Select(code =>
    {
        var isRest = code[0] == 'p';
        var isDotted = code[^1] == '.';
        var isTriplet = code[^1] == 't';
        var number = int.Parse(code[(isRest ? 1 : 0)..(isDotted || isTriplet ? ^1 : ^0)], CultureInfo.InvariantCulture);
        var duration = All.First(value => (int)value.ReciprocalLength == number).GetDuration(isDotted, isTriplet);
        return isRest ? -duration : duration;
    }).ToArray();

    public static RhythmicValue Get(string name)
    {
        if (Values.TryGetValue(name, out var value))
        {
            return value;
        }

        throw new ArgumentException("Unknown rhythmic value.", nameof(name));
    }
}

public sealed class MusicNote
{
    private static readonly string[] LetterNames = { "c", "d", "e", "f", "g", "a", "h" };
    private static readonly string[] FlatLetterNames = { "ces", "des", "es", "fes", "ges", "as", "b" };
    private static readonly string[] DoubleFlatLetterNames = { "ceses", "deses", "eses", "feses", "geses", "asas", "heses" };
    private static readonly string[] SharpLetterNames = { "cis", "dis", "eis", "fis", "gis", "ais", "his" };
    private static readonly string[] DoubleSharpLetterNames = { "cisis", "disis", "eisis", "fisis", "gisis", "aisis", "hisis" };
    private static readonly int[] SemitonesInLetter = { 0, 2, 4, 5, 7, 9, 11 };
    private static readonly string[] SolmizationNames = { "do", "re", "mi", "fa", "sol", "la", "si" };

    public static IReadOnlyList<NoteOctave> Octaves { get; } =
        new[]
        {
            new NoteOctave(0, "subkontra", "subkontra"),
            new NoteOctave(1, "kontra", "kontra"),
            new NoteOctave(2, "wielka", "wielkie"),
            new NoteOctave(3, "mała", "małe"),
            new NoteOctave(4, "razkreślna", "razkreślne"),
            new NoteOctave(5, "dwukreślna", "dwukreślne"),
            new NoteOctave(6, "trzykreślna", "trzykreślne"),
            new NoteOctave(7, "czterokreślna", "czterokreślne"),
            new NoteOctave(8, "pięciokreślna", "pięciokreślne")
        };

    public int Number { get; }
    public string FullName { get; }
    public string BaseLetterName { get; }
    public string LetterName { get; }
    public string SolmizationName { get; }
    public int OctaveNumber { get; }
    public NoteOctave Octave { get; }
    public string ChromaticSign { get; }
    public string Ks2ChromaticSign { get; }
    public RhythmicValue RhythmicValue { get; }
    public bool IsDotted { get; }

    /// <summary>Jedna z trzech nut trioli.</summary>
    public bool IsTriplet { get; }

    /// <summary>Długość nuty w jednostkach opisanych przy <see cref="RhythmicValue.Quarter"/>.</summary>
    public int Duration => RhythmicValue.GetDuration(IsDotted, IsTriplet);

    public int NumberInOctave { get; }
    public int DistanceToNext { get; }
    public int DistanceToPrevious { get; }

    /// <summary>
    /// Wysokość dźwięku jako numer MIDI (C4 = 60): oktawa o indeksie k zawiera c..h w oktawie Ck,
    /// np. oktawa „razkreślna” (4) zaczyna się od c¹ = C4 = 261,6 Hz.
    /// </summary>
    public int MidiKey { get; }

    public float SignatureSize { get; set; } = 1.1f;
    public string SignatureType { get; set; } = "brak";
    public string? OtherSignature { get; set; }

    public MusicNote(int number, string chromaticSign = "none", string rhythmicValueName = "cala_nuta", bool isDotted = false, bool isTriplet = false)
    {
        if (number < 0 || number >= NoteRangeSettings.Notes.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(number));
        }

        Number = number;
        ChromaticSign = NormalizeChromaticSign(chromaticSign);
        Ks2ChromaticSign = ToKs2ChromaticSign(ChromaticSign);
        RhythmicValue = RhythmicValue.Get(rhythmicValueName);
        if (isDotted && (isTriplet || !RhythmicValue.CanBeDotted))
        {
            throw new ArgumentException("This rhythmic value cannot be dotted.", nameof(isDotted));
        }

        IsDotted = isDotted;
        IsTriplet = isTriplet;

        OctaveNumber = (Number + 5) / 7;
        Octave = Octaves[OctaveNumber];
        NumberInOctave = (Number + 5) % 7;

        var letters = GetLetterSet(Ks2ChromaticSign);
        LetterName = letters[NumberInOctave];
        BaseLetterName = LetterNames[NumberInOctave];
        SolmizationName = SolmizationNames[NumberInOctave];
        FullName = $"{LetterName} {Octave.NoteName}";

        DistanceToNext = NumberInOctave is 2 or 6 ? 1 : 2;
        DistanceToPrevious = NumberInOctave is 0 or 3 ? 1 : 2;

        var alteration = ChromaticSign switch
        {
            "sharp" => 1,
            "flat" => -1,
            "double-sharp" => 2,
            "double-flat" => -2,
            _ => 0
        };
        MidiKey = 12 * (OctaveNumber + 1) + SemitonesInLetter[NumberInOctave] + alteration;
    }

    /// <summary>Ta sama nuta w zapisie: w tym samym miejscu i z tym samym znakiem. Fis i ges brzmią tak samo, ale to różne nuty.</summary>
    public bool IsSame(MusicNote other) => other.Number == Number && other.ChromaticSign == ChromaticSign;

    /// <summary>
    /// Nuta położona o tyle stopni i półtonów dalej albo null, gdy wymagałaby więcej niż podwójnego znaku chromatycznego lub
    /// wychodziłaby poza skalę programu.
    /// </summary>
    /// <param name="steps">Liczba stopni na pięciolinii, ujemna w dół.</param>
    public MusicNote? Move(int steps, int semitones)
    {
        var number = Number + steps;
        if (number < 0 || number >= NoteRangeSettings.Notes.Count)
        {
            return null;
        }

        var sign = (MidiKey + semitones - new MusicNote(number).MidiKey) switch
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

    /// <summary>Ta sama wysokość z inną wartością rytmiczną.</summary>
    public MusicNote WithRhythm(string rhythmicValueName, bool isDotted) => new(Number, ChromaticSign, rhythmicValueName, isDotted);

    public static MusicNote FromDisplayName(string note, string chromaticSign = "none", string rhythmicValueName = "cala_nuta")
    {
        var number = NoteRangeSettings.NoteNumber(note);
        if (number < 0)
        {
            throw new ArgumentException("Unknown note.", nameof(note));
        }

        return new MusicNote(number, chromaticSign, rhythmicValueName);
    }

    private static string[] GetLetterSet(string ks2ChromaticSign)
    {
        return ks2ChromaticSign switch
        {
            "krzyzyk" => SharpLetterNames,
            "bemol" => FlatLetterNames,
            "podwojny_krzyzyk" => DoubleSharpLetterNames,
            "podwojny_bemol" => DoubleFlatLetterNames,
            _ => LetterNames
        };
    }

    private static string NormalizeChromaticSign(string chromaticSign)
    {
        return chromaticSign switch
        {
            "none" or "flat" or "sharp" or "double-flat" or "double-sharp" => chromaticSign,
            "brak" => "none",
            "bemol" => "flat",
            "krzyzyk" => "sharp",
            "podwojny_bemol" => "double-flat",
            "podwojny_krzyzyk" => "double-sharp",
            _ => throw new ArgumentException("Unknown chromatic sign.", nameof(chromaticSign))
        };
    }

    private static string ToKs2ChromaticSign(string chromaticSign)
    {
        return chromaticSign switch
        {
            "flat" => "bemol",
            "sharp" => "krzyzyk",
            "double-flat" => "podwojny_bemol",
            "double-sharp" => "podwojny_krzyzyk",
            _ => "brak"
        };
    }
}