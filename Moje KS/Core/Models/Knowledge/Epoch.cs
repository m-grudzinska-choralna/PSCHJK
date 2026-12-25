using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Epoka w historii muzyki. Lata są umowne, według Zintegrowanej Platformy Edukacyjnej (zpe.gov.pl).</summary>
/// <param name="After">Odmiana po „zaraz po”; null przy ostatniej epoce.</param>
/// <param name="Before">Odmiana po „tuż przed”; null przy pierwszej epoce.</param>
/// <param name="In">Odmiana po „w”.</param>
/// <param name="FromClass">Klasa, od której trzeba znać cechy epoki. Nazwy i kolejność wszystkich obowiązują od klasy 5.</param>
/// <param name="Sound">Co słychać w nagraniach z tej epoki.</param>
/// <param name="Picture">Rysunek na karcie i początek nazw plików z nagraniami.</param>
/// <param name="Traits">Zjawiska, które pasują tylko do tej epoki.</param>
public sealed record Epoch(
    string Name, string? After, string? Before, string In, int FromClass, string Years, string Sound, string Picture, IReadOnlyList<string> Traits)
{
    public static IReadOnlyList<Epoch> All { get; } = new Epoch[]
    {
        new("średniowiecze", "średniowieczu", null, "średniowieczu", 5, "od 500 do 1450 roku", "wszyscy śpiewają jedną melodię, bez instrumentów", "sredniowiecze",
            new[] { "chorał gregoriański", "„Bogurodzica”", "„Gaude Mater Polonia”", "pierwsze nuty na liniach", "śpiew mnichów po łacinie, na jeden głos" }),
        new("renesans", "renesansie", "renesansem", "renesansie", 5, "od 1450 do 1600 roku", "chór śpiewa na kilka głosów, bez instrumentów", "renesans",
            new[] { "złoty wiek muzyki polskiej", "śpiew a cappella na wiele głosów", "pierwsze drukowane nuty", "psalmy z tekstami Kochanowskiego", "lutnia jako ulubiony instrument" }),
        new("barok", "baroku", "barokiem", "baroku", 5, "od 1600 do 1750 roku", "równy, żywy ruch i dużo ozdobników", "barok",
            new[] { "rozkwit fugi", "pierwsze opery", "basso continuo", "concerto grosso", "suity na klawesyn" }),
        new("klasycyzm", "klasycyzmie", "klasycyzmem", "klasycyzmie", 6, "od 1750 do 1820 roku", "prosta melodia i równe, przejrzyste frazy", "klasycyzm",
            new[] { "powstanie formy sonatowej", "pierwsze kwartety smyczkowe", "prostota i symetryczna budowa", "fortepian wypiera klawesyn", "Haydn, Mozart i Beethoven w Wiedniu" }),
        new("romantyzm", "romantyzmie", "romantyzmem", "romantyzmie", 6, "od 1820 do 1900 roku", "dużo uczuć i nastrojów, śpiewne melodie", "romantyzm",
            new[] { "nokturny i ballady na fortepian", "opery narodowe", "pierwsze poematy symfoniczne", "uczucia i fantazja najważniejsze", "wielcy wirtuozi, np. Paganini i Liszt" }),
        new("XX i XXI wiek", null, "XX wiekiem", "XX wieku", 6, "od 1900 roku do dziś", "nowe, ostre współbrzmienia i zmienne rytmy", "wspolczesnosc",
            new[] { "muzyka elektroniczna", "jazz", "muzyka bez tonacji, czyli atonalna", "aleatoryzm, czyli udział przypadku", "muzyka filmowa" })
    };

    public static Epoch Get(string name) => All.First(epoch => epoch.Name == name);
}

/// <summary>Kompozytor albo inna postać ważna dla swojej epoki.</summary>
/// <param name="Meaning">Czym się wyróżnia, w kilku słowach.</param>
/// <param name="Works">Utwory, po których trzeba poznać kompozytora. Tytuły, których nikt inny nie użył.</param>
public sealed record Composer(string Name, string Epoch, int FromClass, string Meaning, params string[] Works)
{
    /// <summary>
    /// Sąsiednia epoka, z którą też się go łączy, np. Beethovena z romantyzmem. Nie staje obok dobrej odpowiedzi, bo uczeń nie miałby jak
    /// rozstrzygnąć.
    /// </summary>
    public string? Border { get; init; }

