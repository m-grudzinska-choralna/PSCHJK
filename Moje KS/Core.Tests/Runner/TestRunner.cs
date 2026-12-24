using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Xunit;
using Xunit.Sdk;

namespace KsztalcenieSluchu.Tests.Runner;

/// <summary>Jeden test albo jeden wiersz danych testu z <see cref="TheoryAttribute"/>.</summary>
/// <param name="Group">Klasa testów.</param>
/// <param name="Title">Nazwa tej klasy na stronie z wynikami, z atrybutu <see cref="DisplayNameAttribute"/>.</param>
public sealed record TestCase(string Group, string Title, string Name, Func<Task> Run);

/// <summary>Znajduje i uruchamia testy xUnit w jednym wątku. Zwykły program do ich uruchamiania używa wielu, a przeglądarka ich nie ma.</summary>
public static class TestRunner
{
    /// <param name="filter">Fragment nazwy klasy albo testu; pusty oznacza wszystkie.</param>
    /// <param name="part">Część znalezionych testów, np. „2/6”; pusta oznacza wszystkie.</param>
    public static IReadOnlyList<TestCase> Find(string filter, string part)
    {
        var tests = Assembly.GetExecutingAssembly().GetTypes()
            .OrderBy(GetTitle, StringComparer.Ordinal)
            .SelectMany(type => type.GetMethods()
                .Where(method => method.GetCustomAttribute<FactAttribute>() is not null)
                .SelectMany(method => CreateCases(type, method)))
            .Where(test => $"{test.Group}.{test.Name}".Contains(filter, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (part.Length == 0)
        {
            return tests;
        }

        // Co szósty test, a nie kolejne, bo najwolniejsze stoją obok siebie
        var (number, count) = (int.Parse(part.Split('/')[0]), int.Parse(part.Split('/')[1]));
        return tests.Where((_, index) => index % count == number - 1).ToList();
    }

    private static string GetTitle(Type type) => type.GetCustomAttribute<DisplayNameAttribute>()?.DisplayName ?? type.Name;

    private static IEnumerable<TestCase> CreateCases(Type type, MethodInfo method)
    {
        TestCase Create(string name, object?[]? row) => new(type.Name, GetTitle(type), name, () => Run(type, method, row));
        if (method.GetCustomAttribute<TheoryAttribute>() is null)
        {
            return new[] { Create(method.Name, null) };
        }

        return method.GetCustomAttributes<DataAttribute>()
            .SelectMany(data => data.GetData(method))

            // [InlineData(null)] to jeden pusty argument, a nie brak argumentów
            .Select(row => row ?? new object?[] { null })
            .Select(row => Create($"{method.Name}({string.Join(", ", row.Select(Describe))})", row));
    }

    private static string Describe(object? value) => value is Array items ? $"[{string.Join(", ", items.Cast<object>())}]" : value?.ToString() ?? "null";

    // Każdy test dostaje nowy obiekt klasy, tak jak w xUnit
    private static async Task Run(Type type, MethodInfo method, object?[]? row)
    {
        try
        {
            var instance = Activator.CreateInstance(type);
            try
            {
                if (method.Invoke(instance, row) is Task task)
                {
                    await task;
                }
            }
            finally
            {
                (instance as IDisposable)?.Dispose();
            }
        }
        catch (TargetInvocationException error) when (error.InnerException is { } inner)
        {
            throw inner;
        }
    }
}
