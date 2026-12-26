using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml;
using System.Xml.Linq;

namespace KsztalcenieSluchu.Models;

/// <param name="Dictation">Null, gdy plik ma coś, czego program nie umie zapisać.</param>
/// <param name="Problems">Zdania dla nauczyciela: który takt i co w nim jest.</param>
public sealed record MusicXmlResult(OwnDictation? Dictation, IReadOnlyList<string> Problems);

/// <summary>
/// Wczytuje melodię z pliku MusicXML, który zapisuje MuseScore i inne programy do nut: .musicxml, .xml albo skompresowany .mxl. Tekst,
/// dynamikę, łuki frazowe i artykulację pomija. Tego, czego uczeń nie mógłby zapisać, np. drugiego głosu, nie zgaduje, tylko o tym mówi.
/// </summary>
/// <remarks>Opis zapisu: https://www.w3.org/2021/06/musicxml40/</remarks>
public static class MusicXmlReader
{
    public const string Extensions = ".musicxml,.mxl,.xml";

    private const string NotMusicXml = "To nie jest plik MusicXML. W MuseScore wybierz „Plik”, „Eksportuj” i „MusicXML”.";
    private const string MuseScoreFile = "To jest plik samego MuseScore. Otwórz go tam i wybierz „Plik”, „Eksportuj” i „MusicXML”.";

    /// <summary>Tyle najwyżej może zajmować rozpakowany plik.</summary>
    private const int MaxLength = 20 * 1024 * 1024;

    private const string OnlyVoice = "1";

    public static MusicXmlResult Read(byte[] data, string fileName)
    {
        try
        {
            var document = Load(data, out var isMuseScore);
            return isMuseScore ? Fail(MuseScoreFile)
                : document?.Root is not { } root ? Fail(NotMusicXml)
                : root.Name.LocalName switch
                {
                    "score-partwise" => new Reader(root, fileName).Read(),
                    "museScore" => Fail(MuseScoreFile),
                    "score-timewise" => Fail("Ten plik MusicXML ma układ „timewise”, którego program nie czyta. Zapisz go jeszcze raz w MuseScore."),
                    _ => Fail(NotMusicXml)
                };
        }
        catch (Exception error) when (error is XmlException or InvalidDataException or FormatException or OverflowException)
        {
            return Fail(NotMusicXml);
        }
    }

    private static MusicXmlResult Fail(string problem) => new(null, new[] { problem });

    // ---- Plik ----

