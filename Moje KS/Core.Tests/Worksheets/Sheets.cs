using System.Collections.Generic;
using System.Linq;
using KsztalcenieSluchu.Models;

namespace KsztalcenieSluchu.Tests.Worksheets;

/// <summary>Zestawy do testów.</summary>
internal static class Sheets
{
    public static Worksheet Create(int classNumber, params (DictationKind Kind, int Count)[] tasks) => new()
    {
        Number = 1234,
        Class = classNumber,
        Pupils = 25,
        Tasks = tasks.Select(task => new WorksheetTask { Kind = task.Kind.ToString(), Count = task.Count }).ToList()
    };

    /// <summary>Rozwiązania wszystkich przykładów ucznia razem z odpowiedziami do wyboru.</summary>
    public static IReadOnlyList<string> GetExamples(Worksheet sheet, int pupil)
    {
        var session = sheet.CreateSession(pupil);
        return session.Plan.Tasks
            .SelectMany((task, index) => Enumerable.Range(0, task.Count).Select(example => session.Get(index, example)))
            .Select(example => WorksheetPage.GetSolution(example)
                + (example is CardExample card ? "|" + string.Join(",", card.Question.Answers.Select(answer => answer.Code)) : string.Empty))
            .ToList();
    }
}
