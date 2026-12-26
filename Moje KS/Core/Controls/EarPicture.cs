using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace KsztalcenieSluchu.Controls;

/// <summary>Rysunek na karcie odpowiedzi: instrument, głos, zespół, epoka albo cecha melodii.</summary>
public sealed class EarPicture : Control
{
    public static readonly StyledProperty<string?> PictureProperty = AvaloniaProperty.Register<EarPicture, string?>(nameof(Picture));

    private static readonly Dictionary<string, Func<IEnumerable<VectorPart>>> Pictures =
        InstrumentPictures.All.Concat(MelodyPictures.All).Concat(VoicePictures.All).Concat(EpochPictures.All).Concat(FolkPictures.All).ToDictionary(item => item.Key, item => item.Value);

    // Kształty powstają przy pierwszym pokazaniu, bo wszystkie naraz opóźniałyby otwarcie ćwiczenia
    private static readonly Dictionary<string, IReadOnlyList<VectorPart>> Drawn = new();

    static EarPicture() => AffectsRender<EarPicture>(PictureProperty);

    /// <summary>Nazwa rysunku; nieznana nie rysuje niczego.</summary>
    public string? Picture
    {
        get => GetValue(PictureProperty);
        set => SetValue(PictureProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Picture is not { } name || !Pictures.TryGetValue(name, out var create))
        {
            return;
        }

        if (!Drawn.TryGetValue(name, out var parts))
        {
            Drawn[name] = parts = create().ToList();
        }

        using (VectorDrawing.PushScale(context, Bounds.Size))
        {
            VectorDrawing.Draw(context, parts);
        }
    }
}
