using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Takt melodii i akord pod nim.</summary>
/// <param name="Chord">Stopień prymy akordu, liczony od 0.</param>
/// <param name="Notes">Miejsce na pięciolinii i długość w ćwierćnutach.</param>
internal sealed record PhraseBar(int Chord, IReadOnlyList<(int Number, double Beats)> Notes);

/// <summary>Odcinek utworu: melodia razem z harmonią.</summary>
internal sealed record Phrase(Tonality Key, int Beats, IReadOnlyList<PhraseBar> Bars)
{
    public IReadOnlyList<int> Numbers => Bars.SelectMany(bar => bar.Notes).Select(note => note.Number).ToList();

    public IReadOnlyList<double> Rhythm => Bars.SelectMany(bar => bar.Notes).Select(note => note.Beats).ToList();

    /// <summary>Ten odcinek, a zaraz po nim następne.</summary>
    public Phrase Then(params Phrase[] next) => this with { Bars = Bars.Concat(next.SelectMany(phrase => phrase.Bars)).ToList() };
}

internal enum AccompanimentStyle
{
    None,

    /// <summary>Bas na raz i akordy na pozostałe miary.</summary>
    Chords,

    /// <summary>Akordy rozłożone na ósemki.</summary>
    Broken
}

/// <summary>Układa krótkie przykłady, na których słychać fakturę, formę i pojedyncze elementy utworu.</summary>
internal sealed class WorkComposer
{
    // Od d¹ do g²
    private const int Lowest = 24;
    private const int Highest = 34;
    private const int Octave = 7;

    private static readonly string[] Keys = { "C-dur", "D-dur", "F-dur", "G-dur" };

    private static readonly int[][] Harmonies = { new[] { 0, 3, 4, 0 }, new[] { 0, 0, 4, 0 }, new[] { 0, 5, 4, 0 } };

    private readonly Random _random;

    public WorkComposer(Random random) => _random = random;

    public Tonality DrawKey() => Get(Keys[_random.Next(Keys.Length)]);

    private static Tonality Get(string name) => Tonality.All.First(tonality => tonality.Name == name);

    /// <summary>Tonacja jednoimienna, np. c-moll przy C-dur.</summary>
    public static Tonality GetParallel(Tonality key) => key.IsMajor ? Get($"{key.Name.Split('-')[0].ToLowerInvariant()}-moll") : throw new ArgumentException(key.Name);

    /// <summary>Tonacja subdominanty.</summary>
    public static Tonality GetSubdominant(Tonality key) => Get(key.Name switch { "C-dur" => "F-dur", "G-dur" => "C-dur", "D-dur" => "G-dur", _ => "B-dur" });

    // ---- Melodie ----

    /// <summary>Cztery takty zakończone toniką.</summary>
    /// <param name="rhythm">Długości nut w jednym takcie; ostatni takt to jedna długa nuta.</param>
    public Phrase CreatePhrase(Tonality key, int beats, params double[] rhythm) =>
        CreatePhrase(key, beats, Harmonies[_random.Next(Harmonies.Length)], rhythm);

    /// <summary>Temat wariacji: ma dość dźwięków, po których słychać różnicę między dur a moll.</summary>
    public Phrase CreateTheme(Tonality key, int beats, params double[] rhythm)
    {
        while (true)
        {
            var theme = CreatePhrase(key, beats, rhythm);
            var minor = ChangeMode(theme);
            if (theme.Numbers.Count(number => GetKey(theme.Key, number) != GetKey(minor.Key, number)) >= 3)
            {
                return theme;
            }
        }
    }

    private Phrase CreatePhrase(Tonality key, int beats, IReadOnlyList<int> harmony, IReadOnlyList<double> rhythm)
    {
        while (true)
        {
            var bars = new List<PhraseBar>();
            var last = _random.Next(Lowest + 2, Highest - 2);
            for (var index = 0; index < harmony.Count; index++)
            {
                bars.Add(CreateBar(key, harmony[index], index == harmony.Count - 1 ? new double[] { beats } : rhythm, ref last));
            }

            // Melodia stojąca w miejscu niczego by nie pokazała
            var phrase = new Phrase(key, beats, bars);
            if (phrase.Numbers.Distinct().Count() > 3 && DictationGenerator.GetDegree(key, last) == harmony[^1])
            {
                return phrase;
            }
        }
    }

    // Na miarach są dźwięki akordu, a między nimi sąsiednie dźwięki gamy
    private PhraseBar CreateBar(Tonality key, int chord, IReadOnlyList<double> rhythm, ref int last)
    {
        var notes = new List<(int, double)>();
        var position = 0d;
        foreach (var beats in rhythm)
        {
            var previous = last;
            var isOnBeat = position % 1 == 0;
            var choices = Enumerable.Range(Lowest, Highest - Lowest + 1)
                .Where(number => number != previous && Math.Abs(number - previous) <= (isOnBeat ? 4 : 1))
                .Where(number => !isOnBeat || IsInChord(key, number, chord))
                .ToList();
            last = choices[_random.Next(choices.Count)];
            notes.Add((last, beats));
            position += beats;
        }

        return new PhraseBar(chord, notes);
    }

