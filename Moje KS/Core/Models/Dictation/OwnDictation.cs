using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Dyktando nauczyciela, wczytane z programu do nut. Zapisuje się w przeglądarce i mieści w linku dla uczniów.</summary>
public sealed record OwnDictation(string Title, Tonality Tonality, Metre Metre, bool Bass, IReadOnlyList<IReadOnlyList<DictationNote>> Bars)
{
    /// <summary>Dłuższego nikt nie zapisze po kilku odsłuchaniach.</summary>
    public const int MaxBars = 16;

    public const int MaxTitle = 60;

    public const double SlowestTempo = 40;
    public const double FastestTempo = 120;

    private const int MinSounds = 2;

    /// <summary>Same uderzenia, bez wysokości.</summary>
    public bool IsRhythmOnly { get; init; }

    public int Upbeat { get; init; }

    /// <summary>Tempo z pliku, w ćwierćnutach na minutę.</summary>
    public double? Tempo { get; init; }

    /// <summary>Najniższa i najwyższa nuta, którą uczeń może wpisać w każdym kluczu.</summary>
    public static (int From, int To) GetRange(bool bass) => bass ? (5, 26) : (18, 40);

    /// <summary>Np. „e-moll · 3/4 · 8 taktów z przedtaktem · klucz basowy”.</summary>
    public string Description => string.Join(" · ", new[]
    {
        IsRhythmOnly ? "sam rytm" : Tonality.Name,
        Metre.ToString(),
        PolishText.Count(NumberedBars, "takt", "takty", "taktów") + (Upbeat > 0 ? " z przedtaktem" : string.Empty),
        Bass ? "klucz basowy" : null
    }.OfType<string>());

    // Przedtaktu się nie liczy
    private int NumberedBars => Upbeat > 0 ? Bars.Count - 1 : Bars.Count;

    public bool HasTies => Bars.Any(bar => bar.Any(note => note.IsTied));

    /// <summary>Numery nut, które są w melodii.</summary>
    public (int From, int To) Range
    {
        get
        {
            var numbers = Bars.SelectMany(bar => bar).Where(note => !note.IsRest).Select(note => note.Note.Number).ToList();
            return (numbers.Min(), numbers.Max());
        }
    }

    /// <summary>Czy takty mają właściwe długości, a nuty da się zapisać i zagrać.</summary>
    public bool IsValid => NumberedBars is >= 1 and <= MaxBars
        && Upbeat >= 0 && Upbeat < Metre.Length
        && Bars.Select((bar, index) => bar.Count > 0 && bar.Sum(note => note.Duration) == Dictation.GetLength(Metre, Upbeat, index, Bars.Count)).All(isFull => isFull)
        && Bars.SelectMany(bar => bar).Where(note => !note.IsRest).All(IsPlayable)
        && Bars.SelectMany(bar => bar).Count(note => !note.IsRest) >= MinSounds
        && DictationSound.Find(CreateDictation(DictationKind.MelodyRhythm, IsRhythmOnly), Bars).All(sound => !sound.IsBroken);

    private bool IsPlayable(DictationNote note) => note.Note.Number >= GetRange(Bass).From && note.Note.Number <= GetRange(Bass).To;

    public Dictation CreateDictation(DictationKind kind, bool isRhythmOnly) =>
        new(kind, Tonality, Metre, Bass, isRhythmOnly || IsRhythmOnly, Bars) { Upbeat = Upbeat, Title = Title };

    /// <summary>Ta sama melodia i tytuł, choćby w innej tonacji o tych samych znakach.</summary>
    public bool IsSameAs(OwnDictation other) => (other.Title, other.Metre, other.Bass, other.IsRhythmOnly, other.Upbeat, other.CreateCode())
        == (Title, Metre, Bass, IsRhythmOnly, Upbeat, CreateCode());

    // ---- Zapis ----

    private static readonly IReadOnlyDictionary<string, char> SignCodes = new Dictionary<string, char>
    {
        ["none"] = 'n', ["sharp"] = 's', ["flat"] = 'f', ["double-sharp"] = 'x', ["double-flat"] = 'v'
    };

    /// <summary>Krótki zapis nut: numer, znak i długość, np. „30n48”, z „~” przy łuku; pauza to „p48”, a takty dzieli „|”.</summary>
    internal string CreateCode() => string.Join('|', Bars.Select(bar => string.Join(' ', bar.Select(note => note.IsRest
        ? $"p{note.Duration}"
        : $"{note.Note.Number}{SignCodes[note.Note.ChromaticSign]}{note.Duration}{(note.IsTied ? "~" : string.Empty)}"))));

    internal static IReadOnlyList<IReadOnlyList<DictationNote>>? ParseCode(string? code, bool bass)
    {
        var bars = (code ?? string.Empty).Split('|').Select(bar => bar.Split(' ').Select(note => ParseNote(note, bass)).ToList()).ToList();
        return bars.Any(bar => bar.Contains(null)) ? null : bars.Select(bar => (IReadOnlyList<DictationNote>)bar.OfType<DictationNote>().ToList()).ToList();
    }

    private static DictationNote? ParseNote(string code, bool bass)
    {
        var isTied = code.EndsWith('~');
        var text = isTied ? code[..^1] : code;
        var place = text.IndexOfAny(SignCodes.Values.Append('p').ToArray());
        if (place < 0 || !TryParse(text[(place + 1)..], out var duration) || RhythmicValue.FromDuration(duration) is null)
        {
            return null;
        }

        if (text[place] == 'p')
        {
            return place == 0 && !isTied ? DictationNote.CreateRest(duration, bass) : null;
        }

        return TryParse(text[..place], out var number) && number < NoteRangeSettings.Notes.Count
            ? DictationNote.Create(number, SignCodes.First(item => item.Value == text[place]).Key, duration) with { IsTied = isTied }
            : null;
    }

    private static bool TryParse(string text, out int number) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);
}
