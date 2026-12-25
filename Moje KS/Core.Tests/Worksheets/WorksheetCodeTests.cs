using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Worksheets;

/// <summary>Kod z wynikiem, który uczeń podaje nauczycielowi.</summary>
[DisplayName("21. Zestawy dla uczniów: kod")]
public sealed class WorksheetCodeTests
{
    private readonly Worksheet _sheet = Sheets.Create(4, (DictationKind.Intervals, 5), (DictationKind.BuildChord, 3), (DictationKind.Rhythm, 1));

    [Fact]
    public void Every_result_of_every_pupil_comes_back()
    {
        var codes = new HashSet<string>();
        for (var pupil = 1; pupil <= Worksheet.MaxPupils; pupil++)
        {
            foreach (var points in new[] { new[] { 0, 0, 0 }, new[] { 5, 6, 4 }, new[] { 3, 1, 2 }, new[] { 0, 6, 0 } })
            {
                var code = WorksheetCode.Create(_sheet, pupil, points);
                Assert.Matches("^[0-9A-HJKMNP-TV-Z]{4}(-[0-9A-HJKMNP-TV-Z]{1,4})+$", code);
                Assert.True(codes.Add(code));
                Assert.Equal((pupil, string.Join(",", points)), Read(_sheet, code));
            }
        }
    }

    [Fact]
    public void The_longest_sheet_still_has_a_short_code()
    {
        var sheet = Sheets.Create(6, Enumerable.Repeat((DictationKind.Rhythm, Worksheet.MaxCount), Worksheet.MaxTasks).ToArray());
        var points = Enumerable.Repeat(40, 8).ToArray();
        var code = WorksheetCode.Create(sheet, 40, points);
        Assert.Equal((40, string.Join(",", points)), Read(sheet, code));
        Assert.Equal(14, code.Count(char.IsLetterOrDigit));
    }

    [Fact]
    public void Small_letters_spaces_and_similar_letters_are_accepted()
    {
        // Kod, w którym są i zero, i jedynka
        var (pupil, code) = Enumerable.Range(1, 40).Select(pupil => (pupil, code: WorksheetCode.Create(_sheet, pupil, new[] { 1, 2, 3 })))
            .First(item => item.code.Contains('0') && item.code.Contains('1'));
        foreach (var text in new[] { code.ToLowerInvariant(), code.Replace('-', ' '), code.Replace("-", ""), code.Replace('0', 'O').Replace('1', 'I'), code.Replace('1', 'l') })
        {
            Assert.Equal((pupil, "1,2,3"), Read(_sheet, text));
        }
    }

    /// <summary>Pomyłka w jednym znaku nigdy nie daje cudzego albo innego wyniku.</summary>
    [Fact]
    public void Mistyped_code_is_rejected()
    {
        var code = WorksheetCode.Create(_sheet, 12, new[] { 4, 2, 0 });
        for (var index = 0; index < code.Length; index++)
        {
            foreach (var letter in "0123456789ABCDEFGHJKMNPQRSTVWXYZ".Where(letter => code[index] != '-' && letter != code[index]))
            {
                Assert.Null(WorksheetCode.Read(_sheet, code[..index] + letter + code[(index + 1)..]));
            }
        }

        Assert.Null(WorksheetCode.Read(_sheet, code[..^1]));
        Assert.Null(WorksheetCode.Read(_sheet, code + "0"));
        Assert.Null(WorksheetCode.Read(_sheet, code[..^1] + "U"));
        Assert.Null(WorksheetCode.Read(_sheet, string.Empty));
    }

    [Fact]
    public void Code_fits_only_its_own_sheet()
    {
        var code = WorksheetCode.Create(_sheet, 12, new[] { 4, 2, 0 });
        var other = Sheets.Create(4, (DictationKind.Intervals, 5), (DictationKind.BuildChord, 3), (DictationKind.Rhythm, 1));
        Assert.NotNull(WorksheetCode.Read(other, code));
        other.Number++;
        Assert.Null(WorksheetCode.Read(other, code));
    }

    [Fact]
    public void Words_from_a_message_are_separated() => Assert.Equal(
        new[] { "Nr", "5", "7K3M-9QPA", "a", "nr", "6", "AAAA-BBBB" },
        WorksheetCode.Split("Nr 5: „7K3M-9QPA”, a nr 6 - (AAAA-BBBB)."));

    private static (int, string) Read(Worksheet sheet, string code) =>
        WorksheetCode.Read(sheet, code) is var (pupil, points) ? (pupil, string.Join(",", points)) : throw new InvalidOperationException($"Nieodczytany kod {code}");
}