    private static bool IsInChord(Tonality key, int number, int chord) => ((DictationGenerator.GetDegree(key, number) - chord + Octave) % Octave) is 0 or 2 or 4;

    /// <summary>Ta sama harmonia i rytm, ale inna melodia.</summary>
    public Phrase ChangeMelody(Phrase phrase)
    {
        while (true)
        {
            var changed = CreatePhrase(phrase.Key, phrase.Beats, phrase.Bars.Select(bar => bar.Chord).ToList(), phrase.Bars[0].Notes.Select(note => note.Beats).ToList());
            var same = changed.Numbers.Zip(phrase.Numbers).Count(pair => pair.First == pair.Second);
            if (same <= phrase.Numbers.Count / 3)
            {
                return changed;
            }
        }
    }

    /// <summary>Te same dźwięki w rytmie punktowanym.</summary>
    public static Phrase ChangeRhythm(Phrase phrase) => phrase with
    {
        Bars = phrase.Bars.Select(bar => bar with
        {
            Notes = bar.Notes.Select((note, index) => index + 1 < bar.Notes.Count || index % 2 == 1
                ? (note.Number, index % 2 == 0 ? 1.5 * note.Beats : 0.5 * note.Beats)
                : note).ToList()
        }).ToList()
    };

    /// <summary>Tonikę zastępuje akord VI stopnia, a subdominantę akord II stopnia.</summary>
    public static Phrase ChangeHarmony(Phrase phrase) => phrase with
    {
        Bars = phrase.Bars.Select(bar => bar with { Chord = bar.Chord switch { 0 => 5, 3 => 1, 5 => 3, var chord => chord } }).ToList()
    };

    // ---- Wariacje ----

    /// <summary>Każda dłuższa nuta zamienia się w ósemki z dźwiękami sąsiednimi.</summary>
    public static Phrase Ornament(Phrase phrase) => phrase with
    {
        Bars = phrase.Bars.Select((bar, index) => index == phrase.Bars.Count - 1 ? bar : bar with
        {
            Notes = bar.Notes.SelectMany(note => Enumerable.Range(0, (int)(note.Beats * 2))
                .Select(part => (note.Number + (part % 2 == 0 ? 0 : part % 4 == 1 ? 1 : -1), 0.5))).ToList()
        }).ToList()
    };

    public static Phrase ChangeMode(Phrase phrase) => phrase with { Key = GetParallel(phrase.Key) };

    // ---- Budowa okresowa i ewolucyjna ----

    /// <summary>Poprzednik kończy się na dominancie, a następnik zaczyna się tak samo i kończy na tonice.</summary>
    public (Phrase First, Phrase Second) CreatePeriod(Tonality key, int beats, params double[] rhythm)
    {
        var first = CreatePhrase(key, beats, new[] { 0, 3, 0, 4 }, rhythm);
        while (true)
        {
            var end = CreatePhrase(key, beats, new[] { 0, 3, 4, 0 }, rhythm);
            if (Math.Abs(first.Bars[1].Notes[^1].Number - end.Bars[2].Notes[0].Number) <= 3)
            {
                return (first, first with { Bars = first.Bars.Take(2).Concat(end.Bars.Skip(2)).ToList() });
            }
        }
    }

    /// <summary>Jeden motyw snuje się przez osiem taktów w progresji, w równych ósemkach i bez zatrzymania.</summary>
    public Phrase CreateSpinning(Tonality key, int beats)
    {
        // Prymy kolejnych akordów: na zmianę kwarta w górę i kwinta w dół
        var roots = new[] { 0, 3, -1, 2, -2, 1, -3, 0 };
        var motif = new List<int> { 0 };
        while (motif.Count < 2 * beats)
        {
            // Na miarach dźwięki akordu, a między nimi sąsiednie
            var isOnBeat = motif.Count % 2 == 0;
            var choices = Enumerable.Range(0, 5).Where(step => step != motif[^1] && (isOnBeat ? step % 2 == 0 : Math.Abs(step - motif[^1]) == 1)).ToList();
            motif.Add(choices[_random.Next(choices.Count)]);
        }

        var tonic = GetTonic(key);
        return new Phrase(key, beats, roots.Select((root, index) => new PhraseBar(
            (root + Octave) % Octave,
            index == roots.Length - 1
                ? new[] { (tonic, (double)beats) }
                : motif.Select(step => (tonic + root + step, 0.5)).ToList())).ToList());
    }

    // Od c¹ do g¹
    private static int GetTonic(Tonality key) => Enumerable.Range(Lowest - 1, Octave).First(number => DictationGenerator.GetDegree(key, number) == 0);

    // ---- Kanon ----

