using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;
using static KsztalcenieSluchu.Tests.MusicXml;

namespace KsztalcenieSluchu.Tests.Rhythm;

/// <summary>Melodia z MuseScore: co program wczytuje, a o czym mówi, że tego nie umie.</summary>
[DisplayName("22. Pliki z MuseScore")]
public sealed class MusicXmlReaderTests
{
    private const string TwoNotes = "C4 2, C4 2";

    private static MusicXmlResult Read(string xml, string name = "Moje dyktando.musicxml") => MusicXmlReader.Read(ToBytes(xml), name);

    private static OwnDictation Load(params string[] measures)
    {
        var (dictation, problems) = Read(MusicXml.Create(measures));
        Assert.True(dictation is not null, string.Join(" ", problems));
        Assert.Empty(problems);
        return dictation!;
    }

    private static string GetProblem(params string[] measures) => GetProblemOf(MusicXml.Create(measures));

    private static string GetProblemOf(string xml)
    {
        var (dictation, problems) = Read(xml);
        Assert.Null(dictation);
        return Assert.Single(problems);
    }

    [Fact]
    public void Melody_is_read_exactly()
    {
        var dictation = Load(
            Attributes(fifths: 2, metre: "3/4") + "<direction><sound tempo=\"72\"/></direction>" + Notes("D4 1, F#4 0.5, G4 0.5, A4 1"),
            Notes("B4 1.5, C5 0.25, C#5 0.25, r 1"),
            Notes("D5 0.5t, C#5 0.5t, B4 0.5t, A4 2~"),
            Notes("A4 1, D4 2"));
        Assert.Equal(("Dyktando 1", "D-dur", "3/4", 72d, false, false, 0),
            (dictation.Title, dictation.Tonality.Name, dictation.Metre.ToString(), dictation.Tempo, dictation.Bass, dictation.IsRhythmOnly, dictation.Upbeat));
        Assert.Equal(
            "24n48 26s24 27n24 28n48|29n72 30n12 30s12 p48|31n16 30s16 29n16 28n96~|28n48 24n96", dictation.CreateCode());
        Assert.Equal(new[] { "d razkreślne", "fis razkreślne" }, dictation.Bars[0].Take(2).Select(note => note.Note.FullName));
    }

    [Theory]
    [InlineData("C", 4, 60)]
    [InlineData("B", 3, 59)]
    [InlineData("A", 5, 81)]
    public void Notes_have_the_right_height(string step, int octave, int key)
    {
        var dictation = Load(Attributes() + Notes($"{step}{octave} 2, C4 2"));
        Assert.Equal(key, dictation.Bars[0][0].Note.MidiKey);
        Assert.Equal(key, NoteSoundKey(dictation));

        static int NoteSoundKey(OwnDictation dictation) =>
            DictationPlayback.Create(new[] { dictation.Bars }, dictation.Metre, 60, isFlat: false, countIn: false, hasPulse: false, 0)[0].MidiKey;
    }

    [Fact]
    public void Bass_clef_and_double_signs_are_read()
    {
        var dictation = Load(Attributes(fifths: -3, clef: MusicXml.Bass, mode: "<mode>minor</mode>") + Notes("C3 1, Eb3 1, Bbb2 1, F##3 1"));
        Assert.Equal((true, "c-moll"), (dictation.Bass, dictation.Tonality.Name));
        Assert.Equal(new[] { 48, 51, 45, 55 }, dictation.Bars[0].Select(note => note.Note.MidiKey));
    }

    // MuseScore zwykle nie zapisuje trybu
    [Theory]
    [InlineData(0, "", "A4 4", "a-moll")]
    [InlineData(0, "", "C4 4", "C-dur")]
    [InlineData(0, "", "G4 4", "C-dur")]
    [InlineData(1, "<mode>major</mode>", "E4 4", "e-moll")]
    [InlineData(1, "<mode>minor</mode>", "B4 4", "e-moll")]
    [InlineData(-2, "<mode>none</mode>", "Bb4 4", "B-dur")]
    [InlineData(3, "", "F#4 4", "fis-moll")]
    [InlineData(-7, "", "Cb5 4", "Ces-dur")]
    [InlineData(7, "", "C#5 4", "Cis-dur")]
    public void Key_is_found_from_the_last_note(int fifths, string mode, string last, string expected) =>
        Assert.Equal(expected, Load(Attributes(fifths, mode: mode) + Notes("E4 4"), Notes(last)).Tonality.Name);

