using System;
using Items;
using UnityEngine;
using UnityEngine.UI;

namespace MeldingPot
{
    /// <summary>One slot below the pot. It shows a material, or a "+" when it is empty.</summary>
    public class PotSlotUI : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private GameObject plus;

        public event Action Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke());
        }

        /// <summary>Use null for an empty slot.</summary>
        public void Show(Item item)
        {
            bool hasItem = item != null;

            icon.gameObject.SetActive(hasItem);
            plus.SetActive(!hasItem);
            button.interactable = hasItem;

            if (hasItem)
                icon.sprite = item.icon;
        }
    }
}