    public static IReadOnlyList<Composer> All { get; } = new Composer[]
    {
        new("Guido z Arezzo", "średniowiecze", 6, "mnich, który zapisał nuty na liniach"),
        new("Wincenty z Kielczy", "średniowiecze", 6, "autor hymnu „Gaude Mater Polonia”"),
        new("Mikołaj z Radomia", "średniowiecze", 6, "polski kompozytor z czasów króla Jagiełły") { Border = "renesans" },

        new("Mikołaj Gomółka", "renesans", 5, "autor muzyki do psalmów Kochanowskiego", "„Melodie na psałterz polski”"),
        new("Wacław z Szamotuł", "renesans", 5, "kompozytor na dworze Zygmunta Augusta", "„Już się zmierzcha”"),
        new("Giovanni Pierluigi da Palestrina", "renesans", 6, "włoski mistrz muzyki chóralnej"),

        new("Johann Sebastian Bach", "barok", 5, "niemiecki organista i mistrz fugi", "„Koncerty brandenburskie”", "„Pasja według św. Mateusza”"),
        new("Antonio Vivaldi", "barok", 5, "skrzypek z Wenecji, autor setek koncertów", "„Cztery pory roku”"),
        new("Georg Friedrich Händel", "barok", 5, "mistrz oratorium, mieszkał w Londynie", "„Mesjasz”", "„Muzyka na wodzie”"),
        new("Arcangelo Corelli", "barok", 6, "włoski skrzypek, mistrz concerto grosso"),
        new("Adam Jarzębski", "barok", 6, "polski skrzypek z dworu Wazów"),

        new("Joseph Haydn", "klasycyzm", 6, "kompozytor zwany ojcem symfonii", "Symfonia „Z uderzeniem w kocioł”", "Oratorium „Stworzenie świata”"),
        new("Wolfgang Amadeus Mozart", "klasycyzm", 6, "cudowne dziecko, które koncertowało w wieku 6 lat", "„Czarodziejski flet”", "„Wesele Figara”", "„Eine kleine Nachtmusik”"),
        new("Ludwig van Beethoven", "klasycyzm", 6, "kompozytor, który stracił słuch, ale nadal tworzył", "„Dla Elizy”", "Sonata „Księżycowa”", "Symfonia „Eroica”") { Border = "romantyzm" },

        new("Fryderyk Chopin", "romantyzm", 6, "pianista z Żelazowej Woli, autor nokturnów", "Etiuda „Rewolucyjna”", "Preludium „Deszczowe”", "Walc „Minutowy”"),
        new("Stanisław Moniuszko", "romantyzm", 6, "ojciec polskiej opery narodowej", "„Halka”", "„Straszny dwór”", "„Prząśniczka”"),
        new("Henryk Wieniawski", "romantyzm", 6, "wirtuoz skrzypiec z Lublina"),
        new("Franz Schubert", "romantyzm", 6, "austriacki autor ponad 600 pieśni", "„Król Olch”", "Kwintet „Pstrąg”") { Border = "klasycyzm" },
        new("Bedřich Smetana", "romantyzm", 6, "twórca czeskiej opery narodowej", "„Wełtawa”"),
        new("Edvard Grieg", "romantyzm", 6, "najsławniejszy kompozytor norweski", "Suita „Peer Gynt”") { Border = "XX i XXI wiek" },
        new("Piotr Czajkowski", "romantyzm", 6, "rosyjski mistrz baletu", "„Jezioro łabędzie”", "„Dziadek do orzechów”"),

        new("Karol Szymanowski", "XX i XXI wiek", 6, "miłośnik muzyki góralskiej, mieszkał w Zakopanem", "„Harnasie”", "„Król Roger”", "„Pieśni kurpiowskie”"),
        new("Witold Lutosławski", "XX i XXI wiek", 6, "polski mistrz aleatoryzmu", "„Gry weneckie”", "„Łańcuch”"),
        new("Krzysztof Penderecki", "XX i XXI wiek", 6, "kompozytor, który szukał nowych brzmień smyczków", "„Tren ofiarom Hiroszimy”"),
        new("Grażyna Bacewicz", "XX i XXI wiek", 6, "skrzypaczka i kompozytorka z Łodzi"),
        new("Janina Garścia", "XX i XXI wiek", 6, "autorka utworów na fortepian dla dzieci"),
        new("Béla Bartók", "XX i XXI wiek", 6, "węgierski kompozytor, zbierał pieśni ludowe", "„Mikrokosmos”")
    };
}
