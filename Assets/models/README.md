# YOLO 模型准备指南

由于 GitHub 文件大小限制，YOLO 模型文件（`.onnx`）不包含在仓库中。你需要自行下载或导出模型。

## 📦 推荐模型

### YOLOv8（Ultralytics）

**下载地址**：https://github.com/ultralytics/ultralytics

```bash
# 安装 ultralytics
pip install ultralytics

# 导出 ONNX 模型
yolo export model=yolov8n.pt format=onnx  # nano
yolo export model=yolov8s.pt format=onnx  # small
yolo export model=yolov8m.pt format=onnx  # medium
yolo export model=yolov8l.pt format=onnx  # large
yolo export model=yolov8x.pt format=onnx  # xlarge
```

### YOLOv9

**下载地址**：https://github.com/WongKinYiu/yolov9

```bash
# 导出 ONNX
python export.py --weights yolov9-c.pt --include onnx
```

### YOLOv10

**下载地址**：https://github.com/THU-MIG/yolov10

```bash
# 导出 ONNX
yolo export model=yolov10n.pt format=onnx
```

### YOLOv11

**下载地址**：https://github.com/ultralytics/ultralytics

```bash
# 导出 ONNX
yolo export model=yolo11n.pt format=onnx
```

## 📁 模型放置

将导出的 `.onnx` 文件放入以下目录：

```
YoloSharp/
└── Assets/
	└── models/
		├── yolov8n.onnx
		├── yolov8s.onnx
		├── yolov9c.onnx
		└── ...
```

应用会自动扫描 `models` 文件夹并加载所有可用模型。

## 🔍 模型要求

- **格式**：ONNX（`.onnx` 文件）
- **元数据**：模型必须包含 YOLO 元数据（类别名称、任务类型等）
- **支持任务**：
  - `detect` - 目标检测
  - `segment` - 实例分割
  - `pose` - 姿态估计
  - `obb` - 旋转边界框检测
  - `classify` - 图像分类

## 💡 提示

### 模型性能对比

| 模型 | 参数量 | 推理速度（CPU） | 精度 |
|------|--------|----------------|------|
| YOLOv8n | 3.2M | 最快 | 中等 |
| YOLOv8s | 11.2M | 快 | 良好 |
| YOLOv8m | 25.9M | 中等 | 很好 |
| YOLOv8l | 43.7M | 慢 | 优秀 |
| YOLOv8x | 68.2M | 很慢 | 最佳 |

**建议**：
- CPU 推理：使用 `yolov8n` 或 `yolov8s`
- GPU 推理：可使用 `yolov8m` 或更大模型

### 自定义模型

如果你训练了自己的 YOLO 模型，确保：

1. 导出时包含元数据：
   ```python
   from ultralytics import YOLO
   model = YOLO('your_model.pt')
   model.export(format='onnx')
   ```

2. 验证导出的 ONNX 模型：
   ```python
   import onnx
   model = onnx.load('your_model.onnx')
   # 检查模型元数据
   for prop in model.metadata_props:
	   print(f"{prop.key}: {prop.value}")
   ```

## ❓ 常见问题

### Q: 模型无法加载？
A: 确保模型是标准 ONNX 格式，且包含 YOLO 元数据。

### Q: 推理速度慢？
A: 尝试使用更小的模型（如 yolov8n）或启用 GPU 加速。

### Q: GPU 加速不工作？
A: 确保安装了 CUDA Toolkit 和 cuDNN，并在项目中启用了 `<GpuPackage>true</GpuPackage>`。

---

如有问题，请在 [Issues](https://github.com/yuanchao2016/YoloSharp/issues) 中提问。
