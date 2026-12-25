using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.Tests.Views;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Knowledge;

[DisplayName("23b. Elementy dzieła, faktura i formy: ekran")]
public sealed class WorksViewTests : ScreenTests
{
    private readonly Storage _storage = new();

    public override void Dispose()
    {
        Screen.ShowGalleryCommand.Execute(null);
        base.Dispose();
        _storage.Dispose();
    }

    private DictationViewModel Screen => Main.Dictation;

    [Theory]
    [InlineData("co się zmienia")]
    [InlineData("faktura")]
    [InlineData("forma")]
    [InlineData("budowa")]
    public async Task Cards_and_parts_are_visible_without_scrolling(string title)
    {
        Recordings.Load();
        Main.SelectExerciseCommand.Execute("Dyktanda");
        Screen.SelectedLevel = Ask.Class(6);
        Screen.Kinds.Single(tile => tile.Info.Kind == DictationKind.Works).SelectCommand.Execute(null);
        foreach (var topic in Screen.Topics)
        {
            topic.IsSelected = topic.Topic.Title == title;
        }

        await InEveryWindow(async () =>
        {
            for (var number = 1; number <= 6; number++)
            {
                AssertVisible();
                Screen.Choices[number % Screen.Choices.Count].SelectCommand.Execute(null);
                await Settle();
                AssertVisible();
                Screen.NextCommand.Execute(null);
                await Settle();
            }
        });

        void AssertVisible()
        {
            var exercise = GetView<DictationView>();
            var (work, answers) = (Find<ScrollViewer>(exercise, "Work"), Find<ItemsControl>(exercise, "Answers"));
            AssertTextsFit(exercise);
            AssertFits(answers, work, "Karty");
            Assert.True(work.Extent.Height <= work.Viewport.Height + 1, $"Trzeba przewijać: {work.Extent.Height} w {work.Viewport.Height}");
        }
    }
}
