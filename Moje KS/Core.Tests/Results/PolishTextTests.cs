using System;
using System.ComponentModel;
using System.Globalization;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Results;

[DisplayName("20. Co już umiem: liczby i daty po polsku")]
public sealed class PolishTextTests
{
    [Theory]
    [InlineData(0, "0 gwiazdek")]
    [InlineData(1, "1 gwiazdka")]
    [InlineData(2, "2 gwiazdki")]
    [InlineData(4, "4 gwiazdki")]
    [InlineData(5, "5 gwiazdek")]
    [InlineData(11, "11 gwiazdek")]
    [InlineData(12, "12 gwiazdek")]
    [InlineData(14, "14 gwiazdek")]
    [InlineData(21, "21 gwiazdek")]
    [InlineData(22, "22 gwiazdki")]
    [InlineData(25, "25 gwiazdek")]
    [InlineData(101, "101 gwiazdek")]
    [InlineData(112, "112 gwiazdek")]
    [InlineData(134, "134 gwiazdki")]
    public void Numbers_have_the_right_form(int number, string text) =>
        Assert.Equal(text, PolishText.Count(number, "gwiazdka", "gwiazdki", "gwiazdek"));

    [Theory]
    [InlineData("2027-01-03", "dzisiaj")]
    [InlineData("2027-01-04", "dzisiaj")] // zegar cofnięty między odpowiedziami
    [InlineData("2027-01-02", "wczoraj")]
    [InlineData("2027-01-01", "2 dni temu")]
    [InlineData("2026-12-28", "6 dni temu")]
    [InlineData("2026-12-27", "27 grudnia 2026")]
    [InlineData("2025-02-01", "1 lutego 2025")]
    public void Day_is_described_as_people_say_it(string day, string text) =>
        Assert.Equal(text, PolishText.Ago(DateOnly.Parse(day, CultureInfo.InvariantCulture), new DateOnly(2027, 1, 3)));

    [Fact]
    public void Months_have_the_right_names()
    {
        var names = "stycznia lutego marca kwietnia maja czerwca lipca sierpnia września października listopada grudnia".Split(' ');
        for (var month = 1; month <= 12; month++)
        {
            Assert.Equal($"9 {names[month - 1]}", PolishText.Date(new DateOnly(2026, month, 9), new DateOnly(2026, 12, 24)));
        }
    }
}
