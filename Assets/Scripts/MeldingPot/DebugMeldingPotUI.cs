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

        [Tooltip("Everything that is only visible after Start.")]
        [SerializeField] private GameObject meldingScreen;
        [Tooltip("The part of Melding Screen that is hidden again on the result: the energy and the progress bar.")]
        [SerializeField] private GameObject drawingOnly;
        [SerializeField] private Slider progressBar;
        [SerializeField] private Text titleText;
        [SerializeField] private Text statusText;
        [Tooltip("The color of the shape name in the title.")]
        [SerializeField] private Color shapeNameColor = new Color(1f, 0.81f, 0.23f);

        private void Awake()
        {
            startButton.onClick.AddListener(cooking.StartCooking);
        }

        private void Start()
        {
            if (EventSystem.current == null)
                Debug.LogWarning("Melding Pot: this scene has no EventSystem, so the start button can't be clicked.", this);
        }

        private void Update()
        {
            bool isPreparing = controller.State == MeldingPotState.Preparing;

            startButton.gameObject.SetActive(isPreparing);
            startButton.interactable = cooking.CanStart;
            startButtonText.text = cooking.HasEnergy ? "Start" : "No energy";
            energyCost.SetActive(cooking.EnergyCost > 0);
            energyCostText.text = cooking.EnergyCost.ToString();
            meldingScreen.SetActive(!isPreparing);
            drawingOnly.SetActive(controller.State == MeldingPotState.Melding);
            progressBar.value = drawer.Progress;
            titleText.text = GetTitle();
            statusText.text = GetStatus();
        }

        private string GetTitle()
        {
            if (drawer.State == DrawingState.Idle)
                return "";

            if (drawer.State == DrawingState.Finished)
                return "Finished!";

            string color = ColorUtility.ToHtmlStringRGB(shapeNameColor);
            return $"Stir {drawer.ShapeNumber}/{drawer.ShapeCount}: <color=#{color}>{drawer.Current.Pattern.shape}</color>";
        }

        private string GetStatus()
        {
            ShapeAttempt current = drawer.Current;

            switch (drawer.State)
            {
                case DrawingState.Drawing:
                    if (current.Progress.IsWrongWay)
                        return "Wrong way!";

                    string status = "Drag along the dots, then let go to check";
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
