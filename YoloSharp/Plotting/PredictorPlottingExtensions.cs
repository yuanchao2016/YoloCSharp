using Compunet.YoloSharp.Global;
using Path = System.IO.Path;

namespace Compunet.YoloSharp.Plotting;

public static class PredictorPlottingExtensions
{
    #region TaskAndSave Sync

    // 复用的图像加载方法（可以放在同一个静态类中）
    private static (Image? image, string? inputPath) LoadImageFromPath(object path)
    {
        switch (path)
        {
            case string pathString when !string.IsNullOrEmpty(pathString):
                return (Image.Load(pathString), pathString);

            case Image image:
                return (image, null);

            default:
                return (null, null);
        }
    }


    public static YoloResult<Pose> PoseAndSave(this YoloPredictor predictor, object path, string? output = null, YoloConfiguration? configuration = null, PosePlottingOptions? options = null)
    {

        var (image, inputPath) = path switch
        {
            string s when !string.IsNullOrEmpty(s) => (Image.Load(s), s),
            Image img => (img, null),
            _ => (null, null)
        };

        if (image == null)
            throw new ArgumentException("Invalid path or image", nameof(path));

        var result = predictor.Pose(image, configuration);

        // PlotImage 返回 Image，实际是 Image<Rgba32>
        var plotted = result.PlotImage(image, options);

        result.PlottedImage = plotted;
        // 强制转换为 Image<Rgba32>
        var rgbaImage = (Image<Rgba32>)plotted;

        // 赋值给 ProcessedImage
        result.ProcessedImage = rgbaImage;

        // 提取像素数据
        var width = rgbaImage.Width;
        var height = rgbaImage.Height;
        var pixelData = new byte[width * height * 4];
        rgbaImage.CopyPixelDataTo(pixelData);
        result.PixelData = pixelData;

        if (inputPath != null && Config.SaveImages)
            plotted.Save(output ?? CreateImageOutputPath(inputPath, predictor.Metadata.Task));

        return result;

    }


    public static YoloResult<Detection> DetectAndSave(this YoloPredictor predictor, object path, string? output = null, YoloConfiguration? configuration = null, DetectionPlottingOptions? options = null)
    {
        // 参数验证
        if (predictor == null) throw new ArgumentNullException(nameof(predictor));
        if (path == null) throw new ArgumentNullException(nameof(path));

        // 统一处理输入源
        var (image, inputPath) = LoadImageFromPath(path);
        if (image == null)
            throw new ArgumentException("无法加载图像，请确保路径有效或传入有效的Image对象", nameof(path));

        // 执行预测
        var result = predictor.Detect(image, configuration);

        // 绘制结果
        var plotted = result.PlotImage(image, options);
        result.PlottedImage = plotted;

        // 强制转换为 Image<Rgba32>
        var rgbaImage = (Image<Rgba32>)plotted;

        // 赋值给 ProcessedImage
        result.ProcessedImage = rgbaImage;

        // 提取像素数据
        var width = rgbaImage.Width;
        var height = rgbaImage.Height;
        var pixelData = new byte[width * height * 4];
        rgbaImage.CopyPixelDataTo(pixelData);
        result.PixelData = pixelData;

        // 保存图像（仅当输入为文件路径时）
        if (inputPath != null && Config.SaveImages)
        {
            output ??= CreateImageOutputPath(inputPath, predictor.Metadata.Task);
            plotted.Save(output);
        }

        return result;


        //using var image = Image.Load(path);
        //var result = predictor.Detect(image, configuration);

        //using var plotted = result.PlotImage(image, options);
        //result.PlottedImage = plotted;
        //output ??= CreateImageOutputPath(path, predictor.Metadata.Task);
        //if (Config.SaveImages)
        //    plotted.Save(output);

        //return result;
    }

