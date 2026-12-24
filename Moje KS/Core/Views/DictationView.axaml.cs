using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace KsztalcenieSluchu.Views;

/// <summary>Dyktanda i rozpoznawanie ze słuchu: wybór rodzaju oraz ekran słuchania i odpowiadania.</summary>
public partial class DictationView : UserControl
{
    /// <summary>W niższym widoku ćwiczenia ze słuchu mają mniejsze przyciski i karty.</summary>
    private const double LowHeight = 470;

    /// <summary>Tyle miejsca zajmuje w pełnej skali pięciolinia z podpisami.</summary>
    private const double CaptionedMelodyHeight = 166;

    public DictationView()
    {
        InitializeComponent();
        Exercise.PropertyChanged += OnExercisePropertyChanged;
        Solution.PropertyChanged += OnSolutionPropertyChanged;
        Work.SizeChanged += (_, _) => FitSheets();
        IntervalSlots.PropertyChanged += OnChainPropertyChanged;
        IntervalPalette.PropertyChanged += OnChainPropertyChanged;
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        Exercise.Classes.Set("low", e.NewSize.Height < LowHeight);
    }

    private void OnChainPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == IsVisibleProperty || change.Property == BoundsProperty)
        {
            FitSheets();
        }
    }

    // W niskim oknie nuty maleją, żeby było widać całą pięciolinię. Jej skala nie zmienia się, gdy po odpowiedzi znikają klawisze interwałów
    private void FitSheets()
    {
        const double spacing = 4;
        const double solutionTitle = 24;
        var melody = Work.Bounds.Height;
        if (IntervalSlots.IsVisible)
        {
            melody -= IntervalSlots.Bounds.Height + spacing;
            if (!IntervalPalette.IsVisible)
            {
                melody -= IntervalPalette.Bounds.Height + IntervalPalette.Margin.Top;
            }
        }

        // Bez podpisów też wiadomo, jakie to interwały, bo te same są w polach nad nutami
        Melody.ShowNames = !IntervalSlots.IsVisible || melody >= CaptionedMelodyHeight;
        Melody.ViewportHeight = Math.Max(1, melody);
        SolutionSheet.ViewportHeight = Exercise.Classes.Contains("ear") ? Math.Max(1, Work.Bounds.Height - solutionTitle) : 0;
    }

    // Na małym ekranie rozwiązanie wypada poniżej widocznej części, a uczeń nie wie, że się pojawiło. Następne pytanie zaczyna się od góry
    private void OnSolutionPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property != IsVisibleProperty)
        {
            return;
        }

        FitSheets();
        if (Solution.IsVisible)
        {
            Dispatcher.UIThread.Post(ShowSolution, DispatcherPriority.Background);
        }
        else
        {
            Work.Offset = default;
        }
    }

    private void ShowSolution()
    {
        // Po szybkim Enterze może tu być już następne pytanie
        if (Solution.IsVisible)
        {
            Solution.BringIntoView();
        }
    }

    // Avalonia nie przelicza rozmiaru kontrolki, która zmieniła się tuż przed ukryciem panelu
    private void OnExercisePropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == IsVisibleProperty && Exercise.IsVisible)
        {
            Work.Offset = default;
            foreach (var control in Exercise.GetVisualDescendants().OfType<Layoutable>())
            {
                control.InvalidateMeasure();
            }
        }
    }
}