    [Fact]
    public void Rhythm_alone_comes_from_percussion()
    {
        var dictation = Load(Attributes(metre: "2/4", clef: Percussion) + Notes("x 1, x 0.5, x 0.5"), Notes("x 1.5, r 0.5"));
        Assert.Equal((true, "29n48 29n24 29n24|29n72 p24"), (dictation.IsRhythmOnly, dictation.CreateCode()));

        // Bez klucza perkusyjnego też to widać po nutach
        Assert.True(Load(Attributes() + Notes("x 2, x 2")).IsRhythmOnly);
    }

    // ---- Takty ----

    [Fact]
    public void Upbeat_is_recognised()
    {
        const string upbeat = "<measure number=\"0\" implicit=\"yes\">";
        var dictation = Load(upbeat + Attributes(metre: "3/4") + Notes("G4 1") + "</measure>", Notes("C5 2, B4 1"), Notes("C5 2"));
        Assert.Equal((48, 2), (dictation.Upbeat, dictation.CreateDictation(DictationKind.MelodyRhythm, isRhythmOnly: false).NumberedBars));

        // Ostatni takt nieskrócony, ale z pauzą na końcu
        Assert.Equal("28n96", Load(upbeat + Attributes(metre: "3/4") + Notes("G4 1") + "</measure>", Notes("C5 2, B4 1"), Notes("A4 2, r 1")).CreateCode().Split('|')[^1]);
        Assert.Equal("Melodia zaczyna się przedtaktem, więc ostatni takt musi być o niego krótszy.",
            GetProblem(upbeat + Attributes(metre: "3/4") + Notes("G4 1") + "</measure>", Notes("C5 2, B4 1"), Notes("C5 3")));

        // Triola wypada na mierze liczonej od końca przedtaktu
        Assert.Equal(72, Load(upbeat + Attributes() + Notes("G4 0.5, G4 0.5t, A4 0.5t, B4 0.5t") + "</measure>", Notes("C5 4"), Notes("C5 2, G4 0.5")).Upbeat);

        // Przedtaktu nie wlicza się do szesnastu
        Assert.Equal(17, Load(Enumerable.Repeat(Notes("C5 4"), 15).Prepend(upbeat + Attributes() + Notes("G4 1") + "</measure>").Append(Notes("C5 3")).ToArray()).Bars.Count);
    }

    [Fact]
    public void Empty_bars_around_the_melody_are_skipped()
    {
        var dictation = Load(Attributes() + Notes("R 4"), Notes("C4 2, D4 2"), Notes("R 4"), Notes("C4 4"), Notes("R 4"), Notes("R 4"));
        Assert.Equal("23n96 24n96|p192|23n192", dictation.CreateCode());
        Assert.Equal("Takt 2: pauza na cały takt. Program ma ją tylko w takcie 4/4.",
            GetProblem(Attributes(metre: "3/4") + Notes("C4 3"), Notes("R 3"), Notes("C4 3")));
    }

    [Fact]
    public void Lowest_and_highest_notes_are_the_ones_pupils_can_write()
    {
        Assert.Equal((18, 40), Load(Attributes() + Notes("E3 2, F6 2")).Range);
        Assert.Equal((5, 26), Load(Attributes(clef: MusicXml.Bass) + Notes("F1 2, F4 2")).Range);
        Assert.StartsWith("Takt 1: nuta za nisko", GetProblem(Attributes() + Notes("D3 2, E6 2")));
        Assert.StartsWith("Takt 1: nuta za nisko", GetProblem(Attributes() + Notes("E3 2, G6 2")));
    }

    [Theory]
    [InlineData("C4 1, D4 1, E4 1", "Takt 2: za mało nut na metrum 4/4.")]
    [InlineData("C4 1, D4 1, E4 1, F4 1, G4 1", "Takt 2: za dużo nut na metrum 4/4.")]
    [InlineData("C4 3.5, D4 0.5", "Takt 2: wartość nuty, której program nie ma.")]
    [InlineData("C2 4", "Takt 2: nuta za nisko albo za wysoko dla tego klucza.")]
    [InlineData("C8 4", "Takt 2: nuta za nisko albo za wysoko dla tego klucza.")]
    [InlineData("C?4 4", "Takt 2: dźwięk, którego program nie umie zapisać.")]
    [InlineData("C4 0.5, D4 0.5t, E4 0.5t, F4 0.5t, G4 0.5, A4 2", "Takt 2: triola, która nie zaczyna się razem z miarą albo nie jest z trzech nut.")]
    [InlineData("C4 1t, D4 0.5t, E4 1, F4 2", "Takt 2: triola, która nie zaczyna się razem z miarą albo nie jest z trzech nut.")]
    public void Bad_bar_is_named(string bar, string problem) => Assert.Equal(problem, GetProblem(Attributes() + Notes(TwoNotes), Notes(bar), Notes("C4 4")));

