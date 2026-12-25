using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Polski taniec narodowy: metrum, tempo, typowy rytm i akcenty.</summary>
/// <param name="Tempo">Liczba ćwierćnut na minutę.</param>
/// <param name="Unit">Długość miary taktu, w ćwierćnutach.</param>
/// <param name="Features">Cechy, po których poznaje się taniec.</param>
internal sealed record Dance(string Name, Metre Metre, double Tempo, double Unit, string Features)
{
    /// <summary>Rytm, po którym poznaje się taniec.</summary>
    public required double[] Typical { get; init; }

    public required double[][] Others { get; init; }

    /// <summary>Rytm ostatniego taktu.</summary>
    public required double[] Ending { get; init; }

    public required IReadOnlyList<AccompanimentTone> Accompaniment { get; init; }

    public bool IsMinor { get; init; }

    /// <summary>Miejsca w takcie, które brzmią mocniej niż reszta melodii.</summary>
    public double[] Accents { get; init; } = { 0 };

    /// <summary>Jaka część każdej nuty brzmi.</summary>
    public double Share { get; init; } = 0.9;

    /// <summary>Krótkie, szybkie tańce słychać dwa razy z inną melodią.</summary>
    public int Periods { get; init; } = 1;

    public double Beats => Typical.Sum();

    public static IReadOnlyList<Dance> All { get; } = new Dance[]
    {
        new("krakowiak", GetMetre(2, 4), 132, 1, "na dwa, szybki, z synkopami")
        {
            Typical = new[] { 0.5, 1, 0.5 },
            Others = new[] { new[] { 0.5, 0.5, 1 }, new[] { 0.5, 0.5, 0.5, 0.5 }, new[] { 0.25, 0.25, 0.5, 0.5, 0.5 } },
            Ending = new[] { 0.5, 0.5, 1 },
            Accompaniment = Concat(
                AccompanimentTone.CreateBass(0, 0.5), AccompanimentTone.CreateChord(0.5, 0.4), AccompanimentTone.CreateBass(1, 0.5, step: 4), AccompanimentTone.CreateChord(1.5, 0.4)),
            Accents = new[] { 0, 0.5 },
            Periods = 2
        },
        new("kujawiak", GetMetre(3, 4), 96, 1, "na trzy, wolny i śpiewny, często w moll")
        {
            Typical = new[] { 0.5, 0.5, 1, 1 },
            Others = new[] { new[] { 1d, 1, 1 }, new[] { 1, 0.5, 0.5, 1 }, new[] { 1, 1, 0.5, 0.5 } },
            Ending = new[] { 1d, 2 },
            Accompaniment = OnThree(1, 0.9),
            IsMinor = true,
            Share = 1
        },
        new("mazur", GetMetre(3, 4), 168, 1, "na trzy, szybki, z akcentem na drugiej albo trzeciej mierze")
        {
            Typical = new[] { 0.75, 0.25, 1, 1 },
            Others = new[] { new[] { 0.5, 0.5, 1, 1 }, new[] { 0.75, 0.25, 0.75, 0.25, 1 } },
            Ending = new[] { 0.5, 0.5, 2 },
            Accompaniment = OnThree(1, 0.6),
            Accents = new[] { 1d, 2 },
            Share = 0.8
        },
        new("oberek", GetMetre(3, 8), 150, 0.5, "na trzy, najszybszy ze wszystkich, wirowy")
        {
            Typical = new[] { 0.25, 0.25, 0.5, 0.5 },
            Others = new[] { new[] { 0.25, 0.25, 0.25, 0.25, 0.5 }, new[] { 0.5, 0.5, 0.5 }, new[] { 0.25, 0.25, 0.25, 0.25, 0.25, 0.25 } },
            Ending = new[] { 0.5, 1 },
            Accompaniment = OnThree(0.5, 0.35),
            Periods = 2
        },
        new("polonez", GetMetre(3, 4), 92, 1, "na trzy, uroczysty, w umiarkowanym tempie")
        {
            Typical = new[] { 0.5, 0.25, 0.25, 0.5, 0.5, 0.5, 0.5 },
            Others = new[] { new[] { 0.25, 0.25, 0.25, 0.25, 1, 1 }, new[] { 0.75, 0.25, 0.5, 0.5, 1 }, new[] { 0.5, 0.5, 0.5, 0.25, 0.25, 0.5, 0.5 } },
            Ending = new[] { 0.25, 0.25, 0.25, 0.25, 1, 1 },
            Accompaniment = Concat(
                AccompanimentTone.CreateBass(0, 0.5), AccompanimentTone.CreateChord(0.5, 0.2), AccompanimentTone.CreateChord(0.75, 0.2),
                AccompanimentTone.CreateChord(1, 0.4), AccompanimentTone.CreateChord(1.5, 0.4), AccompanimentTone.CreateChord(2, 0.4), AccompanimentTone.CreateChord(2.5, 0.4))
        }
    };

    public static Dance Get(string name) => All.First(dance => dance.Name == name);

    private static Metre GetMetre(int beats, int unit) => Metre.All.First(metre => metre.Beats == beats && metre.Unit == unit);

    private static IReadOnlyList<AccompanimentTone> OnThree(double unit, double chord) => Concat(
        AccompanimentTone.CreateBass(0, unit), AccompanimentTone.CreateChord(unit, chord), AccompanimentTone.CreateChord(2 * unit, chord));

    private static IReadOnlyList<AccompanimentTone> Concat(params object[] parts) =>
        parts.SelectMany(part => part is AccompanimentTone tone ? new[] { tone } : (IEnumerable<AccompanimentTone>)part).ToList();
}
