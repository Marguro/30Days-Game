using System;
using System.Collections.Generic;
using ShapeDrawing;
using UnityEngine;

namespace MeldingPot
{
    public enum MeldingPotState
    {
        Preparing,
        Melding,
        Outcome
    }

    /// <summary>
    /// Runs the whole minigame: Preparing, then Melding, then Outcome.
    /// Preparing waits for StartMelding(). Melding is the drawing, done by ShapeDrawer.
    /// Outcome turns the score into food. Listen to Finished to get it.
    /// </summary>
    public class MeldingPotController : MonoBehaviour
    {
        [Header("Food")]
        [Tooltip("How much food a perfect round gives. PotCooking replaces this with the Max Amount of the recipe.")]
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

        [Tooltip("Start melding as soon as the scene plays, without pressing the start button.")]
        [SerializeField] private bool startAutomatically;

        [Header("Parts of the prefab")]
        [SerializeField] private ShapeDrawer drawer;

        private bool foodSettingsChanged;

        /// <summary>Happens once at the end of every round, with the food the player gets.</summary>
        public event Action<MeldResult> Finished;

        public MeldingPotState State { get; private set; } = MeldingPotState.Preparing;

        /// <summary>The food from the last round. Null until a round has finished.</summary>
        public MeldResult Result { get; private set; }

        /// <summary>How much food a perfect round gives. Set it before the round ends.</summary>
        public int PotYield
        {
            get => potYield;
            set => potYield = Mathf.Max(0, value);
        }

        private void OnValidate()
        {
            foodSettingsChanged = true;
        }

        private void OnEnable()
        {
            drawer.DrawingFinished += ShowOutcome;
            drawer.ScoreChanged += CalculateResult;
        }

        private void OnDisable()
        {
            drawer.DrawingFinished -= ShowOutcome;
            drawer.ScoreChanged -= CalculateResult;
        }

        private void Start()
        {
            if (startAutomatically && State == MeldingPotState.Preparing)
                StartMelding();
        }

        private void Update()
        {
            // Changing the food settings now shows what the round would have given.
            // This doesn't raise Finished again, so nobody gets the food twice.
            if (State == MeldingPotState.Outcome && foodSettingsChanged)
                CalculateResult(drawer.Score);
        }

        /// <summary>Clears the drawing and goes back to Preparing, where the player chooses materials.</summary>
        public void Prepare()
        {
            drawer.Clear();
            Result = null;
            State = MeldingPotState.Preparing;
        }

        /// <summary>Goes from Preparing to Melding, with random shapes.</summary>
        public void StartMelding()
        {
            StartMelding(null);
        }

        /// <summary>Goes from Preparing to Melding with exactly these shapes. For example, chosen by a recipe.</summary>
        public void StartMelding(IReadOnlyList<ShapePattern> shapes)
        {
            if (State != MeldingPotState.Preparing)
                return;

            bool hasStarted = shapes == null ? drawer.Begin() : drawer.Begin(shapes);
            if (!hasStarted)
                return;

            Result = null;
            State = MeldingPotState.Melding;
        }

        private void ShowOutcome(int score)
        {
            CalculateResult(score);
            State = MeldingPotState.Outcome;
            Finished?.Invoke(Result);
        }

        private void CalculateResult(int score)
        {
            foodSettingsChanged = false;
            Result = YieldCalculator.GetResult(score, potYield, scoreTiers);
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

            if (Application.isPlaying && State != MeldingPotState.Melding)
            {
                foodSettingsChanged = false;
                Result = result;
                Finished?.Invoke(result);
            }
        }
    }
}
