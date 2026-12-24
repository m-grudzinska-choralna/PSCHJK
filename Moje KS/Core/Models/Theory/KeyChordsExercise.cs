using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Akordy w podanej tonacji: triada harmoniczna, D7 z rozwiązaniem i trójdźwięki na stopniach gamy.</summary>
public sealed class KeyChordsExercise : BuildExercise
{
    private const string Triad = "triad";
    private const string Seventh = "d7";
    private const string Degrees = "degrees";
    private const string Inversions = "d7-inv";

    private const int Dominant = 4;
    private const int DegreeCount = 7;
    private const int DegreesInTask = 3;

    /// <summary>Kolejne postacie D7: składniki D7 i toniki, na którą się rozwiązuje, liczone w stopniach od prymy D7.</summary>
    /// <param name="Optional">Niska pryma toniki, na którą schodzi pryma D7. Można ją pominąć, bo tonika jest już wyżej.</param>
    private sealed record SeventhForm(string Symbol, string Name, int[] Chord, int[] Tonic, int[] Optional);

    private static readonly SeventhForm[] Forms =
    {
        new("D7", "D7", new[] { 0, 2, 4, 6 }, new[] { 3, 5 }, new[] { -4 }),
        new("D6/5", "D7 w I przewrocie (D6/5)", new[] { 2, 4, 6, 7 }, new[] { 3, 5, 7 }, Array.Empty<int>()),
        new("D4/3", "D7 w II przewrocie (D4/3)", new[] { 4, 6, 7, 9 }, new[] { 3, 5, 7, 10 }, Array.Empty<int>()),
        new("D2", "D7 w III przewrocie (D2)", new[] { 6, 7, 9, 11 }, new[] { 5, 7, 10 }, Array.Empty<int>())
    };

    public KeyChordsExercise(Random? random = null) : base(random)
    {
    }

    public override int SeriesLength => 5;

    public override EarSetting? GetSetting(StudyLevel level) => CreateSignSetting(level, BuildSigns.Given);

    public override IReadOnlyList<Tonality> GetTonalities(StudyLevel level) => EarKeys.Get(level);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => new (EarTopic Topic, int FromClass)[]
        {
            (new EarTopic(Triad, "triada", "tonika, subdominanta i dominanta"), 1),
            (new EarTopic(Seventh, "D7 i T", "dominanta septymowa z rozwiązaniem na tonikę"), 5),
            (new EarTopic(Degrees, "stopnie", "trójdźwięki na podanych stopniach gamy"), 6),
            (new EarTopic(Inversions, "przewroty D7", "D6/5, D4/3 i D2 z rozwiązaniem", IsSelected: false), 6)
        }
        .Where(item => level.Number >= item.FromClass)
        .Select(item => item.Topic)
        .ToList();

    public override BuildTask Create(EarRequest request)
    {
        var code = DrawTopic(request.Topics);
        var tonality = DrawTonality(request, GetTonalities(request.Level));
        var signs = GetSigns(request.Setting);
        return code switch
        {
            Triad => CreateTriad(tonality, request.Bass, signs),
            Degrees => CreateDegrees(tonality, request.Bass, signs),
            Seventh => CreateSeventh(Forms[0], tonality, request.Bass, signs),
            _ => CreateSeventh(Pick(Forms.Skip(1).ToList()), tonality, request.Bass, signs)
        };
    }

    // ---- Trójdźwięki ----

    private static BuildTask CreateTriad(Tonality tonality, bool bass, BuildSigns signs)
    {
        var functions = new[] { HarmonicFunction.Tonic, HarmonicFunction.Subdominant, HarmonicFunction.Dominant };
        var names = new[] { "Tonika", "Subdominanta", "Dominanta" };
        var degrees = new[] { 0, 3, Dominant };
        var symbols = functions.Select(function => ChordProgression.GetSymbol(function, tonality)).ToList();
        return CreateChords(
            $"Zapisz triadę w {tonality}: {TheoryText.Join(symbols)}.", tonality, bass, signs, degrees, symbols, slot =>
                $"{names[slot]} to trójdźwięk na {TheoryText.GetNumeral(degrees[slot])} stopniu gamy.") with
        {
            CreateResults = check => new[] { CreateResult($"triada w {tonality}", check.IsRight) }
        };
    }

    private BuildTask CreateDegrees(Tonality tonality, bool bass, BuildSigns signs)
    {
        var degrees = Enumerable.Range(0, DegreeCount).ToArray();
        Random.Shuffle(degrees);
        degrees = degrees.Take(DegreesInTask).Order().ToArray();
        var numerals = degrees.Select(TheoryText.GetNumeral).ToList();
        return CreateChords(
            $"Zapisz w {tonality}{(tonality.IsMajor ? string.Empty : " harmonicznej")} trójdźwięki na {TheoryText.Join(numerals)} stopniu.",
            tonality, bass, signs, degrees, numerals, slot => $"Trójdźwięk na {numerals[slot]} stopniu zaczyna się od {numerals[slot]} dźwięku gamy.") with
        {
            CreateResults = check => check.Slots
                .Select((slot, index) => CreateResult($"trójdźwięk na {numerals[index]} stopniu", check.IsKeyRight && slot.IsRight))
                .ToList()
        };
    }

