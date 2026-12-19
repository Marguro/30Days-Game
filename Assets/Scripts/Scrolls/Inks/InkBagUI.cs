using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scrolls
{
    /// <summary>The list of inks on the screen.</summary>
    public class InkBagUI : MonoBehaviour
    {
        [Serializable]
        private class InkButton
        {
            public SpellInk ink;
            public InkButtonUI button;
        }

        [Tooltip("The Inks object inside ScrollPaper.")]
        [SerializeField] private InkBag inkBag;

        [Header("Parts of the prefab")]
        [SerializeField] private List<InkButton> inkButtons = new List<InkButton>();

        private void Awake()
        {
            foreach (InkButton item in inkButtons)
            {
                item.button.SetInk(item.ink);
                item.button.Clicked += () => inkBag.Pick(item.ink);
            }
        }

        private void OnEnable()
        {
            inkBag.Changed += ShowInks;
        }

        private void OnDisable()
        {
            inkBag.Changed -= ShowInks;
        }

        private void Start()
        {
            ShowInks();
        }

        private void ShowInks()
        {
            foreach (InkButton item in inkButtons)
                item.button.Show(inkBag.GetCount(item.ink), item.ink == inkBag.Picked);
        }
    }
}
