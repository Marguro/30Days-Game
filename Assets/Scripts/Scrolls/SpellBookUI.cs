using System.Collections.Generic;
using TMPro;
using UnityEngine;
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
        [SerializeField] private string lockedInfo = "No tome";

        [Header("Covers")]
        [SerializeField] private Button monsterCover;
        [SerializeField] private TMP_Text monsterCoverText;
        [SerializeField] private Button spellCover;
        [SerializeField] private TMP_Text spellCoverText;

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

        private bool isSpellTab;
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

        public void OpenSpells()
        {
            window.SetActive(true);
            ShowTab(true);
        }

        public void OpenMonsters()
        {
            window.SetActive(true);
            ShowTab(false);
        }

        public void Close()
        {
            window.SetActive(false);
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
                int level = i + 1;
                if (tomes.IsOpen(type, level))
                    text += $"<b>{GetLevelName(type.levels[i])}</b>\n<size=80%>{type.levels[i].Info}</size>\n";
                else
                    text += $"{lockedName}\n<size=80%>{lockedInfo}</size>\n";
            }

            return text + "\n";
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
