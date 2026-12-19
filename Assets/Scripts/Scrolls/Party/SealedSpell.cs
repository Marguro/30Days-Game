namespace Scrolls
{
    /// <summary>A finished spell on a character's scroll. It never changes after it is sealed.</summary>
    public class SealedSpell
    {
        public SealedSpell(SpellType type, SpellElement element, int level, SpellInk ink, int accuracy, string customName)
        {
            Type = type;
            Element = element;
            Level = level;
            Ink = ink;
            Accuracy = accuracy;
            CustomName = customName;
        }

        public SpellType Type { get; }
        public SpellElement Element { get; }

        /// <summary>1 is the first level.</summary>
        public int Level { get; }

        public SpellInk Ink { get; }

        /// <summary>0 to 100.</summary>
        public int Accuracy { get; }

        /// <summary>The name the player typed. Empty when they didn't type one.</summary>
        public string CustomName { get; }

        /// <summary>The name the player gave it, or else the normal name, for example Fire Bolt.</summary>
        public string Name => CustomName.Length > 0 ? CustomName : Type.levels[Level - 1].GetName(Element);
    }
}
