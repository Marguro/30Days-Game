using UnityEngine;
using UnityEngine.UI;

namespace Scrolls
{
    /// <summary>The buttons the player uses while drawing. For now there is only the eraser.</summary>
    public class ScrollToolsUI : MonoBehaviour
    {
        [Tooltip("The Drawing object inside ScrollPaper.")]
        [SerializeField] private ScrollDrawer drawer;

        [Header("Parts of the prefab")]
        [SerializeField] private Button eraserButton;

        private void Awake()
        {
            eraserButton.onClick.AddListener(drawer.Clear);
        }
    }
}
