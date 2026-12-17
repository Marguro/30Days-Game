using System;
using ThirtyDays.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    /// <summary>What one row of a stall shows. A row has up to two buttons; a button with no label is hidden.</summary>
    public struct StallRow
    {
        public string icon;
        public Sprite sprite;
        public string name;
        public string detail;
        public string firstButton;
        public string secondButton;
    }

    /// <summary>One row in a stall window: a picture or emoji, a name, a line of detail and up to two buy buttons.</summary>
    public class StallRowView : MonoBehaviour
    {
        [SerializeField] private Image iconImage;
        [SerializeField] private TMP_Text iconText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private Button firstButton;
        [SerializeField] private Button secondButton;
        [SerializeField] private AnimationConfig animationConfig;

        /// <summary>The picture shown for this item, for effects that copy it.</summary>
        public Graphic Icon => iconImage.gameObject.activeSelf ? (Graphic)iconImage : iconText;

        /// <summary>The player pressed button 0 or 1.</summary>
        public event Action<int> Pressed;

        private void Awake()
        {
            firstButton.onClick.AddListener(() => Pressed?.Invoke(0));
            secondButton.onClick.AddListener(() => Pressed?.Invoke(1));
        }

        public void Show(StallRow row, bool quiet)
        {
            bool sprite = row.sprite != null;
            iconImage.gameObject.SetActive(sprite);
            iconText.gameObject.SetActive(!sprite);
            if (sprite)
                iconImage.sprite = row.sprite;
            else
                iconText.text = row.icon;

            nameText.text = row.name;
            if (!quiet && row.detail != detailText.text)
                Pop.On(detailText, animationConfig);

            detailText.text = row.detail;
            SetButton(firstButton, row.firstButton);
            SetButton(secondButton, row.secondButton);
        }

        private static void SetButton(Button button, string label)
        {
            button.gameObject.SetActive(!string.IsNullOrEmpty(label));
            if (!string.IsNullOrEmpty(label))
                button.GetComponentInChildren<TMP_Text>().text = label;
        }
    }
}
