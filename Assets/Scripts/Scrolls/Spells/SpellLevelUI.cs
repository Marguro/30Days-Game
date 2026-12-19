using System.Collections.Generic;
using UnityEngine;

namespace Scrolls
{
    /// <summary>The buttons to pick the level of the spell. Their names change with the type and the element.</summary>
    public class SpellLevelUI : MonoBehaviour
    {
        [Tooltip("The Spell object inside ScrollPaper.")]
        [SerializeField] private SpellPicker picker;
        [Tooltip("The Tomes object inside ScrollPaper.")]
        [SerializeField] private TomeShelf tomes;

        [Header("Parts of the prefab")]
        [Tooltip("The first button is level 1.")]
        [SerializeField] private List<SpellButtonUI> levelButtons = new List<SpellButtonUI>();
        [Tooltip("The small text on a locked level.")]
        [SerializeField] private string lockedText = "No tome";

        private void Awake()
        {
            for (int i = 0; i < levelButtons.Count; i++)
            {
                int level = i + 1;
                levelButtons[i].Clicked += () => picker.PickLevel(level);
            }
        }

        private void OnEnable()
        {
            picker.SpellChanged += ShowLevels;
        }

        private void OnDisable()
        {
            picker.SpellChanged -= ShowLevels;
        }

        private void Start()
        {
            ShowLevels();
        }

        private void ShowLevels()
        {
            for (int i = 0; i < levelButtons.Count; i++)
            {
                int level = i + 1;
                bool exists = level <= picker.Type.levels.Count;
                levelButtons[i].gameObject.SetActive(exists);
                if (!exists)
                    continue;

                SpellLevel spellLevel = picker.Type.levels[i];
                bool isOpen = tomes.IsOpen(picker.Type, level);
                string info = isOpen ? spellLevel.Info : lockedText;

                levelButtons[i].SetName($"{spellLevel.GetName(picker.Element)}\n<size=70%>{info}</size>");
                levelButtons[i].SetPicked(level == picker.Level);
                levelButtons[i].SetUsable(isOpen);
            }
        }
    }
}