    public static YoloResult<ObbDetection> DetectObbAndSave(this YoloPredictor predictor, object path, string? output = null, YoloConfiguration? configuration = null, DetectionPlottingOptions? options = null)
    {
        // 参数验证
        if (predictor == null) throw new ArgumentNullException(nameof(predictor));
        if (path == null) throw new ArgumentNullException(nameof(path));

        // 统一处理输入源
        var (image, inputPath) = LoadImageFromPath(path);
        if (image == null)
            throw new ArgumentException("无法加载图像，请确保路径有效或传入有效的Image对象", nameof(path));

        // 执行预测
        var result = predictor.DetectObb(image, configuration);

        // 绘制结果
        var plotted = result.PlotImage(image, options);
        result.PlottedImage = plotted;

        // 强制转换为 Image<Rgba32>
        var rgbaImage = (Image<Rgba32>)plotted;

        // 赋值给 ProcessedImage
        result.ProcessedImage = rgbaImage;

        // 提取像素数据
        var width = rgbaImage.Width;
        var height = rgbaImage.Height;
        var pixelData = new byte[width * height * 4];
        rgbaImage.CopyPixelDataTo(pixelData);
        result.PixelData = pixelData;

        // 保存图像（仅当输入为文件路径时）
        if (inputPath != null && Config.SaveImages)
        {
            output ??= CreateImageOutputPath(inputPath, predictor.Metadata.Task);
            plotted.Save(output);
        }

        return result;

        //using var image = Image.Load(path);

        //var result = predictor.DetectObb(image, configuration);

        //using var plotted = result.PlotImage(image, options);

        //result.PlottedImage = plotted;
        //output ??= CreateImageOutputPath(path, predictor.Metadata.Task);
        //if (Config.SaveImages)
        //    plotted.Save(output);

        //return result;
    }

    public static YoloResult<Segmentation> SegmentAndSave(this YoloPredictor predictor, object path, string? output = null, YoloConfiguration? configuration = null, SegmentationPlottingOptions? options = null)
    {


        // 参数验证
        if (predictor == null) throw new ArgumentNullException(nameof(predictor));
        if (path == null) throw new ArgumentNullException(nameof(path));

        // 统一处理输入源
        var (image, inputPath) = LoadImageFromPath(path);
        if (image == null)
            throw new ArgumentException("无法加载图像，请确保路径有效或传入有效的Image对象", nameof(path));

        // 执行预测
        var result = predictor.Segment(image, configuration);

        // 绘制结果
        var plotted = result.PlotImage(image, options);
        result.PlottedImage = plotted;

        var rgbaImage = (Image<Rgba32>)plotted;

        // 赋值给 ProcessedImage
        result.ProcessedImage = rgbaImage;

        // 提取像素数据
        var width = rgbaImage.Width;
        var height = rgbaImage.Height;
        var pixelData = new byte[width * height * 4];
        rgbaImage.CopyPixelDataTo(pixelData);
        result.PixelData = pixelData;

        // 保存图像（仅当输入为文件路径时）
        if (inputPath != null && Config.SaveImages)
        {
            output ??= CreateImageOutputPath(inputPath, predictor.Metadata.Task);
            plotted.Save(output);
        }

        return result;

        //using var image = Image.Load(path);

        //var result = predictor.Segment(image, configuration);

        //using var plotted = result.PlotImage(image, options);
        //result.PlottedImage = plotted;
        //output ??= CreateImageOutputPath(path, predictor.Metadata.Task);
        //if (Config.SaveImages)
        //    plotted.Save(output);

        //return result;
    }

    public static YoloResult<Classification> ClassifyAndSave(this YoloPredictor predictor, object path, string? output = null, YoloConfiguration? configuration = null, ClassificationPlottingOptions? options = null)
    {

        // 参数验证
        if (predictor == null) throw new ArgumentNullException(nameof(predictor));
        if (path == null) throw new ArgumentNullException(nameof(path));

        // 统一处理输入源
        var (image, inputPath) = LoadImageFromPath(path);
        if (image == null)
            throw new ArgumentException("无法加载图像，请确保路径有效或传入有效的Image对象", nameof(path));

        // 执行预测
        var result = predictor.Classify(image, configuration);

        // 绘制结果
        var plotted = result.PlotImage(image, options);
        result.PlottedImage = plotted;

        // 保存图像（仅当输入为文件路径时）
        if (inputPath != null && Config.SaveImages)
        {
            output ??= CreateImageOutputPath(inputPath, predictor.Metadata.Task);
            plotted.Save(output);
        }

        return result;

        //using var image = Image.Load(path);

        //var result = predictor.Classify(image, configuration);

        //using var plotted = result.PlotImage(image, options);
        //result.PlottedImage = plotted;
        //output ??= CreateImageOutputPath(path, predictor.Metadata.Task);
        //if (Config.SaveImages)
        //    plotted.Save(output);

        //return result;
    }

    #endregion

    #region TaskAndSaveAsync

