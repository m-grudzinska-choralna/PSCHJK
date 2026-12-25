using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Zapisywanie usłyszanej kadencji: same funkcje, bas, najwyższy głos albo brakujące akordy. Podstawa programowa, s. 214: uczeń
/// „zapisuje, uzupełnia i koryguje” także kadencje.
/// </summary>
public sealed class WriteCadenceExercise : BuildExercise
{
    private const string Deceptive = "zwodnicza";

    /// <summary>Od tej klasy tonika VI stopnia jest wśród odpowiedzi.</summary>
    private const int SixthDegreeClass = 6;

    internal const string Functions = "functions";
    internal const string BassLine = "bass";
    internal const string TopLine = "top";
    internal const string Chords = "chords";

    private const HarmonicFunction T = HarmonicFunction.Tonic;
    private const HarmonicFunction S = HarmonicFunction.Subdominant;
    private const HarmonicFunction D = HarmonicFunction.Dominant;
    private const HarmonicFunction D7 = HarmonicFunction.DominantSeventh;
    private const HarmonicFunction Vi = HarmonicFunction.SixthDegree;

    private static readonly HarmonicFunction[] AllFunctions = { T, S, D, D7, Vi };

    // Tyle miejsca, żeby nuta nie wyszła poza trzecią linię dodaną
    private static readonly (int From, int To) BassRange = (7, 22);
    private static readonly (int From, int To) TopRange = (20, 36);

    private static readonly EarSettingItem[] Parts =
    {
        new(Functions, "same funkcje"),
        new(BassLine, "bas"),
        new(TopLine, "najwyższy głos"),
        new(Chords, "brakujące akordy")
    };

    /// <param name="Forms">Zawsze cztery akordy, więc ich liczba niczego nie zdradza. Pierwszy to tonika, która utrwala tonację.</param>
    private sealed record Cadence(EarTopic Topic, string Title, int FromClass, params HarmonicFunction[][] Forms);

    private static readonly Cadence[] Cadences =
    {
        new(new("mala", "mała", "Kadencja doskonała mała: D – T"), "doskonała mała", 5, new[] { T, T, D, T }, new[] { T, D, D, T }),
        new(new("wielka", "wielka", "Kadencja doskonała wielka: S – D – T"), "doskonała wielka", 5, new[] { T, S, D, T }),
        new(new("zawieszona", "zawieszona", "Kadencja zawieszona: kończy się na D"), "zawieszona", 5, new[] { T, T, S, D }, new[] { T, S, T, D }, new[] { T, S, S, D }),
        new(new("plagalna", "plagalna", "Kadencja plagalna: S – T (kościelna)"), "plagalna", 6, new[] { T, T, S, T }, new[] { T, S, S, T }),
        new(new(Deceptive, "zwodnicza", "Kadencja zwodnicza: D – TVI"), "zwodnicza", 6, new[] { T, S, D, Vi }, new[] { T, T, D, Vi })
    };

    public WriteCadenceExercise(Random? random = null) : base(random)
    {
    }

    public override int SeriesLength => 5;

    public override bool HasClef => false;

    public override EarSetting GetSetting(StudyLevel level) => new("Zapisuję", Parts, Parts[0]);

    public override IReadOnlyList<Tonality> GetTonalities(StudyLevel level) => EarKeys.Get(level);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => Cadences
        .Select(cadence => cadence.Topic with { IsSelected = level.Number >= cadence.FromClass })
        .ToList();

    public override BuildTask Create(EarRequest request)
    {
        var code = DrawTopic(request.Topics);
        var cadence = Cadences.First(item => item.Topic.Code == code);
        var tonality = DrawTonality(request, GetTonalities(request.Level));
        var functions = AddSeventh(Pick(cadence.Forms));
        var chords = ChordProgression.Create(tonality, functions, Random);
        var symbols = chords.Select(chord => ChordProgression.GetSymbol(chord.Function, tonality)).ToList();
        var explanation = $"To kadencja {cadence.Title} w {tonality}: {string.Join(" – ", symbols)}.";
        var task = (request.Setting ?? Functions) switch
        {
            BassLine => CreateVoice(request, isBass: true, tonality, chords, explanation),
            TopLine => CreateVoice(request, isBass: false, tonality, chords, explanation),
            Chords => CreateChords(request.Level, tonality, chords, explanation),
            _ => CreateFunctions(request, tonality, chords, explanation)
        };
        return task with { Heard = CreateScore(chords.Select(GetNotes)), Whole = new SheetRow[] { ChordProgression.CreateRow(tonality, chords) } };
    }

