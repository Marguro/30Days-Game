using UnityEngine;

namespace Scrolls
{
    /// <summary>One monster in the monster book, for example Ember Imp.</summary>
    [CreateAssetMenu(fileName = "Monster_", menuName = "Scrolls/Monster")]
    public class MonsterInfo : ScriptableObject
    {
        public string id;
        public string displayName;
        public bool isBoss;
        public SpellElement element;
        [Tooltip("Spells of this element work best against the monster.")]
        public SpellElement weakTo;
        [Tooltip("Can be empty. Then the book shows a circle in the element's color.")]
        public Sprite picture;
        [TextArea] public string description;
    }
}