    public static async Task<YoloResult<Pose>> PoseAndSaveAsync(this YoloPredictor predictor, object path, string? output = null, YoloConfiguration? configuration = null, PosePlottingOptions? options = null)
    {


        // 参数验证
        if (predictor == null) throw new ArgumentNullException(nameof(predictor));
        if (path == null) throw new ArgumentNullException(nameof(path));

        // 统一处理输入源
        var (image, inputPath) = LoadImageFromPath(path);
        if (image == null)
            throw new ArgumentException("无法加载图像，请确保路径有效或传入有效的Image对象", nameof(path));

        // 执行预测
        var result = await predictor.PoseAsync(image, configuration);

        // 绘制结果
        var plotted = await result.PlotImageAsync(image, options);
        result.PlottedImage = plotted;


        var rgbaImage = (Image<Rgba32>)plotted;

        // 赋值给 ProcessedImage
        result.ProcessedImage = rgbaImage;

        // 提取像素数据
        var width = rgbaImage.Width;
        var height = rgbaImage.Height;
        var pixelData = new byte[width * height * 4];
        rgbaImage.CopyPixelDataTo(pixelData);
        result.PixelData = pixelData;

        var boxes = new List<YoloBox>();
        foreach (var detection in result)  // YoloSharpResult 是 IEnumerable<Detection>
        {
            boxes.Add(new YoloBox
            {
                Bounds = detection.Bounds,          // RectangleF 类型
                Label = detection.Name.Name,      // 类别名称
                ClassIndex = detection.Name.Id,   // 类别索引
                Confidence = detection.Confidence // 置信度
            });
        }


        result.Boxes = boxes;
        result.Speed = new SpeedResult();


        // 保存图像（仅当输入为文件路径时）
        if (inputPath != null && Config.SaveImages)
        {
            output ??= CreateImageOutputPath(inputPath, predictor.Metadata.Task);
            await plotted.SaveAsync(output);
        }

        return result;

        //using var image = Image.Load(path);

        //var result = await predictor.PoseAsync(image, configuration);

        //using var plotted = await result.PlotImageAsync(image, options);
        //result.PlottedImage = plotted;
        //output ??= CreateImageOutputPath(path, predictor.Metadata.Task);
        //  if(Config.SaveImages)
        //await plotted.SaveAsync(output);

        //return result;
    }

    public static async Task<YoloResult<Detection>> DetectAndSaveAsync(this YoloPredictor predictor, object path, string? output = null, YoloConfiguration? configuration = null, DetectionPlottingOptions? options = null)
    {

        // 参数验证
        if (predictor == null) throw new ArgumentNullException(nameof(predictor));
        if (path == null) throw new ArgumentNullException(nameof(path));

        // 统一处理输入源
        var (image, inputPath) = LoadImageFromPath(path);
        if (image == null)
        {
            return null;
            //throw new ArgumentException("无法加载图像，请确保路径有效或传入有效的Image对象", nameof(path));
        }

        // 执行预测
        var result = await predictor.DetectAsync(image, configuration);

        // 绘制结果
        var plotted = await result.PlotImageAsync(image, options);
        result.PlottedImage = plotted;

        var rgbaImage = (Image<Rgba32>)plotted;

        // 赋值给 ProcessedImage
        result.ProcessedImage = rgbaImage;

        // 提取像素数据
        var width = rgbaImage.Width;
        var height = rgbaImage.Height;
        var pixelData = new byte[width * height * 4];
        rgbaImage.CopyPixelDataTo(pixelData);
        result.PixelData = pixelData;


        var boxes = new List<YoloBox>();
        foreach (var detection in result)  // YoloSharpResult 是 IEnumerable<Detection>
        {
            boxes.Add(new YoloBox
            {
                Bounds = detection.Bounds,          // RectangleF 类型
                Label = detection.Name.Name,      // 类别名称
                ClassIndex = detection.Name.Id,   // 类别索引
                Confidence = detection.Confidence // 置信度
            });
        }

       
        result.Boxes = boxes;
        result.Speed = new SpeedResult();

        // 保存图像（仅当输入为文件路径时）
        if (inputPath != null && Config.SaveImages)
        {
            output ??= CreateImageOutputPath(inputPath, predictor.Metadata.Task);
            await plotted.SaveAsync(output);
        }

        return result;
        //using var image = Image.Load(path);

        //var result = await predictor.DetectAsync(image, configuration);

        //using var plotted = await result.PlotImageAsync(image, options);
        //result.PlottedImage = plotted;
        //output ??= CreateImageOutputPath(path, predictor.Metadata.Task);
        //if (Config.SaveImages)
        //    await plotted.SaveAsync(output);

        //return result;
    }


