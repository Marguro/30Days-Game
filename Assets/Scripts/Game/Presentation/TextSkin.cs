using TMPro;
using UnityEngine;

namespace ThirtyDays.Presentation
{
    /// <summary>Gives a text the colour that reads well on the background of this role. Its see-through amount is kept.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(TMP_Text))]
    public class TextSkin : MonoBehaviour
    {
        [SerializeField] private UiTheme theme;
        [SerializeField] private UiRole background;
        [SerializeField] private bool accent;

        private void OnEnable()
        {
            if (theme != null)
                theme.Changed += Apply;

            Apply();
        }

        private void OnDisable()
        {
            if (theme != null)
                theme.Changed -= Apply;
        }

        public void Apply()
        {
            UiStyle style = theme != null ? theme.Style(background) : null;
            if (style == null)
                return;

            var text = GetComponent<TMP_Text>();
            Color color = accent ? style.accentColor : style.textColor;
            color.a = text.color.a;
            text.color = color;
        }
    }
}
