using Items;
using UnityEngine;
using UnityEngine.UI;

namespace Recipes
{
    /// <summary>One material in a recipe row: its icon, with a "+" in front unless it is the first one.</summary>
    public class MaterialIconUI : MonoBehaviour
    {
        [SerializeField] private GameObject plus;
        [SerializeField] private Image icon;

        public void Show(Item item, bool isFirst)
        {
            plus.SetActive(!isFirst);
            icon.sprite = item.icon;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
