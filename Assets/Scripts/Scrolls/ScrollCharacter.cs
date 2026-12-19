using System.Collections.Generic;

namespace Scrolls
{
    /// <summary>Someone who takes a scroll to the fight, and the spells on it.</summary>
    public class ScrollCharacter
    {
        private readonly List<SealedSpell> spells = new List<SealedSpell>();

        public ScrollCharacter(string name)
        {
            Name = name;
        }

        public string Name { get; }
        public IReadOnlyList<SealedSpell> Spells => spells;

        public void AddSpell(SealedSpell spell)
        {
            spells.Add(spell);
        }

        public void ClearSpells()
        {
            spells.Clear();
        }

        /// <summary>False when this type can't be on the same scroll as the spells that are already there.</summary>
        public bool CanMix(SpellType type)
        {
            foreach (SealedSpell spell in spells)
            {
                if (spell.Type != type && (spell.Type.needsOwnScroll || type.needsOwnScroll))
                    return false;
            }

            return true;
        }
    }
}
