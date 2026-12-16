using System.Collections.Generic;
using System.Globalization;
using ThirtyDays.Flow;
using ThirtyDays.Save;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    /// <summary>
    /// The save and load window: the autosave and the player's slots. Its open button stays on screen during a run,
    /// above every other window; the main menu opens it to load. It asks the GameManager to save, load and delete.
    /// Anything that loses progress needs a second press. The shop's clock stops while it is open.
    /// </summary>
    public class SaveSlotsView : ScreenView
    {
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private Transform rowArea;
        [SerializeField] private SaveSlotRowView rowTemplate;

        private readonly List<SaveSlotRowView> rows = new List<SaveSlotRowView>();
        private bool isOpen;
        private bool pausedBefore;
        // The button waiting for its second press.
        private (int slot, SlotAction action)? asked;

        private void Awake()
        {
            rowTemplate.gameObject.SetActive(false);
            for (int i = 0; i <= game.SlotCount; i++)
            {
                SaveSlotRowView row = Instantiate(rowTemplate, rowArea);
                row.gameObject.name = "Slot " + i;
                row.gameObject.SetActive(true);
                int slot = i;
                row.Pressed += action => Press(slot, action);
                rows.Add(row);
            }

            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
        }

        // After every Update, so the windows underneath have already ignored this Esc.
        private void LateUpdate()
        {
            openButton.gameObject.SetActive(game.State == GameState.Playing && !isOpen);
            if (!isOpen)
                return;

            if (!CanShowIn(game.State))
                isOpen = false;
            else if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                Close();
        }

        private static bool CanShowIn(GameState state) => state == GameState.Playing || state == GameState.MainMenu;

        protected override bool IsVisible(GameState state) => isOpen && CanShowIn(state);

        protected override void OnRunReplaced() => isOpen = false;

        public void Open()
        {
            if (isOpen || !CanShowIn(game.State))
                return;

            isOpen = true;
            asked = null;
            pausedBefore = game.ShopPaused;
            game.ShopPaused = true;
            game.ModalOpen = true;
            Redraw();
        }

        public void Close()
        {
            isOpen = false;
            game.ShopPaused = pausedBefore;
            game.ModalOpen = false;
            Redraw();
        }

        protected override void Draw()
        {
            titleText.text = game.State == GameState.Playing ? "💾 บันทึก / โหลดเกม" : "💾 โหลดเกม";
            for (int slot = 0; slot < rows.Count; slot++)
                rows[slot].Show(Row(game.Slot(slot)));
        }

        private SaveSlotRow Row(SaveSlotInfo info)
        {
            bool playing = game.State == GameState.Playing;
            bool auto = info.slot == SaveManager.AutoSlot;

            return new SaveSlotRow
            {
                title = auto ? "บันทึกอัตโนมัติ" : $"ช่อง {info.slot}",
                detail = Detail(info),
                save = playing && !auto ? Label(info.slot, SlotAction.Save, "บันทึก") : null,
                // During a run the autosave is that run, so there is nothing to load or delete.
                load = info.CanLoad && !(playing && auto) ? Label(info.slot, SlotAction.Load, "โหลด") : null,
                delete = !info.IsEmpty && !(playing && auto) ? Label(info.slot, SlotAction.Delete, "ลบ") : null
            };
        }

        private string Label(int slot, SlotAction action, string label) =>
            asked == (slot, action) ? "กดอีกครั้ง" : label;

        private string Detail(SaveSlotInfo info)
        {
            switch (info.status)
            {
                case LoadStatus.Missing: return "ว่าง";
                case LoadStatus.Corrupted: return "ไฟล์เสียหาย";
                case LoadStatus.Incompatible: return "มาจากเกมเวอร์ชันใหม่กว่า";
            }

            string text = $"วันที่ {info.day} · {game.Config.Phase(info.phase).displayName}\n" +
                          $"💰 {info.money} · ชื่อเสียง {info.reputation}";
            if (info.savedAt.HasValue)
                text += " · " + info.savedAt.Value.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
            if (info.status == LoadStatus.Recovered)
                text += " (ไฟล์สำรอง)";

            return text;
        }

        private void Press(int slot, SlotAction action)
        {
            // Saving into an empty slot loses nothing; everything else asks first.
            bool risky = action != SlotAction.Save || !game.Slot(slot).IsEmpty;
            if (risky && asked != (slot, action))
            {
                asked = (slot, action);
                Redraw();
                return;
            }

            asked = null;
            switch (action)
            {
                case SlotAction.Save:
                    game.SaveToSlot(slot);
                    break;
                case SlotAction.Load:
                    game.LoadSlot(slot);
                    break;
                case SlotAction.Delete:
                    game.DeleteSlot(slot);
                    break;
            }

            Redraw();
        }
    }
}
