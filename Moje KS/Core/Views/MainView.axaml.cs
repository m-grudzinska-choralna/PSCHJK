using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using KsztalcenieSluchu.Models;
using KsztalcenieSluchu.ViewModels;

namespace KsztalcenieSluchu.Views;

/// <summary>
/// Wspólny widok aplikacji (desktop + przeglądarka). Nie zawiera niczego zależnego od okna systemowego.
/// </summary>
public partial class MainView : UserControl
{
    private bool _noticeShown;

    public MainView()
    {
        InitializeComponent();
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        AddHandler(KeyUpEvent, OnKeyUp, RoutingStrategies.Tunnel);
        Loaded += OnLoaded;
        ReviewScroll.PropertyChanged += OnReviewLayoutChanged;
        ReviewHeader.PropertyChanged += OnReviewLayoutChanged;
    }

    // Zapis z ćwiczenia zajmuje w „Nauce z sową” całe miejsce między sową a kafelkami
    private void OnReviewLayoutChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (change.Property != BoundsProperty)
        {
            return;
        }

        // W wąskim oknie odpowiedź sowy zajmuje trzy wiersze. Nuty nie mogą się przez nią przesunąć
        ReviewHeader.MinHeight = ReviewScroll.Bounds.Width < DictationView.NarrowWidth ? 112 : 0;
        ReviewSheet.ViewportHeight = Math.Max(
            ReviewArea.MinHeight,
            ReviewScroll.Bounds.Height - ReviewHeader.Bounds.Height - ReviewTiles.Height - ReviewArea.Margin.Top - ReviewArea.Margin.Bottom);
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        Focus();
        if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
        {
            TextCopier.Write = clipboard.SetTextAsync;
        }

        if (_noticeShown)
        {
            return;
        }

