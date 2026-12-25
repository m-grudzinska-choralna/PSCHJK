using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Materiał, na którym porównuje się dźwięk z nutami: interwały, akordy albo gamy.</summary>
internal abstract class ExampleMaterial
{
    private ExampleMaterial(string code, string name, double width, int fromClass)
    {
        Setting = new EarSettingItem(code, name);
        Width = width;
        FromClass = fromClass;
    }

    public static ExampleMaterial Intervals { get; } = new IntervalMaterial();
    public static ExampleMaterial Chords { get; } = new ChordMaterial();
    public static ExampleMaterial Scales { get; } = new ScaleMaterial();

    /// <summary>Pozycja opcji „Materiał”.</summary>
    public EarSettingItem Setting { get; }

    /// <summary>Szerokość jednego przykładu w nutach, w odstępach między liniami.</summary>
    public double Width { get; }

    public int FromClass { get; }

    /// <summary>Przykład zajmuje w nutach tyle miejsca, że karty muszą stać pod nim.</summary>
    public virtual bool IsLong => false;

    /// <summary>Na tyle znaków przykluczowych zostaje miejsce.</summary>
    public virtual int GetKeySignSpace(StudyLevel level) => 0;

    public abstract IReadOnlyList<EarTopic> GetTopics(StudyLevel level);

    /// <summary>Po jednym przykładzie na każdy kod, wszystkie zagrane i zapisane w ten sam sposób.</summary>
    /// <param name="codes">Mogą się powtarzać tylko wtedy, gdy przykłady są od różnych nut.</param>
    /// <param name="isSameStart">Wszystkie zaczynają się od tej samej nuty, jeśli da się je tak zapisać.</param>
    /// <param name="playback">Null oznacza losowy sposób, który klasa już zna.</param>
    public abstract IReadOnlyList<Example> Create(
        Random random, EarRequest request, IReadOnlyList<string> codes, bool isSameStart, HarmonyPlayback? playback = null);

    /// <summary>Inne pozycje, od tej, którą najłatwiej pomylić z podaną.</summary>
    public abstract IEnumerable<string> SortBySimilarity(string code, IEnumerable<string> codes);

    /// <param name="examples">Przykłady, na których nuty musi być miejsce, choćby pojawiły się dopiero po odpowiedzi.</param>
    public IReadOnlyList<SheetRow> CreateSheet(EarRequest request, Tonality key, IReadOnlyList<SheetSlot> slots, IReadOnlyList<Example> examples)
    {
        // Zwykle wystarcza zakres klasy, więc pięciolinia nie przesuwa się między pytaniami
        var (from, to) = request.Bass ? request.Level.BassNotes : request.Level.TrebleNotes;
        var numbers = examples.SelectMany(example => example.Notes).Select(note => note.Number).ToList();
        return new SheetRow[]
        {
            new SheetSlotsRow(key, request.Bass, slots, (Math.Min(from, numbers.Min()), Math.Max(to, numbers.Max())))
            {
                KeySignSpace = GetKeySignSpace(request.Level)
            }
        };
    }

    /// <summary>Kilka dźwięków brzmiących razem albo kolejno.</summary>
    private abstract class HarmonyMaterial : ExampleMaterial
    {
        /// <summary>Przykłady od różnych nut zaczynają się co najmniej o cały ton od siebie, żeby było je słychać jako różne.</summary>
        private const int MinDistance = 2;

        protected HarmonyMaterial(string code, string name, double width, int fromClass) : base(code, name, width, fromClass)
        {
        }

        protected abstract EarAnswer GetTopic(StudyLevel level, string code);

        /// <summary>Tworzy nuty, od najniższej, z podaną na dole (1) albo na górze (-1). Null, gdy nie da się ich tak zapisać.</summary>
        protected abstract Func<MusicNote, IReadOnlyList<MusicNote>?> CreateLayout(Random random, string code, int direction);

        protected abstract (string Symbol, string Name) Describe(string code, IReadOnlyList<MusicNote> notes);

