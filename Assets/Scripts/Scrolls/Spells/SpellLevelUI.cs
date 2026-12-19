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
        [Tooltip("The small text on a level when the player doesn't own its tome.")]
        [SerializeField] private string lockedText = "No tome";
        [Tooltip("The small text when the player owns the tome, but didn't study it yet.")]
        [SerializeField] private string notStudiedText = "Not studied";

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
            tomes.Changed += ShowLevels;
        }

        private void OnDisable()
        {
            picker.SpellChanged -= ShowLevels;
            tomes.Changed -= ShowLevels;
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
                TomeState state = tomes.GetState(picker.Type, level);

                levelButtons[i].SetName($"{spellLevel.GetName(picker.Element)}\n<size=70%>{GetInfo(spellLevel, state)}</size>");
                levelButtons[i].SetPicked(level == picker.Level);
                levelButtons[i].SetUsable(state == TomeState.Learned);
            }
        }

        // The small text: what the spell does, or why it is locked.
        private string GetInfo(SpellLevel spellLevel, TomeState state)
        {
            switch (state)
            {
                case TomeState.NotOwned:
                    return lockedText;
                case TomeState.NotStudied:
                    return notStudiedText;
                case TomeState.Studying:
                    return $"{TomeShelf.GetNightsText(tomes.NightsLeft)} left";
                default:
                    return spellLevel.Info;
            }
        }
    }
}
