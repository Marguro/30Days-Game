using System.Collections.Generic;
using ThirtyDays.Core;
using ThirtyDays.Flow;
using ThirtyDays.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    /// <summary>
    /// One button per activity in the GameConfig, greyed out when the phase or energy doesn't allow it.
    /// The number keys are a second way in; they go through the same check and show why it failed.
    /// The activities have no gameplay yet: doing one only pays its energy.
    /// </summary>
    public class ActivityPanelView : ScreenView
    {
        [SerializeField] private Button buttonTemplate;
        [SerializeField] private Transform buttonArea;
        [Tooltip("Number keys do nothing while one of these windows is open.")]
        [SerializeField] private GameObject[] blockers;
        [SerializeField] private PopUpBook book;

        private readonly List<Button> buttons = new List<Button>();

        private void Awake()
        {
            buttonTemplate.gameObject.SetActive(false);
            foreach (ActivityDefinition activity in game.Config.activities)
            {
                Button button = Instantiate(buttonTemplate, buttonArea);
                button.gameObject.name = activity.id;
                button.gameObject.SetActive(true);

                string id = activity.id;
                button.onClick.AddListener(() => Perform(id));
                buttons.Add(button);
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || game.State != GameState.Playing || Covered())
                return;

            for (int i = 0; i < buttons.Count && i < 9; i++)
            {
                if (keyboard[Key.Digit1 + i].wasPressedThisFrame)
                    Perform(game.Config.activities[i].id);
            }
        }

        private bool Covered()
        {
            if (game.ModalOpen || book != null && book.IsTurning)
                return true;

            foreach (GameObject window in blockers)
            {
                if (window.activeInHierarchy)
                    return true;
            }

            return false;
        }

        protected override bool IsVisible(GameState state) => state == GameState.Playing;

        protected override void Draw()
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                ActivityDefinition activity = game.Config.activities[i];
                buttons[i].interactable = game.Session.CanPerform(activity, out _);

                string cost = activity.energyCost > 0 ? $" (พลังงาน {activity.energyCost})" : "";
                buttons[i].GetComponentInChildren<TMP_Text>().text = $"{i + 1}. {activity.displayName}{cost}";
            }
        }

        private void Perform(string id)
        {
            if (game.PerformActivity(id) && !game.HasActivityHandler(id))
                game.Show($"{game.Config.FindActivity(id).displayName} (ระบบนี้ยังไม่พร้อม)");
        }
    }
}
