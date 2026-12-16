using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    public enum SlotAction
    {
        Save,
        Load,
        Delete
    }

    /// <summary>What one row of the slot window shows. A button with no label is hidden.</summary>
    public struct SaveSlotRow
    {
        public string title;
        public string detail;
        public string save;
        public string load;
        public string delete;
    }

    /// <summary>One slot in the slot window. It only shows what it is given and reports presses.</summary>
    public class SaveSlotRowView : MonoBehaviour
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private Button saveButton;
        [SerializeField] private Button loadButton;
        [SerializeField] private Button deleteButton;

        public event Action<SlotAction> Pressed;

        private void Awake()
        {
            saveButton.onClick.AddListener(() => Pressed?.Invoke(SlotAction.Save));
            loadButton.onClick.AddListener(() => Pressed?.Invoke(SlotAction.Load));
            deleteButton.onClick.AddListener(() => Pressed?.Invoke(SlotAction.Delete));
        }

        public void Show(SaveSlotRow row)
        {
            titleText.text = row.title;
            detailText.text = row.detail;
            Fill(saveButton, row.save);
            Fill(loadButton, row.load);
            Fill(deleteButton, row.delete);
        }

        private static void Fill(Button button, string label)
        {
            button.gameObject.SetActive(label != null);
            if (label != null)
                button.GetComponentInChildren<TMP_Text>().text = label;
        }
    }
}
