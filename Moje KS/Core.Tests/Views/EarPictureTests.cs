using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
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
        foreach (var exercise in new EarExercise[] { new MelodyFeatureExercise(new Random(1)), new InstrumentExercise(new Random(1)) })
        {
            foreach (var classNumber in Enumerable.Range(1, 6))
            {
                var settings = exercise.GetSetting(Ask.Class(classNumber))?.Items.Select(item => (string?)item.Name) ?? new string?[] { null };
                foreach (var setting in settings)
                {
                    var topics = Ask.GetTopics(exercise, classNumber, setting).Select(topic => topic.Title).ToList();
                    pictures.UnionWith(Ask.Questions(exercise, classNumber, topics.Count, setting, topics)
                        .SelectMany(question => question.Answers)
                        .Select(answer => answer.Picture!));
                }
            }
        }

        return pictures.ToList();
    }

    /// <summary>Ile punktów rysunku jest zamalowanych.</summary>
    private static int CountPixels(string? picture)
    {
        const int bytesPerPixel = 4;
        var control = new EarPicture { Picture = picture, Width = Side, Height = Side };
        control.Measure(new Size(Side, Side));
        control.Arrange(new Rect(0, 0, Side, Side));
        using var bitmap = new RenderTargetBitmap(new PixelSize(Side, Side));
        bitmap.Render(control);

        var bytes = new byte[Side * Side * bytesPerPixel];
        var buffer = Marshal.AllocHGlobal(bytes.Length);
        try
        {
            bitmap.CopyPixels(new PixelRect(0, 0, Side, Side), buffer, bytes.Length, Side * bytesPerPixel);
            Marshal.Copy(buffer, bytes, 0, bytes.Length);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }

        // Czwarty bajt to krycie
        return Enumerable.Range(0, Side * Side).Count(pixel => bytes[pixel * bytesPerPixel + 3] > 0);
    }

    [Fact]
    public void Every_card_has_a_drawing()
    {
        var used = GetUsedPictures();
        Assert.Equal(InstrumentPictures.All.Keys.Concat(MelodyPictures.All.Keys).Order(), used.Order());
        Assert.All(used, picture => Assert.InRange(CountPixels(picture), 400, Side * Side));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("nieznany")]
    public void Unknown_picture_draws_nothing(string? picture) => Assert.Equal(0, CountPixels(picture));
}
