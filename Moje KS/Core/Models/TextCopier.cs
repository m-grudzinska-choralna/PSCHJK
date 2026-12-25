using System;
using System.Threading.Tasks;

namespace KsztalcenieSluchu.Models;

/// <summary>Schowek. Ustawia go okno programu, tak jak przeglądarka <see cref="FileExchange"/>.</summary>
public static class TextCopier
{
    public static Func<string, Task>? Write { get; set; }

    /// <summary>False, gdy przeglądarka nie pozwala. Tekst trzeba wtedy zaznaczyć albo przepisać.</summary>
    public static async Task<bool> Copy(string text)
    {
        if (Write is not { } write)
        {
            return false;
        }

        try
        {
            await write(text);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
