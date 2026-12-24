namespace KsztalcenieSluchu.ViewModels;

/// <summary>Zakres oktaw klawiatury do wyboru w „Rozpoznawaniu klawiszy”.</summary>
/// <param name="FromOctave">Numer najniższej oktawy; null oznacza zakres według klucza albo własny wybór.</param>
/// <param name="ToOctave">Numer najwyższej oktawy.</param>
public sealed record KeyboardRangeOption(string Name, int? FromOctave = null, int? ToOctave = null, bool IsCustom = false)
{
    public bool IsByClef => FromOctave is null && !IsCustom;

    public override string ToString() => Name;
}
