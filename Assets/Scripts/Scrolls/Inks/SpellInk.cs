using UnityEngine;

namespace Scrolls
{
    /// <summary>An ink for writing scrolls, for example Common or Rare.</summary>
    [CreateAssetMenu(fileName = "SpellInk", menuName = "Scriptable Objects/Spell Ink")]
    public class SpellInk : ScriptableObject
    {
        [Tooltip("A short name for the save file, for example common. The main game uses the same one, so don't change it.")]
        public string id;

        [Tooltip("The name the player sees.")]
        public string displayName;

        [Tooltip("The color of the ink in the bottle and of the drawn lines.")]
        [ColorUsage(false)] public Color color = Color.black;
    }
}
