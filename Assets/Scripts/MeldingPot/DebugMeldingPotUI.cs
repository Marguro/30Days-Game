using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MeldingPot
{
    /// <summary>
    /// Temporary UI for testing. It only reads from the controller and the drawing, and starts a round,
    /// so the real UI can replace it without changing the drawing.
    /// </summary>
    public class DebugMeldingPotUI : MonoBehaviour
    {
        [SerializeField] private MeldingPotController controller;
        [SerializeField] private MeldingPotDrawing drawing;
        [SerializeField] private Button startButton;
        [SerializeField] private Text startButtonText;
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

            // There is nothing to prepare yet, so go straight to melding.
            controller.StartMelding();
        }

        private void Update()
        {
            bool isPreparing = controller.State == MeldingPotState.Preparing;

            startButton.gameObject.SetActive(controller.State != MeldingPotState.Melding);
            startButtonText.text = isPreparing ? "Start" : "Play again";
            progressBar.gameObject.SetActive(!isPreparing);
            progressBar.value = drawing.Progress;
            statusText.text = GetStatus();
            ShowResult();
        }

        private void ShowResult()
        {
            // Result is null until a round has finished.
            MeldResult result = controller.Result;
            resultPanel.SetActive(result != null);
            if (result == null)
                return;

            resultTitle.text = result.TierName;
            resultAmount.text = $"Food {result.Amount} / {result.PotYield}";
            resultScore.text = $"Score {result.Score}";
        }

        private string GetStatus()
        {
            ShapeAttempt current = drawing.Current;

            switch (drawing.State)
            {
                case DrawingState.Drawing:
                    if (current.Progress.IsWrongWay)
                        return "Wrong way!";

                    string status = $"Shape {drawing.ShapeNumber} / {drawing.ShapeCount}";
                    if (drawing.HasTimeLimit)
                        status += $"     Time {Mathf.CeilToInt(drawing.TimeLeft)}";
                    return status;

                case DrawingState.TryAgain:
                    return "The shape is not right. Try again!";

                case DrawingState.ShapeDone:
                    // No score here: the player only sees it at the end of the round.
                    return current.Progress.IsComplete ? "Done!" : "Time's up!";

                case DrawingState.Finished:
                    var scores = new List<string>();
                    foreach (ShapeAttempt attempt in drawing.Attempts)
                        scores.Add($"{attempt.Pattern.shape} {attempt.Score}");
                    return string.Join("     ", scores);

                default:
                    return "";
            }
        }
    }
}
