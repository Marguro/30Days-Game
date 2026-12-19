using UnityEngine;

namespace Scrolls
{
    /// <summary>One monster in the monster book, for example Ember Imp.</summary>
    [CreateAssetMenu(fileName = "Monster", menuName = "Scriptable Objects/Monster")]
    public class MonsterInfo : ScriptableObject
    {
        [Tooltip("A short name for the save file, for example imp. The main game uses the same one, so don't change it.")]
        public string id;
        [Tooltip("The name the player sees.")]
        public string displayName;
        [Tooltip("On for a boss. Bosses get their own pages in the book.")]
        public bool isBoss;
        [Tooltip("The monster's own element.")]
        public SpellElement element;
        [Tooltip("Spells of this element work best against the monster.")]
        public SpellElement weakTo;
        [Tooltip("Can be empty. Then the book shows a circle in the element's color.")]
        public Sprite picture;
        [Tooltip("One short line about the monster, shown in the book after it is seen.")]
        [TextArea] public string description;
    }
}
