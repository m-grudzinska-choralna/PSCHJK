using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;

namespace KsztalcenieSluchu.Models;

/// <summary>Strony do wydruku albo rozesłania: linki dla uczniów i klucz odpowiedzi dla nauczyciela.</summary>
public static class WorksheetPage
{
    private const string Style =
        "body{font-family:Arial,sans-serif;max-width:900px;margin:24px auto;padding:0 16px;color:#1b2b40;line-height:1.4}"
        + "h1{font-size:24px}h2{font-size:19px;margin:28px 0 6px;border-bottom:2px solid #c7ddfb}h3{font-size:15px;margin:12px 0 2px}"
        + "ol{margin:2px 0 6px;padding-left:28px}p{margin:6px 0}a{word-break:break-all}.info{color:#5b6b85}"
        + "@media print{h2{break-after:avoid}h3{break-after:avoid}li{break-inside:avoid}}";

    /// <summary>Ćwiczenia z zestawu w jednym wierszu, np. „Interwały (5), Akordy (3)”.</summary>
    public static string Describe(Worksheet sheet) =>
        string.Join(", ", sheet.CreatePlan().Tasks.Select(task => $"{WorksheetTask.GetTitle(task.Info)} ({task.Count})"));

    public static string CreateLinks(Worksheet sheet)
    {
        var page = new StringBuilder();
        Add(page, "p", "Każdy numer ma inne przykłady. Na końcu zestawu uczeń dostaje kod z wynikiem i podaje go nauczycielowi.");
        Add(page, "h2", "Jeden link dla całej klasy");
        Add(page, "p", "Uczeń sam wybiera w nim swój numer z dziennika.");
        AddLink(page, sheet, pupil: 0);
        for (var pupil = 1; pupil <= sheet.Pupils; pupil++)
        {
            Add(page, "h2", $"Uczeń nr {pupil}");
            AddLink(page, sheet, pupil);
        }

        return Wrap(sheet, "Linki do zestawu", page);
    }

    /// <summary>Początek klucza; po nim idą części uczniów.</summary>
    public static string CreateKey(Worksheet sheet, IEnumerable<string> pupils)
    {
        var page = new StringBuilder();
        if (sheet.CreatePlan().Tasks.Any(task => task.Kind == DictationKind.BarOrder))
        {
            Add(page, "p", "Takty bez wysokości są zapisane wartościami, np. „1/8”. Kropka przy wartości to nuta z kropką, „t” nuta trioli, „p” pauza, "
                + "„+” wspólna belka, kreska „|” koniec taktu, a w nawiasie kwadratowym stoi wartość do dopisania.", "info");
        }

        if (sheet.CreatePlan().Tasks.Any(task => task.Info.IsDictation))
        {
            Add(page, "p", "Dyktanda są zapisane literami i wartościami, np. „g¹ 1/4”. Kropka przy wartości to nuta z kropką, „t” nuta trioli, "
                + "„p” pauza, „~” łuk do następnej nuty, a kreska „|” koniec taktu.", "info");
        }

        foreach (var pupil in pupils)
        {
            page.Append(pupil);
        }

        return Wrap(sheet, "Klucz odpowiedzi", page);
    }

    /// <summary>Rozwiązania jednego ucznia. Układanie dyktand trwa, więc wywołujący robi między uczniami przerwy.</summary>
    internal static string CreatePupilKey(Worksheet sheet, int pupil)
    {
        var page = new StringBuilder();
        var session = sheet.CreateSession(pupil);
        Add(page, "h2", $"Uczeń nr {pupil}");
        for (var index = 0; index < session.Plan.Tasks.Count; index++)
        {
            var task = session.Plan.Tasks[index];
            Add(page, "h3", $"{index + 1}. {WorksheetTask.GetTitle(task.Info)}");
            page.Append("<ol>");
            for (var example = 0; example < task.Count; example++)
            {
                Add(page, "li", GetSolution(session.Get(index, example)));
            }

            page.Append("</ol>\n");
        }

        return page.ToString();
    }

