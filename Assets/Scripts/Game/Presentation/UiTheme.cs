using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThirtyDays.Presentation
{
    /// <summary>What a piece of UI is, so the theme can dress it. Add new ones at the end.</summary>
    public enum UiRole
    {
        Screen,
        Window,
        Button,
        Bar,
        Row,
        Card,
        Inset,
        Toast,
        Dim
    }

    [Serializable]
    public class UiStyle
    {
        public UiRole role;
        [Tooltip("The background. Set the sprite's Border in the Sprite Editor so it stretches cleanly. Empty draws a flat colour.")]
        public Sprite sprite;
        [Tooltip("Multiplied with the sprite. Keep white for finished art.")]
        public Color tint = Color.white;
        public Color textColor = Color.black;
        [Tooltip("For names and other highlighted text.")]
        public Color accentColor = Color.black;
    }

    /// <summary>
    /// The look of the whole UI. Put real sprites here and every window and button changes; the scene is not edited.
    /// </summary>
    [CreateAssetMenu(menuName = "Thirty Days/UI Theme")]
    public class UiTheme : ScriptableObject
    {
        public List<UiStyle> styles = new List<UiStyle>();

        public event Action Changed;

        public UiStyle Style(UiRole role) => styles.Find(style => style.role == role);

#if UNITY_EDITOR
        // Redraw after the Inspector has finished; Unity forbids changing images inside OnValidate.
        private void OnValidate() => UnityEditor.EditorApplication.delayCall += () => Changed?.Invoke();
#endif
    }
}
