using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Włoskie określenie wykonawcze.</summary>
/// <param name="Family">Słowa bliskie znaczeniem. Nie stoją obok siebie na kartach, bo dobrych odpowiedzi byłoby kilka.</param>
public sealed record MusicTerm(string Name, int FromClass, TermGroup Group, string Meaning, string Family)
{
    /// <summary>Skrót używany w nutach.</summary>
    public string? Abbreviation { get; init; }

    /// <summary>Tempo w ćwierćnutach na minutę albo głośność od 1; null, gdy określenia nie da się z innymi uporządkować.</summary>
    public int? Order { get; init; }

    public static IReadOnlyList<MusicTerm> All { get; } = new MusicTerm[]
    {
        new("pianissimo", 3, TermGroup.Dynamics, "bardzo cicho", "pp") { Abbreviation = "pp", Order = 1 },
        new("piano", 3, TermGroup.Dynamics, "cicho", "p") { Abbreviation = "p", Order = 2 },
        new("mezzopiano", 3, TermGroup.Dynamics, "średnio cicho", "mp") { Abbreviation = "mp", Order = 3 },
        new("mezzoforte", 3, TermGroup.Dynamics, "średnio głośno", "mf") { Abbreviation = "mf", Order = 4 },
        new("forte", 3, TermGroup.Dynamics, "głośno", "f") { Abbreviation = "f", Order = 5 },
        new("fortissimo", 3, TermGroup.Dynamics, "bardzo głośno", "ff") { Abbreviation = "ff", Order = 6 },
        new("crescendo", 3, TermGroup.Dynamics, "coraz głośniej", "cresc") { Abbreviation = "cresc." },
        new("diminuendo", 3, TermGroup.Dynamics, "coraz ciszej", "dim") { Abbreviation = "dim." },
        new("decrescendo", 5, TermGroup.Dynamics, "coraz ciszej", "dim") { Abbreviation = "decresc." },
        new("sforzato", 5, TermGroup.Dynamics, "z nagłym, mocnym akcentem", "sf") { Abbreviation = "sf" },

        new("legato", 3, TermGroup.Articulation, "płynnie, łącząc dźwięki", "legato"),
        new("staccato", 3, TermGroup.Articulation, "krótko, odrywając dźwięki", "staccato"),
        new("pizzicato", 4, TermGroup.Articulation, "szarpiąc struny palcami", "pizzicato") { Abbreviation = "pizz." },
        new("arco", 4, TermGroup.Articulation, "grając smyczkiem", "arco"),
        new("portato", 5, TermGroup.Articulation, "miękko oddzielając dźwięki", "portato"),
        new("tenuto", 5, TermGroup.Articulation, "wytrzymując dźwięk do końca", "tenuto") { Abbreviation = "ten." },
        new("glissando", 5, TermGroup.Articulation, "ślizgając się z dźwięku na dźwięk", "glissando") { Abbreviation = "gliss." },
        new("tremolo", 5, TermGroup.Articulation, "szybko powtarzając dźwięk", "tremolo"),
        new("arpeggio", 5, TermGroup.Articulation, "dźwięki akordu jeden po drugim", "arpeggio"),

        new("largo", 4, TermGroup.Tempo, "bardzo wolno, szeroko", "slow") { Order = 46 },
        new("grave", 5, TermGroup.Tempo, "bardzo wolno, poważnie", "slow") { Order = 44 },
        new("lento", 3, TermGroup.Tempo, "wolno", "slow") { Order = 54 },
        new("adagio", 4, TermGroup.Tempo, "wolno, spokojnie", "slow") { Order = 60 },
        new("andante", 3, TermGroup.Tempo, "w tempie spokojnego kroku", "andante") { Order = 76 },
        new("moderato", 3, TermGroup.Tempo, "umiarkowanie", "moderato") { Order = 96 },
        new("allegretto", 4, TermGroup.Tempo, "dość szybko", "allegretto") { Order = 112 },
        new("allegro", 3, TermGroup.Tempo, "szybko", "allegro") { Order = 132 },
        new("vivace", 4, TermGroup.Tempo, "żywo", "allegro") { Order = 152 },
        new("presto", 3, TermGroup.Tempo, "bardzo szybko", "presto") { Order = 180 },
        new("prestissimo", 5, TermGroup.Tempo, "najszybciej, jak się da", "presto") { Order = 208 },

        new("accelerando", 4, TermGroup.Changes, "coraz szybciej", "accel") { Abbreviation = "accel." },
        new("ritardando", 4, TermGroup.Changes, "coraz wolniej", "rit") { Abbreviation = "rit." },
        new("rallentando", 5, TermGroup.Changes, "coraz wolniej", "rit") { Abbreviation = "rall." },
        new("a tempo", 4, TermGroup.Changes, "z powrotem w poprzednim tempie", "a tempo"),
        new("tempo primo", 5, TermGroup.Changes, "z powrotem w tempie z początku utworu", "a tempo") { Abbreviation = "Tempo I" },
        new("rubato", 5, TermGroup.Changes, "swobodnie, raz szybciej, raz wolniej", "rubato"),

        new("dolce", 5, TermGroup.Expression, "słodko, łagodnie", "dolce"),
        new("cantabile", 5, TermGroup.Expression, "śpiewnie", "cantabile") { Abbreviation = "cant." },
        new("espressivo", 5, TermGroup.Expression, "z wyrazem", "espressivo") { Abbreviation = "espr." },
        new("maestoso", 5, TermGroup.Expression, "uroczyście, majestatycznie", "maestoso"),
        new("grazioso", 5, TermGroup.Expression, "z wdziękiem", "grazioso"),
        new("giocoso", 5, TermGroup.Expression, "wesoło, żartobliwie", "giocoso"),
        new("con fuoco", 5, TermGroup.Expression, "z ogniem", "fuoco"),
        new("tranquillo", 5, TermGroup.Expression, "spokojnie", "tranquillo"),
        new("leggiero", 6, TermGroup.Expression, "lekko", "leggiero"),
        new("agitato", 6, TermGroup.Expression, "niespokojnie, gwałtownie", "agitato"),
        new("con brio", 6, TermGroup.Expression, "z werwą", "fuoco"),
        new("energico", 6, TermGroup.Expression, "energicznie", "fuoco"),

        new("molto", 5, TermGroup.Words, "bardzo", "molto"),
        new("poco", 5, TermGroup.Words, "trochę", "poco"),
        new("poco a poco", 5, TermGroup.Words, "stopniowo, po trochu", "poco a poco"),
        new("più", 5, TermGroup.Words, "bardziej, więcej", "più"),
        new("meno", 5, TermGroup.Words, "mniej", "meno"),
        new("non troppo", 5, TermGroup.Words, "nie za bardzo", "non troppo"),
        new("sempre", 6, TermGroup.Words, "ciągle, zawsze", "sempre"),
        new("subito", 6, TermGroup.Words, "nagle", "subito")
    };

    public static MusicTerm Get(string name) => All.First(term => term.Name == name);

    public static IReadOnlyList<MusicTerm> ForClass(int number) => All.Where(term => term.FromClass <= number).ToList();
}

/// <summary>Rodzaj określeń, czyli pozycja listy „Pytaj o”.</summary>
public sealed record TermGroup(string Code, string Title, string Description)
{
    public static TermGroup Dynamics { get; } = new("dynamics", "dynamika", "Jak głośno grać");
    public static TermGroup Articulation { get; } = new("articulation", "artykulacja", "Jak wydobyć dźwięk");
    public static TermGroup Tempo { get; } = new("tempo", "tempo", "Jak szybko grać");
    public static TermGroup Changes { get; } = new("changes", "zmiany tempa", "Przyspieszanie, zwalnianie i powrót");
    public static TermGroup Expression { get; } = new("expression", "wyraz", "W jakim nastroju grać");
    public static TermGroup Words { get; } = new("words", "małe słowa", "Dodatki do innych określeń, np. „molto”");

    public static IReadOnlyList<TermGroup> All { get; } = new[] { Dynamics, Articulation, Tempo, Changes, Expression, Words };
}
