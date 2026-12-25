using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Element krótkiego przykładu ze znakiem.</summary>
/// <param name="Kind">Nuta, kreska albo znak, który stoi w miejscu nuty.</param>
/// <param name="Line">Linia pięciolinii: 1 to dolna, a 1,5 to miejsce nad nią.</param>
/// <param name="Rhythm">Nazwa wartości rytmicznej, np. „cwiercnuta”.</param>
/// <param name="Sign">Znak chromatyczny; null, gdy przy nucie nic nie stoi.</param>
public sealed record SignItem(SignItemKind Kind, double Line = 0, string Rhythm = "", string? Sign = null, int Dots = 0);

public enum SignItemKind
{
    Note,
    TrebleClef,
    BassClef,
    BarLine,
    RepeatBarLine,
    FinalBarLine,
    BarRepeat
}

/// <summary>Kilka nut, przy których widać znak i słychać, co znaczy.</summary>
public static class SignExample
{
    // Wysokość to linia pięciolinii, potem ewentualny znak, a po dwukropku długość: 1 cała nuta, 2 półnuta, 4 ćwierćnuta, 8 ósemka
    private static readonly Dictionary<string, string> Texts = new()
    {
        ["clef-g"] = "G 2:1",
        ["clef-f"] = "F 4:1",
        ["sharp"] = "2.5:4 2.5#:4",
        ["flat"] = "3:4 3b:4",
        ["natural"] = "2.5#:4 2.5n:4",
        ["double-sharp"] = "2.5:4 2.5x:4",
        ["double-flat"] = "3:4 3bb:4",
        ["repeat"] = "2:4 2.5:4 3:4 2:4 :|",
        ["final"] = "3:4 2.5:4 2:2 |.",
        ["volta"] = "2:4 3:4 | 4:2 :| 2:2 |.",
        ["da-capo"] = "2:4 2.5:2 | 2.5:4 1.5:2 |.",
        ["segno"] = "2:4 3:4 4:4 3:4",
        ["coda"] = "2:4 3:4 4:4 3:4",
        ["dot"] = "3:2. 2:4",
        ["double-dot"] = "3:2.. 2:8",
        ["tie"] = "3:2 | 3:2",
        ["fermata"] = "2:4 3:4 4:2",
        ["legato"] = "2:4 2.5:4 3:4 3.5:4",
        ["staccato"] = "2:4 2.5:4 3:4 3.5:4",
        ["accent"] = "2:4 3:4 4:4 3:4",
        ["tenuto"] = "2:4 2.5:4 3:4 3.5:4",
        ["crescendo"] = "2:4 2.5:4 3:4 3.5:4",
        ["diminuendo"] = "3.5:4 3:4 2.5:4 2:4",
        ["octave-up"] = "3:4 3.5:4 4:4 4.5:4",
        ["octave-down"] = "3:4 2.5:4 2:4 1.5:4",
        ["bar-repeat"] = "2:2 3:2 | % |.",
        ["tremolo"] = "2:2 3:2"
    };

    // Wszystkie znaki od pianissimo do fortissimo stoją pod tymi samymi nutami
    private const string DynamicsText = "2:4 3:4 4:2";

    // Kolejność i głośność od najcichszego
    private static readonly string[] Loudness = { "pp", "p", "mp", "mf", "f", "ff" };
    private static readonly double[] Gains = { 0.1, 0.2, 0.33, 0.5, 0.75, 1 };

    private static readonly Performance Plain = new();

    /// <summary>Głośność określenia, np. „mf”.</summary>
    public static double GetGain(string dynamics) => Gains[Array.IndexOf(Loudness, dynamics)];

    public static IReadOnlyList<SignItem> GetItems(string code) =>
        Texts.GetValueOrDefault(code, DynamicsText).Split(' ').Select(Parse).ToList();

