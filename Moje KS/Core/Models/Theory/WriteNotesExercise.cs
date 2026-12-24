using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Zapisywanie na pięciolinii nut o podanych nazwach.</summary>
public sealed class WriteNotesExercise : BuildExercise
{
    private const int NotesInTask = 4;
    private const string Letters = "letter";
    private const string FullNames = "full";
    private const string Solmization = "solmization";

    private static readonly EarSettingItem[] Names =
    {
        new(Letters, "literowe (e¹)"),
        new(FullNames, "pełne (e razkreślne)"),
        new(Solmization, "solmizacyjne (mi)")
    };

    /// <param name="FromClass">Od tej klasy pozycja jest na liście.</param>
    /// <param name="SelectedFrom">Od tej klasy jest od razu zaznaczona.</param>
    private sealed record NoteKind(string Code, string Title, string Description, string[] Signs, int FromClass, int SelectedFrom);

    private static readonly NoteKind[] Kinds =
    {
        new("natural", "bez znaków", "c, d, e, f, g, a, h", new[] { "none" }, 1, 1),
        new("sharp", "z krzyżykiem", "np. fis, cis", new[] { "sharp" }, 1, 2),
        new("flat", "z bemolem", "np. b, es", new[] { "flat" }, 1, 2),
        new("double", "podwójne", "podwójny krzyżyk i podwójny bemol, np. fisis, heses", new[] { "double-sharp", "double-flat" }, 5, 7)
    };

    public WriteNotesExercise(Random? random = null) : base(random)
    {
    }

    /// <summary>W jednym zadaniu są cztery nuty.</summary>
    public override int SeriesLength => 5;

    public override EarSetting GetSetting(StudyLevel level) => new("Nazwy nut", Names, Names[0]);

    public override IReadOnlyList<EarTopic> GetTopics(StudyLevel level, string? setting) => Kinds
        .Where(kind => level.Number >= kind.FromClass)
        .Select(kind => new EarTopic(kind.Code, kind.Title, kind.Description, level.Number >= kind.SelectedFrom))
        .ToList();

    public override BuildTask Create(EarRequest request)
    {
        var notes = CreateNotes(request);
        var isSolmization = request.Setting == Solmization;
        Func<MusicNote, string> getName = request.Setting switch
        {
            Solmization => note => note.SolmizationName + GetSymbol(note.ChromaticSign),
            FullNames => note => note.FullName,
            _ => TheoryText.GetMarkedName
        };
        var hasSigns = notes.Any(note => note.ChromaticSign != "none");
        return new BuildTask(
            $"Zapisz nuty: {string.Join(", ", notes.Select(getName))}.",
            "Kliknij na pięciolinii nad każdą nazwą." + (hasSigns ? " Znak dodasz przyciskiem pod nutami." : string.Empty)
                + (isSolmization ? " Oktawa może być dowolna." : string.Empty),
            "Wszystkie nuty są na swoich miejscach.", Tonality.CMajor, request.Bass,
            notes.Select(note => new BuildSlot(new[] { note }, getName(note)) { EndLine = SheetBarLine.Single }).ToList())
        {
            Octaves = isSolmization ? BuildOctaves.Any : BuildOctaves.Exact,
            HasDoubleSigns = request.Topics.Contains("double"),
            HasLetterKeys = false,
            Explain = check => Explain(check, request.Bass, getName),
            CreateResults = check => check.Slots
                .Select((slot, index) => CreateResult(getName(notes[index]), slot.IsRight, slot.Written.Select(getName).FirstOrDefault()))
                .ToList()
        };
    }

    private IReadOnlyList<MusicNote> CreateNotes(EarRequest request)
    {
        var (from, to) = request.Bass ? request.Level.BassNotes : request.Level.TrebleNotes;
        var notes = new List<MusicNote>();
        for (var attempt = 0; notes.Count < NotesInTask && attempt < NotesInTask * Kinds.Length; attempt++)
        {
            var code = DrawTopic(request.Topics);
            var kind = Kinds.First(item => item.Code == code);
            var candidates = Enumerable.Range(from, to - from + 1)
                .SelectMany(number => kind.Signs.Select(sign => new MusicNote(number, sign)))
                .Where(note => IsUsed(note, request.Level) && notes.All(other => other.Number != note.Number))
                .ToList();

            // Ta sama nazwa w innej oktawie trafia się tylko wtedy, gdy zakres jest wąski
            var fresh = candidates.Where(note => notes.All(other => other.NumberInOctave != note.NumberInOctave)).ToList();
            if (candidates.Count > 0)
            {
                notes.Add(Pick(fresh.Count > 0 ? fresh : candidates));
            }
        }

        return notes.Count > 0 ? notes : throw new NoMaterialException("W zakresie klasy nie ma takich nut.");
    }

    // Nuty takie jak hisis albo feses prawie się nie zdarzają
    private static bool IsUsed(MusicNote note, StudyLevel level) => note.ChromaticSign switch
    {
        "double-sharp" => note.DistanceToNext != 1,
        "double-flat" => note.DistanceToPrevious != 1,
        _ => level.Number >= 5 || !TheoryNotes.IsOdd(note)
    };

    private static string GetSymbol(string sign) => sign switch
    {
        "sharp" => "♯",
        "flat" => "♭",
        "double-sharp" => "♯♯",
        "double-flat" => "♭♭",
        _ => string.Empty
    };

    private static string Explain(BuildCheck check, bool bass, Func<MusicNote, string> getName)
    {
        var (slot, _) = check.FirstMistake!.Value;
        var (expected, written) = (slot.Expected[0], slot.Written[0]);
        var (name, writtenName) = (getName(expected), getName(written));
        var place = $"Nuta {name} leży {TheoryText.DescribePlace(expected.Number, bass)}.";
        if (written.Number == expected.Number)
        {
            return expected.ChromaticSign == "none"
                ? $"Miejsce jest dobre, ale {name} nie ma znaku."
                : $"Miejsce jest dobre, ale {name} to {expected.BaseLetterName} {DescribeSign(expected.ChromaticSign)}.";
        }

        return written.MidiKey == expected.MidiKey ? $"Zamiast {name} jest {writtenName}. Brzmi tak samo, ale to inna nuta. {place}"
            : written.NumberInOctave == expected.NumberInOctave ? $"Zamiast {name} jest {writtenName}: dobra litera, ale inna oktawa. {place}"
            : $"Zamiast {name} jest {writtenName}. {place}";
    }

    private static string DescribeSign(string sign) => sign switch
    {
        "sharp" => "z krzyżykiem",
        "flat" => "z bemolem",
        "double-sharp" => "z podwójnym krzyżykiem",
        _ => "z podwójnym bemolem"
    };
}
