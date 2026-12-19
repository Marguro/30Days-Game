using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scrolls
{
    /// <summary>The inks the player has, and which one is picked. Every sealed spell uses 1.</summary>
    public class InkBag : MonoBehaviour
    {
        [Serializable]
        private class InkStack
        {
            public SpellInk ink;
            [Min(0)] public int count;
        }

        [Tooltip("How many of each ink the player starts with. The first one is picked at the start.")]
        [SerializeField] private List<InkStack> inks = new List<InkStack>();

        /// <summary>Another ink is picked, or a count changed.</summary>
        public event Action Changed;

        /// <summary>The ink that the next sealed spell uses.</summary>
        public SpellInk Picked { get; private set; }

        public bool HasPickedInk => GetCount(Picked) > 0;

        private void Awake()
        {
            if (inks.Count > 0)
                Picked = inks[0].ink;
            else
                Debug.LogWarning("Scrolls: add at least one ink to Inks.", this);
        }

        public void Pick(SpellInk ink)
        {
            Picked = ink;
            Changed?.Invoke();
        }

        public int GetCount(SpellInk ink)
        {
            InkStack stack = FindStack(ink);
            return stack == null ? 0 : stack.count;
        }

        /// <summary>Takes 1 of the picked ink.</summary>
        public void UsePicked()
        {
            if (!HasPickedInk)
                return;

            FindStack(Picked).count--;
            Changed?.Invoke();
        }

        private InkStack FindStack(SpellInk ink)
        {
            foreach (InkStack stack in inks)
            {
                if (stack.ink == ink)
                    return stack;
            }

            return null;
        }
    }
}
