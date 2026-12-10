using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MeldingPot
{
    /// <summary>
    /// Temporary UI for testing. It only reads from MeldingPotMinigame and calls Begin(),
    /// so the real UI can replace it without changing the minigame.
    /// </summary>
    public class DebugMeldingPotUI : MonoBehaviour
    {
        [SerializeField] private MeldingPotMinigame minigame;
        [SerializeField] private Button startButton;
        [SerializeField] private Text startButtonText;
        [SerializeField] private Slider progressBar;
        [SerializeField] private Text statusText;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Text resultTitle;
        [SerializeField] private Text resultAmount;
        [SerializeField] private Text resultScore;
        [SerializeField] private Text resultDetails;

        private void Awake()
        {
            startButton.onClick.AddListener(() => minigame.Begin());
        }

        private void Start()
        {
            if (EventSystem.current == null)
                Debug.LogWarning("Melding Pot: this scene has no EventSystem, so the start button can't be clicked.", this);
        }

        private void Update()
        {
            bool canStart = minigame.State == MeldState.Ready || minigame.State == MeldState.Finished;

            startButton.gameObject.SetActive(canStart);
            startButtonText.text = minigame.State == MeldState.Ready ? "Start" : "Play again";
            progressBar.gameObject.SetActive(minigame.State != MeldState.Ready);
            progressBar.value = minigame.Progress;
            statusText.text = GetStatus();
            ShowResult();
        }

        private void ShowResult()
        {
            // Result is null until a round has finished.
            MeldResult result = minigame.Result;
            resultPanel.SetActive(result != null);
            if (result == null)
                return;

            resultTitle.text = result.TierName;
            resultAmount.text = $"Food {result.Amount} / {result.PotYield}";
            resultScore.text = $"Score {result.Score}     Accuracy {ToPercent(minigame.Accuracy)}";

            var details = new List<string>();
            foreach (ShapeAttempt attempt in minigame.Attempts)
            {
                string line = $"{attempt.Pattern.shape}: accuracy {ToPercent(attempt.Accuracy)}";
                if (attempt.WrongTries > 0)
                    line += $", {attempt.WrongTries} wrong";
                details.Add(line);
            }
            resultDetails.text = string.Join("\n", details);
        }

        private static string ToPercent(float value)
        {
            return $"{Mathf.RoundToInt(value * 100f)}%";
        }

        private string GetStatus()
        {
            ShapeAttempt current = minigame.Current;

            switch (minigame.State)
            {
                case MeldState.Melding:
                    if (current.Progress.IsWrongWay)
                        return "Wrong way!";

                    string status = $"Shape {minigame.ShapeNumber} / {minigame.ShapeCount}";
                    if (minigame.HasTimeLimit)
                        status += $"     Time {Mathf.CeilToInt(minigame.TimeLeft)}";
                    return status;

                case MeldState.TryAgain:
                    return "The shape is not right. Try again!";

                case MeldState.ShapeDone:
                    // No score here: the player only sees it at the end of the round.
                    return current.Progress.IsComplete ? "Done!" : "Time's up!";

                case MeldState.Finished:
                    var scores = new List<string>();
                    foreach (ShapeAttempt attempt in minigame.Attempts)
                        scores.Add($"{attempt.Pattern.shape} {attempt.Score}");
                    return string.Join("     ", scores);

                default:
                    return "";
            }
        }
    }
}
