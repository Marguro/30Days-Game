using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrolls
{
    /// <summary>One monster on a page of the monster book.</summary>
    public class MonsterEntryUI : MonoBehaviour
    {
        [SerializeField] private Image picture;
        [Tooltip("The big ? for a monster that wasn't seen yet.")]
        [SerializeField] private GameObject unknownMark;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text infoText;
        [Tooltip("Picks the element the monster is weak to.")]
        [SerializeField] private Button weaknessButton;
        [SerializeField] private TMP_Text weaknessButtonText;

        [Header("Text")]
        [SerializeField] private string unknownName = "???";
        [SerializeField] private string unknownInfo = "Not seen yet. Meet it in a fight to learn more.";

        /// <summary>The weakness button was clicked. It gives the element.</summary>
        public event Action<SpellElement> WeaknessClicked;

        private MonsterInfo monster;

        private void Awake()
        {
            weaknessButton.onClick.AddListener(() => WeaknessClicked?.Invoke(monster.weakTo));
        }

        public void Show(MonsterInfo newMonster, bool isSeen)
        {
            monster = newMonster;
            unknownMark.SetActive(!isSeen);
            picture.gameObject.SetActive(isSeen);
            weaknessButton.gameObject.SetActive(isSeen);

            // Bosses show BOSS even before they are seen.
            string boss = monster.isBoss ? " <size=70%>BOSS</size>" : "";

            if (!isSeen)
            {
                nameText.text = unknownName + boss;
                infoText.text = unknownInfo;
                return;
            }

            // Without a picture, the circle gets the color of the monster's element.
            picture.color = monster.picture != null ? Color.white : monster.element.guideColor;
            if (monster.picture != null)
                picture.sprite = monster.picture;

            nameText.text = $"{monster.displayName}{boss} <size=70%>{monster.element.displayName}</size>";
            infoText.text = $"Weak to: <b>{monster.weakTo.displayName}</b>\n<i>{monster.description}</i>";
            weaknessButtonText.text = $"Use {monster.weakTo.displayName}";
        }
    }
}