    private static SignItem Parse(string text)
    {
        SignItemKind? kind = text switch
        {
            "G" => SignItemKind.TrebleClef,
            "F" => SignItemKind.BassClef,
            "|" => SignItemKind.BarLine,
            ":|" => SignItemKind.RepeatBarLine,
            "|." => SignItemKind.FinalBarLine,
            "%" => SignItemKind.BarRepeat,
            _ => null
        };
        if (kind is { } found)
        {
            return new SignItem(found);
        }

        var parts = text.Split(':');
        var line = parts[0].TrimEnd('#', 'b', 'n', 'x');
        var rhythm = parts[1].TrimEnd('.');
        return new SignItem(
            SignItemKind.Note, double.Parse(line, CultureInfo.InvariantCulture),
            rhythm switch { "1" => "cala_nuta", "2" => "polnuta", "4" => "cwiercnuta", _ => "osemka" },
            parts[0][line.Length..] switch { "#" => "sharp", "b" => "flat", "n" => "none", "x" => "double-sharp", "bb" => "double-flat", _ => null },
            parts[1].Length - rhythm.Length);
    }

    /// <summary>To, co zapisano w przykładzie. Pusta lista, gdy znaku nie da się pokazać dźwiękiem.</summary>
    public static IReadOnlyList<NoteSound.ScoreTone> CreateScore(string code)
    {
        var bars = new List<List<(int Key, double Beats)>> { new() };
        var bass = false;
        foreach (var item in GetItems(code))
        {
            switch (item.Kind)
            {
                case SignItemKind.BassClef:
                    bass = true;
                    break;
                case SignItemKind.Note:
                    bars[^1].Add((GetKey(item, bass), GetBeats(item)));
                    break;
                case SignItemKind.BarLine or SignItemKind.RepeatBarLine:
                    bars.Add(new());
                    break;
            }
        }

        return code switch
        {
            // Po słowach „dal segno” i przy skoku do cody trzeba znać cały utwór
            "segno" or "coda" => Array.Empty<NoteSound.ScoreTone>(),
            "repeat" => Plain.Play(Join(0, 0)),
            "volta" => Plain.Play(Join(0, 1, 0, 2)),
            "da-capo" => Plain.Play(Join(0, 1, 0)),
            "bar-repeat" => Plain.Play(Join(0, 0)),
            "tie" => Plain.Play(new[] { (bars[0][0].Key, bars[0][0].Beats + bars[1][0].Beats) }),
            "fermata" => Plain.Play(bars[0].SkipLast(1).Append((bars[0][^1].Key, bars[0][^1].Beats * 2)).ToList()),
            "legato" => (Plain with { Share = 1.05 }).Play(bars[0]),
            "staccato" => (Plain with { Share = 0.3 }).Play(bars[0]),
            "tenuto" => (Plain with { Share = 1 }).Play(bars[0]),
            "accent" => Plain.Play(bars[0]).Select((tone, index) => tone with { Gain = index == AccentedNote ? 1 : 0.35 }).ToList(),
            "crescendo" => (Plain with { Gain = 0.15, EndGain = 1 }).Play(bars[0]),
            "diminuendo" => (Plain with { Gain = 1, EndGain = 0.15 }).Play(bars[0]),
            "octave-up" => Plain.Play(Transpose(12)),
            "octave-down" => Plain.Play(Transpose(-12)),
            "tremolo" => Plain.Play(bars[0].SelectMany(note => Enumerable.Repeat((note.Key, 0.5), (int)(note.Beats * 2))).ToList()),
            _ when Loudness.Contains(code) => (Plain with { Gain = GetGain(code) }).Play(bars[0]),
            _ => Plain.Play(bars.SelectMany(bar => bar).ToList())
        };

        List<(int Key, double Beats)> Join(params int[] order) => order.SelectMany(index => bars[index]).ToList();

        List<(int Key, double Beats)> Transpose(int semitones) => bars[0].Select(note => (note.Key + semitones, note.Beats)).ToList();
    }

    /// <summary>Numer nuty z akcentem w przykładzie.</summary>
    public const int AccentedNote = 2;

    private static int GetKey(SignItem item, bool bass)
    {
        // Na środkowej linii w kluczu wiolinowym jest h¹, a w basowym d
        var number = DictationNote.MiddleTreble + (int)Math.Round((item.Line - 3) * 2) - (bass ? 12 : 0);
        return new MusicNote(number, item.Sign ?? "none").MidiKey;
    }

    private static double GetBeats(SignItem item)
    {
        var beats = item.Rhythm switch { "cala_nuta" => 4.0, "polnuta" => 2, "cwiercnuta" => 1, _ => 0.5 };
        return beats * (2 - Math.Pow(0.5, item.Dots));
    }
}
