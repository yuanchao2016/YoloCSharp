using System;

namespace Compunet.YoloSharp;

public class YoloPredictorOptions
{
    public static YoloPredictorOptions Default { get; } = new();

#if USE_CUDA_DEFAULT
    public bool UseCuda { get; init; } = true;
#else
    public bool UseCuda { get; init; }
#endif

    public bool UseTensorRT { get; init; }
    public int CudaDeviceId { get; init; }

    public SessionOptions? SessionOptions { get; init; }

    public YoloConfiguration? Configuration { get; init; }

    internal InferenceSession CreateSession(string path)
    {
        var sessionOptions = GetSessionOptions();
        
        if (sessionOptions != null)
        {
            return new InferenceSession(path, sessionOptions);
        }

        return new InferenceSession(path);
    }

    internal InferenceSession CreateSession(byte[] model)
    {
        var sessionOptions = GetSessionOptions();

        if (sessionOptions != null)
        {
            return new InferenceSession(model, sessionOptions);
        }

        return new InferenceSession(model);
    }

    private SessionOptions? GetSessionOptions()
    {
        if (UseCuda)
        {
            if (SessionOptions is not null)
                throw new InvalidOperationException("'UseCuda' and 'SessionOptions' cannot be used together");

            // 尝试创建并附加 CUDA 提供器；若失败则回退到 null（CPU）
            try
            {
                var so = new SessionOptions();
                // 典型 API：so.AppendExecutionProvider_CUDA(CudaDeviceId);
                // 或者调用你项目中定义的封装方法
              //  CudaDeviceId = 1;
                so.AppendExecutionProvider_CUDA(0);
                return so;
            }
            catch (Microsoft.ML.OnnxRuntime.OnnxRuntimeException ex)
            {
                // 输出完整异常以便诊断（例如缺少本机 CUDA 提供器 DLL、CUDA 运行时或驱动不匹配等）
                Console.Error.WriteLine("Failed to append CUDA execution provider: " + ex.ToString());

                // 回退到 CPU: 返回 null 表示创建 InferenceSession 时不传入 SessionOptions
                return null;
            }
        }

        // 如果用户未提供 SessionOptions，则为 CPU 提供默认的优化选项以提升性能
        if (SessionOptions is null)
        {
            var so = new SessionOptions();
            // 启用所有图优化
            so.GraphOptimizationLevel = GraphOptimizationLevel.ORT_ENABLE_ALL;
            // 并行执行模式可能在多核 CPU 上更快
            so.ExecutionMode = ExecutionMode.ORT_PARALLEL;
            // 通常把 IntraOp 设置为处理器逻辑核心数，InterOp 设置为 1
            try
            {
                so.IntraOpNumThreads = Math.Max(1, Environment.ProcessorCount);
                so.InterOpNumThreads = 1;
            }
            catch { }

            return so;
        }

        return SessionOptions;
    }
}
