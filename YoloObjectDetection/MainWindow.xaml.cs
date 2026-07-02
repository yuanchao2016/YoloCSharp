using Compunet.YoloSharp;
using Compunet.YoloSharp.Data;
using Compunet.YoloSharp.Plotting;
using Microsoft.Win32;
using OpenCvSharp;
using OpenCvSharp.WpfExtensions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace YoloObjectDetection
{
    public partial class MainWindow : System.Windows.Window, INotifyPropertyChanged
    {
        #region Fields and Attributes   
        private VideoCapture _capture;
        private bool _isCameraMode = false;
        private CancellationTokenSource _cancellationTokenSource;
        private Mat _frame;
        private bool _isRunning = false;
        private int _frameCount = 0;
        private DateTime _lastFpsUpdate;
        private string _currentVideoPath;
        private YoloPredictor _predictor;
        private string? _selectedModelPath;
        // 1. Add fields
        private ByteTrackTracker _tracker;
        // Detection worker thread related fields
        private Mat? _latestFrameForDetect;
        private readonly object _detectLock = new();
        private volatile bool _isDetectingForWorker = false;
        private int _detectLongSide = 640; // Long side resize before feeding into the model (adjustable)
        private Task? _detectionWorkerTask;
        // Thumbnail window reference, ensure only one window is displayed at a time
        private System.Windows.Window? _thumbnailWindow;
        public ObservableCollection<ModelItem> Models { get; } = new();
        private ModelItem? _selectedModel;
        public ModelItem? SelectedModel
        {
            get => _selectedModel;
            set
            {
                _selectedModel = value; OnPropertyChanged(nameof(SelectedModel));
            }
        }

        private TrackedModel? _SelectItem;
        public TrackedModel SelectItem
        {
            get => _SelectItem;
            set
            {
                _SelectItem = value; OnPropertyChanged(nameof(SelectItem)); _SelectItem = value;
                if (_SelectItem?.ImageSource != null)
                {
                    imgShow.Source = _SelectItem.ImageSource;
                }
            }
        }

        #region Model Selection
        // Additional model directories (can be relative or absolute paths).
        private static readonly string[] AdditionalModelDirs = new[]
        {
            "..\\YoloSharp.Demo\\bin\\Debug\\net10.0\\models"
        };

        private void RefreshModelList()
        {
            Models.Clear();
            var modelDir = Path.Combine(AppContext.BaseDirectory, "models");
            var searchDirs = new List<string> { modelDir };

            foreach (var d in AdditionalModelDirs)
            {
                if (string.IsNullOrWhiteSpace(d)) continue;
                string resolved;
                try { resolved = Path.IsPathRooted(d) ? d : Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, d)); }
                catch { continue; }
                if (Directory.Exists(resolved) && !searchDirs.Contains(resolved)) searchDirs.Add(resolved);
            }

            foreach (var dir in searchDirs)
            {
                if (!Directory.Exists(dir)) continue;
                foreach (var f in Directory.EnumerateFiles(dir, "*.onnx", SearchOption.TopDirectoryOnly))
                {
                    var fileName = Path.GetFileName(f);
                    var displayName = fileName;
                    if (Models.Any(m => m.Name == displayName))
                    {
                        var suffix = Path.GetFileName(dir);
                        var idx = 1;
                        while (Models.Any(m => m.Name == displayName))
                        {
                            displayName = $"{fileName} ({suffix})#{idx++}";
                        }
                    }

                    string key = string.Empty;
                    string des = string.Empty;
                    if (fileName == "yolo11n-cls.onnx")
                    {
                        key = "classify";
                        des = "Image Classification";
                    }
                    else if (fileName == "yolo11n.onnx")
                    {
                        key = "detect";
                        des = "Object Detection";
                    }
                    else if (fileName == "yolo11n-obb.onnx")
                    {
                        key = "obb";
                        des = "Rotated Object Detection";
                    }
                    else if (fileName == "yolo11n-pose.onnx")
                    {
                        key = "pose";
                        des = "Pose Estimation";
                    }
                    else if (fileName == "yolo11n-seg.onnx")
                    {
                        key = "segment";
                        des = "Instance Segmentation";
                    }
                    else if (fileName == "yolo-tired.onnx")
                    {
                        key = "tired";
                        des = "Fatigue Detection";
                    }
                    else if (fileName == "yolo-phone.onnx")
                    {
                        key = "phone";
                        des = "Phone Detection";
                    }
                    else if (fileName == "yolo-glasses.onnx")
                    {
                        key = "glasses";
                        des = "Glasses Detection";
                    }
                    var item = new ModelItem
                    {
                        Name = displayName,
                        Path = f,
                        Key = key,
                        Des = des,
                        DesAll = $"{fileName} {des}"
                    };

                    // Try to read model metadata to get class names (ignore if fails)
                    try
                    {
                        using var pred = new YoloPredictor(f);
                        var names = pred.Metadata?.Names;
                        if (names != null && names.Length > 0)
                        {
                            item.ClassesText = string.Join(", ", names.Select(n => n.Name));
                            // With Chinese notes
                            var withNotes = names.Select(n =>
                            {
                                var zh = ClassNameTranslator.GetChinese(n.Name);
                                return string.IsNullOrEmpty(zh) ? n.Name : $"{n.Name}（{zh}）";
                            });
                            item.ClassesWithNotes = string.Join(", ", withNotes);
                        }
                        else
                        {
                            item.ClassesText = "(No labels detected)";
                            item.ClassesWithNotes = item.ClassesText;
                        }
                    }
                    catch
                    {
                        // Unable to parse model metadata, keep empty or show prompt
                        item.ClassesText = "(Unable to read model labels)";
                    }

                    Models.Add(item);
                }
            }

            if (Models.Count > 0)
            {
                SelectedModel = Models[Models.Count - 1];
            }
        }
        #endregion

        private void ModelComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (sender is ComboBox cb && cb.SelectedItem is ModelItem mi)
            {
                SelectedModel = mi;
            }
        }
        // Show popup with large image when clicking thumbnail
        private void Thumbnail_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            try
            {
                if (sender is System.Windows.Controls.Image img && img.DataContext is TrackedModel tm && tm?.ImageSource != null)
                {
                    var bitmap = tm.ImageSource;
                    var wnd = new System.Windows.Window
                    {
                        Title = tm.Name ?? "Recognition Result",
                        Content = new Border
                        {
                            Background = System.Windows.Media.Brushes.Black,
                            Child = new System.Windows.Controls.Image
                            {
                                Source = bitmap,
                                Stretch = Stretch.Uniform
                            },
                            Padding = new Thickness(6)
                        },
                        SizeToContent = SizeToContent.WidthAndHeight,
                        WindowStartupLocation = WindowStartupLocation.CenterOwner,
                        Owner = this
                    };
                    // Limit the maximum size to 800x600 and scale according to the image aspect ratio
                    const double maxW = 800.0;
                    const double maxH = 600.0;
                    double imgW = bitmap.PixelWidth;
                    double imgH = bitmap.PixelHeight;
                    double scale = Math.Min(1.0, Math.Min(maxW / imgW, maxH / imgH));

                    if (wnd.Content is Border b && b.Child is System.Windows.Controls.Image imgCtrl)
                    {
                        imgCtrl.Width = imgW * scale;
                        imgCtrl.Height = imgH * scale;
                    }

                    // Close existing popup if any, ensure only one popup is displayed at a time
                    try
                    {
                        if (_thumbnailWindow != null)
                        {
                            try { _thumbnailWindow.Close(); } catch { }
                            _thumbnailWindow = null;
                        }
                    }
                    catch { }

                    _thumbnailWindow = wnd;
                    _thumbnailWindow.Closed += (_, _) => { _thumbnailWindow = null; };

                    wnd.Show();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Open thumbnail failed: {ex}");
            }
        }
        public ObservableCollection<TrackedModel> Detections { get; } = new();
        public ObservableCollection<TrackedModel> DetectionsVideo { get; } = new();
        private string _logText = string.Empty;
        public string LogText { get => _logText; set { _logText = value; OnPropertyChanged(nameof(LogText)); } }
        private string _statusMessage = "Ready";
        public string StatusMessage { get => _statusMessage; set { _statusMessage = value; OnPropertyChanged(nameof(StatusMessage)); } }
        private string _detectionTime = string.Empty;
        public string DetectionTime { get => _detectionTime; set { _detectionTime = value; OnPropertyChanged(nameof(DetectionTime)); } }
        private bool _isBusy = false;
        public bool IsBusy { get => _isBusy; set { _isBusy = value; OnPropertyChanged(nameof(IsBusy)); } }
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        #endregion
        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;
            RefreshModelList();
            _tracker = new ByteTrackTracker();  
        }

        #region Button Operations
        private void BtnPause_Click(object sender, RoutedEventArgs e)
        {
            TogglePause();
        }

        private void OpenVideoButton_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "Videos|*.mp4;*.avi;*.mov;*.mkv;*.lrv" };
            if (dlg.ShowDialog() != true) return;
            LoadVideo(dlg.FileName);
        }

        private void OpenCameraButton_Click(object sender, RoutedEventArgs e)
        {
            // Toggle camera open/close
            try
            {
                if (_isRunning && _isCameraMode)
                {
                    // Currently running camera -> close it
                    CloseVideoButton_Click(null, null);
                    Dispatcher.Invoke(() =>
                    {
                        try { OpenCameraButton.Content = "Open Camera"; } catch { }
                    });
                }
                else
                {
                    // Open default camera (index 0)
                    StartCameraCapture(0);
                    Dispatcher.Invoke(() =>
                    {
                        try { OpenCameraButton.Content = "Close Camera"; } catch { }
                    });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Camera toggle error: {ex.Message}");
            }
        }

        /// <summary>
        /// Start camera capture by device index (e.g., 0)
        /// </summary>
        private async void StartCameraCapture(int deviceIndex)
        {
            try
            {
                if (_cancellationTokenSource != null)
                {
                    _cancellationTokenSource.Cancel();
                    _cancellationTokenSource.Dispose();
                    _cancellationTokenSource = null;
                    await Task.Delay(100);
                }
                _isRunning = false;

                if (_frame != null)
                {
                    _frame.Dispose();
                    _frame = null;
                }
                if (_capture != null)
                {
                    _capture.Dispose();
                    _capture = null;
                }

                // Open camera device
                _capture = new VideoCapture(deviceIndex);
                if (!_capture.IsOpened())
                {
                    MessageBox.Show($"Unable to open camera device #{deviceIndex}.\nPlease ensure a camera is connected and accessible.");
                    return;
                }

                _frame = new Mat();
                _isRunning = true;
                _isCameraMode = true;
                _frameCount = 0;
                _lastFpsUpdate = DateTime.Now;

                // Camera may not provide FPS or frame count
                _videoFps = _capture.Fps;
                if (_videoFps <= 0) _videoFps = 30;
                _totalFrames = 0; // unknown for live camera

                // Disable slider seeking for camera
                sliderPlay.Maximum = 0;

                // Update UI
                txtCurrentTime.Text = "00:00:00";
                txtTotalTime.Text = "Live";
                SizeText.Text = $"Resolution: {_capture.FrameWidth}x{_capture.FrameHeight}";
                Title = $"YOLO Camera Recognition - Camera #{deviceIndex} ({_videoFps:F1} fps)";
                InitDisplay(_capture.FrameWidth, _capture.FrameHeight);

                if (_cancellationTokenSource != null)
                {
                    _cancellationTokenSource.Dispose();
                }
                _cancellationTokenSource = new CancellationTokenSource();

                // Start background detection worker
                _detectionWorkerTask = Task.Run(() => DetectionLoop(_cancellationTokenSource.Token));

                // Start processing loop
                await Task.Run(() => ProcessLoop(_cancellationTokenSource.Token));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to start camera: {ex.Message}");
            }
        }
        private void OpenButton_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "Images|*.jpg;*.jpeg;*.png;*.bmp" };
            if (dlg.ShowDialog() != true) return;
            LoadImage(dlg.FileName);
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
           Detections.Clear();
            OverlayCanvas.Children.Clear();
            PreviewImage.Source = null;
            LogText = string.Empty;
            StatusMessage = "Cleared";
            DetectionTime = string.Empty;
            imgShow.Source = null;

            // Close thumbnail window
            try
            {
                if (_thumbnailWindow != null)
                {
                    try { _thumbnailWindow.Close(); } catch { }
                    _thumbnailWindow = null;
                }
            }
            catch { }
        }

        private void PreviewImage_DragOver(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effects = DragDropEffects.Copy;
            else e.Effects = DragDropEffects.None;
            e.Handled = true;
        }

        private async void PreviewImage_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            var files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files.Length == 0) return;
            var file = files[0];
            LoadImage(file);
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            _predictor?.Dispose();
        }

        private async void CloseVideoButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isRunning)
            {
                _isRunning = false;
                _cancellationTokenSource.Cancel();
                try
                {
                    await Task.WhenAny(_detectionWorkerTask ?? Task.CompletedTask, Task.Delay(500));
                }
                catch { }
                await Task.Delay(200); // Wait for processing thread to end
                videoImage.Source = null;
                await Task.Delay(800);
                FpsText.Text = "FPS: 0";
                videoImage.Source = null;
                StatusMessage = "Video Closed";

                // Reset progress display
                sliderPlay.Value = 0;
                txtCurrentTime.Text = "00:00:00";
                txtTotalTime.Text = "00:00:00";

                lock (_detectLock)
                {
                    try { _latestFrameForDetect?.Dispose(); } catch { }
                    _latestFrameForDetect = null;
                }
                _tracker?.Reset();  // Add this line
            }
            BtnClear_Click(null,null);
            // reset camera button state
            try
            {
                Dispatcher.Invoke(() =>
                {
                    OpenCameraButton.Content = "Open Camera";
                });
            }
            catch { }
            _isCameraMode = false;
        }
        


        #endregion

        #region Video Playback and Recognition
        private void LoadVideo(string path)
        {
            StartCapture(path);
        }


        public void TogglePause()
        {
            IsPausing = !IsPausing;
        }

        /// <summary>
        /// Update time display
        /// </summary>
        /// <param name="currentFrame">Current frame index</param>
        private void UpdateTimeDisplay(int currentFrame)
        {
            if (_capture == null || _capture.IsDisposed) return;

            try
            {
                double fps = _capture.Fps;
                if (fps <= 0) fps = 30;

                double totalFrames = _capture.FrameCount;
                double currentSec = currentFrame / fps;
                double totalSec = totalFrames / fps;

                // Update display on UI thread
                Dispatcher.InvokeAsync(() =>
                {
                    txtCurrentTime.Text = CommonHelper.FormatTime(currentSec);
                    txtTotalTime.Text = CommonHelper.FormatTime(totalSec);
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Failed to update time display: {ex.Message}");
            }
        }



        /// <summary>
        /// Start video capture (file version)
        /// </summary>
        private async void StartCapture(string videoPath)
        {
            try
            {
                _currentVideoPath = videoPath;
                _isCameraMode = false;
                if (_cancellationTokenSource != null)
                {
                    _cancellationTokenSource.Cancel();
                    _cancellationTokenSource.Dispose();
                    _cancellationTokenSource = null;
                    await Task.Delay(100);
                }
                _isRunning = false;

                if (_frame != null)
                {
                    _frame.Dispose();
                    _frame = null;
                }
                if (_capture != null)
                {
                    _capture.Dispose();
                    _capture = null;
                }
                _capture = new VideoCapture(videoPath, VideoCaptureAPIs.FFMPEG);
                if (!_capture.IsOpened())
                {
                    MessageBox.Show($"Unable to open video file: {videoPath}\nPlease ensure:\n1. The file exists\n2. H.265 decoder is installed (e.g., K-Lite Codec Pack or LAV Filters)");
                    return;
                }
                _frame = new Mat();
                _isRunning = true;
                _frameCount = 0;
                _lastFpsUpdate = DateTime.Now;


                // Save video parameters
                _videoFps = _capture.Fps;
                if (_videoFps <= 0) _videoFps = 30;
                _totalFrames = _capture.FrameCount;

                // Set Slider range
                sliderPlay.Maximum = _totalFrames > 0 ? _totalFrames - 1 : 0;

                // Update time display
                UpdateTimeDisplay(0);


                if (_cancellationTokenSource != null)
                {
                    _cancellationTokenSource.Dispose();
                }
                _cancellationTokenSource = new CancellationTokenSource();

                // Start background detection worker thread (process latest frame)
                _detectionWorkerTask = Task.Run(() => DetectionLoop(_cancellationTokenSource.Token));

                // Get video information and display
                double fps = _capture.Fps;
                double totalFrames = _capture.FrameCount;
                sliderPlay.Maximum = totalFrames > 0 ? totalFrames - 1 : 0;
                SizeText.Text = $"Resolution: {_capture.FrameWidth}x{_capture.FrameHeight}";

                double durationSec = totalFrames / fps;

                Title = $"YOLO Video Recognition - {System.IO.Path.GetFileName(videoPath)} ({fps:F1} fps, {durationSec:F1}s)";
                InitDisplay(_capture.FrameWidth, _capture.FrameHeight);
                // Start processing thread
                await Task.Run(() => ProcessLoop(_cancellationTokenSource.Token));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to start: {ex.Message}");
            }
        }

        private void InitDisplay(int width, int height)
        {
            _frameWidth = width;
            _frameHeight = height;
            _writeableBitmap = new WriteableBitmap(width, height, 96, 96, PixelFormats.Bgr24, null);
            videoImage.Source = _writeableBitmap;
        }

        private int _frameWidth, _frameHeight;

        private WriteableBitmap _writeableBitmap;
        private Mat _displayFrame = new Mat();  // Frame dedicated for display
        private readonly object _frameLock = new object();
        private bool IsPausing = false; // Whether paused
        // In ProcessLoop
        private async Task ProcessLoop(CancellationToken cancellationToken)
        {
            // ... Initialization code omitted  
            double fps = _capture.Fps;
            if (fps <= 0) fps = 30;
            int delayMs = (int)(1000.0 / fps);
            if (_displayFrame == null || _displayFrame.IsDisposed)
            {
                _displayFrame = new Mat();
            }
            while (_isRunning)
            {
                if (IsPausing)
                {
                    await Task.Delay(100, cancellationToken);
                    continue;
                }

                var frameStart = DateTime.Now;
                // Read new frames to _frame
                if (!_capture.Read(_frame) || _frame.Empty())
                {
                    break;  // Video playback finished
                }

                // Safely copy to display frame (lock to prevent UI thread from reading simultaneously)
                lock (_frameLock)
                {
                    if (_frame != null && !_frame.IsDisposed && _displayFrame != null && !_displayFrame.IsDisposed)
                    {
                        _frame.CopyTo(_displayFrame);
                    }
                }


                // Update UI (always render the latest frame) and pass the latest frame to the background detection thread (overwrite old frame)
                await Dispatcher.InvokeAsync(() =>
                {
                    // Render display frame to WriteableBitmap
                    _writeableBitmap.Lock();
                    try
                    {
                        long bytesCount = _displayFrame.Total() * _displayFrame.ElemSize();
                        byte[] buffer = new byte[bytesCount];
                        Marshal.Copy(_displayFrame.Data, buffer, 0, (int)bytesCount);
                        Marshal.Copy(buffer, 0, _writeableBitmap.BackBuffer, (int)bytesCount);
                        _writeableBitmap.AddDirtyRect(new Int32Rect(0, 0, _displayFrame.Width, _displayFrame.Height));
                    }
                    finally
                    {
                        _writeableBitmap.Unlock();
                    }

                    // Submit the latest frame to the background detection thread (overwrite old frame)
                    if (chkRecognize.IsChecked == true)
                    {
                        lock (_detectLock)
                        {
                            try
                            {
                                _latestFrameForDetect?.Dispose();
                            }
                            catch { }
                            _latestFrameForDetect = _displayFrame.Clone();
                        }
                    }
                });



                // 5. Update FPS display
                _frameCount++;
                if ((DateTime.Now - _lastFpsUpdate).TotalSeconds >= 1)
                {
                    double currentFps = _frameCount / (DateTime.Now - _lastFpsUpdate).TotalSeconds;
                    await Dispatcher.InvokeAsync(() =>
                    {
                        FpsText.Text = $"FPS: {currentFps:F1}";
                    });
                    _frameCount = 0;
                    _lastFpsUpdate = DateTime.Now;
                }

                // Update progress bar
                await Dispatcher.InvokeAsync(() =>
                {
                    if (!_isDragging)  // Only update automatically when not dragging
                    {
                        _isProgrammaticUpdate = true;
                        int currentFrame = (int)_capture.PosFrames;
                        sliderPlay.Value = currentFrame;
                        UpdateTimeDisplay(currentFrame);  // ✅ Update time display
                        _isProgrammaticUpdate = false;
                    }
                });

                // 6. Frame rate control
                var elapsed1 = (DateTime.Now - frameStart).TotalMilliseconds;
                int sleepTime1 = delayMs - (int)elapsed1;
                if (sleepTime1 > 0)
                {
                    await Task.Delay(sleepTime1, cancellationToken);
                }
                await Dispatcher.InvokeAsync(() =>
                {
                    // VideoImage.Source = null;
                });
            }

            _displayFrame?.Dispose();
            _capture?.Release();

        }

        // Background detection loop: only process the latest frame and publish the results to the   UI
        private async Task DetectionLoop(CancellationToken cancellationToken)
        {
            while (_isRunning && !cancellationToken.IsCancellationRequested)
            {
                Mat? frameToProcess = null;
                lock (_detectLock)
                {
                    if (_latestFrameForDetect != null && !_isDetectingForWorker)
                    {
                        frameToProcess = _latestFrameForDetect;
                        _latestFrameForDetect = null;
                        _isDetectingForWorker = true;
                    }
                }

                if (frameToProcess == null)
                {
                    try { await Task.Delay(10, cancellationToken); } catch { }
                    continue;
                }

                try
                {
                    // If predictor is null or the user has switched models, safely rebuild the predictor in the background
                    if (_predictor == null || _selectedModelPath != SelectedModel?.Path)
                    {
                        try { _predictor?.Dispose(); } catch { }
                        _predictor = new YoloPredictor(SelectedModel?.Path ?? string.Empty);
                        _selectedModelPath = SelectedModel?.Path;
                    }

                    // Convert to ImageSharp and resize if needed to speed up inference
                    var img = MatConverter.MatToImageSharp(frameToProcess);
                    try
                    {
                        int maxSide = Math.Max(img.Width, img.Height);
                        if (_detectLongSide > 0 && maxSide > _detectLongSide)
                        {
                            double scale = _detectLongSide / (double)maxSide;
                            int w = Math.Max(1, (int)(img.Width * scale));
                            int h = Math.Max(1, (int)(img.Height * scale));
                            img.Mutate(x => x.Resize(w, h));
                        }

                        var sw = Stopwatch.StartNew();
                        var result = await _predictor.PredictAndSaveAsync(img);
                        sw.Stop();
                        if (result == null)
                        {
                            result?.Dispose();
                            img.Dispose();
                            continue;
                        }

                        // Minimize the result and publish to UI (only update the image and simple detection list)
                        BitmapSource? bmp = null;
                        if (result.ProcessedImage != null)
                            bmp = ImageSharpToWPFConverter.ToBitmapSource(result.ProcessedImage);
                        else if (result.PlottedImage != null)
                            bmp = ImageSharpToWPFConverter.ToBitmapSource(result.PlottedImage.CloneAs<Rgba32>());

                        // Prepare simplified detection information and fuse with tracker (ByteTrack)
                        var boxes = result.Boxes;

                        // Map detection boxes from inference size back to original frame size and build TrackedObject list
                        List<TrackedObject> detectionsForTracker = new();
                        if (boxes != null && boxes.Count > 0)
                        {
                            double scaleX = frameToProcess.Width / (double)img.Width;
                            double scaleY = frameToProcess.Height / (double)img.Height;
                            foreach (var box in boxes)
                            {
                                detectionsForTracker.Add(new TrackedObject
                                {
                                    Label = box.Label,
                                    Confidence = (float)box.Confidence,
                                    X = (float)(box.Bounds.X * scaleX),
                                    Y = (float)(box.Bounds.Y * scaleY),
                                    Width = (float)(box.Bounds.Width * scaleX),
                                    Height = (float)(box.Bounds.Height * scaleY)
                                });
                            }
                        }

                        // Update tracker (thread-safe)
                        IReadOnlyList<TrackedObject> tracked = Array.Empty<TrackedObject>();
                        lock (_detectLock)
                        {
                            try
                            {
                                if (detectionsForTracker.Count > 0)
                                {
                                    tracked = _tracker.Update(detectionsForTracker);
                                }
                                else
                                {
                                    // No detections, still call Update to advance predictions and get current tracks
                                    tracked = _tracker.Update(new List<TrackedObject>());
                                }
                            }
                            catch (Exception ex)
                            {
                                Debug.WriteLine($"Tracker update error: {ex}");
                                tracked = Array.Empty<TrackedObject>();
                            }
                        }

                        // Prepare tracked items with thumbnails for UI (prepare BitmapImage in background thread for direct binding in UI thread)
                        List<TrackedModel> uiItems = new();
                        System.Drawing.Bitmap? fullBmp = null;
                        try
                        {
                            // If there are tracked objects, generate a full-frame Bitmap for cropping
                            if (tracked != null && tracked.Count > 0)
                            {
                                try
                                {
                                    fullBmp = MatConverter.MatToBitmapUnsafe(frameToProcess);
                                }
                                catch (Exception ex)
                                {
                                    Debug.WriteLine($"Convert frame to bitmap failed: {ex}");
                                    fullBmp = null;
                                }
                            }

                            if (tracked != null && tracked.Count > 0)
                            {
                                int idx = 1;
                                foreach (var t in tracked)
                                {
                                    BitmapImage? thumb = null;
                                    if (fullBmp != null)
                                    {
                                        try
                                        {
                                            int x1 = (int)Math.Max(0, Math.Floor(t.X));
                                            int y1 = (int)Math.Max(0, Math.Floor(t.Y));
                                            int x2 = (int)Math.Min(fullBmp.Width, Math.Ceiling(t.X + t.Width));
                                            int y2 = (int)Math.Min(fullBmp.Height, Math.Ceiling(t.Y + t.Height));
                                            if (x2 > x1 && y2 > y1)
                                            {
                                                thumb = ImageCutoutHelper.CutoutToBitmapImageCommon(fullBmp, x1, y1, x2, y2);
                                            }
                                        }
                                        catch (Exception ex)
                                        {
                                            Debug.WriteLine($"Crop thumbnail failed: {ex}");
                                        }
                                    }

                                    uiItems.Add(new TrackedModel
                                    {
                                        Name = t.Label,
                                        Position = $"X:{t.X:F1} Y:{t.Y:F1} W:{t.Width:F1} H:{t.Height:F1}",
                                        Similarity = $"{t.Confidence:F2}",
                                        Index = idx++,
                                        ImageSource = thumb ?? new BitmapImage()
                                    });
                                }
                            }
                        }
                        finally
                        {
                            try { fullBmp?.Dispose(); } catch { }
                        }

                        Dispatcher.Invoke(() =>
                        {
                            DetectionTime = $"Elapsed {sw.Elapsed.TotalMilliseconds:F0} ms";
                            if (bmp != null)
                            {
                                VideoProcessedImage.Source = bmp;
                            }

                            // Update simple detection/tracking list for UI display (replace old list)
                            DetectionsVideo.Clear();
                            foreach (var it in uiItems)
                            {
                                DetectionsVideo.Add(it);
                            }
                        });
                        result.Dispose();
                        img.Dispose();
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Detection process error: {ex}");
                    }
                }
                finally
                {
                    try { frameToProcess.Dispose(); } catch { }
                    _isDetectingForWorker = false;
                }
            }
        }

        #endregion

        #region Playback progress control

        private bool _isDragging = false;
        private bool _isProgrammaticUpdate = false;
        private double _videoFps = 30;
        private double _totalFrames = 0;

        private void SliderPlay_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            _isDragging = true;
        }

        private async void SliderPlay_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _isDragging = false;

            if (_capture == null || _capture.IsDisposed)
                return;

            if (!_capture.IsOpened())
                return;

            int targetFrame = (int)sliderPlay.Value;

            // Check if the target frame is valid
            double totalFrames = _capture.Get(VideoCaptureProperties.FrameCount);
            if (targetFrame < 0 || targetFrame >= totalFrames)
                return;
            // Pause the playback loop to safely seek
            bool previousPause = IsPausing;
            IsPausing = true;
            try
            {
                // Wait for the processing loop to observe the paused state
                await Task.Delay(40);

                try
                {
                    // Use a safer way to set the position (avoid conflicts with the display thread within the lock)
                    lock (_frameLock)
                    {
                        bool success = _capture.Set(VideoCaptureProperties.PosFrames, targetFrame);
                        if (!success)
                        {
                            double fps = _capture.Get(VideoCaptureProperties.Fps);
                            if (fps <= 0) fps = 30;
                            double posMsec = targetFrame * (1000.0 / fps);
                            _capture.Set(VideoCaptureProperties.PosMsec, posMsec);
                        }
                    }

                    // Refresh the display and let the UI show the frame just jumped to
                    RefreshCurrentFrame();
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Seek error: {ex.Message}");
                    Debug.WriteLine($"Stack trace: {ex.StackTrace}");
                    ReinitializeCapture();
                }
            }
            finally
            {
                // Restore the previous pause state
                IsPausing = previousPause;
            }
        }

        private void RefreshCurrentFrame()
        {
            if (_capture == null || _capture.IsDisposed)
                return;

            try
            {
                using (Mat frame = new Mat())
                {
                    // Read the current frame
                    if (_capture.Read(frame) && !frame.Empty())
                    {
                        // Copy the read frame to _displayFrame for display, keeping it consistent with the ProcessLoop rendering path
                        lock (_frameLock)
                        {
                            if (_displayFrame == null || _displayFrame.IsDisposed)
                            {
                                _displayFrame = new Mat();
                            }
                            frame.CopyTo(_displayFrame);
                        }

                        // Update the display on the UI thread using WriteableBitmap (consistent with the main loop rendering path)
                        Dispatcher.Invoke(() =>
                        {
                            try
                            {
                                _writeableBitmap.Lock();
                                try
                                {
                                    long bytesCount = _displayFrame.Total() * _displayFrame.ElemSize();
                                    byte[] buffer = new byte[bytesCount];
                                    Marshal.Copy(_displayFrame.Data, buffer, 0, (int)bytesCount);
                                    Marshal.Copy(buffer, 0, _writeableBitmap.BackBuffer, (int)bytesCount);
                                    _writeableBitmap.AddDirtyRect(new Int32Rect(0, 0, _displayFrame.Width, _displayFrame.Height));
                                }
                                finally
                                {
                                    _writeableBitmap.Unlock();
                                }
                            }
                            catch (Exception ex)
                            {
                                Debug.WriteLine($"RefreshCurrentFrame render error: {ex}");
                            }
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Refresh frame error: {ex.Message}");
            }
        }
        private void ReinitializeCapture()
        {
            // Attempt to reinitialize video capture
            string currentFile = _currentVideoPath; // Save the current video path
            _capture?.Dispose();
            _capture = new VideoCapture(currentFile);
        }
        private void SliderPlay_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            // No action needed, only seek on mouse release
        }
        #endregion

        #region Image Recognition   

        private async void DetectButton_Click(object sender, RoutedEventArgs e)
        {
            if (PreviewImage.Source == null)
            {
                StatusMessage = "Please open an image first";
                return;
            }

            if (SelectedModel == null)
            {
                StatusMessage = "Please select a model first";
                return;
            }

            string? imagePath = (PreviewImage.Tag as string);
            if (string.IsNullOrEmpty(imagePath))
            {
                StatusMessage = "Unable to get image path, please open an image via 'Open Image' or drag and drop";
                return;
            }
            imgShow.Source = null; // Clear display
            Detections.Clear();
            await RunDetectAsync(imagePath);
        }

        private void LoadImage(string path)
        {
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(path);
                bmp.EndInit();
                PreviewImage.Source = bmp;
                PreviewImage.Tag = path; // Save the original path for recognition
                StatusMessage = "Image loaded";
            }
            catch (Exception ex)
            {
                StatusMessage = "Failed to load image: " + ex.Message;
            }
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e)
        {
            DetectionsVideo.Clear();
            VideoProcessedImage.Source = null;
            StatusMessage = "Video recognition results cleared";
        }

        private async Task RunDetectAsync(string imagePath)
        {
            Detections.Clear();
            if (string.IsNullOrEmpty(SelectedModel?.Path) || !File.Exists(SelectedModel.Path))
            {
                StatusMessage = "Model file does not exist: " + SelectedModel?.Path;
                return;
            }
            if (!File.Exists(imagePath))
            {
                StatusMessage = "Image does not exist: " + imagePath;
                return;
            }
            IsBusy = true;
            StatusMessage = "Detecting...";
            try
            {
                // If currently predictor is null or does not match the selected model, recreate it
                if (_predictor == null || _selectedModelPath != SelectedModel?.Path)
                {
                    try { _predictor?.Dispose(); } catch { }
                    _predictor = new YoloPredictor(SelectedModel.Path);
                    _selectedModelPath = SelectedModel.Path;
                }
                // Directly await the asynchronous method, no need for Task.Run
                var sw = Stopwatch.StartNew();
                YoloResult result = await _predictor.PredictAndSaveAsync(imagePath);
                sw.Stop();
                if (result == null)
                    return;
                DetectionTime = $"Elapsed time {sw.Elapsed.TotalMilliseconds:F0} ms";
                // If you need to access PlottedImage
                if (result.PlottedImage != null)
                {
                    System.Drawing.Image img = System.Drawing.Image.FromFile(imagePath);
                    result?.Boxes?.ForEach(box =>
                    {
                        Detections.Add(new TrackedModel
                        {
                            Name = box.Label,
                            Position = $"({box.Bounds.X:F0},{box.Bounds.Y:F0})W:{box.Bounds.Width:F0} H:{box.Bounds.Height:F0}",
                            Similarity = $"{box.Confidence:F2}",
                            Index = Detections.Count + 1,
                            // ImageSource = ImageCutoutHelper.CutoutToBitmapImage(result.PlottedImage, (int)box.Bounds.X, (int)box.Bounds.Y, (int)(box.Bounds.X + box.Bounds.Width), (int)(box.Bounds.Y + box.Bounds.Height))
                            ImageSource = ImageCutoutHelper.CutoutToBitmapImageCommon(img, (int)box.Bounds.X, (int)box.Bounds.Y, (int)(box.Bounds.X + box.Bounds.Width), (int)(box.Bounds.Y + box.Bounds.Height))
                        });
                    });


                    if (result.ProcessedImage != null)
                    {
                        PreviewImage.Source = ImageSharpToWPFConverter.ToBitmapSource(result.ProcessedImage);
                        StatusMessage = "Recognition completed, result image saved and loaded";
                        result.Dispose(); // Release resources immediately after processing
                        result = null; // Free memory to avoid PlottedImage and ProcessedImage occupying a large amount of memory simultaneously    
                    }
                    else
                    {
                        StatusMessage = "Recognition completed, but no output image found. You can check the log or process the result directly in memory.";
                        result.Dispose(); // Release resources immediately after processing
                        result = null;
                    }
                    // You can process the image here, such as saving or displaying it
                    // result.PlottedImage.Save("custom_path.jpg");
                }
            }
            catch (Exception ex)
            {
                var log = Path.Combine(AppContext.BaseDirectory, "error.log");
                try { File.WriteAllText(log, ex.ToString()); } catch { }
                StatusMessage = "Recognition failed, error logged to error.log";
            }
            finally
            {
                IsBusy = false;
            }
        }

        #endregion
    }
}
