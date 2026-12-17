using ThirtyDays.Flow;
using ThirtyDays.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    /// <summary>
    /// The settings window: the animation switches. It opens from the main menu and during a run, and stops the
    /// shop's clock while open. It reads and writes AnimationSettings only; a run is never changed here.
    /// </summary>
    public class SettingsView : ScreenView
    {
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button masterButton;
        [SerializeField] private Button reducedButton;
        [Tooltip("One per MotionKind, in the same order.")]
        [SerializeField] private Button[] kindButtons;
        [SerializeField] private Button previewButton;
        [SerializeField] private VfxPlayer vfx;

        private static readonly string[] KindNames =
            { "แอนิเมชันเมนูและปุ่ม", "พลิกหน้าหนังสือ", "ฉากเคลื่อนไหว", "เอฟเฟกต์ประกาย", "หน้าจอสั่น" };

        private bool isOpen;
        private bool pausedBefore;

        private void Awake()
        {
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            masterButton.onClick.AddListener(() => AnimationSettings.Master = !AnimationSettings.Master);
            reducedButton.onClick.AddListener(() => AnimationSettings.ReducedMotion = !AnimationSettings.ReducedMotion);
            previewButton.onClick.AddListener(() => vfx.Play("sparkle", (RectTransform)previewButton.transform));
            for (int i = 0; i < kindButtons.Length; i++)
            {
                MotionKind kind = (MotionKind)i;
                kindButtons[i].onClick.AddListener(() => AnimationSettings.Set(kind, !AnimationSettings.IsOn(kind)));
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            AnimationSettings.Changed += Redraw;
        }

        protected override void OnDisable()
        {
            AnimationSettings.Changed -= Redraw;
            base.OnDisable();
        }

        // After every Update, so the windows underneath have already ignored this Esc.
        private void LateUpdate()
        {
            // Another window that stops the game, such as saving, hides the button while it is open.
            openButton.gameObject.SetActive(!isOpen && CanShowIn(game.State) && !game.ModalOpen);
            if (!isOpen)
                return;

            if (!CanShowIn(game.State) || Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                Close();
        }

        private static bool CanShowIn(GameState state) => state == GameState.Playing || state == GameState.MainMenu;

        protected override bool IsVisible(GameState state) => isOpen && CanShowIn(state);

        protected override void OnRunReplaced()
        {
            if (isOpen)
                Close();
        }

        public void Open()
        {
            if (isOpen || game.ModalOpen || !CanShowIn(game.State))
                return;

            isOpen = true;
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
            bool master = AnimationSettings.Master;
            Show(masterButton, "แอนิเมชันทั้งหมด", master);
            Show(reducedButton, "ลดการเคลื่อนไหว", AnimationSettings.ReducedMotion);
            reducedButton.interactable = master;

            for (int i = 0; i < kindButtons.Length; i++)
            {
                MotionKind kind = (MotionKind)i;
                Show(kindButtons[i], KindNames[i], AnimationSettings.IsOn(kind));
                kindButtons[i].interactable = master && (kind == MotionKind.Ui || !AnimationSettings.ReducedMotion);
            }

            previewButton.interactable = AnimationSettings.Allows(MotionKind.Particles);
        }

        private static void Show(Button button, string name, bool on) =>
            button.GetComponentInChildren<TMP_Text>().text = $"{name}: {(on ? "เปิด" : "ปิด")}";
    }
}
