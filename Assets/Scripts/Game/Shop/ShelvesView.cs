using System.Collections.Generic;
using ThirtyDays.Core;
using ThirtyDays.Flow;
using ThirtyDays.UI;
using UnityEngine;

namespace ThirtyDays.Shop
{
    /// <summary>
    /// Draws the shelves from the run: which units exist at the current shop level and what is on them.
    /// It only reads the game. Stocking the shelf is done by ShopSystem and this redraws when it changes.
    /// Put this on an object that stays active and drag the object that holds the shelf units into Content.
    /// </summary>
    public class ShelvesView : ScreenView
    {

        [SerializeField] private ShelfUnit[] units;

        /// <summary>The shelves in use at the current shop level, in order. Customers walk to these.</summary>
        public IEnumerable<ShelfUnit> VisibleUnits
        {
            get
            {
                int level = game.Session != null ? game.Session.State.ShopLevel : 1;
                foreach (ShelfUnit unit in units)
                    if (unit.VisibleFromLevel <= level)
                        yield return unit;
            }
        }

        protected override bool IsVisible(GameState state) => state == GameState.Playing;

        protected override void Draw()
        {
            RunState run = game.Session.State;

            int shown = 0;
            foreach (ShelfUnit unit in units)
                if (unit.VisibleFromLevel <= run.ShopLevel)
                    shown++;

            int slots = units.Length > 0 ? units[0].Slots : 0;
            List<string>[] layout = ShelfLayout.Distribute(run.inventory.shelf, shown, slots);

            int next = 0;
            foreach (ShelfUnit unit in units)
            {
                bool visible = unit.VisibleFromLevel <= run.ShopLevel;
                unit.gameObject.SetActive(visible);
                if (visible)
                    unit.Show(layout[next++].ConvertAll(game.Config.FindProduct));
            }
        }
    }
}
