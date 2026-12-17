using UnityEngine;
using UnityEngine.UI;

namespace ThirtyDays.Presentation
{
    /// <summary>Dresses an Image in the theme's style for its role.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Image))]
    public class ThemeSkin : MonoBehaviour
    {
        [SerializeField] private UiTheme theme;
        [SerializeField] private UiRole role;

        public UiRole Role => role;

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
            UiStyle style = theme != null ? theme.Style(role) : null;
            if (style == null)
                return;

            var image = GetComponent<Image>();
            image.sprite = style.sprite;
            image.type = style.sprite != null && style.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            image.color = style.tint;
        }
    }
}
