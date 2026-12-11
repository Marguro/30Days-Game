using TMPro;
using UnityEngine;

namespace Recipes
{
    /// <summary>One failed experiment in the book: the materials the player tried.</summary>
    public class FailedMixUI : MonoBehaviour
    {
        [SerializeField] private MaterialRowUI materialRow;
        [SerializeField] private TMP_Text namesText;

        public void Show(FailedMix mix)
        {
            materialRow.Show(mix.materials);
            namesText.text = Recipe.GetNames(mix.materials);
        }
    }
}
