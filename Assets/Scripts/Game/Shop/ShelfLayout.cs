using System.Collections.Generic;
using ThirtyDays.Core;

namespace ThirtyDays.Shop
{
    /// <summary>
    /// Decides which item goes in which slot of which shelf unit. Plain C#, so it can be tested without a scene.
    /// Items are dealt out one unit at a time, so every visible unit looks stocked, like the web prototype.
    /// </summary>
    public static class ShelfLayout
    {
        /// <summary>
        /// One list of item IDs per unit, one entry per item (a stack of 3 gives 3 entries).
        /// Items that don't fit in <paramref name="slotsPerUnit"/> slots are not shown.
        /// </summary>
        public static List<string>[] Distribute(IReadOnlyList<Stack> shelf, int unitCount, int slotsPerUnit)
        {
            var units = new List<string>[unitCount < 0 ? 0 : unitCount];
            for (int i = 0; i < units.Length; i++)
                units[i] = new List<string>();

            if (units.Length == 0 || shelf == null)
                return units;

            int placed = 0;
            foreach (Stack stack in shelf)
            {
                if (stack == null || string.IsNullOrEmpty(stack.id))
                    continue;

                for (int n = 0; n < stack.count; n++)
                {
                    List<string> unit = units[placed % units.Length];
                    if (unit.Count < slotsPerUnit)
                        unit.Add(stack.id);

                    placed++;
                }
            }

            return units;
        }
    }
}
