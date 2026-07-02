namespace Compunet.YoloSharp.Data;

public class YoloResult<TPrediction>(TPrediction[] predictions) : YoloResult, IEnumerable<TPrediction>, IDisposable where TPrediction : IYoloPrediction<TPrediction>
{
    public TPrediction this[int index] => predictions[index];

    public int Count => predictions.Length;

    public override string ToString() => TPrediction.Describe(predictions);

    #region Enumerator

    public IEnumerator<TPrediction> GetEnumerator()
    {
        foreach (var item in predictions)
        {
            yield return item;
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();


    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
    // 添加释放标志
    private bool _disposed;
    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                // 释放旧属性
                PlottedImage?.Dispose();
                PlottedImage = null;

                // ✅ 释放新添加的 ProcessedImage (ImageSharp)
                ProcessedImage?.Dispose();
                ProcessedImage = null;

                // PixelData 是托管数组，无需释放，设为 null 帮助 GC
                PixelData = null;

                // 如果有其他资源，也在这里释放
                // 例如：predictions 如果是需要释放的对象
                // if (predictions is IDisposable disposable)
                // {
                //     foreach (var item in predictions)
                //     {
                //         (item as IDisposable)?.Dispose();
                //     }
                // }
            }
            _disposed = true;
        }
    }

    #endregion
}