using System.Windows.Forms;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using Compunet.YoloSharp.Predictor;
using Compunet.YoloSharp.Data;

namespace Compunet.YoloSharp.Extensions
{
    public static class PredictionWinFormsExtensions
    {
        // Call predictor.Detect and populate results to ListBox, then return YoloResult<Detection>
        public static YoloResult<Detection> DetectAndPopulate(this YoloPredictor predictor, Image<Rgb24> image, ListBox listBox, YoloConfiguration? configuration = null, float minConfidence = 0f)
        {
            var res = predictor.Detect(image, configuration);

            // Populate the ListBox with detections (thread-safe)
            res.Result.PopulateDetectionsListBox(listBox, minConfidence);

            return res;
        }
    }
}