    // Septyma wymaga rozwiązania, więc może ją mieć tylko dominanta tuż przed toniką
    private IReadOnlyList<HarmonicFunction> AddSeventh(HarmonicFunction[] form)
    {
        var index = Array.LastIndexOf(form, D);
        return index < 0 || index == form.Length - 1 || Random.Next(2) == 0
            ? form
            : form.Select((function, place) => place == index ? D7 : function).ToList();
    }

    // ---- Same funkcje ----

    private static BuildTask CreateFunctions(EarRequest request, Tonality tonality, IReadOnlyList<HarmonicChord> chords, string explanation)
    {
        // Pierwszy akord widać w całości: od niego zaczyna się porównywanie następnych
        var slots = CreateStaves(chords, (chord, index) => index == 0
            ? (chord.Upper, new[] { chord.Bass })
            : (Array.Empty<MusicNote>(), Array.Empty<MusicNote>()))
            .Select((slot, index) => slot with
            {
                Given = slot.Notes,
                Caption = index == 1 ? GetSymbol(chords[0]) : string.Empty,
                Symbol = index > 1 && slot.Bass == true ? GetSymbol(chords[index / 2]) : null
            })
            .ToList();
        var palette = AllFunctions
            .Where(function => function != Vi || HasSixthDegree(request))
            .Select(function => new BuildSymbol(ChordProgression.GetSymbol(function, tonality), GetName(function)))
            .ToList();
        return Create("Posłuchaj kadencji i podpisz akordy.", "Pierwszy to tonika. Funkcje następnych poznasz po najniższym głosie.", explanation, tonality, slots) with
        {
            Symbols = palette,
            ShowsWhole = true,
            Aids = new[] { CreateAid("Sam bas", chords, chord => chord.Bass) },
            Explain = check => ExplainFunction(check, chords),
            CreateResults = check => check.Slots
                .Select((slot, index) => (Slot: slot, Function: chords[index / 2].Function))
                .Where((_, index) => slots[index].Symbol is not null)
                .Select(item => item.Slot.IsRight ? StudyAnswer.Create(GetName(item.Function), given: null)
                    : StudyAnswer.CreateMistake(GetName(item.Function), palette.FirstOrDefault(symbol => symbol.Text == item.Slot.Symbol)?.Name ?? string.Empty))
                .ToList(),
            CreateOwnScore = work => CreateScore(chords.Select((chord, index) =>
                index == 0 ? GetNotes(chord) : FindNotes(tonality, chord, work.GetSymbol(index * 2 + 1))))
        };

        string GetSymbol(HarmonicChord chord) => ChordProgression.GetSymbol(chord.Function, tonality);
    }

    /// <summary>Akord o funkcji wpisanej przez ucznia; dobra funkcja brzmi tak samo jak w zadaniu, a pusta wcale.</summary>
    private static IReadOnlyList<MusicNote> FindNotes(Tonality tonality, HarmonicChord asked, string? symbol)
    {
        if (symbol is null)
        {
            return Array.Empty<MusicNote>();
        }

        var function = AllFunctions.First(item => ChordProgression.GetSymbol(item, tonality) == symbol);
        return GetNotes(function == asked.Function ? asked : ChordProgression.Create(tonality, new[] { function }, new Random(0))[0]);
    }

    private static string ExplainFunction(BuildCheck check, IReadOnlyList<HarmonicChord> chords)
    {
        var (slot, index) = check.FirstMistake!.Value;
        var number = index / 2 + 1;
        var asked = chords[index / 2].Function;
        if (asked is D or D7 && slot.Symbol is "D" or "D7")
        {
            return $"W akordzie {number} dominanta się zgadza. Posłuchaj jeszcze raz, czy ma septymę.";
        }

        var given = AllFunctions.First(function => slot.Symbol!.TrimStart('°') == ChordProgression.GetSymbol(function, Tonality.CMajor));
        return $"Akord {number} to nie {slot.Symbol}: {slot.Symbol} ma w basie {GetRoot(given)} stopień gamy. Posłuchaj samego basu.";
    }

    // ---- Jeden głos ----

