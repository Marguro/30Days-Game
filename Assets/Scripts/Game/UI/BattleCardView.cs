using TMPro;
using UnityEngine;

namespace ThirtyDays.UI
{
    /// <summary>The UI under one fighter: name, health, shield, one charge bar and a few lines of text.</summary>
    public class BattleCardView : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text healthText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private RectTransform healthFill;
        [SerializeField] private RectTransform shieldFill;
        [Tooltip("Enemies: how close the next attack is. Allies: how soon they can cast again.")]
        [SerializeField] private RectTransform chargeFill;

        private int shownHealth = -1;
        private int shownMax = -1;

        public void SetName(string value) => nameText.text = value;

        /// <summary>Text is only rebuilt when the number changes; this is called every frame.</summary>
        public void SetHealth(int health, int max, float shield, float charge)
        {
            if (health != shownHealth || max != shownMax)
            {
                shownHealth = health;
                shownMax = max;
                healthText.text = $"{health}/{max}";
            }

            Fill(healthFill, max > 0 ? (float)health / max : 0f);
            Fill(shieldFill, max > 0 ? shield / max : 0f);
            Fill(chargeFill, charge);
        }

        public void SetDetail(string value) => detailText.text = value;

        /// <summary>Puts the card under its fighter, as a share of the screen's width.</summary>
        public void MoveTo(float share)
        {
            var rect = (RectTransform)transform;
            float half = (rect.anchorMax.x - rect.anchorMin.x) / 2f;
            rect.anchorMin = new Vector2(share - half, rect.anchorMin.y);
            rect.anchorMax = new Vector2(share + half, rect.anchorMax.y);
        }

        private static void Fill(RectTransform bar, float share) =>
            bar.anchorMax = new Vector2(Mathf.Clamp01(share), bar.anchorMax.y);
    }
}
