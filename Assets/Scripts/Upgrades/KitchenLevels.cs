using System;
using System.Collections.Generic;
using UnityEngine;

namespace Upgrades
{
    /// <summary>
    /// The parts of the kitchen that can look different at a higher level.
    /// Add new names at the end: parts save the name as a number, so a new one in the middle changes the others.
    /// </summary>
    public enum KitchenPartName
    {
        Pot,
        Background,
        Wall,
        Table
    }

    /// <summary>One part and the picture it gets.</summary>
    [Serializable]
    public class PartLook
    {
        public KitchenPartName part;
        public Sprite sprite;
    }

    /// <summary>One level of the kitchen.</summary>
    [Serializable]
    public class KitchenLevel
    {
        [Tooltip("Shown on the buy button, like \"Bigger kitchen\".")]
        public string name = "Kitchen";

        [Tooltip("Coins to buy this level. The first level is free, because the player starts with it.")]
        [Min(0)] public int price;

        [Tooltip("The most energy the player has each day.")]
        [Min(1)] public int maxEnergy = 6;

        [Tooltip("The pictures that change at this level. A part that isn't here keeps its picture from the level before.")]
        public List<PartLook> looks = new List<PartLook>();
    }

    /// <summary>
    /// Every level of the kitchen: what it costs and what it changes. Change the game's balance here.
    /// The max level is the number of rows.
    /// </summary>
    [CreateAssetMenu(fileName = "KitchenLevels", menuName = "Scriptable Objects/Kitchen Levels")]
    public class KitchenLevels : ScriptableObject
    {
        [Tooltip("One row for each level, starting with level 1.")]
        [SerializeField] private List<KitchenLevel> levels = new List<KitchenLevel>();

        public int Count => levels.Count;

        /// <summary>Level 1 is the first row.</summary>
        public KitchenLevel Get(int level)
        {
            return levels[level - 1];
        }

        /// <summary>The picture of a part at this level, or null if no level up to here changes it.</summary>
        public Sprite GetLook(KitchenPartName part, int level)
        {
            Sprite sprite = null;

            // The newest level that changes this part wins.
            for (int i = 0; i < level && i < levels.Count; i++)
            {
                foreach (PartLook look in levels[i].looks)
                {
                    if (look.part == part && look.sprite != null)
                        sprite = look.sprite;
                }
            }

            return sprite;
        }
    }
}
