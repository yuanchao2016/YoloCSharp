using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;


namespace YoloObjectDetection
{
    public static class ImageCutoutHelper
    {
        public static Image<Rgba32> CutoutImage(SixLabors.ImageSharp.Image sourceImage, int x1, int y1, int x2, int y2)
        {
            // Verify parameters
            int left = Math.Min(x1, x2);
            int top = Math.Min(y1, y2);
            int right = Math.Max(x1, x2);
            int bottom = Math.Max(y1, y2);

            // Boundary check
            left = Math.Clamp(left, 0, sourceImage.Width);
            top = Math.Clamp(top, 0, sourceImage.Height);
            right = Math.Clamp(right, left, sourceImage.Width);
            bottom = Math.Clamp(bottom, top, sourceImage.Height);

            int width = right - left;
            int height = bottom - top;

            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException($"Invalid crop area: {left},{top} to {right},{bottom}");
            }

            // Create crop area
            var cropRectangle = new SixLabors.ImageSharp.Rectangle(left, top, width, height);

            // Since Image is an abstract class, we need to handle it based on the actual type
            // Method 1: Clone and convert to Rgba32 format
            var rgbaImage = sourceImage.CloneAs<Rgba32>();

            // Perform cropping
            rgbaImage.Mutate(ctx => ctx.Crop(cropRectangle));

            return rgbaImage;
        }

        /// <summary>
        /// Generic cutout method - more efficient
        /// </summary>
        public static Image<TPixel> CutoutImage<TPixel>(Image<TPixel> sourceImage, int x1, int y1, int x2, int y2)
            where TPixel : unmanaged, IPixel<TPixel>
        {
            // Verify parameters
            int left = Math.Min(x1, x2);
            int top = Math.Min(y1, y2);
            int right = Math.Max(x1, x2);
            int bottom = Math.Max(y1, y2);

            // Boundary check
            left = Math.Clamp(left, 0, sourceImage.Width);
            top = Math.Clamp(top, 0, sourceImage.Height);
            right = Math.Clamp(right, left, sourceImage.Width);
            bottom = Math.Clamp(bottom, top, sourceImage.Height);

            int width = right - left;
            int height = bottom - top;

            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException($"Invalid crop area: {left},{top} to {right},{bottom}");
            }

            // Create crop area and clone
            var cropRectangle = new SixLabors.ImageSharp.Rectangle(left, top, width, height);
            var resultImage = sourceImage.Clone(ctx => ctx.Crop(cropRectangle));

