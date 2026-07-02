using System;

namespace YoloObjectDetection.Data
{
    public class Record
    {
        public string Name { get; set; }
        public double Similarity { get; set; }
        public string Position { get; set; }
        public DateTime RecognizeTime { get; set; }
        public string OriginalFileName { get; set; }
        // ImagePath is the full path to the cropped object image stored on disk
        public string ImagePath { get; set; }
    }
}
