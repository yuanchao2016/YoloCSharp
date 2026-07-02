using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using SkiaSharp;
using YoloCSharp.Helpers;
using YoloDotNet;
using YoloDotNet.Enums;
using YoloDotNet.Extensions;
using YoloDotNet.ExecutionProvider.Cpu;
using YoloDotNet.Models;
using YoloDotNet.Video;

namespace YoloCSharp;

/// <summary>
/// Interaction logic for MainWindow.xaml.
/// Provides YOLO-powered image and video detection using YoloDotNet + SkiaSharp.
/// </summary>
public partial class MainWindow : Window
{
    // ────────────────────────────── Fields ──────────────────────────────────
    private Yolo? _yoloImage;
    private Yolo? _yoloVideo;

    private bool _videoRunning;
    private readonly Stopwatch _fpsWatch = new();
    private long _frameCount;

    // ────────────────────────────── Constructor ──────────────────────────────
    public MainWindow()
    {
        InitializeComponent();
    }

    // ═══════════════════════════ Image Detection ════════════════════════════

    private void BrowseImageModel_Click(object sender, RoutedEventArgs e)
        => TryBrowseFile("ONNX models (*.onnx)|*.onnx|All files (*.*)|*.*",
                         path => ImgModelPath.Text = path);

    private void BrowseImageFile_Click(object sender, RoutedEventArgs e)
        => TryBrowseFile("Images|*.jpg;*.jpeg;*.png;*.bmp;*.webp;*.gif|All files (*.*)|*.*",
                         path => ImgFilePath.Text = path);

    private async void RunImageDetection_Click(object sender, RoutedEventArgs e)
    {
        var modelPath = ImgModelPath.Text.Trim();
        var imagePath = ImgFilePath.Text.Trim();

        if (!ValidatePath(modelPath, "Model path")) return;
        if (!ValidatePath(imagePath, "Image path")) return;

        if (!double.TryParse(ImgConfidence.Text, out var conf) || conf is < 0 or > 1)
        {
            SetImgStatus("Invalid confidence value (must be 0–1).", error: true);
            return;
        }
        if (!double.TryParse(ImgIou.Text, out var iou) || iou is < 0 or > 1)
        {
            SetImgStatus("Invalid IoU value (must be 0–1).", error: true);
            return;
        }

        RunImageBtn.IsEnabled = false;
        ImgDetectionList.Items.Clear();
        SetImgStatus("Loading model…");

        try
        {
            await Task.Run(() =>
            {
                // Dispose any previous instance
                _yoloImage?.Dispose();
                _yoloImage = new Yolo(new YoloOptions
                {
                    ExecutionProvider = new CpuExecutionProvider(modelPath),
                    ImageResize = ImageResize.Proportional,
                    SamplingOptions = new(SKFilterMode.Linear, SKMipmapMode.None)
                });
            });

            SetImgStatus($"Model loaded: {_yoloImage!.ModelInfo}  •  Running detection…");

            BitmapSource? resultBitmap = null;
            List<ObjectDetection>? detections = null;

            await Task.Run(() =>
            {
                using var bitmap = SKBitmap.Decode(imagePath);
                if (bitmap is null)
                    throw new InvalidOperationException("Could not decode image file.");

                detections = _yoloImage.RunObjectDetection(bitmap, conf, iou);
                bitmap.Draw(detections);
                resultBitmap = BitmapHelper.ToBitmapSource(bitmap);
            });

            // Update UI on the UI thread
            ImgPreview.Source = resultBitmap;

            foreach (var d in detections!)
            {
                ImgDetectionList.Items.Add(
                    $"{d.Label.Name,-20} {d.Confidence * 100:F1}%");
            }

            SetImgStatus(
                $"Done — {detections.Count} object(s) detected in '{Path.GetFileName(imagePath)}'.");
        }
        catch (Exception ex)
        {
            SetImgStatus($"Error: {ex.Message}", error: true);
        }
        finally
        {
            RunImageBtn.IsEnabled = true;
        }
    }

    // ═══════════════════════════ Video Detection ════════════════════════════

    private void BrowseVideoModel_Click(object sender, RoutedEventArgs e)
        => TryBrowseFile("ONNX models (*.onnx)|*.onnx|All files (*.*)|*.*",
                         path => VidModelPath.Text = path);

    private void BrowseVideoFile_Click(object sender, RoutedEventArgs e)
        => TryBrowseFile(
            "Video files|*.mp4;*.avi;*.mkv;*.mov;*.wmv;*.flv;*.webm|All files (*.*)|*.*",
            path => VidSource.Text = path);

