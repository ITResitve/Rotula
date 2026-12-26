using Rotula.Core.Imaging;
using SkiaSharp;

namespace Rotula.Rendering;

/// <summary>Decodes a variable-image file (PNG, JPEG, BMP, GIF, WebP...) with SkiaSharp into the same luminance bitmap the designer uses.</summary>
public static class SkiaImageFileLoader
{
    /// <summary>The decoded image, or null when the file is missing, unreadable, unsupported or too large.</summary>
    public static GrayscaleBitmap? Load(string path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path) || path.Length > 1024 || !File.Exists(path)) return null;
            using var bitmap = SKBitmap.Decode(path);
            if (bitmap is null || bitmap.Width < 1 || bitmap.Height < 1 || (long)bitmap.Width * bitmap.Height > 40_000_000) return null;
            int w = bitmap.Width, h = bitmap.Height;
            var gray = new byte[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // Transparent areas become white, because paper is white (the same rule as the designer's image loader).
                    var c = bitmap.GetPixel(x, y);
                    double a = c.Alpha / 255.0;
                    double r = c.Red * a + 255 * (1 - a), g = c.Green * a + 255 * (1 - a), b = c.Blue * a + 255 * (1 - a);
                    gray[y * w + x] = (byte)Math.Round(0.299 * r + 0.587 * g + 0.114 * b);
                }
            return new GrayscaleBitmap(w, h, gray);
        }
        catch (Exception)
        {
            return null;
        }
    }
}
