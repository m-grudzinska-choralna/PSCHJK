using System.Collections.Generic;

namespace KsztalcenieSluchu.Models;

/// <summary>
/// Nagrania do ćwiczenia „Instrumenty ludowe”, z Wikimedia Commons. Licencje pozwalają używać ich za darmo, także na stronie internetowej.
/// Ten sam spis, z adresami licencji, jest w pliku nagrania/zrodla.txt obok plików z dźwiękiem.
/// </summary>
public static class FolkRecordings
{
    // Początek nazwy pliku mówi, co gra. Burczybasa z wolną licencją nie ma, więc zastępują go podobne bębny pocierane, a podpis o tym mówi
    public static IReadOnlyList<Recording> All { get; } = new Recording[]
    {
        new("dudy-1", 14.19, "Melodia góralska z Beskidów", "Dudziarz na konkursie gry na instrumentach ludowych, nagranie: Silar, 2015", "CC BY-SA 4.0",
            "https://commons.wikimedia.org/wiki/File:02015_1370_(1)_Beskidischer_Oberl%C3%A4nder_spielt_auf_einer_Sackpfeife.webm"),
        new("dudy-2", 14.65, "Melodia góralska z Beskidów", "Dudziarz na konkursie gry na instrumentach ludowych, nagranie: Silar, 2015", "CC BY-SA 4.0",
            "https://commons.wikimedia.org/wiki/File:02015_1370_(1)_Beskidischer_Oberl%C3%A4nder_spielt_auf_einer_Sackpfeife.webm"),
        new("lira-1", 13.91, "Melodia na lirę korbową", "Fenevad (lira korbowa)", "Domena publiczna",
            "https://commons.wikimedia.org/wiki/File:HurdySample.ogg"),
        new("lira-2", 15.67, "Melodia na lirę korbową", "Fenevad (lira korbowa)", "Domena publiczna",
            "https://commons.wikimedia.org/wiki/File:HurdySample.ogg"),
        new("lira-3", 14.74, "Kolęda na liry korbowe", "Młode kolędniczki, nagranie: Janbies, 2015", "CC BY-SA 4.0",
            "https://commons.wikimedia.org/wiki/File:02015_young_girl_playing_the_hurdy-gurdy_Christmas_carolers.webm"),
        new("cymbaly-1", 12.89, "Melodia huculska", "Natalia Kumlyk (cymbały), nagranie: Patryk Pawlaczyk i Mariusz Raniszewski, 2017", "CC BY-SA 4.0",
            "https://commons.wikimedia.org/wiki/File:Cymba%C5%82y_huculskie.webm"),
        new("cymbaly-2", 13.82, "Melodia huculska", "Natalia Kumlyk (cymbały), nagranie: Patryk Pawlaczyk i Mariusz Raniszewski, 2017", "CC BY-SA 4.0",
            "https://commons.wikimedia.org/wiki/File:Cymba%C5%82y_huculskie.webm"),
        new("burczybas-1", 14.37, "Rytm na bębnie pocieranym z Austrii, podobnym do burczybasa", "Nagranie: Asurnipal, 2018", "CC BY-SA 4.0",
            "https://commons.wikimedia.org/wiki/File:Friction_drum_in_action.ogg"),
        new("burczybas-2", 13.07, "Rytm na zambombie, hiszpańskim bębnie podobnym do burczybasa", "Nagranie: Poniol, 2013", "CC BY-SA 3.0",
            "https://commons.wikimedia.org/wiki/File:Zambomba.ogg"),
        new("trombita-1", 8.62, "Sygnał na trombitę", "Nagranie: Basak, skansen w Chorzowie, 2024", "CC0",
            "https://commons.wikimedia.org/wiki/File:20240806_Trembita_playing_at_Upper_Silesian_Egnographic_Park.webm")
    };
}