    /// <param name="explainRoot">Zdanie o tym, od którego dźwięku zaczyna się akord w podanym miejscu.</param>
    private static BuildTask CreateChords(
        string text, Tonality tonality, bool bass, BuildSigns signs, IReadOnlyList<int> degrees, IReadOnlyList<string> captions,
        Func<int, string> explainRoot)
    {
        var chords = degrees.Select(degree =>
        {
            var root = GetNumber(tonality, degree, bass);
            var numbers = new[] { root, root + 2, root + 4 };
            var shift = GetCentredShift(numbers, bass);
            return (IReadOnlyList<MusicNote>)numbers.Select(number => GetScaleNote(tonality, number + shift)).ToList();
        }).ToList();
        return new BuildTask(
            text, $"{DescribeSigns(signs)}Każdy akord zapisz w postaci zasadniczej: trzy nuty co tercję.",
            string.Join(", ", captions.Zip(chords, (caption, chord) => $"{caption} to {string.Join("–", chord.Select(note => note.LetterName))}")) + ".",
            tonality, bass, chords.Select((chord, index) => new BuildSlot(chord, captions[index])
            {
                EndLine = index == chords.Count - 1 ? SheetBarLine.Final : SheetBarLine.Single
            }).ToList())
        {
            Signs = signs,
            Octaves = BuildOctaves.Any,
            Playback = BuildPlayback.Chords,
            Explain = check => ExplainChords(check, tonality, captions, explainRoot),
            CreateResults = _ => Array.Empty<StudyAnswer>()
        };
    }

    private static string ExplainChords(BuildCheck check, Tonality tonality, IReadOnlyList<string> captions, Func<int, string> explainRoot)
    {
        if (!check.IsKeyRight)
        {
            return ExplainKey(tonality);
        }

        var (slot, index) = check.FirstMistake!.Value;
        var (expected, written) = (slot.Expected.Select(note => note.Number).ToList(), slot.Written.Select(note => note.Number).ToList());
        if (written.SequenceEqual(expected))
        {
            return $"W akordzie {captions[index]} miejsca są dobre, a znaki nie. {ExplainSigns(tonality)}";
        }

        var isInverted = written.Select(number => number % DegreeCount).Order().SequenceEqual(expected.Select(number => number % DegreeCount).Order());
        return isInverted
            ? $"{captions[index]} ma dobre dźwięki, ale to nie jest postać zasadnicza. {explainRoot(index)} Od niego dopisz nuty co tercję w górę."
            : explainRoot(index);
    }

    // ---- D7 z rozwiązaniem ----

    private static BuildTask CreateSeventh(SeventhForm form, Tonality tonality, bool bass, BuildSigns signs)
    {
        var root = GetNumber(tonality, Dominant, bass);
        root += GetCentredShift(form.Chord.Concat(form.Tonic).Select(step => root + step), bass);
        IReadOnlyList<MusicNote> Create(IEnumerable<int> steps) => steps.Select(step => GetScaleNote(tonality, root + step)).ToList();
        var (chord, tonic) = (Create(form.Chord), Create(form.Tonic));
        var symbol = ChordProgression.GetSymbol(HarmonicFunction.Tonic, tonality);
        string List(IEnumerable<MusicNote> notes) => string.Join("–", notes.Select(note => note.LetterName));
        return new BuildTask(
            $"Zapisz w {tonality} {form.Name} i rozwiąż na tonikę.",
            $"{DescribeSigns(signs)}Zapisz cztery nuty D7, a obok dźwięki toniki. Oktawa może być dowolna.",
            $"{form.Symbol} to {List(chord)}, a po nim {symbol}: {List(tonic)}.", tonality, bass,
            new[]
            {
                new BuildSlot(chord, form.Symbol) { EndLine = SheetBarLine.Single },
                new BuildSlot(tonic, symbol) { Optional = Create(form.Optional), EndLine = SheetBarLine.Final }
            })
        {
            Signs = signs,
            Octaves = BuildOctaves.AnyTogether,
            Playback = BuildPlayback.Chords,
            Explain = check => ExplainSeventh(check, form, tonality),
            CreateResults = check => new[] { CreateResult($"{form.Symbol} z rozwiązaniem", check.IsRight) }
        };
    }

    private static string ExplainSeventh(BuildCheck check, SeventhForm form, Tonality tonality)
    {
        if (!check.IsKeyRight)
        {
            return ExplainKey(tonality);
        }

        var (slot, index) = check.FirstMistake!.Value;
        if (index > 0)
        {
            return "D7 jest dobrze, a w rozwiązaniu jest pomyłka. VII stopień idzie w górę na I, II schodzi na I, a IV, czyli septyma, schodzi na III. "
                + (form == Forms[0] ? "Pryma skacze na prymę toniki, więc tonika nie ma kwinty." : "Pryma D7 zostaje na miejscu.");
        }

        if (slot.Written.Select(note => note.Number).SequenceEqual(slot.Expected.Select(note => note.Number)))
        {
            return $"W D7 miejsca są dobre, a znaki nie. {ExplainSigns(tonality)}";
        }

        var lowest = form.Chord[0] switch { 0 => "pryma, czyli V", 2 => "tercja, czyli VII", 4 => "kwinta, czyli II", _ => "septyma, czyli IV" };
        return $"D7 składa się z V, VII, II i IV stopnia gamy. {(form == Forms[0] ? "W postaci zasadniczej najniżej" : "W tym przewrocie najniżej")} jest {lowest} stopień.";
    }
}