    internal static string GetSolution(ExamExample example) => example switch
    {
        CardExample card => card.Question.Explanation,
        BuildExample build => $"{build.Assignment.Text} {build.Assignment.Explanation}{GetMelodies(build.Assignment)}{GetHeardNotes(build.Assignment)}",
        BarExample bars => $"{bars.Assignment.Text} {bars.Assignment.Describe()}.",
        WritingExample { Dictation: { ConsequentStart: > 0 } period } =>
            $"Poprzednik to takty 1–{period.ConsequentStart}, a dalej jest przykładowy następnik. {GetNotes(period)}",
        WritingExample writing => GetNotes(writing.Dictation),
        _ => throw new ArgumentOutOfRangeException(nameof(example))
    };

    // Wyjaśnienie zadania ze słuchu mówi o całości, np. o funkcjach kadencji, a nie o nutach do zapisania
    private static string GetHeardNotes(BuildTask task)
    {
        var chords = task.Heard is null ? new List<string>() : task.Slots
            .Select((slot, index) => (Slot: slot, Chord: (task.IsGrandStaff ? index / 2 : index) + 1))
            .Where(item => item.Slot.NeededCount > 0)
            .GroupBy(item => item.Chord, item => item.Slot.Notes)
            .Select(chord => $"akord {chord.Key}: {string.Join(", ", chord.SelectMany(notes => notes).OrderBy(note => note.Number).Select(GetName))}")
            .ToList();
        return chords.Count == 0 ? string.Empty : $" Nuty: {string.Join("; ", chords)}.";
    }

    // W melodii polecenie nie wystarcza, żeby sprawdzić zapis z kartki
    private static string GetMelodies(BuildTask task) => task.Metre is null ? string.Empty
        : (task.Pattern is { } pattern ? $" Melodia: {Join(pattern.Notes)}." : string.Empty) + $" Zapis: {Join(task.Slots.Select(slot => slot.Notes[0]))}.";

    private static string Join(IEnumerable<MusicNote> notes) => string.Join(", ", notes.Select(GetName));

    private static string GetName(MusicNote note) => NoteRangeSettings.ToDisplayName(NoteRangeSettings.Notes[note.Number], note.ChromaticSign);

    private static string GetNotes(Dictation dictation) =>
        $"{(dictation.IsRhythmOnly ? string.Empty : $"{dictation.Tonality.Name}, ")}{dictation.Metre}: "
        + string.Join(" | ", dictation.Bars.Select(bar => string.Join(", ", bar.Select(note => GetNote(note, dictation.IsRhythmOnly)))));

    private static string GetNote(DictationNote note, bool isRhythmOnly)
    {
        var (value, isDotted, isTriplet) = RhythmicValue.FromDuration(note.Duration)!.Value;
        var length = (value.ReciprocalLength > 1 ? $"1/{value.ReciprocalLength}" : "1") + (isDotted ? "." : string.Empty) + (isTriplet ? "t" : string.Empty);
        var name = note.IsRest ? "p "
            : isRhythmOnly ? string.Empty
            : GetName(note.Note) + " ";
        return name + length + (note.IsTied ? " ~" : string.Empty);
    }

    private static void AddLink(StringBuilder page, Worksheet sheet, int pupil)
    {
        var link = WebUtility.HtmlEncode(WorksheetLink.Create(sheet, pupil));
        page.Append($"<p><a href=\"{link}\">{link}</a></p>\n");
    }

    private static void Add(StringBuilder page, string tag, string text, string? style = null) =>
        page.Append($"<{tag}{(style is null ? string.Empty : $" class=\"{style}\"")}>{WebUtility.HtmlEncode(text)}</{tag}>\n");

    private static string Wrap(Worksheet sheet, string title, StringBuilder content)
    {
        var page = new StringBuilder("<!DOCTYPE html>\n<html lang=\"pl\">\n<head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\">");
        Add(page, "title", title);
        page.Append($"<style>{Style}</style></head>\n<body>\n");
        Add(page, "h1", title);
        Add(page, "p", $"{(sheet.Own is null ? $"Klasa {sheet.Class}" : "Własny zakres")}, {sheet.Day:dd.MM.yyyy}. {Describe(sheet)}.", "info");
        return page.Append(content).Append("</body>\n</html>\n").ToString();
    }
}