        /// <summary>Pryma brzmiąca razem to jeden dźwięk.</summary>
        protected virtual bool CanSoundTogether(string code) => true;

        public override IReadOnlyList<Example> Create(
            Random random, EarRequest request, IReadOnlyList<string> codes, bool isSameStart, HarmonyPlayback? playback = null)
        {
            var chosen = playback ?? PickPlayback(random, request.Level, codes);
            var direction = chosen == HarmonyPlayback.Descending ? -1 : 1;
            var layouts = codes.Select(code => CreateLayout(random, code, direction)).ToList();
            var notes = (isSameStart ? TheoryNotes.PickTogether(random, request, layouts) : null) ?? PickApart(random, request, layouts, direction);
            return codes.Zip(notes, (code, item) =>
            {
                var (symbol, name) = Describe(code, item);
                return new Example(
                    GetTopic(request.Level, code), symbol, name, $"To {name}.", Tonality.CMajor, item, chosen, DictationPlayback.CreateHarmony(item, chosen));
            }).ToList();
        }

        // Kolejno w dół interwały i akordy rozpoznaje się dopiero wtedy, gdy znane są już przewroty
        private HarmonyPlayback PickPlayback(Random random, StudyLevel level, IReadOnlyList<string> codes)
        {
            var known = new List<HarmonyPlayback> { HarmonyPlayback.Ascending };
            if (codes.All(CanSoundTogether))
            {
                known.Add(HarmonyPlayback.Together);
            }

            if (level.Number >= 4)
            {
                known.Add(HarmonyPlayback.Descending);
            }

            return known[random.Next(known.Count)];
        }

        private static IReadOnlyList<IReadOnlyList<MusicNote>> PickApart(
            Random random, EarRequest request, IEnumerable<Func<MusicNote, IReadOnlyList<MusicNote>?>> layouts, int direction)
        {
            var starts = new List<int>();
            var picked = new List<IReadOnlyList<MusicNote>>();
            foreach (var layout in layouts)
            {
                var notes = TheoryNotes.Pick(
                    random, request, start => starts.All(other => Math.Abs(other - start.MidiKey) >= MinDistance) ? layout(start) : null);
                picked.Add(notes);
                starts.Add((direction > 0 ? notes[0] : notes[^1]).MidiKey);
            }

            return picked;
        }
    }

    private sealed class IntervalMaterial : HarmonyMaterial
    {
        public IntervalMaterial() : base("intervals", "interwały", width: 9, fromClass: 1)
        {
        }

        public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level) => HarmonyAnswer.GetIntervals(level)
            .Select(answer => new EarTopic(answer.Code, answer.Title, answer.Description))
            .ToList();

        protected override EarAnswer GetTopic(StudyLevel level, string code) => HarmonyAnswer.GetIntervals(level).First(answer => answer.Code == code);

        private static MusicInterval Get(string code) => MusicInterval.All.First(interval => interval.Code == code);

        protected override bool CanSoundTogether(string code) => Get(code).Semitones > 0;

        protected override Func<MusicNote, IReadOnlyList<MusicNote>?> CreateLayout(Random random, string code, int direction)
        {
            var interval = Get(code);
            if (interval.Symbol == IntervalStep.Tritone)
            {
                // Ze słuchu to jedna odpowiedź, a w nutach są dwa zapisy
                var spellings = MusicInterval.All.Where(other => other.Semitones == interval.Semitones).ToList();
                interval = spellings[random.Next(spellings.Count)];
            }

            return start => (direction > 0 ? interval.Above(start) : interval.Below(start)) is not { } end ? null
                : direction > 0 ? new[] { start, end }
                : new[] { end, start };
        }

        protected override (string Symbol, string Name) Describe(string code, IReadOnlyList<MusicNote> notes)
        {
            var interval = MusicInterval.FindBetween(notes[0], notes[1])!.Value.Interval;
            return (interval.Symbol, $"{interval.FullName} ({interval.Symbol})");
        }

