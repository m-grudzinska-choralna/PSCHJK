using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Odpowiednik KS2 Tonacja: nazwa, znaki przykluczowe i gamy w poszczególnych odmianach.</summary>
public sealed class Tonality
{
    private static readonly string[] SharpMajor = { "G-dur", "D-dur", "A-dur", "E-dur", "H-dur", "Fis-dur", "Cis-dur" };
    private static readonly string[] FlatMajor = { "F-dur", "B-dur", "Es-dur", "As-dur", "Des-dur", "Ges-dur", "Ces-dur" };
    private static readonly string[] SharpMinor = { "e-moll", "h-moll", "fis-moll", "cis-moll", "gis-moll", "dis-moll", "ais-moll" };
    private static readonly string[] FlatMinor = { "d-moll", "g-moll", "c-moll", "f-moll", "b-moll", "es-moll", "as-moll" };

    private static readonly string[] SharpOrder = { "f", "c", "g", "d", "a", "e", "h" };
    private static readonly string[] FlatOrder = { "h", "e", "a", "d", "g", "c", "f" };

    /// <summary>Tyle najwięcej znaków może stać przy kluczu.</summary>
    public const int MaxKeySigns = 7;

    /// <summary>Wszystkie tonacje w kolejności listy KS2: najpierw durowe, potem molowe, od siedmiu bemoli do siedmiu krzyżyków.</summary>
    public static IReadOnlyList<Tonality> All { get; } =
        CreateGroup(FlatMajor, "C-dur", SharpMajor).Concat(CreateGroup(FlatMinor, "a-moll", SharpMinor)).ToList();

    public static Tonality CMajor { get; } = All.First(tonality => tonality.Name == "C-dur");

    private readonly MusicNote _tonic;

    private Tonality(string name, string keySign, int keySignCount)
    {
        Name = name;
        KeySign = keySign;
        KeySignLetters = (keySign == "krzyzyk" ? SharpOrder : FlatOrder).Take(keySignCount).ToList();
        IsMajor = name.EndsWith("-dur", StringComparison.Ordinal);
        _tonic = FindNote(name.Split('-')[0].ToLowerInvariant(), octave: 3);
    }

    public string Name { get; }
    public bool IsMajor { get; }

    /// <summary>Znak przykluczowy w nazewnictwie KS2: krzyzyk, bemol albo brak.</summary>
    public string KeySign { get; }

    /// <summary>Litery nut ze znakiem przykluczowym, w kolejności zapisu.</summary>
    public IReadOnlyList<string> KeySignLetters { get; }

    /// <summary>Tonacja równoległa: ma te same znaki przykluczowe i przeciwny tryb.</summary>
    public Tonality Relative => All.First(tonality =>
        tonality.IsMajor != IsMajor && tonality.KeySign == KeySign && tonality.KeySignLetters.Count == KeySignLetters.Count);

    public string KeySignFor(MusicNote note) => KeySignLetters.Contains(note.BaseLetterName) ? KeySign : "brak";

    public override string ToString() => Name;

    /// <summary>Gama od toniki. W kluczu wiolinowym zaczyna się w oktawie małej lub razkreślnej, w basowym w wielkiej lub małej.</summary>
    public IReadOnlyList<MusicNote> CreateScale(ScaleVariant variant, bool bass)
    {
        var octave = bass
            ? _tonic.NumberInOctave >= 4 ? 2 : 3
            : _tonic.NumberInOctave >= 5 ? 3 : 4;
        return CreateScale(variant, octave);
    }

    internal IReadOnlyList<MusicNote> CreateScale(ScaleVariant variant, int octave)
    {
        var note = new MusicNote(_tonic.Number + (octave - _tonic.OctaveNumber) * 7, _tonic.ChromaticSign);
        var notes = new List<MusicNote> { note };
        foreach (var semitones in GetSteps(variant))
        {
            var natural = new MusicNote(note.Number + Math.Sign(semitones));
            note = new MusicNote(natural.Number, ToSign(note.MidiKey + semitones - natural.MidiKey));
            notes.Add(note);
        }

        return notes;
    }

    // KS2 schemat_gamy_*: kolejne odległości w półtonach
    private int[] GetSteps(ScaleVariant variant) => (IsMajor, variant) switch
    {
        (true, ScaleVariant.Natural) => new[] { 2, 2, 1, 2, 2, 2, 1 },
        (true, ScaleVariant.Harmonic) => new[] { 2, 2, 1, 2, 1, 3, 1 },
        (false, ScaleVariant.Natural) => new[] { 2, 1, 2, 2, 1, 2, 2 },
        (false, ScaleVariant.Harmonic) => new[] { 2, 1, 2, 2, 1, 3, 1 },
        (false, ScaleVariant.Dorian) => new[] { 2, 1, 2, 2, 2, 2, 1 },
        (false, ScaleVariant.Melodic) => new[] { 2, 1, 2, 2, 2, 2, 1, -2, -2, -1, -2, -2, -1, -2 },
        _ => throw new ArgumentOutOfRangeException(nameof(variant))
    };

    private static string ToSign(int semitones) => semitones switch
    {
        0 => "none",
        1 => "sharp",
        2 => "double-sharp",
        -1 => "flat",
        -2 => "double-flat",
        _ => throw new ArgumentOutOfRangeException(nameof(semitones))
    };

    private static MusicNote FindNote(string letterName, int octave) =>
        Enumerable.Range(octave * 7 - 5, 7)
            .SelectMany(number => new[] { "none", "flat", "sharp" }.Select(sign => new MusicNote(number, sign)))
            .First(note => note.LetterName == letterName);

    private static IEnumerable<Tonality> CreateGroup(string[] flats, string natural, string[] sharps) =>
        flats.Select((name, index) => new Tonality(name, "bemol", index + 1)).Reverse()
            .Append(new Tonality(natural, "brak", 0))
            .Concat(sharps.Select((name, index) => new Tonality(name, "krzyzyk", index + 1)));
}

public enum ScaleVariant
{
    Natural,
    Harmonic,
    Dorian,
    Melodic
}
