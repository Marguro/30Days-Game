namespace ThirtyDays.Core
{
    /// <summary>
    /// The words a ScrollSpell is written with in the run data. Whatever writes scrolls (the drawing desk) uses
    /// these: type "dmg", "shield", "heal" or "debuff"; element "fire", "water", "wind" or "earth"; tier 1 to 3;
    /// ink as the position in GameConfig.inks (0 is the plainest); accuracy from 0 to 1.
    /// The type words are the ones in the spell book IDs, for example dmg_2.
    /// </summary>
    public static class ScrollCodes
    {
        private static readonly string[] Types = { "dmg", "shield", "heal", "debuff" };
        private static readonly string[] Elements = { "fire", "water", "wind", "earth" };

        public static string Of(SpellType type) => Types[(int)type];
        public static string Of(Element element) => Elements[(int)element];

        public static bool TryType(string code, out SpellType type)
        {
            int index = System.Array.IndexOf(Types, code);
            type = (SpellType)(index < 0 ? 0 : index);
            return index >= 0;
        }

        public static Element ElementOf(string code)
        {
            int index = System.Array.IndexOf(Elements, code);
            return (Element)(index < 0 ? 0 : index);
        }
    }
}
