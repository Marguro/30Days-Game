using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scrolls
{
    /// <summary>Tells if the spell can be sealed now, or why not.</summary>
    public enum SealState
    {
        Ready,
        NothingDrawn,
        ScrollFull,
        CantMix,
        NoInk,
        AccuracyTooLow
    }

    /// <summary>
    /// The characters who need scrolls, and which one the player is writing for.
    /// Sealing puts the drawn spell on that character's scroll and uses 1 ink.
    /// </summary>
    public class ScrollParty : MonoBehaviour
    {
        [Header("Characters")]
        [SerializeField] private List<string> characterNames = new List<string>();

        [Header("Sealing")]
        [Tooltip("How many spells fit on one scroll.")]
        [SerializeField, Min(1)] private int spellsPerScroll = 3;
        [Tooltip("A drawing with a lower accuracy can't be sealed. 0 accepts every drawing.")]
        [SerializeField, Range(0, 100)] private int minimumAccuracy = 0;

        [Header("Parts of the prefab")]
        [SerializeField] private SpellPicker picker;
        [SerializeField] private ScrollDrawer drawer;
        [SerializeField] private ScrollScore score;
        [SerializeField] private InkBag inkBag;

        private readonly List<ScrollCharacter> characters = new List<ScrollCharacter>();

        /// <summary>The character, a scroll, the ink or the drawing changed, so the screen has to be updated.</summary>
        public event Action Changed;

        /// <summary>A spell was just put on a scroll.</summary>
        public event Action<SealedSpell> SpellSealed;

        public IReadOnlyList<ScrollCharacter> Characters => characters;

        /// <summary>The character the player is writing for.</summary>
        public ScrollCharacter Current { get; private set; }

        public int SpellsPerScroll => spellsPerScroll;
        public int MinimumAccuracy => minimumAccuracy;

        private void Awake()
        {
            foreach (string characterName in characterNames)
                characters.Add(new ScrollCharacter(characterName));

            if (characters.Count > 0)
                Current = characters[0];
            else
                Debug.LogWarning("Scrolls: add at least one name to Character Names.", this);
        }

        // The score changes after every line, after erasing, and after picking another spell.
        private void OnEnable()
        {
            score.ScoreChanged += SendChanged;
            inkBag.Changed += UseInk;
        }

        private void OnDisable()
        {
            score.ScoreChanged -= SendChanged;
            inkBag.Changed -= UseInk;
        }

        private void Start()
        {
            UseInk();
        }

        public void PickCharacter(ScrollCharacter character)
        {
            Current = character;
            SendChanged();
        }

        public SealState GetSealState()
        {
            if (Current.Spells.Count >= spellsPerScroll)
                return SealState.ScrollFull;

            if (!Current.CanMix(picker.Type))
                return SealState.CantMix;

            if (!inkBag.HasPickedInk)
                return SealState.NoInk;

            if (drawer.Points.Count == 0)
                return SealState.NothingDrawn;

            if (score.Total < minimumAccuracy)
                return SealState.AccuracyTooLow;

            return SealState.Ready;
        }

        /// <summary>Puts the drawn spell on the scroll, and empties the paper for the next one.</summary>
        public void Seal()
        {
            if (GetSealState() != SealState.Ready)
                return;

            SealedSpell spell = new SealedSpell(picker.Type, picker.Element, picker.Level, inkBag.Picked, score.Total, picker.CustomName);
            Current.AddSpell(spell);
            inkBag.UsePicked();

            // This also sends Changed, because the score goes back to 0.
            drawer.Clear();
            SpellSealed?.Invoke(spell);
        }

        // The drawing gets the color of the picked ink.
        private void UseInk()
        {
            if (inkBag.Picked != null)
                drawer.SetInkColor(inkBag.Picked.color);

            SendChanged();
        }

        private void SendChanged()
        {
            Changed?.Invoke();
        }
    }
}
