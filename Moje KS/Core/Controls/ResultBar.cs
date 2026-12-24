using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using KsztalcenieSluchu.ViewModels;

namespace KsztalcenieSluchu.Controls;

/// <summary>Pasek z częścią dobrych odpowiedzi; kolor mówi, czy materiał jest już opanowany.</summary>
public sealed class ResultBar : Control
{
    public static readonly StyledProperty<double> ShareProperty = AvaloniaProperty.Register<ResultBar, double>(nameof(Share));
    public static readonly StyledProperty<ResultMark> MarkProperty = AvaloniaProperty.Register<ResultBar, ResultMark>(nameof(Mark));

    private static readonly IBrush Track = Brush.Parse("#E1EAF6");
    private static readonly IBrush Unknown = Brush.Parse("#8DB8F0");
    private static readonly IBrush Weak = Brush.Parse("#E8710A");
    private static readonly IBrush Fair = Brush.Parse("#F0B429");
    private static readonly IBrush Good = Brush.Parse("#35A853");

    static ResultBar() => AffectsRender<ResultBar>(ShareProperty, MarkProperty);

    /// <summary>Od 0 do 1.</summary>
    public double Share
    {
        get => GetValue(ShareProperty);
        set => SetValue(ShareProperty, value);
    }

    public ResultMark Mark
    {
        get => GetValue(MarkProperty);
        set => SetValue(MarkProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        var (width, height) = (Bounds.Width, Bounds.Height);
        var radius = height / 2;
        context.DrawRectangle(Track, null, new Rect(0, 0, width, height), radius, radius);
        var brush = Mark switch { ResultMark.Good => Good, ResultMark.Fair => Fair, ResultMark.Weak => Weak, _ => Unknown };

        // Nawet przy samych błędach widać kropkę, więc pasek nie wygląda na pusty
        context.DrawRectangle(brush, null, new Rect(0, 0, Math.Max(height, width * Math.Clamp(Share, 0, 1)), height), radius, radius);
    }
}
