using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Znak w zapisie nutowym: jak się nazywa i co każe zrobić.</summary>
/// <param name="Code">Stały kod; według niego powstaje rysunek i zapisują się postępy.</param>
/// <param name="FromClass">Klasa, od której znak jest w wymaganiach.</param>
public sealed record MusicSign(string Code, int FromClass, SignGroup Group, string Name, string Meaning)
{
    public static IReadOnlyList<MusicSign> All { get; } = new MusicSign[]
    {
        new("clef-g", 1, SignGroup.Notes, "klucz wiolinowy", "na drugiej linii jest g¹"),
        new("clef-f", 1, SignGroup.Notes, "klucz basowy", "na czwartej linii jest f"),
        new("sharp", 1, SignGroup.Notes, "krzyżyk", "podwyższa dźwięk o pół tonu"),
        new("flat", 1, SignGroup.Notes, "bemol", "obniża dźwięk o pół tonu"),
        new("natural", 1, SignGroup.Notes, "kasownik", "odwołuje krzyżyk albo bemol"),
        new("double-sharp", 5, SignGroup.Notes, "podwójny krzyżyk", "podwyższa dźwięk o cały ton"),
        new("double-flat", 5, SignGroup.Notes, "podwójny bemol", "obniża dźwięk o cały ton"),

        new("repeat", 1, SignGroup.Form, "znak repetycji", "powtórz ten fragment"),
        new("final", 1, SignGroup.Form, "kreska końcowa", "tu kończy się utwór"),
        new("volta", 2, SignGroup.Form, "pierwsza i druga volta", "za drugim razem zagraj inne zakończenie"),
        new("da-capo", 4, SignGroup.Form, "da capo al fine", "powtórz od początku do słowa „Fine”"),
        new("segno", 5, SignGroup.Form, "segno", "stąd powtarza się po słowach „dal segno”"),
        new("coda", 5, SignGroup.Form, "coda", "przy powtórce przejdź stąd do zakończenia"),

        new("dot", 2, SignGroup.Length, "kropka przy nucie", "nuta dłuższa o połowę"),
        new("tie", 2, SignGroup.Length, "łuk przedłużający", "łączy dwie nuty w jeden dźwięk"),
        new("fermata", 2, SignGroup.Length, "fermata", "przytrzymaj ten dźwięk dłużej"),
        new("double-dot", 5, SignGroup.Length, "dwie kropki przy nucie", "nuta dłuższa o trzy czwarte"),

        new("legato", 3, SignGroup.Articulation, "łuk legato", "graj płynnie, bez przerw między dźwiękami"),
        new("staccato", 3, SignGroup.Articulation, "staccato", "graj krótko, odrywaj dźwięki"),
        new("accent", 3, SignGroup.Articulation, "akcent", "zagraj ten dźwięk mocniej"),
        new("tenuto", 5, SignGroup.Articulation, "tenuto", "wytrzymaj dźwięk do końca"),

        new("pp", 3, SignGroup.Dynamics, "pianissimo", "bardzo cicho"),
        new("p", 3, SignGroup.Dynamics, "piano", "cicho"),
        new("mp", 3, SignGroup.Dynamics, "mezzopiano", "średnio cicho"),
        new("mf", 3, SignGroup.Dynamics, "mezzoforte", "średnio głośno"),
        new("f", 3, SignGroup.Dynamics, "forte", "głośno"),
        new("ff", 3, SignGroup.Dynamics, "fortissimo", "bardzo głośno"),
        new("crescendo", 3, SignGroup.Dynamics, "crescendo", "coraz głośniej"),
        new("diminuendo", 3, SignGroup.Dynamics, "diminuendo", "coraz ciszej"),

        new("octave-up", 4, SignGroup.Shortcuts, "przenośnik oktawowy w górę", "zagraj o oktawę wyżej, niż jest zapisane"),
        new("octave-down", 4, SignGroup.Shortcuts, "przenośnik oktawowy w dół", "zagraj o oktawę niżej, niż jest zapisane"),
        new("bar-repeat", 5, SignGroup.Shortcuts, "powtórzenie taktu", "zagraj jeszcze raz poprzedni takt"),
        new("tremolo", 5, SignGroup.Shortcuts, "skrócony zapis ósemek", "zagraj tę nutę jako cztery ósemki")
    };

    public static MusicSign Get(string code) => All.First(sign => sign.Code == code);

    /// <summary>Znaki, które zna podana klasa.</summary>
    public static IReadOnlyList<MusicSign> ForClass(int number) => All.Where(sign => sign.FromClass <= number).ToList();
}

/// <summary>Rodzaj znaków, czyli pozycja listy „Pytaj o”.</summary>
public sealed record SignGroup(string Code, string Title, string Description)
{
    public static SignGroup Notes { get; } = new("notes", "klucze i znaki", "Klucze i znaki chromatyczne przy nutach");
    public static SignGroup Form { get; } = new("form", "powtórki", "Repetycja, volty, da capo i zakończenia");
    public static SignGroup Length { get; } = new("length", "przedłużanie", "Kropka, łuk przedłużający i fermata");
    public static SignGroup Articulation { get; } = new("articulation", "artykulacja", "Legato, staccato, akcent");
    public static SignGroup Dynamics { get; } = new("dynamics", "dynamika", "Od pianissimo do fortissimo, crescendo i diminuendo");
    public static SignGroup Shortcuts { get; } = new("shortcuts", "skróty pisowni", "Przenośniki oktawowe i powtarzane nuty");

    public static IReadOnlyList<SignGroup> All { get; } = new[] { Notes, Form, Length, Articulation, Dynamics, Shortcuts };
}
