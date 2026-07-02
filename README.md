# YoloCSharp

**YOLO Image and Video Recognition using WPF** — built for Visual Studio 2022 / 2026.

A clean WPF desktop application that runs real-time object detection on **images** and **video
files / webcams** using [YoloDotNet](https://github.com/NickSwardh/YoloDotNet) (ONNX Runtime +
SkiaSharp) with no Python runtime required.

---

## ✨ Features

| Feature | Details |
|---|---|
| 🖼️ Image Detection | Load any JPG / PNG / BMP / WebP image and detect objects with drawn bounding-box annotations |
| 🎬 Video Detection | Process a local video file or a live webcam feed frame-by-frame |
| 🏷️ Detection List | Each image detection is shown in a sidebar list with class label and confidence |
| ⚡ ONNX Runtime | CPU inference out of the box; CUDA / DirectML GPU support via a one-line package swap |
| 🔧 Configurable | Confidence and IoU thresholds are exposed in the UI |

---

## 🚀 Quick Start

### Prerequisites

| Tool | Purpose |
|---|---|
| [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) | Build & run |
| [Visual Studio 2022 / 2026](https://visualstudio.microsoft.com/) | IDE (with "**.NET desktop development**" workload) |
| [FFmpeg](https://ffmpeg.org/download.html) | Required for **video** processing only (must be on `PATH`) |
| A YOLO ONNX model | See [Exporting a model](#exporting-a-yolo-model) below |

### Build

```bash
git clone https://github.com/yuanchao2016/YoloCSharp.git
cd YoloCSharp
dotnet restore
dotnet build
```

Or open `YoloCSharp.sln` in Visual Studio and press **F5**.

---

## 🖼️ Image Detection

1. Click **Browse…** next to *Model (.onnx)* and select your ONNX model.
2. Click **Browse…** next to *Image* and select an image file.
3. Adjust *Confidence* and *IoU* thresholds as needed.
4. Click **▶ Detect**.

The annotated image appears in the preview pane; each detected object is listed with its label
and confidence score in the sidebar.

---

## 🎬 Video Detection

1. Click **Browse…** next to *Model (.onnx)* and select your ONNX model.
2. Supply a **video source** in the *Source* field:
   - **Local file:** paste the full path, e.g. `C:\videos\traffic.mp4`
   - **Webcam (Windows):** `device=Logitech BRIO:1920:1080:30`
   - **Webcam (Linux):** `device=/dev/video0:1280:720:30`
3. Click **▶ Start**. Click **⏹ Stop** to end processing.

> **Note:** Video processing requires **FFmpeg** to be installed and available on the system
> `PATH`. Download from <https://ffmpeg.org/download.html>.

---

## ⚡ GPU Acceleration

The project uses **CPU inference** by default. To switch to NVIDIA CUDA or DirectML (AMD /
Intel), edit `YoloCSharp.csproj`:

```xml
<!-- Remove the CPU provider: -->
<!-- <PackageReference Include="YoloDotNet.ExecutionProvider.Cpu" Version="1.1.0" /> -->

<!-- Add exactly ONE of: -->
<PackageReference Include="YoloDotNet.ExecutionProvider.Cuda"    Version="1.1.0" />
<!-- <PackageReference Include="YoloDotNet.ExecutionProvider.DirectML" Version="1.1.0" /> -->
```

Then update the `CpuExecutionProvider` call in `MainWindow.xaml.cs` to the matching provider
class (`CudaExecutionProvider`, `DirectMlExecutionProvider`, etc.).

---

## 📦 Exporting a YOLO Model

YoloCSharp works with any Ultralytics YOLO model exported as ONNX.

```bash
pip install ultralytics

# YOLOv8 / v11 (opset 17)
yolo export model=yolov8n.pt format=onnx opset=17

# YOLOv26 (opset 18)
yolo export model=yolo26n.pt format=onnx opset=18
```

> ⚠️ **Model Licensing:** YoloCSharp is MIT-licensed. Most Ultralytics YOLO models are
> AGPL-3.0 or require a commercial licence for commercial use. See
> [Ultralytics licensing](https://www.ultralytics.com/license/) for details.

---

## 🛠️ Project Structure

```
YoloCSharp.sln          Visual Studio solution
YoloCSharp.csproj       WPF project (net8.0-windows)
App.xaml / .cs          Application entry point and global styles
MainWindow.xaml / .cs   Main window: Image Detection + Video Detection tabs
Helpers/
  BitmapHelper.cs       SKBitmap → WPF BitmapSource conversion
```

---

## 📄 License

[MIT](LICENSE)
