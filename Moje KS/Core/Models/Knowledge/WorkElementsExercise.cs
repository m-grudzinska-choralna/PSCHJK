using System;
using System.Collections.Generic;

namespace KsztalcenieSluchu.Models;

/// <summary>Elementy dzieła muzycznego, faktura, formy, wykonawcy i gatunki jako pojęcia. Podstawa programowa, wiedza o muzyce, s. 217–219.</summary>
public sealed class WorkElementsExercise : FactsExercise
{
    // Przykład z ćwiczenia „Tańce narodowe”
    private const string Dance = "dance";

    // Nagranie z ćwiczenia „Głosy i zespoły”
    private const string Voice = "voice";

    private static readonly FactGroup Elements = new("elements", "elementy dzieła", "Melodyka, rytmika, harmonika i inne");
    private static readonly FactGroup Texture = new("texture", "faktura", "Ile jest głosów i co je łączy");
    private static readonly FactGroup Voices = new("voices", "głosy", "Sopran, alt, tenor, bas i dwa pośrednie");
    private static readonly FactGroup Ensembles = new("ensembles", "zespoły", "Kwartet, kwintet, orkiestra, chór");
    private static readonly FactGroup Forms = new("forms", "formy", "Z jakich części składa się utwór");
    private static readonly FactGroup Dances = new("dances", "tańce polskie", "Krakowiak, kujawiak, mazur, oberek i polonez");
    private static readonly FactGroup Genres = new("genres", "gatunki", "Fuga, suita, symfonia, koncert, opera");