            return resultImage;
        }

        /// <summary>
        /// Convert Image to WPF BitmapSource
        /// </summary>
        public static BitmapSource ToBitmapSource(SixLabors.ImageSharp.Image image)
        {
            // First, convert to Rgba32 format
            using var rgbaImage = image.CloneAs<Rgba32>();
            return ToBitmapSource(rgbaImage);
        }

        /// <summary>
        /// Convert generic Image to WPF BitmapSource
        /// </summary>
        public static BitmapSource ToBitmapSource<TPixel>(Image<TPixel> image)
            where TPixel : unmanaged, IPixel<TPixel>
        {
            using var memoryStream = new MemoryStream();

            // Use PNG encoder to preserve transparency
            var encoder = new SixLabors.ImageSharp.Formats.Png.PngEncoder();
            image.Save(memoryStream, encoder);
            memoryStream.Seek(0, SeekOrigin.Begin);

            // Create WPF BitmapImage
            var bitmapImage = new BitmapImage();
            bitmapImage.BeginInit();
            bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
            bitmapImage.StreamSource = memoryStream;
            bitmapImage.EndInit();
            bitmapImage.Freeze(); // Allow cross-thread usage

            return bitmapImage;
        }

        /// <summary>
        /// High-performance conversion - direct pixel manipulation (avoids encoding/decoding)
        /// </summary>
        public static unsafe BitmapSource ToBitmapSourceFast<TPixel>(Image<TPixel> image)
            where TPixel : unmanaged, IPixel<TPixel>
        {
            int width = image.Width;
            int height = image.Height;

            // Convert to Rgba32 for processing
            using var rgbaImage = image.CloneAs<Rgba32>();

            // Create pixel array
            var pixels = new byte[width * height * 4];

            // Copy pixel data
            rgbaImage.CopyPixelDataTo(pixels);

            // Create WriteableBitmap
            var bitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgra32, null);
            bitmap.WritePixels(new Int32Rect(0, 0, width, height), pixels, width * 4, 0);
            bitmap.Freeze();

            return bitmap;
        }

        public static BitmapImage CutoutToBitmapImage(SixLabors.ImageSharp.Image sourceImage, int x1, int y1, int x2, int y2)
        {
            // 1. Verify and adjust crop area
            int left = Math.Min(x1, x2);
            int top = Math.Min(y1, y2);
            int right = Math.Max(x1, x2);
            int bottom = Math.Max(y1, y2);

            left = Math.Clamp(left, 0, sourceImage.Width);
            top = Math.Clamp(top, 0, sourceImage.Height);
            right = Math.Clamp(right, left, sourceImage.Width);
            bottom = Math.Clamp(bottom, top, sourceImage.Height);

            int width = right - left;
            int height = bottom - top;

            if (width <= 0 || height <= 0)
            {
                throw new ArgumentException($"Invalid crop area: width={width}, height={height}");
            }

            // 2. Convert to RGBA32 format and perform crop
            using var rgbaImage = sourceImage.CloneAs<Rgba32>();
            var cropRect = new SixLabors.ImageSharp.Rectangle(left, top, width, height);
            rgbaImage.Mutate(ctx => ctx.Crop(cropRect));

            // 3. Save to memory stream and convert to BitmapImage
            using var memoryStream = new MemoryStream();
            rgbaImage.Save(memoryStream, new SixLabors.ImageSharp.Formats.Png.PngEncoder());
            memoryStream.Seek(0, SeekOrigin.Begin);

            var bitmapImage = new BitmapImage();
            bitmapImage.BeginInit();
            bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
            bitmapImage.StreamSource = memoryStream;
            bitmapImage.EndInit();
            bitmapImage.Freeze(); // Allow cross-thread usage

            return bitmapImage;
        }


        public static BitmapImage CutoutToBitmapImageCommon(System.Drawing.Image sourceImage, int x1, int y1, int x2, int y2)
        {
            // Validate parameters
            if (sourceImage == null)
                throw new ArgumentNullException(nameof(sourceImage));

            // Calculate crop area
            int left = Math.Min(x1, x2);
            int top = Math.Min(y1, y2);
            int right = Math.Max(x1, x2);
            int bottom = Math.Max(y1, y2);

            // Boundary check
            left = Math.Max(0, Math.Min(left, sourceImage.Width));
            top = Math.Max(0, Math.Min(top, sourceImage.Height));
            right = Math.Max(left, Math.Min(right, sourceImage.Width));
            bottom = Math.Max(top, Math.Min(bottom, sourceImage.Height));

            int width = right - left;
            int height = bottom - top;

            if (width <= 0 || height <= 0)
                throw new ArgumentException("Invalid crop area");

            // Perform crop     
            using (var bitmap = new Bitmap(width, height))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.DrawImage(sourceImage,
                    new System.Drawing.Rectangle(0, 0, width, height),
                    new System.Drawing.Rectangle(left, top, width, height),
                    GraphicsUnit.Pixel);

                // Convert to BitmapImage
                return ConvertBitmapToBitmapImage(bitmap);
            }
        }

        private static BitmapImage ConvertBitmapToBitmapImage(Bitmap bitmap)
        {
            using (var memoryStream = new MemoryStream())
            {
                // Save as PNG format (preserve transparent background)
                bitmap.Save(memoryStream, ImageFormat.Png);
                memoryStream.Seek(0, SeekOrigin.Begin);

                var bitmapImage = new BitmapImage();
                bitmapImage.BeginInit();
                bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
                bitmapImage.StreamSource = memoryStream;
                bitmapImage.EndInit();
                bitmapImage.Freeze();

                return bitmapImage;
            }
        }

    }
}
