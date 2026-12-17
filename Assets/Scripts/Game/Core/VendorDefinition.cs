using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThirtyDays.Core
{
    /// <summary>One group of lines a vendor says, for example the greetings for one level of closeness.</summary>
    [Serializable]
    public class DialogueLines
    {
        public string[] lines = Array.Empty<string>();
    }

    /// <summary>
    /// A stall on the town map: who runs it, what it sells and what they say. A new vendor is a new asset
    /// (Create > Thirty Days > Vendor) added to GameConfig.vendors. A vendor can sell any mix of ingredients,
    /// inks and spell tomes.
    /// </summary>
    [CreateAssetMenu(fileName = "VND_new", menuName = "Thirty Days/Vendor")]
    public class VendorDefinition : ScriptableObject
    {
        [Tooltip("Stable ID that code, saves and story events use. Never change it after release.")]
        public string id;
        [Tooltip("The person, for example ยายมะลิ.")]
        public string npcName;
        [Tooltip("The stall, for example แผงสมุนไพร.")]
        public string stallName;
        [Tooltip("An emoji for the stall on the map.")]
        public string mapIcon = "🏪";
        [Tooltip("An emoji for the person, until there is a portrait.")]
        public string face = "🙂";
        [Tooltip("A row of emoji for the goods on the counter.")]
        public string goodsOnCounter = "";
        [Tooltip("Where the stall's button is on the map: 0,0 bottom left, 1,1 top right.")]
        public Vector2 mapPosition = new Vector2(0.5f, 0.5f);
        [Tooltip("Their building in the town. Empty draws a simple house with a roof in the awning colour.")]
        public Sprite mapBuildingSprite;
        public Color backdropColor = new Color(0.9f, 0.8f, 0.6f);
        public Color awningColor = new Color(0.7f, 0.4f, 0.2f);

        [Header("Art (empty shows a placeholder)")]
        public Sprite backgroundSprite;
        public Sprite awningSprite;
        [Tooltip("The person behind the counter. Empty shows the face emoji.")]
        public Sprite characterSprite;
        public Sprite counterSprite;
        [Tooltip("The goods on the counter. Empty shows the goods emoji.")]
        public Sprite goodsSprite;

        [Header("Sells")]
        public List<IngredientDefinition> ingredients = new List<IngredientDefinition>();
        public List<InkDefinition> inks = new List<InkDefinition>();
        public List<TomeDefinition> tomes = new List<TomeDefinition>();

        [Header("Says")]
        [Tooltip("When the player comes in. One group per level of closeness, from the lowest.")]
        public DialogueLines[] greetings = Array.Empty<DialogueLines>();
        [Tooltip("When the player talks to them.")]
        public string[] smallTalk = Array.Empty<string>();
        [Tooltip("After a purchase.")]
        public string[] thanks = Array.Empty<string>();
        [Tooltip("When the player can't pay.")]
        public string notEnoughMoney = "";

        public string Greeting(int tier, System.Random random)
        {
            if (greetings.Length == 0)
                return "";

            return Pick(greetings[Math.Min(tier, greetings.Length - 1)].lines, random);
        }

        public string SmallTalk(System.Random random) => Pick(smallTalk, random);
        public string Thanks(System.Random random) => Pick(thanks, random);

        private static string Pick(string[] lines, System.Random random) =>
            lines == null || lines.Length == 0 ? "" : lines[random.Next(lines.Length)];
    }
}
