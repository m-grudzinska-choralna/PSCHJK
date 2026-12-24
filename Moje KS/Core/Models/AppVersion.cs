using System.Linq;
using System.Reflection;

namespace KsztalcenieSluchu.Models;

/// <summary>Wersja aplikacji i ostatni commit, wpisane do biblioteki podczas budowania (cel ReadGitVersion w Core.csproj).</summary>
public static class AppVersion
{
    public static string Version { get; } = Read("GitVersion") is { Length: > 0 } version ? $"Wersja {version}" : "Wersja nieznana";

    /// <summary>Skrót i nazwa commita, np. „203a37c zadanie”. Puste, gdy podczas budowania nie było gita.</summary>
    public static string Commit { get; } = Read("GitCommit") ?? string.Empty;

    private static string? Read(string key)
        => typeof(AppVersion).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(attribute => attribute.Key == key)?.Value;
}