    [Fact]
    public void Things_the_program_cannot_write_are_named()
    {
        var note = Notes("C4 4");
        string InSecondBar(string bar) => GetProblem(Attributes() + note, bar, note);
        Assert.Equal("Takt 2: dwie nuty naraz. Dyktando musi być na jeden głos.", InSecondBar(Notes("C4 4") + Notes("E4 4").Replace("<pitch>", "<chord/><pitch>")));
        Assert.Equal("Takt 2: przednutka.", InSecondBar("<note><grace/><pitch><step>D</step><octave>4</octave></pitch><voice>1</voice></note>" + note));
        Assert.Equal("Takt 2: drugi głos. Dyktando musi być na jeden głos.", InSecondBar(note + "<backup><duration>48</duration></backup>" + Notes("E4 4", voice: 2)));
        Assert.Equal("Takt 2: znak powtórki. Zapisz powtarzane takty jeszcze raz.", InSecondBar(note + "<barline><repeat direction=\"backward\"/></barline>"));
        Assert.Equal("Takt 2: znak powtórki. Zapisz powtarzane takty jeszcze raz.", InSecondBar(note + "<barline><ending number=\"1\" type=\"stop\"/></barline>"));
        Assert.Equal("Takt 2: zmiana metrum.", InSecondBar("<attributes><time><beats>3</beats><beat-type>4</beat-type></time></attributes>" + note));
        Assert.Equal("Takt 2: zmiana tonacji.", InSecondBar("<attributes><key><fifths>1</fifths></key></attributes>" + note));
        Assert.Equal("Takt 2: zmiana klucza.", InSecondBar($"<attributes>{MusicXml.Bass}</attributes>" + note));
        Assert.Equal("Takt 1: klucz, którego program nie ma. Może być wiolinowy albo basowy.", GetProblem(Attributes(clef: "<clef><sign>C</sign><line>3</line></clef>") + note));
        Assert.Equal("Takt 1: klucz, którego program nie ma. Może być wiolinowy albo basowy.",
            GetProblem(Attributes(clef: "<clef><sign>G</sign><line>2</line><clef-octave-change>-1</clef-octave-change></clef>") + note));
        Assert.Equal("Takt 2: nietypowa grupa rytmiczna, np. duola albo kwintola. Program zna tylko triolę.", InSecondBar(
            Notes("C4 1").Replace("<stem>", "<time-modification><actual-notes>2</actual-notes><normal-notes>3</normal-notes></time-modification><stem>") + Notes("C4 3")));
        Assert.Equal("Takt 2: nuta z dwiema kropkami. Użyj łuku.", InSecondBar(Notes("C4 1.75").Replace("<stem>", "<dot/><dot/><stem>") + Notes("C4 0.25, C4 2")));
        Assert.Equal("Program nie ma metrum 11/8.", GetProblem(Attributes(metre: "11/8") + Notes("C4 1.5, D4 4")));
        Assert.Equal("Nuty są na dwóch pięcioliniach. Dyktando musi być na jednej.", GetProblem(Attributes().Replace("<clef>", "<staves>2</staves><clef>") + note));
        Assert.Equal("Nuty są dla więcej niż jednego instrumentu. Dyktando musi być na jeden.",
            GetProblemOf(CreateParts(new[] { Attributes() + note }, new[] { Attributes() + note })));
        Assert.Equal("Dyktando ma 18 taktów, a może mieć najwyżej 16.", GetProblem(Enumerable.Repeat(note, 17).Prepend(Attributes() + note).ToArray()));
        Assert.Equal("Dyktando ma 17 taktów, a może mieć najwyżej 16.", GetProblem(Enumerable.Repeat(note, 16).Prepend(Attributes() + note).ToArray()));
        Assert.Equal("W pliku nie ma nut.", GetProblem(Attributes() + Notes("R 4")));
        Assert.Equal("Dyktando musi mieć co najmniej dwie nuty, a łuk może łączyć tylko dwie takie same obok siebie.", GetProblem(Attributes() + note));
        Assert.Equal("Dyktando musi mieć co najmniej dwie nuty, a łuk może łączyć tylko dwie takie same obok siebie.", GetProblem(Attributes() + Notes("C4 2~, D4 2")));
    }

