using System;

namespace KsztalcenieSluchu.ViewModels;

/// <summary>Gotowy zakres nut do czytania. Bez <paramref name="GetNotes"/> użytkownik sam wybiera nuty.</summary>
/// <param name="GetNotes">Numery najniższej i najwyższej nuty w kluczu wiolinowym i w basowym.</param>
public sealed record RangePresetOption(string Name, Func<((int From, int To) Treble, (int From, int To) Bass)>? GetNotes = null)
{
    public bool IsCustom => GetNotes is null;

    public override string ToString() => Name;
}