        public override IEnumerable<string> SortBySimilarity(string code, IEnumerable<string> codes) => codes
            .Where(other => other != code)
            .OrderBy(other => Math.Abs(Get(other).Semitones - Get(code).Semitones));
    }

    private sealed class ChordMaterial : HarmonyMaterial
    {
        public ChordMaterial() : base("chords", "trójdźwięki", width: 13, fromClass: 1)
        {
        }

        public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level) => TheoryChords.GetTopics(level);

        protected override EarAnswer GetTopic(StudyLevel level, string code) => TheoryChords.Get(code);

        protected override Func<MusicNote, IReadOnlyList<MusicNote>?> CreateLayout(Random random, string code, int direction)
        {
            var chord = TheoryChords.Get(code);
            return start => TheoryChords.CreateNotes(chord, start, direction);
        }

        protected override (string Symbol, string Name) Describe(string code, IReadOnlyList<MusicNote> notes)
        {
            var chord = TheoryChords.Get(code);
            return (chord.Title, TheoryChords.GetName(chord));
        }

        public override IEnumerable<string> SortBySimilarity(string code, IEnumerable<string> codes) => codes
            .Where(other => other != code)
            .OrderBy(other => TheoryChords.AreSimilar(TheoryChords.Get(other), TheoryChords.Get(code)) ? 0 : 1);
    }

    /// <summary>Gamy w górę. Odmiana melodyczna brzmi wtedy tak samo jak dorycka, więc jej tu nie ma.</summary>
    private sealed class ScaleMaterial : ExampleMaterial
    {
        /// <summary>Gama i trójdźwięk „dur” mają w programie ten sam kod, a lista „Pytaj o” pamięta zaznaczenia według kodów.</summary>
        private const string Prefix = "gama|";

        public ScaleMaterial() : base("scales", "gamy", width: 25, fromClass: 3)
        {
        }

        public override bool IsLong => true;

        public override int GetKeySignSpace(StudyLevel level) => level.Tonalities.Max(key => key.KeySignLetters.Count);

        public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level) => ScaleKind.GetTopics(level, hasMelodic: false)
            .Select(topic => topic with { Code = Prefix + topic.Code })
            .ToList();

        public override IReadOnlyList<Example> Create(
            Random random, EarRequest request, IReadOnlyList<string> codes, bool isSameStart, HarmonyPlayback? playback = null)
        {
            var kinds = codes.Select(code => ScaleKind.Get(code[Prefix.Length..])).ToList();

            // Odmiany molowe są od tej samej toniki, więc różnią się tylko podwyższonymi stopniami
            var first = PickKey(random, request.Level, kinds[0].IsMajor);
            var second = isSameStart ? GetParallel(first) : PickKey(random, request.Level, !first.IsMajor);
            return kinds.Select(kind =>
            {
                var key = kind.IsMajor == first.IsMajor ? first : second;
                var notes = key.CreateScale(kind.Variant, request.Bass).Take(ScaleKind.Octave).ToList();
                var name = kind.IsMajor ? key.Name : $"{key.Name} {kind.ShortTitle}";
                return new Example(
                    kind.Answer with { Code = Prefix + kind.Answer.Code }, name, name, kind.Explain(key), key, notes, HarmonyPlayback.Ascending,
                    EarScore.CreateMelody(notes, step: 0.42, last: 1.1));
            }).ToList();
        }

        private static Tonality PickKey(Random random, StudyLevel level, bool isMajor)
        {
            var keys = EarKeys.Get(level, isMajor);
            return keys[random.Next(keys.Count)];
        }

        /// <summary>Tonacja jednoimienna, np. a-moll dla A-dur.</summary>
        private static Tonality GetParallel(Tonality key) => Tonality.All.First(
            other => other.IsMajor != key.IsMajor && string.Equals(GetTonic(other), GetTonic(key), StringComparison.OrdinalIgnoreCase));

        private static string GetTonic(Tonality key) => key.Name.Split('-')[0];

        public override IEnumerable<string> SortBySimilarity(string code, IEnumerable<string> codes) => codes.Where(other => other != code);
    }
}
