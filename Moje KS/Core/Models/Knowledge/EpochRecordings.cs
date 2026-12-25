using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Nagrania z kolejnych epok do ćwiczeń „Jaka to epoka?” i „Epoki i kompozytorzy”. Część fragmentów jest wspólna z „Głosami i zespołami”.
/// Licencje, źródła i miejsca cięcia są też w pliku nagrania/zrodla.txt.
/// </summary>
public static class EpochRecordings
{
    // Początek nazwy pliku to rysunek epoki
    public static IReadOnlyList<Recording> Added { get; } = new Recording[]
    {
        new("sredniowiecze-1", 16.97, "„Bogurodzica”, najstarsza polska pieśń", "Collegium Vocale", "CC BY 3.0",
            "https://commons.wikimedia.org/wiki/File:Bogurodzica_-_Collegium_Vocale.ogg"),
        new("sredniowiecze-2", 15.11, "Chorał gregoriański, „Ave Maria”", "Schola Gregoriana, dyr. Dariusz Smolarek", "CC BY-SA 3.0",
            "https://commons.wikimedia.org/wiki/File:Schola_Gregoriana-Ave_Maria.ogg"),
        new("sredniowiecze-3", 14.37, "Chorał gregoriański, „Puer natus est”", "Membeth", "Domena publiczna",
            "https://commons.wikimedia.org/wiki/File:Puer.natus.est.ogg"),
        new("sredniowiecze-4", 13.35, "Chorał gregoriański, „Veni Sancte Spiritus”", "Membeth", "Domena publiczna",
            "https://commons.wikimedia.org/wiki/File:Veni.sancte.spiritus.ogg"),
        new("renesans-1", 12.89, "Mikołaj Gomółka, „Nieście chwałę, mocarze”", "Collegium Vocale", "CC BY 3.0",
            "https://commons.wikimedia.org/wiki/File:Miko%C5%82aj_Gom%C3%B3%C5%82ka_--_Nie%C5%9Bcie_chwa%C5%82%C4%99,_mocarze.opus"),
        new("renesans-2", 12.70, "Wacław z Szamotuł, „Alleluja. Chwalcie Pana Boga”", "Collegium Vocale", "CC BY 3.0",
            "https://commons.wikimedia.org/wiki/File:Wac%C5%82aw_z_Szamotu%C5%82_--_Alleluja._Chwalcie_Pana_Boga.opus"),
        new("renesans-3", 15.86, "Giovanni Pierluigi da Palestrina, Kyrie z mszy „Sicut lilium inter spinas”", "The Tudor Consort", "CC BY 3.0",
            "https://commons.wikimedia.org/wiki/File:The_Tudor_Consort_-_02_-_Palestrina_-_Kyrie_-_Missa_Sicut_lilium_inter_spinas.ogg"),
        new("barok-1", 15.58, "Antonio Vivaldi, „Wiosna” z cyklu „Cztery pory roku”, cz. 1", "John Harrison (skrzypce), Wichita State University Chamber Players, dyr. Robert Turizziani", "CC BY-SA 4.0",
            "https://commons.wikimedia.org/wiki/File:Vivaldi_-_Four_Seasons_1_Spring_mvt_1_Allegro_-_John_Harrison_violin.oga"),
        new("barok-2", 15.67, "Johann Sebastian Bach, Koncert klawesynowy A-dur, cz. 1", "Matthew Ganong (klawesyn), Advent Chamber Orchestra", "CC BY-SA 2.0",
            "https://commons.wikimedia.org/wiki/File:Bach_-_Harpsichord_Concerto_BWV_1055_-_1._Allegro.ogg"),
        new("barok-3", 14.65, "Arcangelo Corelli, Concerto grosso g-moll op. 6 nr 8, cz. 1", "Advent Chamber Orchestra", "CC BY-SA 2.0",
            "https://commons.wikimedia.org/wiki/File:Corelli_-_Concerto_Grosso_in_G_minor_-_Christmas_Concerto_-_part_1.ogg"),
        new("klasycyzm-1", 14.84, "Ludwig van Beethoven, Kwartet smyczkowy B-dur op. 18 nr 6, cz. 1", "Kwartet z kolekcji Musopen (2012)", "Domena publiczna",
            "https://archive.org/details/MusopenCollectionAsFlac"),
        new("klasycyzm-2", 13.63, "Wolfgang Amadeus Mozart, uwertura do opery „Wesele Figara”", "Orkiestra z kolekcji Musopen (2012)", "Domena publiczna",
            "https://archive.org/details/MusopenCollectionAsFlac"),
        new("romantyzm-1", 15.21, "Fryderyk Chopin, Nokturn Fis-dur op. 15 nr 2", "Luke Faulkner (fortepian)", "Domena publiczna",
            "https://commons.wikimedia.org/wiki/File:Chopin_-_Nocturne_No._5_in_F-sharp_major,_Op._15_No._2_(Luke_Faulkner).flac"),
        new("romantyzm-2", 16.78, "Fryderyk Chopin, Polonez As-dur op. 53", "Luke Faulkner (fortepian)", "Domena publiczna",
            "https://commons.wikimedia.org/wiki/File:Chopin_-_Polonaise_No._6_in_A-flat_major,_Op._53_%27H%C3%A9ro%C3%AFque%27_(Luke_Faulkner).flac"),
        new("wspolczesnosc-1", 15.11, "Karol Szymanowski, „Zarzyjze, kuniu” z cyklu „Pieśni kurpiowskie” op. 58", "Aleksandra Raszyńska (sopran), Urszula Barnaś (fortepian)", "CC BY 4.0",
            "https://commons.wikimedia.org/wiki/File:Szymanowski_%E2%80%93_Zarzyjze,_kuniu_Op._58_No._9.ogg"),
        new("wspolczesnosc-2", 13.82, "Karol Szymanowski, „Ściani dumbek” z cyklu „Pieśni kurpiowskie” op. 58", "Natalia Kawalek (mezzosopran), Marcin Koziel (fortepian)", "CC BY 4.0",
            "https://commons.wikimedia.org/wiki/File:Szymanowski_%E2%80%93_%C5%9Aciani_dumbek_Op._58_No._7.ogg"),
        new("wspolczesnosc-3", 15.13, "Béla Bartók, II Kwartet smyczkowy op. 17, cz. 2", "Carmel Quartet", "CC BY 3.0",
            "https://commons.wikimedia.org/wiki/File:Bartok_Op._17,_Second_Movement.OGG"),
        new("wspolczesnosc-4", 15.11, "George Gershwin, Preludium nr 1", "La Pianista (fortepian)", "Domena publiczna",
            "https://commons.wikimedia.org/wiki/File:3_Preludes_(Gershwin),_No._1.ogg")
    };

