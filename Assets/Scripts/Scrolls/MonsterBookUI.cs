using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Scrolls
{
    /// <summary>
    /// The pages of the monster book. The normal monsters come first,
    /// then the bosses start on a new page. SpellBookUI turns the pages.
    /// </summary>
    public class MonsterBookUI : MonoBehaviour
    {
        // One page of the book: its title and the monsters on it.
        private class Page
        {
            public bool isBossPage;
            public List<MonsterEntryUI> entries = new List<MonsterEntryUI>();
        }

        [Tooltip("The Monsters object inside ScrollPaper.")]
        [SerializeField] private MonsterBook monsterBook;
        [Tooltip("The Spell object inside ScrollPaper.")]
        [SerializeField] private SpellPicker picker;

        [Header("Pages")]
        [Tooltip("How many normal monsters fit on one page.")]
        [SerializeField, Min(1)] private int monstersPerPage = 3;
        [Tooltip("How many bosses fit on one page.")]
        [SerializeField, Min(1)] private int bossesPerPage = 4;
        [SerializeField] private string monsterTitle = "Monsters";
        [SerializeField] private string bossTitle = "Bosses";

        [Header("Parts of the prefab")]
        [SerializeField] private MonsterEntryUI entryPrefab;
        [Tooltip("Needs a Vertical Layout Group. The monsters of the left page are made in it.")]
        [SerializeField] private Transform leftPage;
        [SerializeField] private Transform rightPage;
        [SerializeField] private TMP_Text leftTitle;
        [SerializeField] private TMP_Text rightTitle;

        private readonly List<Page> pages = new List<Page>();
        private readonly List<MonsterEntryUI> entries = new List<MonsterEntryUI>();
        // For every entry, the number of its monster in the MonsterBook list.
        private readonly List<int> entryMonsters = new List<int>();
        private int shownSpread;

        /// <summary>A weakness button was clicked, so the book can close.</summary>
        public event Action ElementPicked;

        /// <summary>How many times you can turn the page. Two pages are seen together.</summary>
        public int SpreadCount => Mathf.Max(1, Mathf.CeilToInt(pages.Count / 2f));

        private void Awake()
        {
            MakePages(false);
            MakePages(true);
        }

        private void OnEnable()
        {
            monsterBook.Changed += ShowMonsters;
            ShowMonsters();
        }

        private void OnDisable()
        {
            monsterBook.Changed -= ShowMonsters;
        }

        // Puts the normal monsters, or the bosses, on new pages.
        private void MakePages(bool bosses)
        {
            int perPage = bosses ? bossesPerPage : monstersPerPage;
            Page page = null;

            for (int i = 0; i < monsterBook.Count; i++)
            {
                if (monsterBook.GetMonster(i).isBoss != bosses)
                    continue;

                if (page == null || page.entries.Count == perPage)
                {
                    page = new Page();
                    page.isBossPage = bosses;
                    pages.Add(page);
                }

                // Pages go left, right, left, right...
                Transform parent = pages.Count % 2 == 1 ? leftPage : rightPage;
                MonsterEntryUI entry = Instantiate(entryPrefab, parent);
                entry.WeaknessClicked += PickElement;
                entry.name = "Entry " + monsterBook.GetMonster(i).displayName;
                page.entries.Add(entry);
                entries.Add(entry);
                entryMonsters.Add(i);
            }
        }

        public void ShowSpread(int spread)
        {
            shownSpread = spread;

            for (int i = 0; i < pages.Count; i++)
            {
                foreach (MonsterEntryUI entry in pages[i].entries)
                    entry.gameObject.SetActive(i / 2 == spread);
            }

            leftTitle.text = GetTitle(spread * 2);
            rightTitle.text = GetTitle(spread * 2 + 1);
        }

        private string GetTitle(int pageIndex)
        {
            if (pageIndex >= pages.Count)
                return "";

            string title = pages[pageIndex].isBossPage ? bossTitle : monsterTitle;

            // The first page also says how many monsters were seen.
            if (pageIndex == 0)
                title += $" <size=60%>Seen {monsterBook.SeenCount}/{monsterBook.Count}</size>";

            return title;
        }

        private void ShowMonsters()
        {
            for (int i = 0; i < entries.Count; i++)
            {
                int monster = entryMonsters[i];
                entries[i].Show(monsterBook.GetMonster(monster), monsterBook.IsSeen(monster));
            }

            ShowSpread(shownSpread);
        }

        private void PickElement(SpellElement element)
        {
            picker.PickElement(element);
            ElementPicked?.Invoke();
        }
    }
}