    private static BuildTask CreateVoice(
        EarRequest request, bool isBass, Tonality tonality, IReadOnlyList<HarmonicChord> chords, string explanation)
    {
        var symbols = chords.Select(chord => ChordProgression.GetSymbol(chord.Function, tonality)).ToList();
        var slots = chords.Select((chord, index) =>
        {
            var notes = new[] { isBass ? chord.Bass : chord.Upper[^1] };

            // Funkcja zdradzałaby bas, a przy górnym głosie tylko podpowiada, z czego wybierać
            return new BuildSlot(notes, isBass && index > 0 ? string.Empty : symbols[index])
            {
                Given = index == 0 ? notes : Array.Empty<MusicNote>(),
                EndLine = GetEndLine(index, chords)
            };
        }).ToList();
        var name = isBass ? "bas" : "najwyższy głos";
        return Create(
            $"Posłuchaj kadencji i zapisz {name}.",
            isBass ? "Pierwsza nuta jest podana. Bas to najniższy głos, a jego oktawa może być dowolna."
                : "Pierwsza nuta jest podana. Pod nutami są funkcje akordów.",
            explanation, tonality, slots, isBass) with
        {
            VoiceRange = isBass ? BassRange : TopRange,
            Octaves = isBass ? BuildOctaves.Any : BuildOctaves.Exact,
            ShowsWhole = true,
            Aids = new[] { CreateAid(isBass ? "Sam bas" : "Sam górny głos", chords, chord => isBass ? chord.Bass : chord.Upper[^1]) },
            Explain = check =>
            {
                var (slot, index) = check.FirstMistake!.Value;
                return isBass
                    ? $"W akordzie {index + 1} bas jest inny. {ExplainRoots(HasSixthDegree(request))}"
                    : slot.Written[0].Number == slot.Expected[0].Number ? $"W akordzie {index + 1} miejsce jest dobre, a znak nie. {ExplainSigns(tonality)}"
                    : $"W akordzie {index + 1} najwyższy głos jest inny. {ExplainTones(chords[index].Function, symbols[index])}";
            },
            CreateResults = check => check.Slots.Skip(1).Select(slot => CreateResult($"{name} kadencji", slot.IsRight)).ToList(),
            CreateOwnScore = work => CreateScore(work.Notes)
        };
    }

    // ---- Brakujące akordy ----

    private BuildTask CreateChords(StudyLevel level, Tonality tonality, IReadOnlyList<HarmonicChord> chords, string explanation)
    {
        // Bez pełnego składu, np. w tonice bez kwinty, nie da się usłyszeć, które dźwięki są podwojone. W kadencji zwodniczej
        // pełny bywa tylko drugi akord.
        var complete = Enumerable.Range(1, chords.Count - 1).Where(index => ChordProgression.IsComplete(tonality, chords[index])).ToArray();
        Random.Shuffle(complete);
        var missing = complete.Take(level.Number >= 6 ? 2 : 1).ToHashSet();
        var symbols = chords.Select(chord => ChordProgression.GetSymbol(chord.Function, tonality)).ToList();
        var slots = CreateStaves(chords, (chord, _) => (chord.Upper, new[] { chord.Bass }))
            .Select((slot, index) => slot with
            {
                Given = missing.Contains(index / 2) ? Array.Empty<MusicNote>() : slot.Notes,
                Caption = slot.Bass == true ? symbols[index / 2] : string.Empty,
                Octaves = slot.Bass == true ? BuildOctaves.Any : BuildOctaves.Exact
            })
            .ToList();
        return Create(
            missing.Count == 1 ? "Posłuchaj kadencji i zapisz brakujący akord." : "Posłuchaj kadencji i zapisz dwa brakujące akordy.",
            "Na górnej pięciolinii są trzy nuty, a na dolnej bas. Oktawa basu może być dowolna.", explanation, tonality, slots) with
        {
            Aids = new[] { CreateAid("Sam górny głos", chords, chord => chord.Upper[^1]), CreateAid("Sam bas", chords, chord => chord.Bass) },
            Explain = check => ExplainChord(check, tonality, chords, symbols),
            CreateResults = check => check.Slots.Chunk(2)
                .Where((_, index) => missing.Contains(index))
                .Select(staves => CreateResult("akord w kadencji", staves.All(slot => slot.IsRight)))
                .ToList(),
            CreateOwnScore = work => CreateScore(work.Notes.Chunk(2).Select(staves => staves[1].Concat(staves[0]).ToList()))
        };
    }

