using UnityEngine;

namespace ThirtyDays.Core
{
    [CreateAssetMenu(fileName = "MON_new", menuName = "Thirty Days/Battle/Monster")]
    public class MonsterDefinition : ScriptableObject
    {
        [Tooltip("Stable ID that saves use. Never change it after release.")]
        public string id;
        public string displayName;
        public Element element;
        public bool boss;
        [Tooltip("Shown while there is no sprite.")]
        public string face = "👾";
        public Sprite sprite;
    }
}