    public static async Task<YoloResult<ObbDetection>> DetectObbAndSaveAsync(this YoloPredictor predictor, object path, string? output = null, YoloConfiguration? configuration = null, DetectionPlottingOptions? options = null)
    {

        // 参数验证
        if (predictor == null) throw new ArgumentNullException(nameof(predictor));
        if (path == null) throw new ArgumentNullException(nameof(path));

        // 统一处理输入源
        var (image, inputPath) = LoadImageFromPath(path);
        if (image == null)
            throw new ArgumentException("无法加载图像，请确保路径有效或传入有效的Image对象", nameof(path));

        // 执行预测
        var result = await predictor.DetectObbAsync(image, configuration);

        // 绘制结果
        var plotted = await result.PlotImageAsync(image, options);
        result.PlottedImage = plotted;


        var rgbaImage = (Image<Rgba32>)plotted;

        // 赋值给 ProcessedImage
        result.ProcessedImage = rgbaImage;

        // 提取像素数据
        var width = rgbaImage.Width;
        var height = rgbaImage.Height;
        var pixelData = new byte[width * height * 4];
        rgbaImage.CopyPixelDataTo(pixelData);
        result.PixelData = pixelData;

        var boxes = new List<YoloBox>();
        foreach (var detection in result)  // YoloSharpResult 是 IEnumerable<Detection>
        {
            boxes.Add(new YoloBox
            {
                Bounds = detection.Bounds,          // RectangleF 类型
                Label = detection.Name.Name,      // 类别名称
                ClassIndex = detection.Name.Id,   // 类别索引
                Confidence = detection.Confidence // 置信度
            });
        }


        result.Boxes = boxes;
        result.Speed = new SpeedResult();


        // 保存图像（仅当输入为文件路径时）
        if (inputPath != null && Config.SaveImages)
        {
            output ??= CreateImageOutputPath(inputPath, predictor.Metadata.Task);
            await plotted.SaveAsync(output);
        }

        return result;

        //using var image = Image.Load(path);

        //var result = await predictor.DetectObbAsync(image, configuration);

        //using var plotted = await result.PlotImageAsync(image, options);
        //result.PlottedImage = plotted;
        //output ??= CreateImageOutputPath(path, predictor.Metadata.Task);

        //if (Config.SaveImages)
        //    await plotted.SaveAsync(output);

        //return result;
    }

    public static async Task<YoloResult<Segmentation>> SegmentAndSaveAsync(this YoloPredictor predictor, object path, string? output = null, YoloConfiguration? configuration = null, SegmentationPlottingOptions? options = null)
    {

        // 参数验证
        if (predictor == null) throw new ArgumentNullException(nameof(predictor));
        if (path == null) throw new ArgumentNullException(nameof(path));

        // 统一处理输入源
        var (image, inputPath) = LoadImageFromPath(path);
        if (image == null)
            throw new ArgumentException("无法加载图像，请确保路径有效或传入有效的Image对象", nameof(path));

        // 执行预测
        var result = await predictor.SegmentAsync(image, configuration);

        // 绘制结果
        var plotted = await result.PlotImageAsync(image, options);
        result.PlottedImage = plotted;

        var rgbaImage = (Image<Rgba32>)plotted;

        // 赋值给 ProcessedImage
        result.ProcessedImage = rgbaImage;

        // 提取像素数据
        var width = rgbaImage.Width;
        var height = rgbaImage.Height;
        var pixelData = new byte[width * height * 4];
        rgbaImage.CopyPixelDataTo(pixelData);
        result.PixelData = pixelData;

        var boxes = new List<YoloBox>();
        foreach (var detection in result)  // YoloSharpResult 是 IEnumerable<Detection>
        {
            boxes.Add(new YoloBox
            {
                Bounds = detection.Bounds,          // RectangleF 类型
                Label = detection.Name.Name,      // 类别名称
                ClassIndex = detection.Name.Id,   // 类别索引
                Confidence = detection.Confidence // 置信度
            });
        }


        result.Boxes = boxes;
        result.Speed = new SpeedResult();


        // 保存图像（仅当输入为文件路径时）
        if (inputPath != null && Config.SaveImages)
        {
            output ??= CreateImageOutputPath(inputPath, predictor.Metadata.Task);
            await plotted.SaveAsync(output);
        }

        return result;


        //using var image = Image.Load(path);

        //var result = await predictor.SegmentAsync(image, configuration);

        //using var plotted = await result.PlotImageAsync(image, options);

        //result.PlottedImage = plotted;
        //result.PlottedImage = plotted;
        //output ??= CreateImageOutputPath(path, predictor.Metadata.Task);

        //if (Config.SaveImages)
        //    await plotted.SaveAsync(output);

        //return result;
    }

