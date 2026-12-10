using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace MeldingPot
{
    public enum MeldState
    {
        Ready,
        Melding,
        TryAgain,
        ShapeDone,
        Finished
    }

    /// <summary>
    /// Runs the minigame and tells the other scripts what to do.
    /// A round is a few random shapes, drawn one after another. Each shape is drawn in one line:
    /// letting go before it is right clears the line, and the player tries that shape again.
    /// Call Begin() to start a round, and listen to Finished to get the food.
    /// </summary>
    public class MeldingPotMinigame : MonoBehaviour
    {
        [Header("Shapes")]
        [Tooltip("The patterns a round can pick from. One asset per pattern.")]
        [SerializeField] private List<MeldingPotSettings> patterns = new List<MeldingPotSettings>();

        [Tooltip("Fewest shapes in a round.")]
        [SerializeField, Min(1)] private int minShapes = 2;

        [Tooltip("Most shapes in a round. A round never has the same pattern twice.")]
        [SerializeField, Min(1)] private int maxShapes = 3;

        [Tooltip("Seconds to show a finished shape before the next one appears.")]
        [SerializeField, Min(0f)] private float nextShapeDelay = 0.8f;

        [Tooltip("Seconds to show a wrong shape before its line is removed. Pressing again skips the wait.")]
        [SerializeField, Min(0f)] private float tryAgainDelay = 1.2f;

        [Header("Food")]
        [Tooltip("How much food a perfect round gives. A recipe can set this from code later.")]
        [SerializeField, Min(0)] private int potYield = 4;

        [Tooltip("How much of the Pot Yield each score gives. A score below every tier gives nothing.")]
        [SerializeField] private List<ScoreTier> scoreTiers = new List<ScoreTier>
        {
            new ScoreTier("Perfect", 85, 100),
            new ScoreTier("Good", 60, 75),
            new ScoreTier("Okay", 30, 50),
            new ScoreTier("Poor", 0, 25)
        };

        [Header("Testing")]
        [Tooltip("The score used by Test Result. Right-click this component's title and choose Test Result.")]
        [SerializeField, Range(0, 100)] private int testScore = 70;

        [Tooltip("Start a round as soon as the scene plays, without pressing the start button.")]
        [SerializeField] private bool startAutomatically;

        [Header("Parts of the prefab")]
        [SerializeField] private PathVisual pathVisual;
        [SerializeField] private PointerInput pointerInput;
        [SerializeField] private StrokeVisual strokeVisual;

        private readonly List<MeldingPotSettings> roundPatterns = new List<MeldingPotSettings>();
        private readonly List<ShapeAttempt> attempts = new List<ShapeAttempt>();

        private bool isDrawing;
        private float delayLeft;
        private int usedVersion;
        private int wrongTries;
        private bool foodSettingsChanged;

        /// <summary>Happens once at the end of every round, with the food the player gets.</summary>
        public event Action<MeldResult> Finished;

        public MeldState State { get; private set; } = MeldState.Ready;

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

        /// <summary>0 to 1: the average accuracy of all shapes. Wrong tries don't change it. Ready once State is Finished.</summary>
        public float Accuracy { get; private set; }

        /// <summary>The food from the last round. Null until a round has finished.</summary>
        public MeldResult Result { get; private set; }

        /// <summary>How much food a perfect round gives. Set it before the round ends.</summary>
        public int PotYield
        {
            get => potYield;
            set => potYield = Mathf.Max(0, value);
        }

        public bool HasTimeLimit => Current != null && Current.Pattern.timeLimit > 0f;

        /// <summary>Seconds left for the current shape.</summary>
        public float TimeLeft { get; private set; }

        private void OnValidate()
        {
            maxShapes = Mathf.Max(maxShapes, minShapes);
            foodSettingsChanged = true;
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
            if (State != MeldState.Ready)
                return;

            if (startAutomatically)
                Begin();
            else
                pathVisual.Hide();
        }

        private void Update()
        {
            switch (State)
            {
                case MeldState.Melding:
                    UpdateMelding();
                    break;

                case MeldState.TryAgain:
                    delayLeft -= Time.deltaTime;
                    if (delayLeft <= 0f)
                        RestartShape();
                    break;

                case MeldState.ShapeDone:
                    delayLeft -= Time.deltaTime;
                    if (delayLeft <= 0f)
                        GoToNextShape();
                    break;

                case MeldState.Finished:
                    // Changing the score or food settings now shows what the round would have given.
                    // This doesn't raise Finished again, so nobody gets the food twice.
                    if (usedVersion != GetVersion() || foodSettingsChanged)
                        CalculateResult();
                    break;
            }
        }

        private void UpdateMelding()
        {
            // Changing the pattern while playing restarts this shape with the new values.
            if (usedVersion != GetVersion())
            {
                TimeLeft = Current.Pattern.timeLimit;
                RestartShape();
                return;
            }

            if (HasTimeLimit)
            {
                TimeLeft = Mathf.Max(0f, TimeLeft - Time.deltaTime);
                if (TimeLeft <= 0f)
                    FinishShape();
            }
        }

        /// <summary>Starts a round with random shapes from the Patterns list.</summary>
        public void Begin()
        {
            Begin(PickRandomPatterns());
        }

        /// <summary>Starts a round with exactly these shapes, in this order. For example, chosen by a recipe.</summary>
        public void Begin(IReadOnlyList<MeldingPotSettings> shapes)
        {
            if (shapes.Count == 0)
            {
                Debug.LogWarning("Melding Pot: there are no patterns to play. Add some to the Patterns list.", this);
                return;
            }

            roundPatterns.Clear();
            roundPatterns.AddRange(shapes);
            attempts.Clear();
            Score = 0;
            Accuracy = 0f;
            Result = null;

            StartShape(roundPatterns[0]);
        }

        private List<MeldingPotSettings> PickRandomPatterns()
        {
            // Like drawing cards: take a random one out each time, so none comes up twice.
            var deck = new List<MeldingPotSettings>(patterns);
            deck.RemoveAll(pattern => pattern == null); // ignore empty slots in the Inspector

            var picked = new List<MeldingPotSettings>();
            int count = Mathf.Min(Random.Range(minShapes, maxShapes + 1), deck.Count);

            while (picked.Count < count)
            {
                int index = Random.Range(0, deck.Count);
                picked.Add(deck[index]);
                deck.RemoveAt(index);
            }

            return picked;
        }

        private void StartShape(MeldingPotSettings pattern)
        {
            wrongTries = 0;
            attempts.Add(new ShapeAttempt(pattern));
            TimeLeft = pattern.timeLimit;
            ShowShape();
        }

        // Same shape again with a clean pot. The time limit keeps counting from where it was.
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

            State = MeldState.Melding;
            UpdateProgress();
        }

        private void FinishShape()
        {
            isDrawing = false;
            Current.CalculateScore();

            delayLeft = nextShapeDelay;
            State = MeldState.ShapeDone;
            UpdateProgress();
        }

        private void GoToNextShape()
        {
            if (attempts.Count < roundPatterns.Count)
            {
                StartShape(roundPatterns[attempts.Count]);
                return;
            }

            CalculateResult();
            State = MeldState.Finished;
            Finished?.Invoke(Result);
        }

        private void CalculateResult()
        {
            usedVersion = GetVersion();
            foodSettingsChanged = false;

            float totalScore = 0f;
            float totalAccuracy = 0f;
            foreach (ShapeAttempt attempt in attempts)
            {
                attempt.CalculateScore();
                totalScore += attempt.Score;
                totalAccuracy += attempt.Accuracy;
            }

            Score = Mathf.RoundToInt(totalScore / attempts.Count);
            Accuracy = totalAccuracy / attempts.Count;
            Result = YieldCalculator.GetResult(Score, potYield, scoreTiers);
        }

        /// <summary>
        /// Shows what Test Score gives, without playing. In Play mode it also raises Finished,
        /// so you can test anything that listens to it.
        /// </summary>
        [ContextMenu("Test Result")]
        private void TestResult()
        {
            MeldResult result = YieldCalculator.GetResult(testScore, potYield, scoreTiers);
            Debug.Log($"Melding Pot test: score {result.Score} = {result.TierName}, food {result.Amount} / {result.PotYield}", this);

            bool isPlayingRound = State != MeldState.Ready && State != MeldState.Finished;
            if (Application.isPlaying && !isPlayingRound)
            {
                foodSettingsChanged = false;
                Result = result;
                Finished?.Invoke(result);
            }
        }

        private void UpdateProgress()
        {
            // A finished shape counts as a full step, even if its time ran out.
            float current = State == MeldState.ShapeDone ? 1f : Current.Progress.Value;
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
            if (State == MeldState.TryAgain)
                RestartShape();

            if (State != MeldState.Melding)
                return;

            isDrawing = true;
            Current.Progress.StartLine();
            strokeVisual.StartLine();
            AddPoint(point);
        }

        private void AddPoint(Vector2 point)
        {
            // Once the end is reached, the rest of the line doesn't count.
            if (!isDrawing || Current.Progress.IsComplete)
                return;

            Current.AddPoint(point);
            strokeVisual.AddPoint(point);
            pathVisual.MoveArrow(Current.Path, Current.Progress.Value);
            UpdateProgress();

            // A correct shape is done right away. A wrong one is judged when the player lets go.
            if (Current.Progress.IsComplete)
            {
                Current.CalculateScore();
                if (Current.IsCorrect)
                    FinishShape();
            }
        }

        // Every shape has to be drawn in one line, so letting go before it is done means it's wrong.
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

            wrongTries++;
            delayLeft = tryAgainDelay;
            State = MeldState.TryAgain;
        }

        // Draws every pattern in the Scene view, so you can see them without pressing Play.
        private void OnDrawGizmos()
        {
            if (Application.isPlaying)
                return;

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.white;

            foreach (MeldingPotSettings pattern in patterns)
            {
                if (pattern == null)
                    continue;

                MeldPath preview = MeldPath.Create(pattern);
                const int lines = 60;
                for (int i = 0; i < lines; i++)
                    Gizmos.DrawLine(preview.GetPoint((float)i / lines), preview.GetPoint((i + 1f) / lines));
            }
        }
    }
}
