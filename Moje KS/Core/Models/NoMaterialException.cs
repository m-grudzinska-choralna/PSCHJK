using System;

namespace KsztalcenieSluchu.Models;

/// <summary>Z materiału własnego zakresu i wybranych opcji nie da się ułożyć ćwiczenia. Ekran mówi wtedy, co zmienić.</summary>
public sealed class NoMaterialException : Exception
{
    public NoMaterialException(string message) : base(message)
    {
    }
}
