using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Scrolls
{
    /// <summary>
    /// The two book covers on the desk and the book window.
    /// The spell book has the spell list on its first pages and the mastery table on the next ones.
    /// </summary>
    public class SpellBookUI : MonoBehaviour
    {
        [Tooltip("The Book object inside ScrollPaper.")]
        [SerializeField] private SpellBook book;
        [Tooltip("The Tomes object inside ScrollPaper.")]
        [SerializeField] private TomeShelf tomes;
        [Tooltip("The Monsters object inside ScrollPaper.")]
        [SerializeField] private MonsterBook monsterBook;

        [Header("Spell list")]
        [Tooltip("How many types fit on one page of the spell list.")]
        [SerializeField, Min(1)] private int typesPerPage = 2;
        [Tooltip("Shown for a level that is still locked.")]
        [SerializeField] private string lockedName = "???";
        [SerializeField] private string lockedInfo = "Buy its tome";
        [Tooltip("Shown when the player owns the tome, but didn't study it yet.")]
        [SerializeField] private string notStudiedInfo = "Study its tome at night";
        [Tooltip("The text of a locked level is this color.")]
        [SerializeField] private Color lockedColor = new Color(0.6f, 0.53f, 0.45f);
        [Tooltip("The color of the AUTO tag.")]
        [SerializeField] private Color autoColor = new Color(0.18f, 0.55f, 0.24f);
        [Tooltip("The color of the ACTIVE tag.")]
        [SerializeField] private Color activeColor = new Color(0.8f, 0.55f, 0f);

        [Header("Keys")]
        [Tooltip("Opens the book on the tab used last, and closes it again.")]
        [SerializeField] private Key openKey = Key.B;
        [SerializeField] private Key closeKey = Key.Escape;
        [Tooltip("The keys do nothing while the sleep window is open.")]
        [SerializeField] private SleepUI sleepUI;

        [Header("Covers")]
        [SerializeField] private Button monsterCover;
        [SerializeField] private TMP_Text monsterCoverText;
        [SerializeField] private Button spellCover;
        [SerializeField] private TMP_Text spellCoverText;
        [Tooltip("The small text under the covers.")]
        [SerializeField] private TMP_Text hintText;
        [Tooltip("Shown with a keyboard. {0} becomes the open key.")]
        [SerializeField] private string keyHint = "Click a book or press {0}";
        [Tooltip("Shown on a phone, which has no keyboard.")]
        [SerializeField] private string touchHint = "Tap a book to open it";

        [Header("Window")]
        [Tooltip("The part that opens and closes.")]
        [SerializeField] private GameObject window;
        [SerializeField] private Button closeButton;
        [SerializeField] private SpellButtonUI monsterTab;
        [SerializeField] private SpellButtonUI spellTab;
        [SerializeField] private MonsterBookUI monsterPages;
        [Tooltip("Two pages that are seen together. The spell list first, then the mastery table.")]
        [SerializeField] private List<GameObject> spellSpreads = new List<GameObject>();
        [Tooltip("The pages of the spell list, from left to right.")]
        [SerializeField] private List<TMP_Text> spellListPages = new List<TMP_Text>();
        [SerializeField] private MasteryTableUI masteryTable;

        [Header("Turning pages")]
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private TMP_Text pageText;

        // Starts on true, so the first B opens the spell book.
        private bool isSpellTab = true;
        private int spread;

        private void Awake()
        {
            monsterCover.onClick.AddListener(OpenMonsters);
            spellCover.onClick.AddListener(OpenSpells);
            closeButton.onClick.AddListener(Close);
            monsterTab.Clicked += () => ShowTab(false);
            spellTab.Clicked += () => ShowTab(true);
            previousButton.onClick.AddListener(() => ShowSpread(spread - 1));
            nextButton.onClick.AddListener(() => ShowSpread(spread + 1));
            masteryTable.BoxClicked += Close;
            monsterPages.ElementPicked += Close;
        }

        private void OnEnable()
        {
            book.Changed += ShowCover;
            monsterBook.Changed += ShowCover;
        }

        private void OnDisable()
        {
            book.Changed -= ShowCover;
            monsterBook.Changed -= ShowCover;
        }

        private void Start()
        {
            window.SetActive(false);
            ShowCover();
        }

        private void Update()
        {
            CheckKeys();
        }

        public void OpenSpells()
        {
            Open(true);
        }

        public void OpenMonsters()
        {
            Open(false);
        }

        public void Close()
        {
            window.SetActive(false);
        }

        private void CheckKeys()
        {
            // A phone has no keyboard.
            Keyboard keyboard = Keyboard.current;
            hintText.text = keyboard != null ? string.Format(keyHint, openKey) : touchHint;
            if (keyboard == null || IsTyping() || sleepUI.IsOpen)
                return;

            bool isOpen = window.activeSelf;
            if (isOpen && (keyboard[openKey].wasPressedThisFrame || keyboard[closeKey].wasPressedThisFrame))
                Close();
            else if (!isOpen && keyboard[openKey].wasPressedThisFrame)
                Open(isSpellTab);
        }

        // True while the player types in a text box, for example the spell name, so B is a letter there.
        private bool IsTyping()
        {
            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return selected != null && selected.TryGetComponent(out TMP_InputField input) && input.isFocused;
        }

        private void Open(bool showSpells)
        {
            window.SetActive(true);
            ShowTab(showSpells);
        }

        private void ShowCover()
        {
            spellCoverText.text = $"Spell Book\n<size=70%>Written {book.WrittenCount}/{book.TotalCount}</size>";
            monsterCoverText.text = $"Monster Book\n<size=70%>Seen {monsterBook.SeenCount}/{monsterBook.Count}</size>";
        }

        private void ShowTab(bool showSpells)
        {
            isSpellTab = showSpells;
            monsterTab.SetPicked(!showSpells);
            spellTab.SetPicked(showSpells);
            monsterPages.gameObject.SetActive(!showSpells);

            // A tome can be learned while the book is closed, so the list is written again.
            if (showSpells)
                WriteSpellList();

            ShowSpread(0);
        }

        private void ShowSpread(int newSpread)
        {
            int spreadCount = isSpellTab ? spellSpreads.Count : monsterPages.SpreadCount;
            spread = Mathf.Clamp(newSpread, 0, spreadCount - 1);

            for (int i = 0; i < spellSpreads.Count; i++)
                spellSpreads[i].SetActive(isSpellTab && i == spread);

            if (!isSpellTab)
                monsterPages.ShowSpread(spread);

            previousButton.interactable = spread > 0;
            nextButton.interactable = spread < spreadCount - 1;
            pageText.text = $"{spread + 1} / {spreadCount}";
        }

        private void WriteSpellList()
        {
            for (int page = 0; page < spellListPages.Count; page++)
            {
                string text = "";
                for (int i = page * typesPerPage; i < (page + 1) * typesPerPage && i < book.Types.Count; i++)
                    text += GetTypeText(book.Types[i]);

                spellListPages[page].text = text;
            }
        }

        private string GetTypeText(SpellType type)
        {
            string text = $"<size=120%><b>{type.displayName}</b></size>\n";

            for (int i = 0; i < type.levels.Count; i++)
            {
                SpellLevel spellLevel = type.levels[i];
                int level = i + 1;
                string tag = GetModeTag(spellLevel);

                if (tomes.IsOpen(type, level))
                {
                    text += $"<b>{GetLevelName(spellLevel)}</b> {tag}\n";
                    text += $"<size=80%>{spellLevel.Description} · {spellLevel.CooldownText}</size>\n";
                }
                else
                {
                    // A locked level shows its mode, but not its name.
                    string grey = ColorUtility.ToHtmlStringRGB(lockedColor);
                    text += $"<color=#{grey}><b>{lockedName}</b></color> {tag}\n";
                    text += $"<size=80%><color=#{grey}>{GetLockedInfo(type, level)}</color></size>\n";
                }
            }

            return text + "\n";
        }

        // A small colored AUTO or ACTIVE after the name.
        private string GetModeTag(SpellLevel spellLevel)
        {
            Color color = spellLevel.Mode == SpellMode.Auto ? autoColor : activeColor;
            return $"<size=70%><b><color=#{ColorUtility.ToHtmlStringRGB(color)}>{spellLevel.ModeTag}</color></b></size>";
        }

        // For example "Buy its tome · Reputation 50", or "1 night left" while the player studies it.
        private string GetLockedInfo(SpellType type, int level)
        {
            TomeState state = tomes.GetState(type, level);
            if (state == TomeState.Studying)
                return $"{TomeShelf.GetNightsText(tomes.NightsLeft)} left";

            if (state == TomeState.NotStudied)
                return notStudiedInfo;

            int reputation = tomes.GetRequiredReputation(type, level);
            return reputation > 0 ? $"{lockedInfo} · Reputation {reputation}" : lockedInfo;
        }

        // Fire Bolt / Water Lance / Gust Bolt / Stone Shard, or just Fireball when every element has the same name.
        private string GetLevelName(SpellLevel level)
        {
            List<string> names = new List<string>();
            foreach (SpellElement element in book.Elements)
            {
                string elementName = level.GetName(element);
                if (!names.Contains(elementName))
                    names.Add(elementName);
            }

            return string.Join(" / ", names);
        }
    }
}
