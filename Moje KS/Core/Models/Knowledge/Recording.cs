using System;
using System.Collections.Generic;

namespace KsztalcenieSluchu.Models;

/// <summary>Krótki fragment nagrania na wolnej licencji. Licencja wymaga podania wykonawców i źródła, więc widać je po odpowiedzi.</summary>
/// <param name="Name">Nazwa pliku w <see cref="SoundClips"/>.</param>
/// <param name="Work">Kompozytor i utwór.</param>
/// <param name="Page">Strona, z której pochodzi nagranie, z pełnym opisem licencji.</param>
public sealed record Recording(string Name, double Seconds, string Work, string Performers, string License, string Page)
{
    public string Caption => $"{Work}. {Performers}. {License}.";

    public Uri Address => new(Page);

    public IReadOnlyList<NoteSound.ScoreTone> CreateScore() => new[] { NoteSound.ScoreTone.CreateClip(Name, Seconds) };
}
