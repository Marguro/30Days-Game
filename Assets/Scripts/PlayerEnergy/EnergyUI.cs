using TMPro;
using UnityEngine;

namespace PlayerEnergy
{
    /// <summary>Shows the energy, like "5/6".</summary>
    public class EnergyUI : MonoBehaviour
    {
        [SerializeField] private Energy energy;
        [SerializeField] private TMP_Text amountText;

        private void OnEnable()
        {
            energy.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            energy.Changed -= Refresh;
        }

        private void Refresh()
        {
            amountText.text = $"{energy.Current}/{energy.Max}";
        }
    }
}
