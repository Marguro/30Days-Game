using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShapeDrawing
{
    public enum DrawingState
    {
        Idle,
        Drawing,
        TryAgain,
        ShapeDone,
        Finished
    }

    /// <summary>
    /// Lets the player draw shapes along a guide, and scores them. Any minigame can use it:
    /// it only gives a score, and the minigame decides what the score means.
    /// A round is a few shapes, drawn one after another. Each shape is drawn in one line:
    /// letting go before it is right clears the line, and the player tries that shape again.
    /// Call Begin() to start a round, and listen to DrawingFinished to get the score.
    /// </summary>
    public class ShapeDrawer : MonoBehaviour
    {
        [Header("Shapes")]
        [Tooltip("The patterns a round can pick from. One asset per pattern.")]
        [SerializeField] private List<ShapePattern> patterns = new List<ShapePattern>();

        [Tooltip("Fewest shapes in a round.")]
        [SerializeField, Min(1)] private int minShapes = 2;

        [Tooltip("Most shapes in a round. A round never has the same pattern twice.")]
        [SerializeField, Min(1)] private int maxShapes = 3;

        [Tooltip("Seconds to show a finished shape before the next one appears.")]
        [SerializeField, Min(0f)] private float nextShapeDelay = 0.8f;

        [Tooltip("Seconds to show a wrong shape before its line is removed. Pressing again skips the wait.")]
        [SerializeField, Min(0f)] private float tryAgainDelay = 1.2f;

        [Header("Parts of the prefab")]
        [SerializeField] private PathVisual pathVisual;
        [SerializeField] private PointerInput pointerInput;
        [SerializeField] private StrokeVisual strokeVisual;

        private readonly List<ShapePattern> roundPatterns = new List<ShapePattern>();
        private readonly List<ShapeAttempt> attempts = new List<ShapeAttempt>();

        private bool isDrawing;
        private float delayLeft;
        private int usedVersion;
        private int wrongTries;

        /// <summary>Happens once, when every shape is done. Gives the score, 0 to 100.</summary>
        public event Action<int> DrawingFinished;

        /// <summary>Happens when a pattern is changed in the Inspector after the round, which changes the score.</summary>
        public event Action<int> ScoreChanged;

        public DrawingState State { get; private set; } = DrawingState.Idle;

        /// <summary>The shapes played this round, with their scores. The last one is the current shape.</summary>
        public IReadOnlyList<ShapeAttempt> Attempts => attempts;
        public ShapeAttempt Current => attempts.Count > 0 ? attempts[attempts.Count - 1] : null;

        /// <summary>Which shape the player is on, starting at 1.</summary>
        public int ShapeNumber => attempts.Count;
        public int ShapeCount => roundPatterns.Count;

        /// <summary>0 to 1 for the whole round.</summary>
        public float Progress { get; private set; }

        /// <summary>0 to 100: the average of all shapes. Ready once State is Finished.</summary>
        public int Score { get; private set; }

        public bool HasTimeLimit => Current != null && Current.Pattern.timeLimit > 0f;

        /// <summary>Seconds left for the current shape.</summary>
        public float TimeLeft { get; private set; }

        private void OnValidate()
        {
            maxShapes = Mathf.Max(maxShapes, minShapes);
        }

        private void OnEnable()
        {
            pointerInput.Pressed += StartLine;
            pointerInput.Dragged += AddPoint;
            pointerInput.Released += StopLine;
        }

        private void OnDisable()
        {
            pointerInput.Pressed -= StartLine;
            pointerInput.Dragged -= AddPoint;
            pointerInput.Released -= StopLine;
        }

        private void Start()
        {
            // Another script may have called Begin() already.
            if (State == DrawingState.Idle)
                Clear();
        }

        private void Update()
        {
            switch (State)
            {
                case DrawingState.Drawing:
                    UpdateDrawing();
                    break;

                case DrawingState.TryAgain:
                    delayLeft -= Time.deltaTime;
                    if (delayLeft <= 0f)
                        RestartShape();
                    break;

                case DrawingState.ShapeDone:
                    delayLeft -= Time.deltaTime;
                    // Never move on while the player is still holding.
                    if (delayLeft <= 0f && !pointerInput.IsPressed)
                        GoToNextShape();
                    break;

                case DrawingState.Finished:
                    // Changing a pattern now shows what the round would have scored.
                    if (usedVersion != GetVersion())
                    {
                        CalculateScore();
                        ScoreChanged?.Invoke(Score);
                    }
                    break;
            }
        }

        private void UpdateDrawing()
        {
            // Changing the pattern while playing restarts this shape with the new values.
            if (usedVersion != GetVersion())
            {
                TimeLeft = Current.Pattern.timeLimit;
                RestartShape();
                return;
            }

            // The clock stops once the end is reached. The player can keep drawing until they let go.
            if (HasTimeLimit && !Current.Progress.IsComplete)
            {
                TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);
                if (TimeLeft <= 0f)
                    FinishShape();
            }
        }

        /// <summary>Starts a round with random shapes from the Patterns list. False if there are none.</summary>
        public bool Begin()
        {
            return Begin(ShapePicker.Pick(patterns, minShapes, maxShapes));
        }

        /// <summary>Starts a round with exactly these shapes, in this order. False if the list is empty.</summary>
        public bool Begin(IReadOnlyList<ShapePattern> shapes)
        {
            if (shapes.Count == 0)
            {
                Debug.LogWarning("Shape Drawing: there are no patterns to play. Add some to the Patterns list.", this);
                return false;
            }

            roundPatterns.Clear();
            roundPatterns.AddRange(shapes);
            attempts.Clear();
            Score = 0;

            StartShape(roundPatterns[0]);
            return true;
        }

        /// <summary>Removes the guide and the line, so nothing is shown.</summary>
        public void Clear()
        {
            isDrawing = false;
            roundPatterns.Clear();
            attempts.Clear();
            Score = 0;
            Progress = 0f;

            strokeVisual.Clear();
            pathVisual.Hide();
            State = DrawingState.Idle;
        }

        private void StartShape(ShapePattern pattern)
        {
            wrongTries = 0;
            attempts.Add(new ShapeAttempt(pattern));
            TimeLeft = pattern.timeLimit;
            ShowShape();
        }

        // Same shape again with the line removed. The time limit keeps counting from where it was.
        private void RestartShape()
        {
            attempts[attempts.Count - 1] = new ShapeAttempt(Current.Pattern, wrongTries);
            ShowShape();
        }

        private void ShowShape()
        {
            isDrawing = false;
            usedVersion = GetVersion();

            strokeVisual.Clear();
            pathVisual.Show(Current.Path, Current.Pattern.dotCount);

            State = DrawingState.Drawing;
            UpdateProgress();
        }

        private void FinishShape()
        {
            isDrawing = false;
            Current.CalculateScore();

            delayLeft = nextShapeDelay;
            State = DrawingState.ShapeDone;
            UpdateProgress();
        }

        private void GoToNextShape()
        {
            if (attempts.Count < roundPatterns.Count)
            {
                StartShape(roundPatterns[attempts.Count]);
                return;
            }

            CalculateScore();
            State = DrawingState.Finished;
            DrawingFinished?.Invoke(Score);
        }

        private void CalculateScore()
        {
            usedVersion = GetVersion();

            float totalScore = 0f;
            foreach (ShapeAttempt attempt in attempts)
            {
                attempt.CalculateScore();
                totalScore += attempt.Score;
            }

            Score = Mathf.RoundToInt(totalScore / attempts.Count);
        }

        private void UpdateProgress()
        {
            // A finished shape counts as a full step, even if its time ran out.
            float current = State == DrawingState.ShapeDone ? 1f : Current.Progress.Value;
            Progress = (attempts.Count - 1 + current) / roundPatterns.Count;
        }

        // Goes up when any pattern in this round is changed in the Inspector.
        private int GetVersion()
        {
            int version = 0;
            foreach (ShapeAttempt attempt in attempts)
                version += attempt.Pattern.Version;

            return version;
        }

        private void StartLine(Vector2 point)
        {
            // Pressing while the "try again" message shows starts the new try right away.
            if (State == DrawingState.TryAgain)
                RestartShape();

            if (State != DrawingState.Drawing)
                return;

            isDrawing = true;
            Current.Progress.StartLine();
            strokeVisual.StartLine();
            AddPoint(point);
        }

        private void AddPoint(Vector2 point)
        {
            if (!isDrawing)
                return;

            Current.AddPoint(point);
            strokeVisual.AddPoint(point);
            pathVisual.MoveArrow(Current.Path, Current.Progress.Value);
            UpdateProgress();
        }

        // Every shape has to be drawn in one line, so the whole line is judged when the player lets go.
        private void StopLine()
        {
            if (!isDrawing)
                return;

            isDrawing = false;

            // A tap is probably a mistake, so just clear it without a message.
            if (Current.IsOnlyTap)
            {
                RestartShape();
                return;
            }

            Current.CalculateScore();
            if (Current.IsCorrect)
            {
                FinishShape();
                return;
            }

            wrongTries++;
            delayLeft = tryAgainDelay;
            State = DrawingState.TryAgain;
        }

        // Draws every pattern in the Scene view, so you can see them without pressing Play.
        private void OnDrawGizmos()
        {
            if (Application.isPlaying)
                return;

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.white;

            foreach (ShapePattern pattern in patterns)
            {
                if (pattern == null)
                    continue;

                ShapePath preview = ShapePath.Create(pattern);
                const int lines = 60;
                for (int i = 0; i < lines; i++)
                    Gizmos.DrawLine(preview.GetPoint((float)i / lines), preview.GetPoint((i + 1f) / lines));
            }
        }
    }
}
