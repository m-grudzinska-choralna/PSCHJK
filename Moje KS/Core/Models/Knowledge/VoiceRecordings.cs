using System.Collections.Generic;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Nagrania do ćwiczenia „Głosy i zespoły”, z Wikimedia Commons, z kolekcji Musopen i z Biblioteki Kongresu USA. Licencje pozwalają używać
/// ich za darmo, także na stronie internetowej. Ten sam spis, z adresami licencji, jest w pliku nagrania/zrodla.txt obok plików z dźwiękiem.
/// </summary>
public static class VoiceRecordings
{
    // Początek nazwy pliku mówi, kto śpiewa albo gra
    public static IReadOnlyList<Recording> All { get; } = new Recording[]
    {
        new("sopran-1", 16.13, "Georg Friedrich Händel, „Rejoice greatly” z oratorium „Mesjasz”", "Cristina Piccardi (sopran), Advent Chamber Orchestra", "CC BY-SA 2.0",
            "https://commons.wikimedia.org/wiki/File:Handel_-_Messiah_-_Rejoice_Greatly.ogg"),
        new("sopran-2", 14.56, "Franz Schubert, „Pasterz na skale”", "Montserrat Alavedra (sopran), William McColl (klarnet), Joseph Levine (fortepian)", "CC BY-SA 2.0",
            "https://commons.wikimedia.org/wiki/File:Franz_Schubert_-_Der_Hirt_auf_dem_Felsen.ogg"),
        new("sopran-3", 12.13, "Antonín Dvořák, „Pieśń do księżyca” z opery „Rusałka”", "Emmy Destinn (sopran, 1915)", "Domena publiczna",
            "https://commons.wikimedia.org/wiki/File:Emmy_Destinn_-_Antonin_Dvorak_-_Rusalka_-_Song_to_the_Moon_(restored).ogg"),
        new("mezzosopran-1", 12.33, "Robert Schumann, „Seit ich ihn gesehen” z cyklu „Miłość i życie kobiety”", "Callista Huffman (mezzosopran), Giorgi Latsabidze (fortepian)", "Domena publiczna",
            "https://commons.wikimedia.org/wiki/File:Giorgi_Latsabidze_Schumann_Frauenliebe_und_Leben_1.ogg"),
        new("mezzosopran-2", 15.76, "Robert Schumann, „Du Ring an meinem Finger” z cyklu „Miłość i życie kobiety”", "Callista Huffman (mezzosopran), Giorgi Latsabidze (fortepian)", "Domena publiczna",
            "https://commons.wikimedia.org/wiki/File:Giorgi_Latsabidze_Schumann_Frauenliebe_und_Leben_4.ogg"),
        new("mezzosopran-3", 13.44, "Robert Schumann, „Seit ich ihn gesehen” z cyklu „Miłość i życie kobiety”", "Callista Huffman (mezzosopran), Giorgi Latsabidze (fortepian)", "Domena publiczna",
            "https://commons.wikimedia.org/wiki/File:Giorgi_Latsabidze_Schumann_Frauenliebe_und_Leben_1.ogg"),
        new("alt-1", 15.31, "Christoph Willibald Gluck, aria z opery „Orfeusz i Eurydyka”", "Ernestine Schumann-Heink (alt, 1907)", "Domena publiczna",
            "https://commons.wikimedia.org/wiki/File:Gluck_-_Schumann_-_Heink_-_Che_faro_senza_Euridice_(In_German)_(1907).ogg"),
        new("alt-2", 14.53, "Johannes Brahms, „Kołysanka”", "Ernestine Schumann-Heink (alt, 1915)", "Domena publiczna",
            "https://commons.wikimedia.org/wiki/File:Brahms_-_Schumann-Heink_-_Wiegenlied_(Berceuse)_(1915).ogg"),
        new("alt-3", 13.74, "„Go down, Moses”, pieśń spirituals", "Marian Anderson (alt, 1924)", "Domena publiczna",
            "https://commons.wikimedia.org/wiki/File:Go_down_Moses-Victor_19370-Marian_Anderson.mp3"),
        new("tenor-1", 14.02, "Giuseppe Verdi, „La donna è mobile” z opery „Rigoletto”", "Enrico Caruso (tenor, 1908)", "Domena publiczna",
            "https://archive.org/details/loc-jukebox-126158-la-donna-mobile"),
        new("tenor-2", 14.62, "Gaetano Donizetti, „Una furtiva lagrima” z opery „Napój miłosny”", "Enrico Caruso (tenor, 1911)", "Domena publiczna",
            "https://archive.org/details/loc-jukebox-296220-una-furtiva-lagrima"),
        new("tenor-3", 14.44, "Ruggiero Leoncavallo, „Vesti la giubba” z opery „Pajace”", "Enrico Caruso (tenor, 1904)", "Domena publiczna",
            "https://archive.org/details/loc-jukebox-119158-vesti-la-giubba"),
        new("baryton-1", 14.34, "Gioacchino Rossini, aria Figara z opery „Cyrulik sewilski”", "Titta Ruffo (baryton, 1920)", "Domena publiczna",
            "https://archive.org/details/loc-jukebox-188720-largo-al-factotum"),
        new("baryton-2", 15.13, "Georges Bizet, pieśń torreadora z opery „Carmen”", "Pasquale Amato (baryton, 1911)", "Domena publiczna",
            "https://archive.org/details/loc-jukebox-131050-canzone-del-toreador"),
        new("baryton-3", 14.81, "Giuseppe Verdi, „Eri tu” z opery „Bal maskowy”", "Giuseppe de Luca (baryton, 1917)", "Domena publiczna",
            "https://archive.org/details/loc-jukebox-188029-eri-tu"),
        new("bas-1", 13.14, "Ambroise Thomas, aria tamburmajora z opery „Kaid”", "Pol Plançon (bas, 1907)", "Domena publiczna",
            "https://archive.org/details/loc-jukebox-122394-air-du-tambour-major"),
        new("bas-2", 15.13, "Wolfgang Amadeus Mozart, „O Isis i Ozyrysie” z opery „Czarodziejski flet”", "Marcel Journet (bas, 1912)", "Domena publiczna",
            "https://archive.org/details/loc-jukebox-131360-qui-isis"),
        new("bas-3", 14.34, "Wolfgang Amadeus Mozart, „W tych świętych halach” z opery „Czarodziejski flet”", "Pol Plançon (bas, 1905)", "Domena publiczna",
            "https://archive.org/details/loc-jukebox-121345-qui-sdegno-non-s-accende"),
        new("kwartet-1", 14.56, "Antonín Dvořák, Kwartet smyczkowy „Amerykański”, cz. 1", "Kwartet z kolekcji Musopen (2012)", "Domena publiczna",
            "https://archive.org/details/MusopenCollectionAsFlac"),
        new("kwartet-2", 15.76, "Joseph Haydn, Kwartet smyczkowy „Skowronkowy”, cz. 1", "Kwartet z kolekcji Musopen (2012)", "Domena publiczna",
            "https://archive.org/details/MusopenCollectionAsFlac"),
        new("kwartet-3", 15.39, "Wolfgang Amadeus Mozart, Kwartet smyczkowy d-moll KV 421, cz. 1", "Kwartet z kolekcji Musopen (2012)", "Domena publiczna",
            "https://archive.org/details/MusopenCollectionAsFlac"),
        new("kwintet-1", 15.48, "Anton Reicha, Kwintet dęty Es-dur op. 88 nr 2, cz. 1", "Soni Ventorum Wind Quintet", "CC BY-SA 2.0",
            "https://commons.wikimedia.org/wiki/File:Anton_Reicha_-_Wind_Quintet_Op._88_No._2_in_E-flat_major_-_1._Lento_-_Allegro_Moderato.ogg"),
        new("kwintet-2", 14.37, "August Klughardt, Kwintet dęty C-dur op. 79, cz. 1", "Soni Ventorum Wind Quintet", "CC BY-SA 2.0",
            "https://commons.wikimedia.org/wiki/File:August_Klughardt_-_Wind_Quintet_op._79_in_C_major_-_1._Allegro_non_troppo.ogg"),
        new("kwintet-3", 14.46, "Franz Danzi, Kwintet dęty e-moll op. 67 nr 2, cz. 1", "Soni Ventorum Wind Quintet", "CC BY-SA 2.0",
            "https://commons.wikimedia.org/wiki/File:Franz_Danzi_-_Wind_Quintet_Op._67_No._2_in_E_minor_-_1._Allegro_vivo.ogg"),
        new("trio-1", 14.93, "Felix Mendelssohn, Trio fortepianowe d-moll op. 49, cz. 1", "Yu-Ping Tsai (skrzypce), Elisabeth Chang (wiolonczela), Jiahao Han (fortepian)", "CC BY 3.0",
            "https://commons.wikimedia.org/wiki/File:Tsai,_Chang,_%26_Han_-_Mendelssohn%27s_Piano_Trio_No._1_in_D_minor,_Op._49_-_I._Molto_allegro_agitato.ogg"),
        new("trio-2", 14.19, "Felix Mendelssohn, Trio fortepianowe d-moll op. 49, cz. 3", "Yu-Ping Tsai (skrzypce), Elisabeth Chang (wiolonczela), Jiahao Han (fortepian)", "CC BY 3.0",
            "https://commons.wikimedia.org/wiki/File:Tsai,_Chang,_%26_Han_-_Mendelssohn%27s_Piano_Trio_No._1_in_D_minor,_Op._49_-_III._Scherzo_leggiero_e_vivace.ogg"),
        new("trio-3", 14.28, "Felix Mendelssohn, Trio fortepianowe d-moll op. 49, cz. 4", "Yu-Ping Tsai (skrzypce), Elisabeth Chang (wiolonczela), Jiahao Han (fortepian)", "CC BY 3.0",
            "https://commons.wikimedia.org/wiki/File:Tsai,_Chang,_%26_Han_-_Mendelssohn%27s_Piano_Trio_No._1_in_D_minor,_Op._49_-_IV._Finale_allegro_assai_appassionato.ogg"),
        new("orkiestra-1", 15.02, "Bedřich Smetana, „Wełtawa”", "Orkiestra z kolekcji Musopen (2012)", "Domena publiczna",
            "https://archive.org/details/MusopenCollectionAsFlac"),
        new("orkiestra-2", 15.86, "Wolfgang Amadeus Mozart, Symfonia g-moll KV 550, cz. 1", "Orkiestra z kolekcji Musopen (2012)", "Domena publiczna",
            "https://archive.org/details/MusopenCollectionAsFlac"),
        new("orkiestra-3", 14.46, "Edvard Grieg, „W grocie Króla Gór” z suity „Peer Gynt”", "Orkiestra z kolekcji Musopen (2012)", "Domena publiczna",
            "https://archive.org/details/MusopenCollectionAsFlac"),
        new("chor-1", 14.93, "Claude Debussy, „Yver, vous n'estes qu'un villain”", "University of Iowa University Choir, dyr. David Puderbaugh", "CC BY 3.0",
            "https://commons.wikimedia.org/wiki/File:U_of_Iowa_University_Choir-_Debussy_-_Trois_Chansons-_Yver,_vous_n%27este_qu%27un_villain!.ogg"),
        new("chor-2", 15.76, "Tomás Luis de Victoria, „O vos omnes”", "The Tudor Consort", "CC BY 2.5",
            "https://commons.wikimedia.org/wiki/File:Tomas_Luis_de_Victoria_O_vos_omnes_(The_Tudor_Consort).ogg"),
        new("chor-3", 14.93, "Josef Rheinberger, „Abendlied”", "Chór Trinity Church w Bostonie", "CC BY 3.0",
            "https://commons.wikimedia.org/wiki/File:Rheinberger_-_Bleib_bei_uns.ogg")
    };
}