    /// <summary>Nagrania z „Głosów i zespołów”, które brzmią typowo dla swojej epoki.</summary>
    private static readonly Dictionary<string, string[]> Shared = new()
    {
        ["renesans"] = new[] { "chor-2" },
        ["barok"] = new[] { "sopran-1" },
        ["klasycyzm"] = new[] { "orkiestra-2", "kwartet-2" },
        ["romantyzm"] = new[] { "orkiestra-1", "orkiestra-3" }
    };

    private static readonly Dictionary<string, IReadOnlyList<Recording>> ByEpoch = Epoch.All.ToDictionary(
        epoch => epoch.Name,
        epoch => (IReadOnlyList<Recording>)Added.Where(recording => recording.Name.StartsWith(epoch.Picture + "-", StringComparison.Ordinal))
            .Concat(Shared.GetValueOrDefault(epoch.Name, Array.Empty<string>()).Select(name => VoiceRecordings.All.First(recording => recording.Name == name)))
            .ToList());

    public static IReadOnlyList<Recording> Get(Epoch epoch) => ByEpoch[epoch.Name];

    /// <summary>Wszystkie nagrania utworów kompozytora, także te z „Głosów i zespołów”.</summary>
    public static IReadOnlyList<Recording> Get(Composer composer) =>
        Added.Concat(VoiceRecordings.All).Where(recording => recording.Work.StartsWith(composer.Name + ",", StringComparison.Ordinal)).ToList();
}
