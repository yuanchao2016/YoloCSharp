using System;
using System.Linq;
using System.Windows.Forms;
using Compunet.YoloSharp.Data;

namespace Compunet.YoloSharp.Extensions
{
    public static class DetectionWinFormsExtensions
    {
        public static void PopulateDetectionsListBox(this Detection[] detections, ListBox listBox, float minConfidence = 0f)
        {
            if (listBox == null) throw new ArgumentNullException(nameof(listBox));

            void Action()
            {
                listBox.Items.Clear();
                if (detections == null || detections.Length == 0)
                {
                    listBox.Items.Add("(no detections)");
                    return;
                }

                var filtered = detections.Where(d => d.Confidence >= minConfidence).ToArray();
                listBox.Items.Add($"Detections (>= {minConfidence:F2}): {filtered.Length}");

                var counts = filtered.GroupBy(d => d.Name).ToDictionary(g => g.Key, g => g.Count());
                foreach (var kvp in counts.OrderByDescending(k => k.Value))
                {
                    listBox.Items.Add($"{kvp.Key}: {kvp.Value}");
                }

                listBox.Items.Add("---- Details ----");
                for (var i = 0; i < filtered.Length; i++)
                {
                    var d = filtered[i];
                    var b = d.Bounds;
                    listBox.Items.Add($"[{i}] {d.Name} conf={d.Confidence:F3} box=({b.X:F1},{b.Y:F1}) {b.Width:F1}x{b.Height:F1}");
                }
            }

            if (listBox.InvokeRequired)
            {
                listBox.Invoke((Action)Action);
            }
            else
            {
                Action();
            }
        }
    }
}
