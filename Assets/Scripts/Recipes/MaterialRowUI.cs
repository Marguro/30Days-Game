using System.Collections.Generic;
using System.Linq;
using Items;
using UnityEngine;

namespace Recipes
{
    /// <summary>A row of material icons with a "+" between them.</summary>
    public class MaterialRowUI : MonoBehaviour
    {
        [SerializeField] private MaterialIconUI iconPrefab;

        private readonly List<MaterialIconUI> icons = new List<MaterialIconUI>();

        public void Show(IEnumerable<Item> materials)
        {
            List<Item> items = materials.Where(item => item != null).ToList();

            // Reuse the icons we already have and only create the missing ones.
            while (icons.Count < items.Count)
                icons.Add(Instantiate(iconPrefab, transform));

            for (int i = 0; i < icons.Count; i++)
            {
                if (i < items.Count)
                    icons[i].Show(items[i], i == 0);
                else
                    icons[i].Hide();
            }
        }
    }
}
