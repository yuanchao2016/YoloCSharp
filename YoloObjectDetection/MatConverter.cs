using OpenCvSharp;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace YoloObjectDetection
{
    public static class MatConverter
    {
        /// <summary>
        /// Converts OpenCV Mat to SixLabors.ImageSharp Image
        /// </summary>
        public static Image<Bgra32> MatToImageSharp(Mat mat)
        {
            if (mat == null || mat.Empty())
                throw new ArgumentException("Mat cannot be null or empty", nameof(mat));

            // 1. Ensure format is BGRA32 (CV_8UC4)
            Mat workingMat = EnsureBgra32(mat, out bool needDispose);

            try
            {
                var image = new Image<Bgra32>(workingMat.Width, workingMat.Height);

                if (workingMat.IsContinuous())
                {
                    CopyContinuousData(workingMat, image);
                }
                else
                {
                    CopyRowByRow(workingMat, image);
                }
                return image;
            }
            finally
            {
                if (needDispose && workingMat != null)
                {
                    workingMat.Dispose();
                }
            }
        }

        /// <summary>
        /// Ensures Mat format is BGRA32
        /// </summary>
        private static Mat EnsureBgra32(Mat mat, out bool needDispose)
        {
            needDispose = false;
            if (mat.Type() == MatType.CV_8UC4)
                return mat;
            Mat converted = new Mat();
            if (mat.Type() == MatType.CV_8UC3)
            {
                Cv2.CvtColor(mat, converted, ColorConversionCodes.BGR2BGRA);
            }
            else if (mat.Type() == MatType.CV_8UC1)
            {
                Cv2.CvtColor(mat, converted, ColorConversionCodes.GRAY2BGRA);
            }
            else
            {
                Mat temp = new Mat();
                Cv2.CvtColor(mat, temp, ColorConversionCodes.BGR2BGRA);
                temp.CopyTo(converted);
                temp.Dispose();
            }
            needDispose = true;
            return converted;
        }

        /// <summary>
        /// Continuous memory: copies all data at once (high performance)
        /// </summary>
        private static unsafe void CopyContinuousData(Mat mat, Image<Bgra32> image)
        {
            int totalBytes = mat.Rows * mat.Cols * mat.Channels();
            // Do not create Span outside to avoid capturing ref struct in lambda
            image.ProcessPixelRows(accessor =>
            {
                // Create ReadOnlySpan inside lambda to avoid capturing external ref struct
                ReadOnlySpan<Bgra32> sourceSpan = MemoryMarshal.Cast<byte, Bgra32>(new ReadOnlySpan<byte>((byte*)mat.DataPointer, totalBytes));

                for (int y = 0; y < mat.Height; y++)
                {
                    Span<Bgra32> rowSpan = accessor.GetRowSpan(y);      
                    int startIndex = y * mat.Width;
                    sourceSpan.Slice(startIndex, mat.Width).CopyTo(rowSpan);
                }
            });
        }
        /// <summary>
        /// Non-continuous memory: copies row by row
        /// </summary>
        private static void CopyRowByRow(Mat mat, Image<Bgra32> image)
        {
            image.ProcessPixelRows(accessor =>
            {
                for (int y = 0; y < mat.Height; y++)
                {
                    Span<Bgra32> imageRow = accessor.GetRowSpan(y);

                    int rowBytes = mat.Width * mat.Channels();
                    byte[] rowBuffer = new byte[rowBytes];

                    unsafe
                    {
                        byte* rowPtr = (byte*)mat.Ptr(y);
                        for (int i = 0; i < rowBytes; i++)
                        {
                            rowBuffer[i] = rowPtr[i];
                        }
                    }
                    MemoryMarshal.Cast<byte, Bgra32>(rowBuffer).CopyTo(imageRow);
                }
            });
        }

        /// <summary>
        /// Simplified conversion method
        /// </summary>
        public static Image<Bgra32> Convert(Mat mat)
        {
            return MatToImageSharp(mat);
        }


        public static unsafe System.Drawing.Bitmap MatToBitmapUnsafe(Mat mat)
        {
            // Ensure format is BGR24
            if (mat.Type() != MatType.CV_8UC3)
            {
                Mat converted = new Mat();
                Cv2.CvtColor(mat, converted, ColorConversionCodes.BGRA2BGR);
                mat = converted;
            }

            // Create Bitmap
            System.Drawing.Bitmap bitmap = new System.Drawing.Bitmap(mat.Width, mat.Height, mat.Width * 3,
                System.Drawing.Imaging.PixelFormat.Format24bppRgb,
                mat.Data);
            // Note: This method directly uses Mat's memory, need to ensure Mat's lifetime
            return bitmap;
        }


        public static unsafe Mat BitmapToMatZeroCopy(System.Drawing.Bitmap bitmap)
        {
            // Lock Bitmap data
            var bmpData = bitmap.LockBits(
                new System.Drawing.Rectangle(0, 0, bitmap.Width, bitmap.Height),
                System.Drawing.Imaging.ImageLockMode.ReadOnly,
                System.Drawing.Imaging.PixelFormat.Format24bppRgb);

            try
            {
                // Directly use Bitmap's memory to create Mat (zero-copy)
                var mat = new Mat(bitmap.Height, bitmap.Width, MatType.CV_8UC3, bmpData.Scan0, bmpData.Stride);

                // Need to clone because data may become invalid after Bitmap is unlocked
                return mat.Clone();
            }
            finally
            {
                bitmap.UnlockBits(bmpData);
            }
        }
    }
}