    internal static IReadOnlyList<MusicFact> Facts { get; } = new MusicFact[]
    {
        new("melodyka", 4, Elements, "następstwo dźwięków o różnej wysokości", "melodyka") { Examples = new[] { "melodia wznosząca się", "skok o oktawę w górę" } },
        new("rytmika", 4, Elements, "układ dźwięków dłuższych i krótszych", "rytmika") { Examples = new[] { "synkopa", "triola", "rytm punktowany" } },
        new("metrum", 4, Elements, "układ akcentów w takcie", "rytmika") { Examples = new[] { "takt na trzy czwarte", "przedtakt" } },
        new("harmonika", 4, Elements, "akordy i ich następstwa", "harmonika") { Examples = new[] { "dominanta septymowa", "kadencja wielka doskonała" } },
        new("dynamika", 4, Elements, "głośność i jej zmiany", "dynamika") { Examples = new[] { "crescendo", "mezzoforte", "pianissimo" } },
        new("agogika", 4, Elements, "tempo i jego zmiany", "agogika") { Examples = new[] { "allegro", "ritardando", "andante" } },
        new("artykulacja", 4, Elements, "sposób wydobycia dźwięku", "artykulacja") { Examples = new[] { "staccato", "legato", "pizzicato" } },
        new("kolorystyka", 4, Elements, "barwa głosów i instrumentów", "kolorystyka") { Examples = new[] { "melodia przechodzi z fletu do trąbki", "jasne brzmienie skrzypiec" } },

        new("faktura jednogłosowa", 4, Texture, "sama melodia bez towarzyszenia", "jeden głos") { Sound = ("texture", "mono") },
        new("faktura homofoniczna", 4, Texture, "główna melodia z towarzyszeniem", "homofonia") { Sound = ("texture", "homo") },
        new("faktura polifoniczna", 4, Texture, "kilka samodzielnych melodii naraz", "polifonia") { Sound = ("texture", "poly") },
        new("akompaniament", 4, Texture, "towarzyszenie dla głównej melodii", "homofonia"),
        new("imitacja", 5, Texture, "powtarzanie melodii jednego głosu przez drugi", "polifonia") { Sound = ("texture", "poly") },

        new("sopran", 4, Voices, "wysoki głos żeński", "sopran") { Sound = (Voice, "sopran") },
        new("mezzosopran", 4, Voices, "średni głos żeński", "mezzosopran") { Sound = (Voice, "mezzosopran") },
        new("alt", 4, Voices, "niski głos żeński", "alt") { Sound = (Voice, "alt") },
        new("tenor", 4, Voices, "wysoki głos męski", "tenor") { Sound = (Voice, "tenor") },
        new("baryton", 4, Voices, "średni głos męski", "baryton") { Sound = (Voice, "baryton") },
        new("bas", 4, Voices, "niski głos męski", "bas") { Sound = (Voice, "bas") },

        new("kwartet smyczkowy", 4, Ensembles, "dwoje skrzypiec, altówka i wiolonczela", "kwartet") { Sound = (Voice, "kwartet smyczkowy") },
        new("kwintet dęty", 4, Ensembles, "flet, obój, klarnet, fagot i waltornia", "kwintet dęty") { Sound = (Voice, "kwintet dęty") },
        new("trio fortepianowe", 4, Ensembles, "fortepian, skrzypce i wiolonczela", "trio") { Sound = (Voice, "trio fortepianowe") },
        new("kwintet fortepianowy", 4, Ensembles, "fortepian i kwartet smyczkowy", "kwintet fortepianowy"),
        new("orkiestra symfoniczna", 4, Ensembles, "smyczki, instrumenty dęte i perkusja", "orkiestra") { Sound = (Voice, "orkiestra") },
        new("chór", 4, Ensembles, "zespół śpiewaków", "chór") { Sound = (Voice, "chór") },

        new("forma AB", 5, Forms, "dwie części, każda inna", "ab") { Sound = ("form", "ab") },
        new("forma ABA", 5, Forms, "trzy części, ostatnia jak pierwsza", "aba") { Sound = ("form", "aba") },
        new("rondo", 5, Forms, "refren, który wraca między kupletami", "rondo") { Sound = ("form", "rondo") },
        new("wariacje", 5, Forms, "temat i jego kolejne przekształcenia", "wariacje") { Sound = ("form", "variations") },
        new("kanon", 5, Forms, "melodia, w której głosy wchodzą po kolei", "polifonia") { Sound = ("form", "canon") },
        new("forma sonatowa", 5, Forms, "ekspozycja, przetworzenie i repryza", "sonata"),
        new("okres", 5, Forms, "budowa z poprzednika i następnika", "okres") { Sound = ("structure", "period") },
        new("budowa ewolucyjna", 5, Forms, "melodia snuta bez podziału na odcinki", "ewolucja") { Sound = ("structure", "evolution") },

        new("krakowiak", 5, Dances, "szybki taniec na dwa, z synkopami", "krakowiak") { Examples = new[] { "„Albośmy to jacy tacy”", "„Krakowiaczek jeden”" }, Sound = (Dance, "krakowiak") },
        new("kujawiak", 5, Dances, "wolny i śpiewny taniec na trzy", "kujawiak") { Sound = (Dance, "kujawiak") },
        new("mazur", 5, Dances, "szybki taniec z akcentem na słabej mierze", "mazur") { Examples = new[] { "„Mazurek Dąbrowskiego”" }, Sound = (Dance, "mazur") },
        new("oberek", 5, Dances, "najszybszy taniec, wirowy, na trzy", "oberek") { Sound = (Dance, "oberek") },
        new("polonez", 5, Dances, "uroczysty taniec w umiarkowanym tempie", "polonez") { Examples = new[] { "„Bóg się rodzi”" }, Sound = (Dance, "polonez") },

        new("inwencja", 6, Genres, "krótki utwór polifoniczny na klawesyn", "polifonia"),
        new("fuga", 6, Genres, "utwór, w którym temat wchodzi w każdym głosie", "polifonia"),
        new("suita", 6, Genres, "kilka tańców ułożonych w jeden utwór", "suita"),
        new("sonata", 6, Genres, "kilka części na jeden lub dwa instrumenty", "sonata"),
        new("symfonia", 6, Genres, "wieloczęściowy utwór na orkiestrę", "symfonia"),
        new("koncert", 6, Genres, "utwór na solistę z orkiestrą", "koncert"),
        new("opera", 6, Genres, "przedstawienie, w którym aktorzy śpiewają", "opera"),
        new("balet", 6, Genres, "przedstawienie, w którym artyści tańczą", "balet"),
        new("pieśń", 6, Genres, "utwór na głos z fortepianem", "pieśń")
    };

    private readonly WorkExercise _sounds;
    private readonly DancesExercise _dances;
    private readonly VoicesExercise _voices;

    public WorkElementsExercise(Random? random = null) : base(Facts, random)
    {
        _sounds = new WorkExercise(Random);
        _dances = new DancesExercise(Random);
        _voices = new VoicesExercise(Random);
    }

    protected override IReadOnlyList<NoteSound.ScoreTone> GetScore(MusicFact fact) =>
        fact.Sound switch
        {
            null => base.GetScore(fact),
            (Dance, var name) => _dances.CreateScore(name),
            var (topic, answer) => _sounds.CreateScore(topic, answer)
        };

    protected override Recording? DrawRecording(MusicFact fact) => fact.Sound is (Voice, var name) ? _voices.Draw(name) : null;

    public override ReviewKind Review => ReviewKind.WorkElements;

    protected override string GetMeaningQuestion(MusicFact fact) => $"Co to {(fact.Name == "wariacje" ? "są" : "jest")} {fact.Name}?";

    protected override string GetExampleQuestion(MusicFact fact, string example) =>
        fact.Group == Dances ? $"Jaki to taniec: {example}?" : $"Do którego elementu należy: {example}?";
}
