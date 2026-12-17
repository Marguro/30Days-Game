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
        NoInk
    }

    /// <summary>
    /// The characters who need scrolls, and which one the player is writing for.
    /// Sealing puts the drawn spell on that character's scroll and uses 1 ink.
    /// </summary>
    public class ScrollParty : MonoBehaviour
    {
        /// <summary>A party can have up to this many characters.</summary>
        public const int MaxCharacters = 4;

        [Header("Characters")]
        [Tooltip("Up to 4 names. Extra names are ignored.")]
        [SerializeField] private List<string> characterNames = new List<string>();

        [Header("Sealing")]
        [Tooltip("How many spells fit on one scroll.")]
        [SerializeField, Min(1)] private int spellsPerScroll = 3;
        [Tooltip("A drawing with a lower accuracy fails: the ink is used, but the spell isn't put on the scroll.")]
        [SerializeField, Range(0, 100)] private int failBelow = 45;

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

        /// <summary>The drawing wasn't good enough. The ink is gone. It gives the accuracy.</summary>
        public event Action<int> SealFailed;

        public IReadOnlyList<ScrollCharacter> Characters => characters;

        /// <summary>The character the player is writing for.</summary>
        public ScrollCharacter Current { get; private set; }

        public int SpellsPerScroll => spellsPerScroll;

        private void Awake()
        {
            foreach (string characterName in characterNames)
            {
                if (characters.Count == MaxCharacters)
                {
                    Debug.LogWarning($"Scrolls: a party can have only {MaxCharacters} characters. Extra names are ignored.", this);
                    break;
                }
                characters.Add(new ScrollCharacter(characterName));
            }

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

            return SealState.Ready;
        }

        /// <summary>
        /// Uses 1 ink and puts the drawn spell on the scroll, or fails when the accuracy is too low.
        /// Both empty the paper for the next try.
        /// </summary>
        public void Seal()
        {
            if (GetSealState() != SealState.Ready)
                return;

            int accuracy = score.Total;
            SealedSpell spell = new SealedSpell(picker.Type, picker.Element, picker.Level, inkBag.Picked, accuracy, picker.CustomName);
            inkBag.UsePicked();

            if (accuracy < failBelow)
            {
                drawer.Clear();
                SealFailed?.Invoke(accuracy);
                return;
            }

            Current.AddSpell(spell);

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
