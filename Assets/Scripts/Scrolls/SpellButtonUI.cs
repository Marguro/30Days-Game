using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrolls
{
    /// <summary>One button for a type or an element.</summary>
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

        public void SetPicked(bool isPicked)
        {
            background.color = isPicked ? pickedColor : normalColor;
            nameText.color = isPicked ? pickedTextColor : normalTextColor;
        }
    }
}
