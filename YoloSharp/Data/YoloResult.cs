namespace Compunet.YoloSharp.Data;

//public class YoloResult
//{
//    public required Size ImageSize { get; init; }

//    public required SpeedResult Speed { get; init; }

//    public Image? PlottedImage { get; set; }


//    // 使用 ImageSharp，这是跨平台的
//    public Image<Rgba32>? ProcessedImage { get; set; }

//    // 或者直接存储像素数据（纯字节数组，完全平台无关）
//    public byte[]? PixelData { get; set; }

//    public int Stride => ImageSize.Width * 4;

//    public IEnumerable<object> Boxes { get; set; }

//    private bool _disposed = false;

//    public void Dispose()
//    {
//        if (!_disposed)
//        {
//            ProcessedImage?.Dispose();
//            PlottedImage?.Dispose();
//            // PixelData 是托管数组，无需手动释放
//            _disposed = true;
//        }
//        GC.SuppressFinalize(this);
//    }

//}

/// <summary>
/// 检测结果汇总
/// </summary>
public class YoloResult
{
    public required Size ImageSize { get; init; }

    // 根据你的实际 SpeedResult 类型调整
    public required object Speed { get; set; }

    public Image? PlottedImage { get; set; }

    // 使用 ImageSharp，这是跨平台的
    public Image<Rgba32>? ProcessedImage { get; set; }

    // 或者直接存储像素数据（纯字节数组，完全平台无关）
    public byte[]? PixelData { get; set; }

    public int Stride => ImageSize.Width * 4;

    /// <summary>
    /// 检测框列表（强类型）
    /// </summary>
    public List<YoloBox> Boxes { get; set; } = new List<YoloBox>();

    private bool _disposed = false;

    public void Dispose()
    {
        if (!_disposed)
        {
            ProcessedImage?.Dispose();
            PlottedImage?.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
}

public class YoloBox
{
    /// <summary>
    /// 边界框坐标 (X, Y, Width, Height)
    /// </summary>
    public RectangleF Bounds { get; set; }

    /// <summary>
    /// 类别名称
    /// </summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>
    /// 类别索引
    /// </summary>
    public int ClassIndex { get; set; }

    /// <summary>
    /// 置信度 (0-1)
    /// </summary>
    public float Confidence { get; set; }

    /// <summary>
    /// 用于分割任务的掩码数据（可选）
    /// </summary>
    public byte[]? MaskData { get; set; }

    /// <summary>
    /// 用于姿态估计的关键点（可选）
    /// </summary>
    public List<KeyPoint>? KeyPoints { get; set; }
}

/// <summary>
/// 姿态估计关键点
/// </summary>
public class KeyPoint
{
    public float X { get; set; }
    public float Y { get; set; }
    public float Confidence { get; set; }
}

