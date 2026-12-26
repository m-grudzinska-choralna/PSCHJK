using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Controls;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;

namespace KsztalcenieSluchu.Views;

/// <summary>Dyktanda i rozpoznawanie ze słuchu: wybór rodzaju oraz ekran słuchania i odpowiadania.</summary>
public partial class DictationView : UserControl
{
    /// <summary>W niższym widoku ćwiczenia ze słuchu mają mniejsze przyciski i karty.</summary>
    private const double LowHeight = 470;

    /// <summary>W węższym widoku, np. na tablecie, długie polecenia zadań zajmują więcej linii.</summary>
    internal const double NarrowWidth = 800;

    /// <summary>Tyle miejsca zajmuje w pełnej skali pięciolinia z podpisami.</summary>
    private const double CaptionedMelodyHeight = 166;

    public DictationView()
    {
        InitializeComponent();
        Exercise.PropertyChanged += OnExercisePropertyChanged;
        Solution.PropertyChanged += OnSolutionPropertyChanged;
        QuestionSheet.PropertyChanged += OnPartPropertyChanged;
        Answers.PropertyChanged += OnPartPropertyChanged;
        Work.SizeChanged += (_, _) => FitSheets();
        IntervalSlots.PropertyChanged += OnPartPropertyChanged;
        IntervalPalette.PropertyChanged += OnPartPropertyChanged;
        TaskPalette.PropertyChanged += OnPartPropertyChanged;
        BarValues.PropertyChanged += OnPartPropertyChanged;
        TaskSolution.PropertyChanged += OnSolutionPropertyChanged;
        Written.PropertyChanged += OnWrittenPropertyChanged;
        ConnectPad(LeftPad, TapHand.Left);
        ConnectPad(RightPad, TapHand.Right);
    }

    // Uderzenia mierzy przeglądarka, a tu pole tylko zmienia kolor
    private void ConnectPad(Control pad, TapHand hand)
    {
        pad.PointerPressed += (_, _) => (DataContext as DictationViewModel)?.ShowTap(hand, isDown: true);
        pad.PointerReleased += (_, _) => (DataContext as DictationViewModel)?.ShowTap(hand, isDown: false);
        pad.PointerCaptureLost += (_, _) => (DataContext as DictationViewModel)?.ShowTap(hand, isDown: false);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is DictationViewModel screen)
        {
            screen.GetPadMiddle = () => TopLevel.GetTopLevel(this) is { } window && RightPad.TranslatePoint(default, window) is { } corner ? corner.X : 0;
        }
    }

    private int _writtenBar;

    // W małym oknie długie dyktando nie mieści się w całości, więc przewija się razem z pisaniem
    private void OnWrittenPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == SheetCanvas.RowsProperty)
        {
            // Miejsca taktów są znane dopiero po narysowaniu
            Dispatcher.UIThread.Post(() =>
            {
                if (DataContext is not DictationViewModel { IsPaletteVisible: true } screen)
                {
                    return;
                }

                // Ostatnia nuta też może zmienić wysokość zapisu, a pustego taktu już wtedy nie ma
                _writtenBar = screen.ActiveBar ?? _writtenBar;
                if (Work.Extent.Height > Work.Viewport.Height && Written.FindBarArea(_writtenBar) is { } area)
                {
                    // Gdy takt się nie mieści, ucina się numer nad nim, a nie nuty
                    var height = Math.Min(area.Height, Work.Viewport.Height);
                    Written.BringIntoView(new Rect(area.X, area.Bottom - height, area.Width, height));
                }
            }, DispatcherPriority.Background);
        }
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        Exercise.Classes.Set("low", e.NewSize.Height < LowHeight);
        Exercise.Classes.Set("narrow", e.NewSize.Width < NarrowWidth);
    }

    private void OnPartPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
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

        // Długi zapis stoi nad kartami, więc razem muszą zmieścić się w oknie
        QuestionSheet.ViewportHeight = Math.Max(
            1, Work.Bounds.Height - (DockPanel.GetDock(QuestionSheet) == Dock.Top ? Answers.Bounds.Height + QuestionSheet.Margin.Bottom : 0));

        // Tak jak przy interwałach: skala nie zmienia się, gdy po odpowiedzi znikają przyciski
        var task = Work.Bounds.Height - (TaskPalette.IsVisible ? 0 : TaskPalette.Bounds.Height + TaskPalette.Margin.Top);
        Staff.ViewportHeight = Math.Max(1, task);
        TaskSolutionSheet.ViewportHeight = Math.Max(1, task - TaskSolutionSheet.Margin.Top);
        Sung.ViewportHeight = Math.Max(1, Work.Bounds.Height);
        Bars.ViewportHeight = Math.Max(
            1, Work.Bounds.Height - (BarValues.IsVisible || BarValues.ItemCount == 0 ? 0 : BarValues.Bounds.Height + BarValues.Margin.Top));
    }

    // Na małym ekranie rozwiązanie wypada poniżej widocznej części, a uczeń nie wie, że się pojawiło. Następne pytanie zaczyna się od góry
    private void OnSolutionPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property != IsVisibleProperty)
        {
            return;
        }

        FitSheets();
        if (sender is Control { IsVisible: true } solution)
        {
            // Po szybkim Enterze może tu być już następne pytanie
            Dispatcher.UIThread.Post(() =>
            {
                if (solution.IsVisible)
                {
                    solution.BringIntoView();
                }
            }, DispatcherPriority.Background);
        }
        else
        {
            Work.Offset = default;
        }
    }

    private void OnExercisePropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property == IsVisibleProperty && Exercise.IsVisible)
        {
            Work.Offset = default;
            Remeasure();
        }
    }

    // Widok wraca po „Nauce z sową”, a w międzyczasie mogły zmienić się opcje
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty && IsVisible)
        {
            Remeasure();
        }
    }

    // Avalonia nie przelicza rozmiaru kontrolki, która zmieniła się tuż przed ukryciem panelu
    private void Remeasure()
    {
        foreach (var control in Exercise.GetVisualDescendants().OfType<Layoutable>())
        {
            control.InvalidateMeasure();
        }
    }
}
