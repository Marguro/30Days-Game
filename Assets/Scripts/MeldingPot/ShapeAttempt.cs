using System.Collections.Generic;
using UnityEngine;

namespace MeldingPot
{
    /// <summary>
    /// The player's try at one shape: which pattern it was, what they drew, and how it scored.
    /// A round has one of these for every shape. Plain C#.
    /// </summary>
    public class ShapeAttempt
    {
        // Everything the player drew for this shape, in order.
        private readonly List<Vector2> stroke = new List<Vector2>();

        public ShapeAttempt(MeldingPotSettings pattern, int wrongTries = 0)
        {
            Pattern = pattern;
            WrongTries = wrongTries;
            Path = MeldPath.Create(pattern);
            Progress = new MeldProgress(Path, pattern.followDistance);
        }

        public MeldingPotSettings Pattern { get; }
        public MeldPath Path { get; }
        public MeldProgress Progress { get; }

        /// <summary>0 to 1: how closely the player followed the guide.</summary>
        public float Accuracy { get; private set; }

        /// <summary>How many times the player got this shape wrong before this try.</summary>
        public int WrongTries { get; }

        /// <summary>0 to 100: how good this drawing is by itself.</summary>
        public int DrawingScore { get; private set; }

        /// <summary>0 to 100: the drawing's score, minus the points lost for wrong tries.</summary>
        public int Score { get; private set; }

        /// <summary>True when the whole shape is drawn, and drawn well enough. Call CalculateScore first.</summary>
        public bool IsCorrect => Progress.IsComplete && DrawingScore >= Pattern.passScore;

        /// <summary>True when the player only tapped, without drawing a line.</summary>
        public bool IsOnlyTap => stroke.Count <= 1;

        public void AddPoint(Vector2 point)
        {
            stroke.Add(point);
            Progress.AddPoint(point);
        }

        public void CalculateScore()
        {
            Accuracy = TraceScorer.GetAccuracy(stroke, Path, Pattern.fullScoreDistance, Pattern.noScoreDistance);
            DrawingScore = TraceScorer.GetScore(Accuracy, Progress.Coverage);
            Score = Mathf.Max(0, DrawingScore - WrongTries * Pattern.wrongTryPenalty);
        }
    }
}
