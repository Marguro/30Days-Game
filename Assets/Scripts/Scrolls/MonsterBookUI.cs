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
        // One monster on a page: the entry on the screen, its monster and its page.
        private class Entry
        {
            public MonsterEntryUI ui;
            public int monster;
            public int page;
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

        private readonly List<Entry> entries = new List<Entry>();
        // One for every page: true for a page of bosses.
        private readonly List<bool> isBossPage = new List<bool>();
        private int shownSpread;

        /// <summary>A weakness button was clicked, so the book can close.</summary>
        public event Action ElementPicked;

        /// <summary>How many times you can turn the page. Two pages are seen together.</summary>
        public int SpreadCount => Mathf.Max(1, Mathf.CeilToInt(isBossPage.Count / 2f));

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
            int onThisPage = perPage;

            for (int i = 0; i < monsterBook.Count; i++)
            {
                if (monsterBook.GetMonster(i).isBoss != bosses)
                    continue;

                // The page is full, so start a new one.
                if (onThisPage == perPage)
                {
                    isBossPage.Add(bosses);
                    onThisPage = 0;
                }

                Entry entry = new Entry();
                entry.monster = i;
                entry.page = isBossPage.Count - 1;

                // Pages go left, right, left, right...
                Transform parent = entry.page % 2 == 0 ? leftPage : rightPage;
                entry.ui = Instantiate(entryPrefab, parent);
                entry.ui.name = "Entry " + monsterBook.GetMonster(i).displayName;
                entry.ui.WeaknessClicked += PickElement;

                entries.Add(entry);
                onThisPage++;
            }
        }

        public void ShowSpread(int spread)
        {
            shownSpread = spread;

            foreach (Entry entry in entries)
                entry.ui.gameObject.SetActive(entry.page / 2 == spread);

            leftTitle.text = GetTitle(spread * 2);
            rightTitle.text = GetTitle(spread * 2 + 1);
        }

        private string GetTitle(int pageIndex)
        {
            if (pageIndex >= isBossPage.Count)
                return "";

            string title = isBossPage[pageIndex] ? bossTitle : monsterTitle;

            // The first page also says how many monsters were seen.
            if (pageIndex == 0)
                title += $" <size=60%>Seen {monsterBook.SeenCount}/{monsterBook.Count}</size>";

            return title;
        }

        private void ShowMonsters()
        {
            foreach (Entry entry in entries)
                entry.ui.Show(monsterBook.GetMonster(entry.monster), monsterBook.IsSeen(entry.monster));

            ShowSpread(shownSpread);
        }

        private void PickElement(SpellElement element)
        {
            picker.PickElement(element);
            ElementPicked?.Invoke();
        }
    }
}