    private static XDocument? Load(byte[] data, out bool isMuseScore)
    {
        isMuseScore = false;
        if (data.Length < 2 || data[0] != 'P' || data[1] != 'K')
        {
            return Parse(data);
        }

        using var archive = new ZipArchive(new MemoryStream(data), ZipArchiveMode.Read);
        isMuseScore = archive.Entries.Any(entry => entry.FullName.EndsWith(".mscx", StringComparison.OrdinalIgnoreCase));
        if (isMuseScore)
        {
            return null;
        }

        // Spis zawartości wskazuje plik z nutami; bez niego jest nim jedyny XML poza folderem META-INF
        const string contents = "META-INF/container.xml";
        var path = archive.GetEntry(contents) is { } list
            ? Parse(ReadEntry(list)).Descendants().FirstOrDefault(element => element.Name.LocalName == "rootfile")?.Attribute("full-path")?.Value
            : null;
        var score = path is not null ? archive.GetEntry(path)
            : archive.Entries.FirstOrDefault(entry => !entry.FullName.StartsWith("META-INF", StringComparison.Ordinal)
                && (entry.Name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase) || entry.Name.EndsWith(".musicxml", StringComparison.OrdinalIgnoreCase)));
        return score is null ? null : Parse(ReadEntry(score));
    }

    private static byte[] ReadEntry(ZipArchiveEntry entry)
    {
        using var stream = entry.Open();
        using var data = new MemoryStream();
        var buffer = new byte[64 * 1024];
        for (var count = stream.Read(buffer); count > 0; count = stream.Read(buffer))
        {
            data.Write(buffer, 0, count);
            if (data.Length > MaxLength)
            {
                throw new InvalidDataException("Plik jest za duży.");
            }
        }

        return data.ToArray();
    }

    // Opisu formatu (DTD) nie pobiera się z internetu
    private static XDocument Parse(byte[] data)
    {
        using var reader = XmlReader.Create(
            new MemoryStream(data), new XmlReaderSettings { DtdProcessing = DtdProcessing.Ignore, XmlResolver = null, MaxCharactersInDocument = MaxLength });
        return XDocument.Load(reader);
    }

    // ---- Nuty ----

    private sealed record Item(string Voice, bool IsRest, int Duration, DictationNote? Note);

    private sealed record Bar(string Name, List<Item> Items)
    {
        public int Length => Items.Sum(item => item.Duration);
        public bool IsEmpty => Items.All(item => item.IsRest);
    }

    private sealed class Reader
    {
        private readonly XElement _root;
        private readonly string _fileName;
        private readonly List<string> _problems = new();

        private int _divisions = 1;
        private (int Beats, int Unit)? _time;
        private int? _fifths;
        private bool _isMinor;
        private string? _clef;
        private bool _isUnpitched;
        private string _bar = string.Empty;

        public Reader(XElement root, string fileName) => (_root, _fileName) = (root, fileName);

        private bool IsRhythmOnly => _clef == "percussion" || _isUnpitched;
        private bool IsBass => _clef == "F4";

        public MusicXmlResult Read()
        {
            var parts = Children(_root, "part").Where(part => part.Descendants().Any(IsSound)).ToList();
            if (parts.Count != 1)
            {
                return Fail(parts.Count == 0
                    ? "W pliku nie ma nut."
                    : "Nuty są dla więcej niż jednego instrumentu. Dyktando musi być na jeden.");
            }

            var measures = Children(parts[0], "measure").ToList();
            var bars = measures.Select(ReadBar).ToList();
            var voices = bars.SelectMany(bar => bar.Items).Where(item => !item.IsRest).Select(item => item.Voice).Distinct().ToList();
            if (voices.Count > 1)
            {
                var first = bars.First(bar => bar.Items.Any(item => !item.IsRest && item.Voice != voices[0]));
                _problems.Add($"{first.Name}: drugi głos. Dyktando musi być na jeden głos.");
            }

            bars = bars.Select(bar => bar with { Items = bar.Items.Where(item => item.Voice == voices.FirstOrDefault()).ToList() }).ToList();
            if (_time is not { } time)
            {
                Add("W pliku nie ma metrum.");
            }
            else if (FindMetre(time.Beats, time.Unit, bars) is not { } metre)
            {
                Add($"Program nie ma metrum {time.Beats}/{time.Unit}.");
            }
            else if (_problems.Count == 0 && CreateBars(bars, metre) is { } result)
            {
                return Create(result.Bars, metre, result.Upbeat);
            }

            return new MusicXmlResult(null, _problems.Distinct().ToList());
        }

        private void Add(string problem) => _problems.Add(problem);

        private void AddInBar(string problem) => _problems.Add($"{_bar}: {problem}");

        private MusicXmlResult Create(IReadOnlyList<IReadOnlyList<DictationNote>> bars, Metre metre, int upbeat)
        {
            var dictation = new OwnDictation(GetTitle(), GetTonality(bars), metre, IsBass, bars)
            {
                IsRhythmOnly = IsRhythmOnly,
                Upbeat = upbeat,
                Tempo = GetTempo()
            };
            return dictation.IsValid ? new MusicXmlResult(dictation, Array.Empty<string>())
                : Fail("Dyktando musi mieć co najmniej dwie nuty, a łuk może łączyć tylko dwie takie same obok siebie.");
        }

        private Bar ReadBar(XElement measure, int index)
        {
            _bar = $"Takt {measure.Attribute("number")?.Value ?? $"{index + 1}"}";
            if (measure.Attribute("implicit")?.Value == "yes" && index == 0)
            {
                _bar = "Przedtakt";
            }

            var bar = new Bar(_bar, new List<Item>());
            foreach (var element in measure.Elements())
            {
                switch (element.Name.LocalName)
                {
                    case "attributes":
                        ReadAttributes(element);
                        break;
                    case "note":
                        if (ReadNote(element) is { } item)
                        {
                            bar.Items.Add(item);
                        }

                        break;
                    case "barline" when Children(element, "repeat").Any() || Children(element, "ending").Any():
                        AddInBar("znak powtórki. Zapisz powtarzane takty jeszcze raz.");
                        break;
                }
            }

            return bar;
        }

        private void ReadAttributes(XElement attributes)
        {
            if (Child(attributes, "divisions") is { } divisions)
            {
                _divisions = Math.Max(1, ToInt(divisions.Value));
            }

            if (Child(attributes, "staves") is { } staves && ToInt(staves.Value) > 1)
            {
                Add("Nuty są na dwóch pięcioliniach. Dyktando musi być na jednej.");
            }

            if (Child(attributes, "time") is { } time)
            {
                if (Child(time, "senza-misura") is not null || Children(time, "beats").Count() != 1 || !int.TryParse(Child(time, "beats")!.Value, out var beats))
                {
                    AddInBar("metrum, którego program nie ma.");
                }
                else
                {
                    var value = (beats, ToInt(Child(time, "beat-type")?.Value ?? string.Empty));
                    Check(_time is null || _time == value, "zmiana metrum.");
                    _time ??= value;
                }
            }

            if (Child(attributes, "key") is { } key)
            {
                if (Child(key, "fifths") is not { } fifths)
                {
                    AddInBar("nietypowe znaki przy kluczu.");
                }
                else
                {
                    var value = ToInt(fifths.Value);
                    Check(_fifths is null || _fifths == value, "zmiana tonacji.");
                    Check(Math.Abs(value) <= Tonality.MaxKeySigns, "za dużo znaków przy kluczu.");
                    _fifths ??= value;
                    _isMinor = Child(key, "mode")?.Value.Trim() == "minor";
                }
            }

            if (Child(attributes, "clef") is { } clef)
            {
                var sign = Child(clef, "sign")?.Value.Trim();
                var octave = Child(clef, "clef-octave-change") is { } change && ToInt(change.Value) != 0;
                var name = sign == "percussion" ? sign : $"{sign}{Child(clef, "line")?.Value.Trim()}";
                Check(!octave && name is "percussion" or "G2" or "F4", "klucz, którego program nie ma. Może być wiolinowy albo basowy.");
                Check(_clef is null || _clef == name, "zmiana klucza.");
                _clef ??= name;
            }

            void Check(bool isRight, string problem)
            {
                if (!isRight)
                {
                    AddInBar(problem);
                }
            }
        }

        private Item? ReadNote(XElement note)
        {
            // Małe nuty podpowiadają, co gra kto inny
            if (Child(note, "cue") is not null)
            {
                return null;
            }

            if (Child(note, "grace") is not null)
            {
                AddInBar("przednutka.");
                return null;
            }

            if (Child(note, "chord") is not null)
            {
                AddInBar("dwie nuty naraz. Dyktando musi być na jeden głos.");
                return null;
            }

            var rest = Child(note, "rest");
            var length = (long)ToInt(Child(note, "duration")?.Value ?? string.Empty) * RhythmicValue.Quarter;
            var duration = length % _divisions == 0 ? (int)(length / _divisions) : 0;
            var voice = Child(note, "voice")?.Value.Trim() ?? OnlyVoice;
            if (rest is not null)
            {
                // Pauza na cały takt nie ma wartości, a tylko długość
                var isWhole = rest.Attribute("measure")?.Value == "yes" || Child(note, "type") is null;
                return new Item(voice, IsRest: true, duration, isWhole || CheckValue(note, duration) ? null : NoNote);
            }

            _isUnpitched |= Child(note, "unpitched") is not null;
            if (!CheckValue(note, duration))
            {
                return new Item(voice, IsRest: false, duration, NoNote);
            }

            var isTied = Children(note, "tie").Any(tie => tie.Attribute("type")?.Value == "start");
            var pitch = Child(note, "pitch");
            if (IsRhythmOnly || pitch is null)
            {
                return new Item(voice, IsRest: false, duration, DictationNote.Create(DictationNote.MiddleTreble, "none", duration) with { IsTied = isTied });
            }

            const int octaveSteps = 7;
            const int middleOctave = 4;
            const int middleC = 23;
            var step = "CDEFGAB".IndexOf(Child(pitch, "step")?.Value.Trim() ?? " ", StringComparison.Ordinal);
            var number = middleC + (ToInt(Child(pitch, "octave")?.Value ?? string.Empty) - middleOctave) * octaveSteps + step;
            var sign = double.Parse(Child(pitch, "alter")?.Value ?? "0", CultureInfo.InvariantCulture) switch
            {
                0 => "none", 1 => "sharp", 2 => "double-sharp", -1 => "flat", -2 => "double-flat", _ => null
            };
            var (from, to) = OwnDictation.GetRange(IsBass);
            if (step < 0 || sign is null)
            {
                AddInBar("dźwięk, którego program nie umie zapisać.");
            }
            else if (number < from || number > to)
            {
                AddInBar("nuta za nisko albo za wysoko dla tego klucza.");
            }
            else
            {
                return new Item(voice, IsRest: false, duration, DictationNote.Create(number, sign, duration) with { IsTied = isTied });
            }

            return new Item(voice, IsRest: false, duration, NoNote);
        }

        private static DictationNote? NoNote => null;

        private bool CheckValue(XElement note, int duration)
        {
            if (Child(note, "time-modification") is { } group
                && (ToInt(Child(group, "actual-notes")?.Value ?? string.Empty), ToInt(Child(group, "normal-notes")?.Value ?? string.Empty)) is not (3, 2))
            {
                AddInBar("nietypowa grupa rytmiczna, np. duola albo kwintola. Program zna tylko triolę.");
                return false;
            }

            if (RhythmicValue.FromDuration(duration) is not null)
            {
                return true;
            }

            AddInBar(Children(note, "dot").Count() > 1 ? "nuta z dwiema kropkami. Użyj łuku." : "wartość nuty, której program nie ma.");
            return false;
        }

        // ---- Takty ----

        private (IReadOnlyList<IReadOnlyList<DictationNote>> Bars, int Upbeat)? CreateBars(List<Bar> bars, Metre metre)
        {
            // Nowy plik w MuseScore ma na końcu puste takty
            var used = bars.Take(bars.FindLastIndex(bar => !bar.IsEmpty) + 1).SkipWhile(bar => bar.IsEmpty).ToList();
            var upbeat = used.Count > 1 && used[0].Length < metre.Length ? used[0].Length : 0;
            var count = upbeat > 0 ? used.Count - 1 : used.Count;
            if (count > OwnDictation.MaxBars)
            {
                Add($"Dyktando ma {PolishText.Count(count, "takt", "takty", "taktów")}, a może mieć najwyżej {OwnDictation.MaxBars}.");
                return null;
            }

            if (upbeat > 0)
            {
                TrimLast(used[^1], metre.Length - upbeat);
            }

            var result = new List<IReadOnlyList<DictationNote>>();
            foreach (var (bar, index) in used.Select((bar, index) => (bar, index)))
            {
                var length = Dictation.GetLength(metre, upbeat, index, used.Count);
                if (bar.Length != length)
                {
                    Add(upbeat > 0 && index == used.Count - 1 && bar.Length == metre.Length
                        ? "Melodia zaczyna się przedtaktem, więc ostatni takt musi być o niego krótszy."
                        : $"{bar.Name}: {(bar.Length < length ? "za mało nut" : "za dużo nut")} na metrum {metre.Beats}/{metre.Unit}.");
                }
                else if (bar.IsEmpty && length != RhythmicValue.Whole)
                {
                    Add($"{bar.Name}: pauza na cały takt. Program ma ją tylko w takcie 4/4.");
                }
                else if (bar.Items.Select(item => item.Note ?? CreateRest(bar, item)).ToList() is var notes && !notes.Contains(null))
                {
                    result.Add(notes.OfType<DictationNote>().ToList());
                    if (HasBrokenTriplet(bar.Items, upbeat > 0 && index == 0 ? metre.Length - upbeat : 0))
                    {
                        Add($"{bar.Name}: triola, która nie zaczyna się razem z miarą albo nie jest z trzech nut.");
                    }
                }
            }

            return _problems.Count == 0 ? (result, upbeat) : null;
        }

        private DictationNote? CreateRest(Bar bar, Item item)
        {
            if (RhythmicValue.FromDuration(item.Duration) is not null)
            {
                return DictationNote.CreateRest(item.Duration, IsBass);
            }

            Add($"{bar.Name}: pauza, której program nie ma.");
            return null;
        }

        // Kto nie skrócił ostatniego taktu, ma na jego końcu pauzy
        private static void TrimLast(Bar bar, int length)
        {
            while (bar.Length > length && bar.Items.Count > 0 && bar.Items[^1].IsRest && bar.Length - bar.Items[^1].Duration >= length)
            {
                bar.Items.RemoveAt(bar.Items.Count - 1);
            }
        }

        // Program rysuje triolę jako trzy kolejne takie same wartości
        private static bool HasBrokenTriplet(IReadOnlyList<Item> items, int start)
        {
            var position = start;
            for (var index = 0; index < items.Count; index++)
            {
                var duration = items[index].Duration;
                if (!IsTriplet(duration))
                {
                    position += duration;
                    continue;
                }

                var length = 3 * duration;
                if (position % length != 0 || index + 3 > items.Count || items.Skip(index).Take(3).Any(item => item.Duration != duration))
                {
                    return true;
                }

                position += length;
                index += 2;
            }

            return false;
        }

        private static bool IsTriplet(int duration) => RhythmicValue.FromDuration(duration) is { IsTriplet: true };

        // Takt 5/8 i 7/8 dzieli się na dwa sposoby. Właściwy jest ten, w którym na początku grup zaczyna się najwięcej nut
        private static Metre? FindMetre(int beats, int unit, IReadOnlyList<Bar> bars) => Metre.All
            .Where(metre => metre.IsWritten && metre.Beats == beats && metre.Unit == unit)
            .MaxBy(metre => bars.Sum(bar =>
            {
                var position = 0;
                return bar.Items.Count(item =>
                {
                    var isOnBorder = position < metre.Length && metre.IsGroupBorder(position);
                    position += item.Duration;
                    return isOnBorder;
                });
            }));

        // ---- Opis ----

        private Tonality GetTonality(IReadOnlyList<IReadOnlyList<DictationNote>> bars)
        {
            var fifths = IsRhythmOnly ? 0 : _fifths ?? 0;
            var major = Tonality.All.First(tonality =>
                tonality.IsMajor && tonality.KeySignLetters.Count == Math.Abs(fifths) && (fifths == 0 || tonality.KeySign == (fifths > 0 ? "krzyzyk" : "bemol")));
            var minor = major.Relative;

            // MuseScore zwykle nie zapisuje trybu, ale melodia kończy się na tonice
            var last = bars.SelectMany(bar => bar).Last(note => !note.IsRest).Note;
            return !IsRhythmOnly && (_isMinor || last.LetterName == minor.Name.Split('-')[0]) ? minor : major;
        }

        private double? GetTempo()
        {
            var text = _root.Descendants().Where(element => element.Name.LocalName == "sound").Select(sound => sound.Attribute("tempo")?.Value).FirstOrDefault(tempo => tempo is not null);
            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var tempo) && tempo > 0
                ? Math.Clamp(Math.Round(tempo / 2) * 2, OwnDictation.SlowestTempo, OwnDictation.FastestTempo)
                : null;
        }

        private string GetTitle()
        {
            var title = new[] { Child(_root, "work") is { } work ? Child(work, "work-title") : null, Child(_root, "movement-title") }
                .Select(element => element?.Value)
                .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text) && !text.StartsWith("Untitled", StringComparison.OrdinalIgnoreCase)
                    && !text.StartsWith("Bez tytułu", StringComparison.OrdinalIgnoreCase));
            title = string.Join(' ', (title ?? Path.GetFileNameWithoutExtension(_fileName)).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
            return title.Length == 0 ? "Dyktando" : title.Length > OwnDictation.MaxTitle ? title[..OwnDictation.MaxTitle].TrimEnd() + "…" : title;
        }

        // ---- XML ----

        private static bool IsSound(XElement element) =>
            element.Name.LocalName == "note" && Child(element, "rest") is null && Child(element, "cue") is null && Child(element, "duration") is not null;

        private static IEnumerable<XElement> Children(XElement parent, string name) => parent.Elements().Where(element => element.Name.LocalName == name);

        private static XElement? Child(XElement parent, string name) => Children(parent, name).FirstOrDefault();

        private static int ToInt(string text) => int.Parse(text.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
    }
}
