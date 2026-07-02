using System;
using System.Linq;
using Compunet.YoloSharp.Data;

namespace Compunet.YoloSharp.Extensions
{
    public static class DetectionLoggingExtensions
    {
        public static void LogDetections(this Detection[] detections, float minConfidence = 0f)
        {
            if (detections == null)
            {
                Console.WriteLine("Detections: null");
                return;
            }

            var filtered = detections.Where(d => d.Confidence >= minConfidence).ToArray();
            Console.WriteLine($"Detections count (>= {minConfidence}): {filtered.Length}");

            var counts = filtered.GroupBy(d => d.Name).ToDictionary(g => g.Key, g => g.Count());
            if (counts.Count == 0)
            {
                Console.WriteLine("  (no objects detected)");
            }
            else
            {
                foreach (var kvp in counts.OrderByDescending(k => k.Value))
                {
                    Console.WriteLine($"  {kvp.Key}: {kvp.Value}");
                }
            }

            for (var i = 0; i < filtered.Length; i++)
            {
                var d = filtered[i];
                var b = d.Bounds;
                Console.WriteLine($"  [{i}] {d.Name} conf={d.Confidence:F3} box=({b.X:F1},{b.Y:F1}) {b.Width:F1}x{b.Height:F1}");
            }
        }
    }
}
