using System;
using System.Collections.Generic;
using System.Linq;

namespace YoloObjectDetection
{
    public class TrackedObject
    {
        public int Id { get; set; }
        public string Label { get; set; } = string.Empty;
        public float Confidence { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Width { get; set; }
        public float Height { get; set; }

        // Velocity information needed for Kalman filter prediction
        public float Vx { get; set; } = 0;
        public float Vy { get; set; } = 0;
    }

    internal class InternalTrack
    {
        public int Id { get; set; }
        public TrackedObject Object { get; set; } = new TrackedObject();
        public int LostCount { get; set; } = 0;
        public bool IsActive => LostCount <= MaxLostFrames;

        // Kalman filter related
        public float PredictedX { get; set; }
        public float PredictedY { get; set; }
        public float PredictedWidth { get; set; }
        public float PredictedHeight { get; set; }

        public const int MaxLostFrames = 30;

        public void Predict()
        {
            // Simple constant velocity prediction: position += velocity    
            PredictedX = Object.X + Object.Vx;
            PredictedY = Object.Y + Object.Vy;
            PredictedWidth = Object.Width;
            PredictedHeight = Object.Height;
        }

        public void Update(TrackedObject detection)
        {
            // Calculate velocity (for next frame prediction)
            Object.Vx = detection.X - Object.X;
            Object.Vy = detection.Y - Object.Y;

            // Update position
            Object.X = detection.X;
            Object.Y = detection.Y;
            Object.Width = detection.Width;
            Object.Height = detection.Height;
            Object.Confidence = detection.Confidence;
            Object.Label = detection.Label;

            // Keep ID consistent
            detection.Id = Id;
            Object.Id = Id;
        }
    }

    public class ByteTrackTracker
    {
        private int _nextId = 1;
        private readonly List<InternalTrack> _tracks = new List<InternalTrack>();

        // Configurable parameters
        private readonly float _highIouThreshold = 0.5f;   // First round high IoU threshold
        private readonly float _lowIouThreshold = 0.1f;    // Second round low IoU threshold
        private readonly int _maxLostFrames = 30;           // Maximum lost frames
        private readonly bool _useKalmanPredict = true;     // Whether to use motion prediction

        /// <summary>
        /// 更新跟踪器
        /// </summary>
        /// <param name="detections">当前帧的YOLO检测结果</param>
        /// <returns>带ID的跟踪结果</returns>
        public IReadOnlyList<TrackedObject> Update(IEnumerable<TrackedObject> detections)
        {
            var dets = detections.ToList();
            var used = new bool[dets.Count];

            // 1. Predict motion for all existing tracks
            if (_useKalmanPredict)
            {
                foreach (var track in _tracks)
                {
                    track.Predict();
                }
            }

            // 2. Get active tracks
            var activeTracks = _tracks.Where(t => t.IsActive).ToList();

            // 3. First round matching: high confidence boxes with high IoU threshold
            FirstRoundMatch(activeTracks, dets, used);

            // 4. Second round matching: low confidence boxes with low IoU threshold (core of ByteTrack)
            SecondRoundMatch(activeTracks, dets, used);

            // 5. Create new tracks (for unmatched detections)
            CreateNewTracks(dets, used);

            // 6. Increment lost count for unmatched tracks
            foreach (var track in _tracks)
            {
                if (!IsTrackMatchedInThisFrame(track, dets, used))
                {
                    track.LostCount++;
                }
            }

            // 7. Remove tracks that have been lost for too long
            _tracks.RemoveAll(t => t.LostCount > _maxLostFrames * 2);

            // 8. Return active tracks
            return _tracks.Where(t => t.IsActive).Select(t => t.Object).ToList();
        }

        /// <summary>
        /// First round matching: high confidence boxes with high IoU threshold
        /// </summary>
        private void FirstRoundMatch(List<InternalTrack> tracks, List<TrackedObject> dets, bool[] used)
        {
            foreach (var track in tracks)
            {
                var bestIdx = -1;
                var bestIou = 0.0f;

                for (int i = 0; i < dets.Count; i++)
                {
                    if (used[i]) continue;
                    if (dets[i].Confidence < 0.5f) continue; // Only match high confidence boxes

                    var iou = CalculateIou(track, dets[i]);
                    if (iou > bestIou && iou > _highIouThreshold)
                    {
                        bestIou = iou;
                        bestIdx = i;
                    }
                }

                if (bestIdx >= 0)
                {
                    track.Update(dets[bestIdx]);
                    used[bestIdx] = true;
                    track.LostCount = 0;
                }
            }
        }

