using System.Collections.Generic;
using ShapeDrawing;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MeldingPot
{
    /// <summary>
    /// Temporary UI for testing. It only reads from the controller and the drawing, and starts a round,
    /// so the real UI can replace it without changing the minigame.
    /// </summary>
    public class DebugMeldingPotUI : MonoBehaviour
    {
        [SerializeField] private MeldingPotController controller;
        [SerializeField] private ShapeDrawer drawer;
        [SerializeField] private PotCooking cooking;
        [SerializeField] private Button startButton;
        [SerializeField] private Text startButtonText;
        [SerializeField] private GameObject energyCost;
        [SerializeField] private Text energyCostText;
        [SerializeField] private Slider progressBar;
        [SerializeField] private Text statusText;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultTitle;
        [SerializeField] private Text resultAmount;
        [SerializeField] private Text resultScore;

        private void Awake()
        {
            startButton.onClick.AddListener(StartRound);
        }

        private void Start()
        {
            if (EventSystem.current == null)
                Debug.LogWarning("Melding Pot: this scene has no EventSystem, so the start button can't be clicked.", this);
        }

        private void StartRound()
        {
            if (controller.State == MeldingPotState.Outcome)
                controller.Prepare();
            else
                cooking.StartCooking();
        }

        private void Update()
        {
            bool isPreparing = controller.State == MeldingPotState.Preparing;

            startButton.gameObject.SetActive(controller.State != MeldingPotState.Melding);
            startButton.interactable = !isPreparing || cooking.CanStart;
            startButtonText.text = GetStartButtonText(isPreparing);
            energyCost.SetActive(isPreparing && cooking.EnergyCost > 0);
            energyCostText.text = $"-{cooking.EnergyCost}";
            progressBar.gameObject.SetActive(!isPreparing);
            progressBar.value = drawer.Progress;
            statusText.text = GetStatus();
            ShowResult();
        }

        private string GetStartButtonText(bool isPreparing)
        {
            if (!isPreparing)
                return "Cook again";

            return cooking.HasEnergy ? "Start" : "No energy";
        }

        private void ShowResult()
        {
            // Result is null until a round has finished.
            MeldResult result = controller.Result;
            resultPanel.SetActive(result != null);
            if (result == null)
                return;

            bool isWrongMix = cooking.Materials.Count > 0 && cooking.Recipe == null;
            string foodName = cooking.Recipe != null ? cooking.Recipe.result.displayName : "Food";

            resultTitle.text = isWrongMix ? "Failed" : result.TierName;
            resultAmount.text = isWrongMix ? "Wrong mix" : $"{foodName} {result.Amount} / {result.PotYield}";
            resultScore.text = $"Score {result.Score}";
        }

        private string GetStatus()
        {
            ShapeAttempt current = drawer.Current;

            switch (drawer.State)
            {
                case DrawingState.Drawing:
                    if (current.Progress.IsWrongWay)
                        return "Wrong way!";

                    string status = $"Shape {drawer.ShapeNumber} / {drawer.ShapeCount}";
                    if (drawer.HasTimeLimit)
                        status += $"     Time {Mathf.CeilToInt(drawer.TimeLeft)}";
                    return status;

                case DrawingState.TryAgain:
                    return "The shape is not right. Try again!";

                case DrawingState.ShapeDone:
                    // No score here: the player only sees it at the end of the round.
                    return current.Progress.IsComplete ? "Done!" : "Time's up!";

                case DrawingState.Finished:
                    var scores = new List<string>();
                    foreach (ShapeAttempt attempt in drawer.Attempts)
                        scores.Add($"{attempt.Pattern.shape} {attempt.Score}");
                    return string.Join("     ", scores);

                default:
                    return "";
            }
        }
    }
}
