namespace Scrolls
{
    /// <summary>A finished spell on a character's scroll. It never changes after it is sealed.</summary>
    public class SealedSpell
    {
        public SealedSpell(SpellType type, SpellElement element, SpellInk ink, int accuracy)
        {
            Type = type;
            Element = element;
            Ink = ink;
            Accuracy = accuracy;
        }

        public SpellType Type { get; }
        public SpellElement Element { get; }
        public SpellInk Ink { get; }

        /// <summary>0 to 100.</summary>
        public int Accuracy { get; }
    }
}
