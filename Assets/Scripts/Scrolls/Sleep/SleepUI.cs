using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrolls
{
    /// <summary>
    /// The button that puts the scrolls away, and the window that warns the player
    /// when some characters have no spells yet.
    /// </summary>
    public class SleepUI : MonoBehaviour
    {
        [Tooltip("The Controller object inside ScrollPaper.")]
        [SerializeField] private ScrollMiniGameController controller;
        [Tooltip("The Party object inside ScrollPaper.")]
        [SerializeField] private ScrollParty party;
        [Tooltip("The SleepButton object inside ScrollUI.")]
        [SerializeField] private Button sleepButton;
        [Tooltip("The StudyUI object inside ScrollUI. It asks which tome to study.")]
        [SerializeField] private StudyUI studyUI;

        [Header("Empty scroll window")]
        [Tooltip("The part that opens and closes.")]
        [SerializeField] private GameObject window;
        [SerializeField] private TMP_Text messageText;
        [Tooltip("{0} becomes the names of the characters without a spell.")]
        [SerializeField, TextArea] private string message = "No spells yet: <b>{0}</b>\nGo to sleep anyway?";
        [SerializeField] private Button backButton;
        [SerializeField] private Button confirmButton;

        /// <summary>True while this window or the study window waits for an answer.</summary>
        public bool IsOpen => window.activeSelf || studyUI.IsOpen;

        private void Awake()
        {
            sleepButton.onClick.AddListener(TrySleep);
            backButton.onClick.AddListener(Close);
            confirmButton.onClick.AddListener(Sleep);
            studyUI.Answered += controller.Finish;
        }

        private void Start()
        {
            Close();
        }

        // Asks first when someone has an empty scroll.
        private void TrySleep()
        {
            List<string> emptyNames = party.GetEmptyNames();
            if (emptyNames.Count == 0)
            {
                Sleep();
                return;
            }

            messageText.text = string.Format(message, string.Join(", ", emptyNames));
            window.SetActive(true);
        }

        // Asks which tome to study first. After the answer, the minigame ends.
        private void Sleep()
        {
            Close();
            if (!studyUI.TryOpen())
                controller.Finish();
        }

        private void Close()
        {
            window.SetActive(false);
        }
    }
}