    [Fact]
    public void All_problems_are_listed_at_once()
    {
        var (_, problems) = Read(MusicXml.Create(Attributes() + Notes("C2 4"), Notes("C4 4"), Notes("C8 4"), Notes("C4 3.5, D4 0.5")));
        Assert.Equal(new[] { "Takt 1", "Takt 3", "Takt 4" }, problems.Select(problem => problem.Split(':')[0]));
    }

    [Fact]
    public void Unimportant_things_are_ignored()
    {
        // Pusty drugi instrument, pusty drugi głos, małe nuty i 16 taktów
        var note = Notes("C4 4");
        var rests = Notes("R 4");
        var cue = Notes("E4 4").Replace("<note default-x=\"80\">", "<note><cue/>");
        var bars = Enumerable.Repeat(note + "<backup><duration>48</duration></backup>" + Notes("r 4", voice: 2) + cue, 15).Prepend(Attributes() + note).ToArray();
        var (dictation, problems) = Read(CreateParts(bars, new[] { Attributes() + rests }));
        Assert.Empty(problems);
        Assert.Equal(16, dictation!.Bars.Count);
    }

    [Theory]
    [InlineData("C4 1.5, D4 0.5, E4 0.5", "5/8 (3+2)")]
    [InlineData("C4 1, D4 1.5", "5/8 (2+3)")]
    public void Uneven_metre_is_divided_by_the_notes(string bar, string metre) => Assert.Equal(metre, Load(Attributes(metre: "5/8") + Notes(bar)).Metre.ToString());

    // ---- Plik ----

    [Fact]
    public void Compressed_file_is_read()
    {
        const string contents = "<container><rootfiles><rootfile full-path=\"nuty/score.xml\"/></rootfiles></container>";
        var xml = MusicXml.Create(Attributes() + Notes(TwoNotes));
        Assert.NotNull(MusicXmlReader.Read(Pack(("META-INF/container.xml", contents), ("inne.xml", "<a/>"), ("nuty/score.xml", xml)), "a.mxl").Dictation);
        Assert.NotNull(MusicXmlReader.Read(Pack(("score.musicxml", xml)), "a.mxl").Dictation);
    }

    [Fact]
    public void Other_files_are_refused()
    {
        const string export = "W MuseScore wybierz „Plik”, „Eksportuj” i „MusicXML”.";
        foreach (var data in new[]
        {
            Array.Empty<byte>(), ToBytes("%PDF-1.7"), ToBytes("PK\u0003\u0004uszkodzony"), ToBytes("<html/>"), ToBytes("<score-partwise><part>"), Pack(("obraz.png", "x")),
            ToBytes(MusicXml.Create(Attributes().Replace("<divisions>12", "<divisions>dużo") + Notes(TwoNotes)))
        })
        {
            var (dictation, problems) = MusicXmlReader.Read(data, "plik");
            Assert.Null(dictation);
            Assert.Equal($"To nie jest plik MusicXML. {export}", Assert.Single(problems));
        }

        var file = MusicXmlReader.Read(Pack(("score.mscx", "<museScore/>")), "a.mscz");
        Assert.StartsWith("To jest plik samego MuseScore.", Assert.Single(file.Problems));
        Assert.StartsWith("To jest plik samego MuseScore.", GetProblemOf("<museScore version=\"4.40\"/>"));
        Assert.Contains("timewise", GetProblemOf("<score-timewise/>"));
    }

    [Theory]
    [InlineData("Wiosna  w\n lesie", "Wiosna w lesie")]
    [InlineData("", "Moje dyktando")]
    [InlineData("Untitled score", "Moje dyktando")]
    public void Title_comes_from_the_score_or_the_file(string title, string expected) =>
        Assert.Equal(expected, Read(MusicXml.Create(Attributes() + Notes(TwoNotes)).Replace("<work-title>Dyktando 1", $"<work-title>{title}")).Dictation!.Title);

    [Theory]
    [InlineData("20", 40d)]
    [InlineData("101.5", 102d)]
    [InlineData("240", 120d)]
    [InlineData("0", null)]
    public void Tempo_fits_the_slider(string tempo, double? expected) =>
        Assert.Equal(expected, Load(Attributes() + $"<sound tempo=\"{tempo}\"/>" + Notes(TwoNotes)).Tempo);
}
