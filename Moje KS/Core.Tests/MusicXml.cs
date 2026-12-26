using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace KsztalcenieSluchu.Tests;

/// <summary>Plik MusicXML ułożony tak, jak zapisuje go MuseScore 4.</summary>
internal static class MusicXml
{
    public const int Divisions = 12;

    public const string Treble = "<clef><sign>G</sign><line>2</line></clef>";
    public const string Bass = "<clef><sign>F</sign><line>4</line></clef>";
    public const string Percussion = "<clef><sign>percussion</sign></clef>";

    /// <param name="measures">Wnętrza kolejnych taktów.</param>
    public static string Create(params string[] measures) => CreateParts(measures);

    public static string CreateParts(params string[][] parts) => """
        <?xml version="1.0" encoding="UTF-8"?>
        <!DOCTYPE score-partwise PUBLIC "-//Recordare//DTD MusicXML 4.0 Partwise//EN" "http://www.musicxml.org/dtds/partwise.dtd">
        <score-partwise version="4.0">
          <work><work-title>Dyktando 1</work-title></work>
          <identification><encoding><software>MuseScore 4.4.2</software></encoding></identification>
          <defaults><scaling><millimeters>7</millimeters><tenths>40</tenths></scaling></defaults>
          <credit page="1"><credit-type>title</credit-type><credit-words>Dyktando 1</credit-words></credit>
          <part-list>
        """
        + string.Concat(parts.Select((_, index) => $"<score-part id=\"P{index + 1}\"><part-name>Flet</part-name></score-part>"))
        + "</part-list>"
        + string.Concat(parts.Select((measures, index) => $"<part id=\"P{index + 1}\">{string.Concat(measures.Select(CreateMeasure))}</part>"))
        + "</score-partwise>";

    // Takt z własnym znacznikiem, np. przedtakt, zostaje taki, jaki jest
    private static string CreateMeasure(string content, int index) =>
        content.StartsWith("<measure") ? content : $"<measure number=\"{index + 1}\" width=\"200\">{content}</measure>";

    public static string Attributes(int fifths = 0, string metre = "4/4", string clef = Treble, string mode = "") =>
        $"<attributes><divisions>{Divisions}</divisions><key><fifths>{fifths}</fifths>{mode}</key><time><beats>{metre.Split('/')[0]}</beats>"
        + $"<beat-type>{metre.Split('/')[1]}</beat-type></time>{clef}</attributes>";

    /// <summary>Nuty, np. „C4 1” (ćwierćnuta c¹), „F#5 0.5”, „Bb3 2”, „r 1”, „x 1” (perkusja), z „~” na końcu przy łuku; oddzielone przecinkami.</summary>
    public static string Notes(string notes, int voice = 1) => string.Concat(notes.Split(", ").Select(note => Note(note, voice)));

    private static string Note(string text, int voice)
    {
        var isTied = text.EndsWith('~');
        var (name, length) = text.TrimEnd('~').Split(' ') switch { var parts => (parts[0], parts[1]) };
        var isTriplet = length.EndsWith('t');
        var quarters = isTriplet ? 2 / 3.0 * double.Parse(length[..^1], System.Globalization.CultureInfo.InvariantCulture)
            : double.Parse(length, System.Globalization.CultureInfo.InvariantCulture);
        var pitch = name switch
        {
            "r" => "<rest/>",
            "R" => "<rest measure=\"yes\"/>",
            "x" => "<unpitched><display-step>E</display-step><display-octave>4</display-octave></unpitched>",
            _ => $"<pitch><step>{name[0]}</step>{Alter(name[1..^1])}<octave>{name[^1]}</octave></pitch>"
        };
        return $"<note default-x=\"80\">{pitch}<duration>{(int)System.Math.Round(quarters * Divisions)}</duration>{(isTied ? "<tie type=\"start\"/>" : string.Empty)}<voice>{voice}</voice>"
            + (name == "R" ? string.Empty : "<type>quarter</type>")
            + (isTriplet ? "<time-modification><actual-notes>3</actual-notes><normal-notes>2</normal-notes></time-modification>" : string.Empty)
            + "<stem>up</stem><lyric><text>la</text></lyric></note>";
    }

    private static string Alter(string sign) => sign switch
    {
        "" => string.Empty, "#" => "<alter>1</alter>", "b" => "<alter>-1</alter>", "##" => "<alter>2</alter>", "bb" => "<alter>-2</alter>", _ => "<alter>0.5</alter>"
    };

    public static byte[] ToBytes(string xml) => Encoding.UTF8.GetBytes(xml);

    /// <summary>Plik .mxl albo inne archiwum.</summary>
    public static byte[] Pack(params (string Name, string Text)[] files)
    {
        using var data = new MemoryStream();
        using (var archive = new ZipArchive(data, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var (name, text) in files)
            {
                using var stream = archive.CreateEntry(name).Open();
                stream.Write(Encoding.UTF8.GetBytes(text));
            }
        }

        return data.ToArray();
    }
}
