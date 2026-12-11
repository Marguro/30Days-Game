using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlayerEnergy
{
    /// <summary>Shows the energy as a number, like "5/6", and as a row of small bars.</summary>
    public class EnergyUI : MonoBehaviour
    {
        [SerializeField] private Energy energy;
        [SerializeField] private TMP_Text amountText;

        [Header("Bars")]
        [SerializeField] private Transform barArea;
        [SerializeField] private Image barPrefab;
        [SerializeField] private Color fullColor = new Color(1f, 0.81f, 0.23f);
        [SerializeField] private Color emptyColor = new Color(0f, 0f, 0f, 0.35f);

        private readonly List<Image> bars = new List<Image>();

        private void Awake()
        {
            // Use the bars that are already in the prefab. Refresh only adds the missing ones.
            barArea.GetComponentsInChildren(true, bars);
        }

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

            while (bars.Count < energy.Max)
                bars.Add(Instantiate(barPrefab, barArea));

            for (int i = 0; i < bars.Count; i++)
            {
                bars[i].gameObject.SetActive(i < energy.Max);
                bars[i].color = i < energy.Current ? fullColor : emptyColor;
            }
        }
    }
}
