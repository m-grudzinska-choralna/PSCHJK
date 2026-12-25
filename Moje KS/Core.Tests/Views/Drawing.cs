using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;

namespace KsztalcenieSluchu.Tests.Views;

/// <summary>Obrazek narysowany przez kontrolkę, bez pokazywania jej na ekranie.</summary>
internal sealed class Drawing
{
    private const int BytesPerPixel = 4;

    private readonly byte[] _bytes;
    private readonly int _width;
    private readonly int _height;

    public Drawing(Control control, int width, int height)
    {
        (_width, _height) = (width, height);
        control.Measure(new Size(width, height));
        control.Arrange(new Rect(0, 0, width, height));
        using var bitmap = new RenderTargetBitmap(new PixelSize(width, height));
        bitmap.Render(control);

        _bytes = new byte[width * height * BytesPerPixel];
        var buffer = Marshal.AllocHGlobal(_bytes.Length);
        try
        {
            bitmap.CopyPixels(new PixelRect(0, 0, width, height), buffer, _bytes.Length, width * BytesPerPixel);
            Marshal.Copy(buffer, _bytes, 0, _bytes.Length);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>Taki sam tylko dla takich samych obrazków.</summary>
    public string Hash => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(_bytes));

    /// <summary>Ile punktów jest zamalowanych.</summary>
    public int Count => Enumerable.Range(0, _height).Sum(row => GetPixels(row).Count());

    /// <summary>Ile punktów jest wyraźnie niebieskich. Czerwień i błękit to pierwszy i trzeci bajt, w kolejności zależnej od systemu.</summary>
    public int BlueCount => CountColored(100);

    /// <summary>To samo razem z jasnoniebieskimi śladami miejsc do kliknięcia.</summary>
    public int LightBlueCount => CountColored(75);

    private int CountColored(int difference) => Enumerable.Range(0, _width * _height)
        .Count(point => Math.Abs(_bytes[point * BytesPerPixel] - _bytes[point * BytesPerPixel + 2]) > difference);

    /// <summary>Kolumny zamalowane w podanym wierszu. Czwarty bajt punktu to krycie.</summary>
    public IEnumerable<int> GetPixels(int row) =>
        Enumerable.Range(0, _width).Where(column => _bytes[(row * _width + column) * BytesPerPixel + 3] > 0);

    /// <summary>Szerokość tego, co jest na samej górze rysunku, w pasku o podanej wysokości.</summary>
    public int GetTopWidth(int height)
    {
        var top = Enumerable.Range(0, _height).First(row => GetPixels(row).Any());
        var columns = Enumerable.Range(top, height).SelectMany(GetPixels).ToList();
        return columns.Max() - columns.Min() + 1;
    }
}