        _noticeShown = true;
        ShowNotice();
    }

    private void ShowNotice()
    {
        var okButton = new Button
        {
            Content = "OK",
            HorizontalAlignment = HorizontalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            MinWidth = 110,
            Padding = new Thickness(16, 8),
            CornerRadius = new CornerRadius(20),
            Background = new SolidColorBrush(Color.Parse("#C62828")),
            Foreground = Brushes.White,
            FontWeight = FontWeight.SemiBold
        };

        var header = new Border
        {
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                GradientStops =
                {
                    new GradientStop(Color.Parse("#B71C1C"), 0),
                    new GradientStop(Color.Parse("#E53935"), 1)
                }
            },
            Padding = new Thickness(24, 4),
            Child = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Spacing = 8,
                Children =
                {
                    // Narysowany, bo czcionka programu nie ma takiego znaku
                    new Path
                    {
                        Data = Geometry.Parse("F0 M 9,0 L 18,16 H 0 Z M 8.1,5.4 L 8.4,11 H 9.6 L 9.9,5.4 Z M 8.1,12.2 H 9.9 V 14 H 8.1 Z"),
                        Fill = Brushes.White,
                        VerticalAlignment = VerticalAlignment.Center
                    },
                    new TextBlock
                    {
                        Text = "Uwaga!",
                        Foreground = Brushes.White,
                        FontSize = 16,
                        FontWeight = FontWeight.Bold,
                        VerticalAlignment = VerticalAlignment.Center
                    }
                }
            }
        };

        var body = new StackPanel
        {
            Margin = new Thickness(28, 22, 28, 24),
            Spacing = 14,
            Children =
            {
                new TextBlock
                {
                    Text = "Niniejszy program powstał na WYŁĄCZNY użytek\nnauczycielki i osób przez nią upoważnionych.",
                    TextAlignment = TextAlignment.Center,
                    Foreground = new SolidColorBrush(Color.Parse("#8E1B1B")),
                    FontSize = 18,
                    FontWeight = FontWeight.SemiBold,
                    TextWrapping = TextWrapping.Wrap
                },
                new TextBlock
                {
                    Text = "P, 2026",
                    TextAlignment = TextAlignment.Center,
                    Foreground = new SolidColorBrush(Color.Parse("#D84343")),
                    FontSize = 15,
                    FontStyle = FontStyle.Italic,
                    TextWrapping = TextWrapping.Wrap
                },
                okButton
            }
        };

        var card = new Border
        {
            Width = 560,
            MaxWidth = 560,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            CornerRadius = new CornerRadius(12),
            ClipToBounds = true,
            Background = new SolidColorBrush(Color.Parse("#FFEBEE")),
            Child = new StackPanel { Children = { header, body } }
        };

        var overlay = new Grid
        {
            Background = new SolidColorBrush(Color.Parse("#80000000")),
            Children = { card }
        };

        okButton.Click += (_, _) =>
        {
            RootPanel.Children.Remove(overlay);
            Focus();
        };

        RootPanel.Children.Add(overlay);
        okButton.Focus();
    }

    private bool HasDialog => DataContext is MainViewModel { HasDialog: true };

    private void OnKeyUp(object? sender, KeyEventArgs e)
    {
        if (DataContext is MainViewModel { Dictation: { IsRecording: true } tapping })
        {
            tapping.ShowTap(GetHand(e.Key), isDown: false);
        }

        if (e.Key == Key.Space && !HasDialog)
        {
            e.Handled = true;
        }
    }

    // KS2 Edytor.NacisniecieKlawisza
    private static bool HandleEditorKey(NoteEditorViewModel editor, KeyEventArgs e)
    {
        // Skróty przeglądarki (np. Ctrl+C) nie wpisują nut, a w rozwiniętej liście strzałki wybierają pozycję
        var isShift = e.KeyModifiers == KeyModifiers.Shift;
        if ((e.KeyModifiers != KeyModifiers.None && !isShift)
            || (e.Source as Visual)?.FindAncestorOfType<ComboBoxItem>(includeSelf: true) is not null
            || (e.Source as Visual)?.FindAncestorOfType<ComboBox>(includeSelf: true) is { IsDropDownOpen: true })
        {
            return false;
        }

        switch (e.Key)
        {
            case Key.C or Key.D or Key.E or Key.F or Key.G or Key.A or Key.H when !isShift:
                editor.EnterNote(char.ToLowerInvariant(e.Key.ToString()[0]));
                return true;
            case Key.Up or Key.Down:
                editor.MoveNote(e.Key == Key.Up ? 1 : -1, changeSign: isShift);
                return true;
            case Key.Back when !isShift:
                editor.RemoveNote();
                return true;
            case Key.Delete when editor.HasActiveNote && !isShift:
                editor.RemoveNote();
                return true;
            case Key.Escape when editor.HasActiveNote && !isShift:
                editor.SelectNoteCommand.Execute(null);
                return true;
            case Key.Space when editor.IsNoteMode && !isShift:
                editor.TogglePlaybackCommand.Execute(null);
                return true;
            case >= Key.D1 and <= Key.D7 when editor.IsNoteMode:
                editor.SetRhythmicValue(e.Key - Key.D0, changeLast: isShift);
                return true;
            case >= Key.NumPad1 and <= Key.NumPad7 when editor.IsNoteMode:
                editor.SetRhythmicValue(e.Key - Key.NumPad0, changeLast: isShift);
                return true;
            case Key.OemPeriod or Key.Decimal when editor.IsNoteMode:
                editor.ToggleDot(changeLast: isShift);
                return true;
            default:
                return false;
        }
    }

    // Nazwy liter są takie same jak w przeglądarce, tylko bez „Key”
    private static TapHand GetHand(Key key) => Tap.IsLeftKey($"Key{key}") ? TapHand.Left : TapHand.Right;

    /// <summary>Pisanie dyktanda z klawiatury, podobne do edytora nut. Zwraca false dla klawiszy bez znaczenia w dyktandzie.</summary>
    private static bool HandleDictationKey(DictationViewModel dictation, KeyEventArgs e)
    {
        if (dictation.IsRecording)
        {
            // Także spacja i Enter nie mogą teraz niczego nacisnąć
            if (e.Key == Key.Escape)
            {
                dictation.TapCommand.Execute(null);
            }
            else
            {
                dictation.ShowTap(GetHand(e.Key), isDown: true);
            }

            return true;
        }

        if (dictation.IsHearing)
        {
            // Przypadkowy klawisz nie może przerwać śpiewu
            if (e.Key == Key.Escape)
            {
                dictation.SingToMicrophoneCommand.Execute(null);
            }

            return true;
        }

        var isShift = e.KeyModifiers == KeyModifiers.Shift;
        if (!dictation.IsExercise || (e.KeyModifiers != KeyModifiers.None && !isShift)
            || (e.Source as Visual)?.FindAncestorOfType<ComboBoxItem>(includeSelf: true) is not null
            || (e.Source as Visual)?.FindAncestorOfType<ComboBox>(includeSelf: true) is not null)
        {
            return false;
        }

        switch (e.Key)
        {
            case Key.Space:
                if (dictation.TogglePlaybackCommand.CanExecute(null))
                {
                    dictation.TogglePlaybackCommand.Execute(null);
                }

                return true;
            case Key.Enter:
                dictation.Confirm();
                return true;
            case Key.Back or Key.Delete:
                if (dictation.RemoveCommand.CanExecute(null))
                {
                    dictation.RemoveCommand.Execute(null);
                }

                return true;
            case Key.Left or Key.Right:
                dictation.MoveSelection(e.Key == Key.Left ? -1 : 1);
                return true;
            case Key.Up or Key.Down:
                dictation.MoveNote(e.Key == Key.Up ? 1 : -1, changeSign: isShift);
                return true;
            case Key.Escape when dictation.HasSelection:
                dictation.SelectNoteCommand.Execute(null);
                return true;
            case Key.C or Key.D or Key.E or Key.F or Key.G or Key.A or Key.H when !isShift:
                dictation.EnterLetter(char.ToLowerInvariant(e.Key.ToString()[0]));
                return true;
            case Key.T when !isShift && dictation.IsTieVisible:
                dictation.ToggleTieCommand.Execute(null);
                return true;
            case >= Key.D1 and <= Key.D9 when !isShift:
                dictation.SelectByDigit(e.Key - Key.D0);
                return true;
            case >= Key.NumPad1 and <= Key.NumPad9:
                dictation.SelectByDigit(e.Key - Key.NumPad0);
                return true;
            default:
                return false;
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel viewModel || HasDialog)
        {
            return;
        }

        if (viewModel.IsEditor && HandleEditorKey(viewModel.Editor, e))
        {
            e.Handled = true;
            return;
        }

        if (viewModel.IsLessonVisible && HandleDictationKey(viewModel.Dictation, e))
        {
            e.Handled = true;
            return;
        }

        if (viewModel.IsReviewVisible && e.KeyModifiers == KeyModifiers.None
            && e.Key is >= Key.D1 and <= Key.D4 or >= Key.NumPad1 and <= Key.NumPad4)
        {
            viewModel.Review.SelectChoice(e.Key - (e.Key >= Key.NumPad1 ? Key.NumPad1 : Key.D1));
            e.Handled = true;
            return;
        }

        // Po wyborze ćwiczenia z menu fokus zostaje na przycisku menu, a Enter ma wtedy znaczyć „Dalej”
        if (viewModel.IsReviewVisible && viewModel.Review.CanAdvance && e.Key == Key.Enter
            && (e.Source as Visual)?.FindAncestorOfType<ComboBox>(includeSelf: true) is null
            && (e.Source as Visual)?.FindAncestorOfType<ComboBoxItem>(includeSelf: true) is null
            && (e.Source as Visual)?.FindAncestorOfType<MenuItem>(includeSelf: true) is null)
        {
            viewModel.Review.Advance();
            e.Handled = true;
            return;
        }

        switch (e.Key)
        {
            case Key.Left:
                viewModel.GoPreviousCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Right:
                viewModel.GoNextCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Space:
                viewModel.HandleSpaceCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Escape:
                // W przeglądarce nie ma okna do zamknięcia.
                if (TopLevel.GetTopLevel(this) is Window window)
                {
                    window.Close();
                    e.Handled = true;
                }

                break;
        }
    }
}
