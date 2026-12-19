using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Scrolls
{
    /// <summary>Shows for a short time how well the spell was drawn, after the player presses Seal.</summary>
    public class AccuracyPopupUI : MonoBehaviour
    {
        [Serializable]
        private class Grade
        {
            [Tooltip("The highest accuracy that gets this word.")]
            [Range(0, 100)] public int upTo;
            public string word;
        }

        [Tooltip("The Party object inside ScrollPaper.")]
        [SerializeField] private ScrollParty party;

        [Tooltip("How many seconds the popup stays on the screen.")]
        [SerializeField, Min(0.1f)] private float showTime = 3f;

        [Header("Words")]
        [Tooltip("From low to high. An accuracy above the last one gets the last word.")]
        [SerializeField] private List<Grade> grades = new List<Grade>();
        [Tooltip("For a drawing that failed.")]
        [SerializeField] private string failWord = "Failed!";

        [Header("Parts of the prefab")]
        [Tooltip("The part that appears and disappears.")]
        [SerializeField] private GameObject box;
        [SerializeField] private TMP_Text accuracyText;

        private float timeLeft;

        private void OnEnable()
        {
            box.SetActive(false);
            party.SpellSealed += ShowSealed;
            party.SealFailed += ShowFailed;
        }

        private void OnDisable()
        {
            party.SpellSealed -= ShowSealed;
            party.SealFailed -= ShowFailed;
        }

        private void Update()
        {
            if (!box.activeSelf)
                return;

            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
                box.SetActive(false);
        }

        private void ShowSealed(SealedSpell spell)
        {
            Show(GetWord(spell.Accuracy), spell.Accuracy);
        }

        private void ShowFailed(int accuracy)
        {
            Show(failWord, accuracy);
        }

        // Showing it again while it is open shows the new text and starts the time again.
        private void Show(string word, int accuracy)
        {
            accuracyText.text = $"{word} Accuracy {accuracy}%";
            timeLeft = showTime;
            box.SetActive(true);
        }

        private string GetWord(int accuracy)
        {
            if (grades.Count == 0)
                return "";

            foreach (Grade grade in grades)
            {
                if (accuracy <= grade.upTo)
                    return grade.word;
            }

            return grades[grades.Count - 1].word;
        }
    }
}
