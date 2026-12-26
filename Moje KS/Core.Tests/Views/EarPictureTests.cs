using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using Xunit;

namespace KsztalcenieSluchu.Tests.Views;

[DisplayName("Rysunki na kartach")]
public sealed class EarPictureTests
{
    private const int Side = 100;

    /// <summary>Wszystkie rysunki, które mogą się pojawić na kartach.</summary>
    private static IReadOnlyList<string> GetUsedPictures()
    {
        var pictures = new HashSet<string>();
        foreach (var exercise in new EarExercise[] { new MelodyFeatureExercise(new Random(1)), new InstrumentExercise(new Random(1)), new VoicesExercise(new Random(1)), new EpochSoundsExercise(new Random(1)), new FolkExercise(new Random(1)) })
        {
            foreach (var classNumber in Enumerable.Range(1, 6).Where(number => Ask.GetTopics(exercise, number).Count > 0))
            {
                var settings = exercise.GetSetting(Ask.Class(classNumber))?.Items.Select(item => (string?)item.Name) ?? new string?[] { null };
                foreach (var setting in settings)
                {
                    var topics = Ask.GetTopics(exercise, classNumber, setting).Select(topic => topic.Title).ToList();
                    pictures.UnionWith(Ask.Questions(exercise, classNumber, topics.Count, setting, topics)
                        .SelectMany(question => question.Answers)
                        .Select(answer => answer.Picture).OfType<string>());
                }
            }
        }

        return pictures.ToList();
    }

    /// <summary>Ile punktów rysunku jest zamalowanych.</summary>
    private static int CountPixels(string? picture) => new Drawing(new EarPicture { Picture = picture, Width = Side, Height = Side }, Side, Side).Count;

    [Fact]
    public void Every_card_has_a_drawing()
    {
        var used = GetUsedPictures();
        Assert.Equal(InstrumentPictures.All.Keys.Concat(MelodyPictures.All.Keys).Concat(VoicePictures.All.Keys).Concat(EpochPictures.All.Keys).Concat(FolkPictures.All.Keys).Order(), used.Order());
        Assert.All(used, picture => Assert.InRange(CountPixels(picture), 400, Side * Side));
    }

    // Nuta obok śpiewaka stoi na górze, w środku albo na dole pięciolinii
    [Theory]
    [InlineData("sopran", 24)]
    [InlineData("mezzosopran", 48)]
    [InlineData("alt", 72)]
    [InlineData("tenor", 24)]
    [InlineData("baryton", 48)]
    [InlineData("bas", 72)]
    public void Singer_has_a_high_middle_or_low_note(string voice, int place)
    {
        var drawing = new Drawing(new EarPicture { Picture = voice, Width = Side, Height = Side }, Side, Side);

        // Tuż pod linią widać samą nutę, bez pięciolinii, a laska jest wąska
        var noted = new[] { 24, 48, 72 }.Where(line => drawing.GetPixels(line + 3).Count(column => column is >= 74 and <= 90) >= 9);
        Assert.Equal(place, Assert.Single(noted));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("nieznany")]
    public void Unknown_picture_draws_nothing(string? picture) => Assert.Equal(0, CountPixels(picture));
}