    private async void StartStopVideo_Click(object sender, RoutedEventArgs e)
    {
        if (_videoRunning)
        {
            StopVideo();
            return;
        }

        var modelPath = VidModelPath.Text.Trim();
        var source    = VidSource.Text.Trim();

        if (!ValidatePath(modelPath, "Model path")) return;
        if (string.IsNullOrWhiteSpace(source))
        {
            SetVidStatus("Please enter a video source (file path or device string).", error: true);
            return;
        }
        if (!double.TryParse(VidConfidence.Text, out var conf) || conf is < 0 or > 1)
        {
            SetVidStatus("Invalid confidence value (must be 0–1).", error: true);
            return;
        }
        if (!double.TryParse(VidIou.Text, out var iou) || iou is < 0 or > 1)
        {
            SetVidStatus("Invalid IoU value (must be 0–1).", error: true);
            return;
        }

        _videoRunning = true;
        StartStopVideoBtn.Content = "⏹  Stop";
        _frameCount = 0;
        _fpsWatch.Restart();
        SetVidStatus("Loading model…");
        SetVidFps(string.Empty);

        try
        {
            _yoloVideo?.Dispose();
            _yoloVideo = new Yolo(new YoloOptions
            {
                ExecutionProvider = new CpuExecutionProvider(modelPath),
                ImageResize = ImageResize.Proportional,
                SamplingOptions = new(SKFilterMode.Nearest, SKMipmapMode.None)
            });

            _yoloVideo.InitializeVideo(new VideoOptions
            {
                VideoInput = source,
                // No VideoOutput set → preview only, no file saved.
            });

            SetVidStatus($"Model: {_yoloVideo.ModelInfo}  •  Processing…");

            // Wire up frame and end callbacks
            _yoloVideo.OnVideoFrameReceived = (SKBitmap frame, long frameIndex) =>
            {
                var results = _yoloVideo.RunObjectDetection(frame, conf, iou);
                frame.Draw(results);

                var bmp = BitmapHelper.ToBitmapSource(frame);
                _frameCount++;

                Dispatcher.InvokeAsync(() =>
                {
                    VideoFrameDisplay.Source = bmp;

                    if (_fpsWatch.Elapsed.TotalSeconds >= 1.0)
                    {
                        var fps = _frameCount / _fpsWatch.Elapsed.TotalSeconds;
                        SetVidFps($"FPS: {fps:F1}  •  Frame: {frameIndex}");
                        _frameCount = 0;
                        _fpsWatch.Restart();
                    }
                }, System.Windows.Threading.DispatcherPriority.Render);
            };

            _yoloVideo.OnVideoEnd = () =>
            {
                Dispatcher.InvokeAsync(() =>
                {
                    _videoRunning = false;
                    StartStopVideoBtn.Content = "▶  Start";
                    SetVidStatus("Video processing complete.");
                });
            };

            // StartVideoProcessing() is blocking — run on a background thread
            await Task.Run(() => _yoloVideo.StartVideoProcessing());
        }
        catch (Exception ex)
        {
            _videoRunning = false;
            StartStopVideoBtn.Content = "▶  Start";
            SetVidStatus($"Error: {ex.Message}", error: true);
        }
    }

    private void StopVideo()
    {
        try
        {
            _yoloVideo?.StopVideoProcessing();
        }
        catch
        {
            // StopVideoProcessing may throw if already stopped; swallow silently.
        }

        _videoRunning = false;
        StartStopVideoBtn.Content = "▶  Start";
        SetVidStatus("Stopped.");
        SetVidFps(string.Empty);
    }

    // ══════════════════════════════ Helpers ═════════════════════════════════

    /// <summary>Opens a file-open dialog and invokes <paramref name="onSelected"/> with the chosen path.</summary>
    private static void TryBrowseFile(string filter, Action<string> onSelected)
    {
        var dlg = new OpenFileDialog { Filter = filter };
        if (dlg.ShowDialog() == true)
            onSelected(dlg.FileName);
    }

    private static bool ValidatePath(string path, string label)
    {
        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            return true;

        MessageBox.Show($"{label} not found:\n{path}", "File not found",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
        return false;
    }

    private void SetImgStatus(string text, bool error = false)
    {
        ImgStatus.Text = text;
        ImgStatus.Foreground = error
            ? System.Windows.Media.Brushes.Red
            : System.Windows.Media.Brushes.DimGray;
    }

    private void SetVidStatus(string text, bool error = false)
    {
        VidStatus.Text = text;
        VidStatus.Foreground = error
            ? System.Windows.Media.Brushes.Red
            : System.Windows.Media.Brushes.DimGray;
    }

    private void SetVidFps(string text) => VidFps.Text = text;

    // ══════════════════════════ Window Cleanup ══════════════════════════════

    protected override void OnClosed(EventArgs e)
    {
        StopVideo();
        _yoloImage?.Dispose();
        _yoloVideo?.Dispose();
        base.OnClosed(e);
    }
}