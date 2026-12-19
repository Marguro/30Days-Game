using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrolls
{
    /// <summary>A button that can be picked: a type, an element or a character.</summary>
    public class SpellButtonUI : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Image background;

        [Header("Colors")]
        [SerializeField] private Color normalColor = Color.gray;
        [SerializeField] private Color normalTextColor = Color.white;
        [SerializeField] private Color pickedColor = Color.yellow;
        [SerializeField] private Color pickedTextColor = Color.black;

        public event Action Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke());
        }

        public void SetName(string newName)
        {
            nameText.text = newName;
        }

        /// <summary>A button that can't be used is see-through.</summary>
        public void SetUsable(bool isUsable)
        {
            button.interactable = isUsable;
        }

        public void SetPicked(bool isPicked)
        {
            if (isPicked)
                SetColors(pickedColor, pickedTextColor);
            else
                SetColors(normalColor, normalTextColor);
        }

        /// <summary>For buttons with their own colors, like the boxes in the spell book.</summary>
        public void SetColors(Color backColor, Color textColor)
        {
            background.color = backColor;
            nameText.color = textColor;
        }
    }
}
