using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SkiaSharp;

namespace YoloCSharp.Helpers;

/// <summary>
/// Utility methods for converting between SkiaSharp and WPF bitmap types.
/// </summary>
internal static class BitmapHelper
{
    /// <summary>
    /// Converts a <see cref="SKBitmap"/> to a frozen WPF <see cref="BitmapSource"/>
    /// suitable for display in an <see cref="System.Windows.Controls.Image"/> control.
    /// </summary>
    /// <remarks>
    /// The returned <see cref="BitmapSource"/> is frozen (thread-safe) and can be
    /// safely passed to the UI thread via <c>Dispatcher.InvokeAsync</c>.
    /// </remarks>
    public static BitmapSource ToBitmapSource(SKBitmap skBitmap)
    {
        // Ensure BGRA8888 layout, which matches WPF's Bgra32 pixel format.
        SKBitmap workBitmap;
        bool owned;

        if (skBitmap.ColorType == SKColorType.Bgra8888)
        {
            workBitmap = skBitmap;
            owned = false;
        }
        else
        {
            workBitmap = new SKBitmap(skBitmap.Width, skBitmap.Height,
                                     SKColorType.Bgra8888, SKAlphaType.Premul);
            skBitmap.CopyTo(workBitmap, SKColorType.Bgra8888);
            owned = true;
        }

        try
        {
            var wb = new WriteableBitmap(
                workBitmap.Width, workBitmap.Height,
                96d, 96d,
                PixelFormats.Bgra32, null);

            wb.WritePixels(
                new Int32Rect(0, 0, workBitmap.Width, workBitmap.Height),
                workBitmap.Bytes,
                workBitmap.RowBytes,
                0);

            wb.Freeze();
            return wb;
        }
        finally
        {
            if (owned)
                workBitmap.Dispose();
        }
    }
}