    private static string ExplainChord(BuildCheck check, Tonality tonality, IReadOnlyList<HarmonicChord> chords, IReadOnlyList<string> symbols)
    {
        var (slot, index) = check.FirstMistake!.Value;
        var symbol = symbols[index / 2];
        if (index % 2 == 1)
        {
            return $"{symbol} ma w basie {GetRoot(chords[index / 2].Function)} stopień gamy.";
        }

        var (expected, written) = (slot.Expected.Select(note => note.Number).ToList(), slot.Written.Select(note => note.Number).ToList());
        if (written.SequenceEqual(expected))
        {
            return $"W akordzie {symbol} miejsca są dobre, a znaki nie. {ExplainSigns(tonality)}";
        }

        const int octave = 7;
        return written.Select(number => number % octave).Order().SequenceEqual(expected.Select(number => number % octave).Order())
            ? $"{symbol} ma dobre dźwięki, ale w innej kolejności. Posłuchaj, który jest na górze."
            : ExplainTones(chords[index / 2].Function, symbol);
    }

    // ---- Wspólne ----

    private static BuildTask Create(
        string text, string hint, string explanation, Tonality tonality, IReadOnlyList<BuildSlot> slots, bool isBass = false) =>
        new(text, hint, explanation, tonality, isBass, slots)
        {
            SlotWidth = 6,
            Explain = _ => string.Empty,
            CreateResults = _ => Array.Empty<StudyAnswer>()
        };

    /// <summary>Po dwa miejsca na akord: górna pięciolinia, a za nią dolna.</summary>
    private static IEnumerable<BuildSlot> CreateStaves(
        IReadOnlyList<HarmonicChord> chords, Func<HarmonicChord, int, (IReadOnlyList<MusicNote> Upper, IReadOnlyList<MusicNote> Bass)> getNotes) =>
        chords.SelectMany((chord, index) =>
        {
            var (upper, bass) = getNotes(chord, index);
            var endLine = GetEndLine(index, chords);
            return new[]
            {
                new BuildSlot(upper) { Bass = false, EndLine = endLine },
                new BuildSlot(bass) { Bass = true, EndLine = endLine }
            };
        });

    private static IReadOnlyList<MusicNote> GetNotes(HarmonicChord chord) => chord.Upper.Prepend(chord.Bass).ToList();

    private static EarPart CreateAid(string label, IReadOnlyList<HarmonicChord> chords, Func<HarmonicChord, MusicNote> getNote) =>
        new(label, CreateScore(chords.Select(chord => new[] { getNote(chord) })));

    /// <param name="chords">Nuty kolejnych akordów, od najniższej. Pusty akord to cisza, więc następne brzmią o swoim czasie.</param>
    private static IReadOnlyList<NoteSound.ScoreTone> CreateScore(IEnumerable<IReadOnlyList<MusicNote>> chords)
    {
        const double step = 1.4;
        const double last = 2.2;
        var all = chords.ToList();
        return all.SelectMany((notes, index) => notes.Select((note, voice) => new NoteSound.ScoreTone(
            index * step, note.MidiKey, index == all.Count - 1 ? last : step, notes.Count == 1 ? 0.8 : voice == 0 ? 0.42 : 0.32))).ToList();
    }

    private static SheetBarLine GetEndLine(int index, IReadOnlyList<HarmonicChord> chords) =>
        index == chords.Count - 1 ? SheetBarLine.Final : SheetBarLine.Single;

    private static string GetName(HarmonicFunction function) => function switch
    {
        T => "tonika",
        S => "subdominanta",
        D => "dominanta",
        D7 => "dominanta septymowa",
        _ => "tonika VI stopnia"
    };

    private static string GetRoot(HarmonicFunction function) => TheoryText.GetNumeral(ChordProgression.GetTones(function)[0]);

    /// <summary>Tonika VI stopnia może się pojawić, więc jest też w odpowiedziach i wyjaśnieniach.</summary>
    private static bool HasSixthDegree(EarRequest request) => request.Level.Number >= SixthDegreeClass || request.Topics.Contains(Deceptive);

    private static string ExplainRoots(bool hasSixthDegree) =>
        $"Bas w T to I stopień gamy, w S – IV,{(hasSixthDegree ? " w D i D7 – V, a w TVI – VI" : " a w D i D7 – V")}.";

    private static string ExplainTones(HarmonicFunction function, string symbol) =>
        $"{symbol} składa się z {TheoryText.Join(ChordProgression.GetTones(function).Select(TheoryText.GetNumeral).ToList())} stopnia gamy.";
}
