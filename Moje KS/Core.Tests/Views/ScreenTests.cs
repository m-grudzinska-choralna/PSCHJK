using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KsztalcenieSluchu.ViewModels;
using KsztalcenieSluchu.Views;
using Xunit;

namespace KsztalcenieSluchu.Tests.Views;

/// <summary>Cały ekran programu w oknie o podanej wielkości.</summary>
public abstract class ScreenTests : IDisposable
{
    protected ScreenTests() => View = new MainView { DataContext = Main };

    protected MainViewModel Main { get; } = new() { IsSoundEnabled = false };
    protected MainView View { get; }

    public virtual void Dispose()
    {
        TestApp.Results.Stage.Child = null;

        // Przełączniki RadioButton widoków poza oknem tworzą jedną wspólną grupę. Stary i nowy widok zmieniałyby się nawzajem bez końca
        View.DataContext = null;
        GC.SuppressFinalize(this);
    }

    /// <summary>Pokazuje program i zamyka okienko powitalne, które zasłaniałoby podgląd.</summary>
    protected async Task Show(int width, int height)
    {
        (View.Width, View.Height) = (width, height);
        TestApp.Results.Stage.Child = View;
        await Settle();
        View.GetVisualDescendants().OfType<Button>().Single(button => button.Content is "OK").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        await Settle();
    }

    /// <summary>Czeka, aż ekran się ułoży. Do rozwiązania przewija się dopiero potem, dlatego są dwa przebiegi.</summary>
    protected async Task Settle()
    {
        for (var pass = 0; pass < 2; pass++)
        {
            View.UpdateLayout();
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Background);
        }
    }

    /// <summary>Kliknięcie przycisku z poleceniem.</summary>
    protected static void Click(Button button)
    {
        Assert.True(button.IsEffectivelyVisible && button.IsEffectivelyEnabled, $"Nie da się kliknąć: {button.Content}");
        button.Command!.Execute(button.CommandParameter);
    }

    protected void Press(Key key, Interactive? source = null) =>
        (source ?? View).RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key });

    protected T GetView<T>() where T : Control => View.GetVisualDescendants().OfType<T>().Single();

    protected static T Find<T>(Control view, string name) where T : Control => view.FindControl<T>(name)!;

    /// <summary>Miejsce kontrolki w widocznej części ekranu.</summary>
    protected static void AssertFits(Control control, Control parent, string name)
    {
        const double tolerance = 1;
        var place = new Rect(control.Bounds.Size).TransformToAABB(control.TransformToVisual(parent)!.Value);
        Assert.True(
            new Rect(parent.Bounds.Size).Inflate(tolerance).Contains(place), $"{name} wystaje poza widoczną część: {place} w {parent.Bounds.Size}");
    }

    /// <summary>Napisy mieszczą się w swoich przyciskach i nie są ucięte.</summary>
    protected static void AssertTextsFit(Control view)
    {
        IEnumerable<TextBlock> texts = view.GetVisualDescendants().OfType<TextBlock>()
            .Where(text => text.IsEffectivelyVisible && !string.IsNullOrEmpty(text.Text));
        foreach (var text in texts)
        {
            Assert.True(text.TextLayout.Width <= text.Bounds.Width + 1, $"Ucięty napis „{text.Text}”");
            if (text.FindAncestorOfType<Button>() is { } button)
            {
                AssertFits(text, button, $"„{text.Text}”");
            }
        }
    }
}