        /// <summary>
        /// Second round matching: low confidence boxes with low IoU threshold (used to recover occluded targets)
        /// </summary>
        private void SecondRoundMatch(List<InternalTrack> tracks, List<TrackedObject> dets, bool[] used)
        {
            // Only process tracks that were not matched in the first round
            var unmatchedTracks = tracks.Where(t => !IsTrackMatched(t, dets, used)).ToList();

            foreach (var track in unmatchedTracks)
            {
                var bestIdx = -1;
                var bestIou = 0.0f;

                for (int i = 0; i < dets.Count; i++)
                {
                    if (used[i]) continue;

                    // Low confidence boxes also participate in matching
                    var iou = CalculateIou(track, dets[i]);
                    if (iou > bestIou && iou > _lowIouThreshold)
                    {
                        bestIou = iou;
                        bestIdx = i;
                    }
                }

                if (bestIdx >= 0)
                {
                    track.Update(dets[bestIdx]);
                    used[bestIdx] = true;
                    track.LostCount = 0;
                }
            }
        }

        /// <summary>
        /// Create new tracks for unmatched detections
        /// </summary>
        private void CreateNewTracks(List<TrackedObject> dets, bool[] used)
        {
            for (int i = 0; i < dets.Count; i++)
            {
                if (used[i]) continue;

                var newTrack = new InternalTrack
                {
                    Id = _nextId++,
                    Object = new TrackedObject
                    {
                        Id = _nextId - 1,
                        X = dets[i].X,
                        Y = dets[i].Y,
                        Width = dets[i].Width,
                        Height = dets[i].Height,
                        Confidence = dets[i].Confidence,
                        Label = dets[i].Label
                    },
                    LostCount = 0
                };

                // Initialize predicted position
                newTrack.PredictedX = newTrack.Object.X;
                newTrack.PredictedY = newTrack.Object.Y;
                newTrack.PredictedWidth = newTrack.Object.Width;
                newTrack.PredictedHeight = newTrack.Object.Height;

                _tracks.Add(newTrack);
            }
        }

        /// <summary>
        /// Calculate IoU (supports motion prediction)
        /// </summary>
        private float CalculateIou(InternalTrack track, TrackedObject detection)
        {
            float trackX, trackY, trackW, trackH;

            if (_useKalmanPredict && track.LostCount > 0)
            {
                // If the track was lost, use the predicted position for matching
                trackX = track.PredictedX;
                trackY = track.PredictedY;
                trackW = track.PredictedWidth;
                trackH = track.PredictedHeight;
            }
            else
            {
                trackX = track.Object.X;
                trackY = track.Object.Y;
                trackW = track.Object.Width;
                trackH = track.Object.Height;
            }

            var ax1 = trackX;
            var ay1 = trackY;
            var ax2 = trackX + trackW;
            var ay2 = trackY + trackH;

            var bx1 = detection.X;
            var by1 = detection.Y;
            var bx2 = detection.X + detection.Width;
            var by2 = detection.Y + detection.Height;

            var interX1 = Math.Max(ax1, bx1);
            var interY1 = Math.Max(ay1, by1);
            var interX2 = Math.Min(ax2, bx2);
            var interY2 = Math.Min(ay2, by2);

            var interW = Math.Max(0, interX2 - interX1);
            var interH = Math.Max(0, interY2 - interY1);

            var interArea = interW * interH;
            var areaA = trackW * trackH;
            var areaB = detection.Width * detection.Height;
            var union = areaA + areaB - interArea;

            if (union <= 0) return 0;
            return interArea / union;
        }

        /// <summary>
        /// Determine if the track was matched in the current frame
        /// </summary>
        private bool IsTrackMatched(InternalTrack track, List<TrackedObject> dets, bool[] used)
        {
            // Simple implementation: check if the track's ID has a match in the used detections
            // Here we simplify by checking if LostCount was just reset
            return track.LostCount == 0 && _tracks.Contains(track);
        }

        /// <summary>
        /// More precise matching determination
        /// </summary>
        private bool IsTrackMatchedInThisFrame(InternalTrack track, List<TrackedObject> dets, bool[] used)
        {
            // Check if any detection box has used this track's ID
            foreach (var det in dets)
            {
                if (det.Id == track.Id)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Reset the tracker (called when switching videos)
        /// </summary>
        public void Reset()
        {
            _tracks.Clear();
            _nextId = 1;
        }

        /// <summary>
        /// Get the number of currently tracked objects
        /// </summary>
        public int TrackCount => _tracks.Count(t => t.IsActive);
    }
}