    public static async Task<YoloResult<Classification>> ClassifyAndSaveAsync(this YoloPredictor predictor, object path, string? output = null, YoloConfiguration? configuration = null, ClassificationPlottingOptions? options = null)
    {

        // 参数验证
        if (predictor == null) throw new ArgumentNullException(nameof(predictor));
        if (path == null) throw new ArgumentNullException(nameof(path));

        // 统一处理输入源
        var (image, inputPath) = LoadImageFromPath(path);
        if (image == null)
            throw new ArgumentException("无法加载图像，请确保路径有效或传入有效的Image对象", nameof(path));

        // 执行预测
        var result = await predictor.ClassifyAsync(image, configuration);

        // 绘制结果
        var plotted = await result.PlotImageAsync(image, options);
        result.PlottedImage = plotted;

        var boxes = new List<YoloBox>();
        foreach (var detection in result)  // YoloSharpResult 是 IEnumerable<Detection>
        {
            boxes.Add(new YoloBox
            {
               // Bounds = detection.Bounds,          // RectangleF 类型
                Label = detection.Name.Name,      // 类别名称
                ClassIndex = detection.Name.Id,   // 类别索引
                Confidence = detection.Confidence // 置信度
            });
        }


        result.Boxes = boxes;
        result.Speed = new SpeedResult();


        // 保存图像（仅当输入为文件路径时）
        if (inputPath != null && Config.SaveImages)
        {
            output ??= CreateImageOutputPath(inputPath, predictor.Metadata.Task);
            await plotted.SaveAsync(output);
        }

        return result;


        //using var image = Image.Load(path);

        //var result = await predictor.ClassifyAsync(image, configuration);

        //using var plotted = await result.PlotImageAsync(image, options);
        //result.PlottedImage = plotted;
        //output ??= CreateImageOutputPath(path, predictor.Metadata.Task);

        //if (Config.SaveImages)
        //    await plotted.SaveAsync(output);

        //return result;
    }

    #endregion

    #region PredictAndSave

    public static YoloResult PredictAndSave(this YoloPredictor predictor, object path, string? output = null, YoloConfiguration? configuration = null, PlottingOptions? options = null)
    {
        return predictor.Metadata.Task switch
        {
            YoloTask.Pose => PoseAndSave(predictor, path, output, configuration, options as PosePlottingOptions),

            YoloTask.Detect => DetectAndSave(predictor, path, output, configuration, options as DetectionPlottingOptions),
            YoloTask.Obb => DetectObbAndSave(predictor, path, output, configuration, options as DetectionPlottingOptions),
            YoloTask.Segment => SegmentAndSave(predictor, path, output, configuration, options as SegmentationPlottingOptions),
            YoloTask.Classify => ClassifyAndSave(predictor, path, output, configuration, options as ClassificationPlottingOptions),
            _ => throw new NotSupportedException("Unsupported YOLO task")
        };
    }

    public static async Task<YoloResult> PredictAndSaveAsync(this YoloPredictor predictor, object path, string? output = null, YoloConfiguration? configuration = null, PlottingOptions? options = null)
    {
        return predictor.Metadata.Task switch
        {
            YoloTask.Pose =>

                await PoseAndSaveAsync(predictor, path, output, configuration, options as PosePlottingOptions),


            YoloTask.Detect =>
            await DetectAndSaveAsync(predictor, path, output, configuration, options as DetectionPlottingOptions),
            YoloTask.Obb =>
            await DetectObbAndSaveAsync(predictor, path, output, configuration, options as DetectionPlottingOptions),
            YoloTask.Segment =>
            await SegmentAndSaveAsync(predictor, path, output, configuration, options as SegmentationPlottingOptions),
            YoloTask.Classify =>
            await ClassifyAndSaveAsync(predictor, path, output, configuration, options as ClassificationPlottingOptions),



            _ => throw new NotSupportedException("Unsupported YOLO task")
        };
    }

    #endregion

    private static string CreateImageOutputPath(string path, YoloTask task)
    {
        var baseDirectory = Path.GetDirectoryName(path) ?? Environment.CurrentDirectory;

        var plotDirectory = Path.Combine(baseDirectory, task.ToString().ToLower());

        if (Directory.Exists(plotDirectory) == false)
        {
            Directory.CreateDirectory(plotDirectory);
        }

        var extn = Path.GetExtension(path);
        var name = Path.GetFileNameWithoutExtension(path);

        var index = 0;

        while (true)
        {
            var filename = index == 0 ? $"{name}{extn}" : $"{name}_{index}{extn}";
            var fullpath = Path.Combine(plotDirectory, filename);

            if (File.Exists(fullpath))
            {
                index++;
            }
            else
            {
                return fullpath;
            }
        }
    }
}