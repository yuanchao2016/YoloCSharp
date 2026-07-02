using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace YoloObjectDetection
{
    public class ImageSharpToWPFConverter
    {
        public static BitmapSource ToBitmapSource(Image<Rgba32> image)
        {
            try
            {
                var width = image.Width;
                var height = image.Height;
                var stride = width * 4;
                var pixelData = new byte[stride * height];

                image.CopyPixelDataTo(pixelData);

                // ✅ Color correction: Swap R and B channels
                for (int i = 0; i < pixelData.Length; i += 4)
                {
                    byte r = pixelData[i];     // R
                    byte b = pixelData[i + 2]; // B
                    pixelData[i] = b;          // Swap  

                    pixelData[i + 2] = r;
                    // Alpha channel (i+3) remains unchanged
                }

                var bitmapSource = BitmapSource.Create(
                    width, height, 96, 96,
                    PixelFormats.Bgra32,  // Use     Bgra32
                    null,
                    pixelData,
                    stride);

                bitmapSource.Freeze();
                return bitmapSource;
            }
            catch (Exception ex)
            {
                return null;
            }
          
        }

        public static BitmapSource ToBitmapSource(byte[] pixelData, int width, int height)
        {
            var stride = width * 4;
            var bitmapSource = BitmapSource.Create(
                width, height,
                96, 96,
                PixelFormats.Bgra32,
                null,
                (Array)pixelData,  // Cast to Array type
                stride);

            bitmapSource.Freeze();
            return bitmapSource;
        }


        public static BitmapSource BitmapToBitmapSource(Bitmap bitmap)
        {
            if (bitmap == null)
                return null;

            using (MemoryStream stream = new MemoryStream())
            {
                // Save Bitmap to memory stream
                bitmap.Save(stream, System.Drawing.Imaging.ImageFormat.Bmp);
                stream.Position = 0;

                // Create BitmapImage and load from stream
                BitmapImage result = new BitmapImage();
                result.BeginInit();
                result.CacheOption = BitmapCacheOption.OnLoad;
                result.StreamSource = stream;
                result.EndInit();
                result.Freeze(); // Optional: Allow cross-thread access

                return result;
            }
        }
    }
}
