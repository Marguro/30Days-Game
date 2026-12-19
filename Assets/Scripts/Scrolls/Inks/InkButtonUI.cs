using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrolls
{
    /// <summary>One ink in the list: its bottle, its name and how many the player has.</summary>
    public class InkButtonUI : MonoBehaviour
    {
        [SerializeField] private SpellButtonUI button;
        [Tooltip("The part of the bottle that gets the color of the ink.")]
        [SerializeField] private Image bottleInk;
        [SerializeField] private TMP_Text countText;

        [Header("Empty ink")]
        [Tooltip("Makes the whole button see-through.")]
        [SerializeField] private CanvasGroup group;
        [SerializeField, Range(0f, 1f)] private float emptyAlpha = 0.45f;

        public event Action Clicked;

        private void Awake()
        {
            button.Clicked += () => Clicked?.Invoke();
        }

        public void SetInk(SpellInk ink)
        {
            button.SetName(ink.displayName);
            bottleInk.color = ink.color;
        }

        public void Show(int count, bool isPicked)
        {
            countText.text = $"x{count}";
            button.SetPicked(isPicked);
            button.SetUsable(count > 0);
            group.alpha = count > 0 ? 1f : emptyAlpha;
        }
    }
}
