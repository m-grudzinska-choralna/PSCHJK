namespace KsztalcenieSluchu.Models;

/// <summary>Odpowiednik KS2 Symbol: kod obrazka i nazwa wyświetlana jako odpowiedź.</summary>
public sealed record MusicSymbol(string Code, string Name)
{
    /// <summary>Znak, którego nie ma wśród obrazków, więc widać go w krótkim przykładzie nutowym.</summary>
    public MusicSign? Sign { get; init; }
}
