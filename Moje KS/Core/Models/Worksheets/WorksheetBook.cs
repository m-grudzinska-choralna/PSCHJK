using System;
using System.Collections.Generic;
using System.Linq;

namespace KsztalcenieSluchu.Models;

/// <summary>Zestaw rozwiązany na tym urządzeniu.</summary>
public sealed class SolvedWorksheet
{
    public uint Sheet { get; set; }
    public int Pupil { get; set; }
    public string Code { get; set; } = string.Empty;
}

/// <summary>Zestawy zapisane w przeglądarce: u nauczyciela te, które ułożył, a u ucznia kody rozwiązanych.</summary>
public sealed class WorksheetBook
{
    public const string Key = "moje-ks-zestawy";

    private const int MaxSheets = 40;
    private const int MaxSolved = 100;

    /// <summary>Od najnowszego.</summary>
    public List<Worksheet> Sheets { get; set; } = new();

    public List<SolvedWorksheet> Solved { get; set; } = new();

    public static WorksheetBook Load()
    {
        var book = StoredJson.Read(Key, WorksheetJsonContext.Default.WorksheetBook, book => book is { Sheets: not null, Solved: not null }) ?? new WorksheetBook();
        book.Sheets.RemoveAll(sheet => sheet is not { IsValid: true, Pupils: >= 1 and <= Worksheet.MaxPupils });
        book.Solved.RemoveAll(solved => solved is not { Code: not null });
        return book;
    }

    /// <summary>False, gdy przeglądarka nie pozwala zapisywać.</summary>
    public bool Save() => StoredJson.Write(Key, this, WorksheetJsonContext.Default.WorksheetBook);

    public bool Add(Worksheet sheet)
    {
        Sheets.Insert(0, sheet);
        Sheets.RemoveRange(Math.Min(Sheets.Count, MaxSheets), Math.Max(0, Sheets.Count - MaxSheets));
        return Save();
    }

    public void Remove(Worksheet sheet)
    {
        Sheets.Remove(sheet);
        Save();
    }

    /// <summary>Kod zestawu, który uczeń już tu rozwiązał; inaczej null.</summary>
    public string? FindCode(Worksheet sheet, int pupil)
    {
        var fingerprint = WorksheetLink.GetFingerprint(sheet);
        return Solved.FirstOrDefault(solved => solved.Sheet == fingerprint && solved.Pupil == pupil)?.Code;
    }

    /// <summary>Liczy się pierwsze rozwiązanie, bo po nim uczeń zna już odpowiedzi.</summary>
    public void AddSolved(Worksheet sheet, int pupil, string code)
    {
        if (FindCode(sheet, pupil) is not null)
        {
            return;
        }

        Solved.Insert(0, new SolvedWorksheet { Sheet = WorksheetLink.GetFingerprint(sheet), Pupil = pupil, Code = code });
        Solved.RemoveRange(Math.Min(Solved.Count, MaxSolved), Math.Max(0, Solved.Count - MaxSolved));
        Save();
    }
}
