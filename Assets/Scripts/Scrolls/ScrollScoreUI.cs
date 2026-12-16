using TMPro;
using UnityEngine;

namespace Scrolls
{
    /// <summary>Shows the score of the drawing on the screen.</summary>
    public class ScrollScoreUI : MonoBehaviour
    {
        [Tooltip("The Score object inside ScrollPaper.")]
        [SerializeField] private ScrollScore score;

        [Header("Parts of the prefab")]
        [SerializeField] private TMP_Text totalText;

        private void OnEnable()
        {
            score.ScoreChanged += ShowScore;
            ShowScore();
        }

        private void OnDisable()
        {
            score.ScoreChanged -= ShowScore;
        }

        private void ShowScore()
        {
            totalText.text = $"Accuracy {score.Total}%";
        }
    }
}