    /// <summary>Cztery odcinki na tej samej harmonii, więc można je śpiewać jednocześnie.</summary>
    public IReadOnlyList<Phrase> CreateRound(Tonality key)
    {
        const int beats = 4;
        var chords = new[] { 0, 0, 4, 0 };
        var tonic = GetTonic(key);

        // Każdy odcinek ma swój rytm i swoją wysokość, dzięki czemu głosy łatwo odróżnić
        var rhythms = new[] { new[] { 1d, 1, 1, 1 }, new[] { 2d, 1, 1 }, new[] { 0.5, 0.5, 0.5, 0.5, 1, 1 }, new[] { 1.5, 0.5, 1, 1 } };
        var centers = new[] { 1, 4, 5, 0 };
        return rhythms.Select((rhythm, part) =>
        {
            var notes = new List<(int, double)>();
            var position = 0d;
            var last = tonic + centers[part];
            foreach (var duration in rhythm)
            {
                var previous = last;
                var chord = chords[(int)position];
                var isOnBeat = position % 1 == 0;
                var isEnd = position + duration >= beats;
                var choices = Enumerable.Range(tonic + centers[part] - 3, 7)
                    .Where(number => isOnBeat ? IsInChord(key, number, chord) : number != previous && Math.Abs(number - previous) <= 1)
                    .Where(number => !isEnd || part != rhythms.Length - 1 || DictationGenerator.GetDegree(key, number) == 0)
                    .ToList();
                var moving = choices.Where(number => number != previous).ToList();
                last = moving.Count > 0 ? moving[_random.Next(moving.Count)] : choices[0];
                notes.Add((last, duration));
                position += duration;
            }

            return new Phrase(key, beats, new[] { new PhraseBar(0, notes) });
        }).ToList();
    }

    /// <summary>Głosy śpiewają te same odcinki, każdy następny o jeden później i o oktawę niżej albo wyżej.</summary>
    public static IReadOnlyList<NoteSound.ScoreTone> PlayRound(IReadOnlyList<Phrase> round, int voices, Performance performance)
    {
        var shifts = new[] { 0, -Octave, Octave };
        var delay = round[0].Beats * 60 / performance.Tempo;
        var melody = round[0].Then(round.Skip(1).ToArray());
        return Enumerable.Range(0, voices).SelectMany(voice => Play(melody, performance, AccompanimentStyle.None, shifts[voice])
            .Select(tone => tone with { Start = tone.Start + voice * delay })).OrderBy(tone => tone.Start).ToList();
    }

    // ---- Granie ----

    /// <param name="shift">Przesunięcie melodii o tyle miejsc na pięciolinii; 7 to oktawa.</param>
    public static IReadOnlyList<NoteSound.ScoreTone> Play(Phrase phrase, Performance performance, AccompanimentStyle style, int shift = 0)
    {
        var beat = 60 / performance.Tempo;
        var tones = new List<NoteSound.ScoreTone>();
        for (var index = 0; index < phrase.Bars.Count; index++)
        {
            var bar = phrase.Bars[index];
            var start = index * phrase.Beats * beat;
            var position = 0d;
            foreach (var (number, beats) in bar.Notes)
            {
                tones.Add(new NoteSound.ScoreTone(
                    start + position * beat, GetKey(phrase.Key, number + shift), beats * beat * performance.Share, performance.Gain, performance.Timbre));
                position += beats;
            }

            tones.AddRange(Accompany(phrase.Key, bar.Chord, phrase.Beats, style)
                .Select(note => new NoteSound.ScoreTone(
                    start + note.Position * beat, note.Key, note.Beats * beat * Math.Min(1, performance.Share), performance.Gain * note.Gain, performance.Timbre)));
        }

        return tones;
    }

    private static IEnumerable<(double Position, int Key, double Beats, double Gain)> Accompany(Tonality key, int chord, int beats, AccompanimentStyle style)
    {
        const int bassFrom = 12;
        const int chordFrom = 17;
        const double bassGain = 0.6;
        const double chordGain = 0.28;
        const double brokenGain = 0.4;

        int Find(int from, int step) => GetKey(key, Enumerable.Range(from, Octave).First(number => DictationGenerator.GetDegree(key, number) == (chord + step) % Octave));
        switch (style)
        {
            case AccompanimentStyle.Chords:
                yield return (0, Find(bassFrom, 0), 1, bassGain);
                for (var beat = 1; beat < beats; beat++)
                {
                    foreach (var step in new[] { 0, 2, 4 })
                    {
                        yield return (beat, Find(chordFrom, step), 0.8, chordGain);
                    }
                }

                break;

            case AccompanimentStyle.Broken:
                var steps = new[] { 0, 4, 2, 4 };
                for (var part = 0; part < 2 * beats; part++)
                {
                    yield return (part / 2d, Find(part % 4 == 0 ? bassFrom : chordFrom, steps[part % 4]), 0.5, brokenGain);
                }

                break;
        }
    }

    private static int GetKey(Tonality key, int number) => DictationGenerator.CreateScaleNote(key, number, RhythmicValue.Quarter).Note.MidiKey;
}
