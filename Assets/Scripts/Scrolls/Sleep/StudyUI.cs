using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Scrolls
{
    /// <summary>The window that asks which tome to study tonight. SleepUI opens it.</summary>
    public class StudyUI : MonoBehaviour
    {
        [Tooltip("The Tomes object inside ScrollPaper.")]
        [SerializeField] private TomeShelf tomes;

        [Header("Parts of the prefab")]
        [Tooltip("The part that opens and closes.")]
        [SerializeField] private GameObject window;
        [Tooltip("Needs a Vertical Layout Group. The tome buttons are made in it.")]
        [SerializeField] private Transform tomeList;
        [SerializeField] private SpellButtonUI tomeButtonPrefab;
        [SerializeField] private Button skipButton;

        // One button for every tome, in the same order as the tomes.
        private readonly List<SpellButtonUI> tomeButtons = new List<SpellButtonUI>();

        /// <summary>The player picked a tome, or chose not to study.</summary>
        public event Action Answered;

        /// <summary>True while the window waits for an answer.</summary>
        public bool IsOpen => window.activeSelf;

        private void Awake()
        {
            foreach (TomeShelf.Tome tome in tomes.Tomes)
                MakeButton(tome);

            skipButton.onClick.AddListener(Answer);
            window.SetActive(false);
        }

        /// <summary>Opens the window. False when there is nothing to study, so the window stays closed.</summary>
        public bool TryOpen()
        {
            bool hasTome = false;
            for (int i = 0; i < tomeButtons.Count; i++)
            {
                bool canStudy = tomes.CanStudy(tomes.Tomes[i]);
                tomeButtons[i].gameObject.SetActive(canStudy);
                hasTome |= canStudy;
            }

            window.SetActive(hasTome);
            return hasTome;
        }

        // For example "Meteor... · 2 nights".
        private void MakeButton(TomeShelf.Tome tome)
        {
            string spellName = tome.type.levels[tome.level - 1].ShortName;
            string nights = tome.studyNights == 1 ? "1 night" : $"{tome.studyNights} nights";

            SpellButtonUI button = Instantiate(tomeButtonPrefab, tomeList);
            button.SetName($"{spellName} · {nights}");
            button.Clicked += () => PickTome(tome);
            tomeButtons.Add(button);
        }

        private void PickTome(TomeShelf.Tome tome)
        {
            tomes.Study(tome);
            Answer();
        }

        private void Answer()
        {
            window.SetActive(false);
            Answered?.Invoke();
        }
    }
}
