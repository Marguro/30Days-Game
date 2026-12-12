using PlayerEnergy;
using UnityEngine;

namespace Upgrades
{
    /// <summary>
    /// Gives the energy the max of the kitchen level. It reads the level when it is shown,
    /// and changes again when the player buys a level.
    /// It can be on more than one object (the pot and the Upgrades window): setting the same max twice does nothing.
    /// </summary>
    public class KitchenEnergy : MonoBehaviour
    {
        [SerializeField] private KitchenProgress progress;
        [SerializeField] private Energy energy;

        private void OnEnable()
        {
            progress.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            progress.Changed -= Refresh;
        }

        private void Refresh()
        {
            energy.SetMax(progress.Current.maxEnergy);
        }
    }
}
