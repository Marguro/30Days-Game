using UnityEngine;

namespace Scrolls
{
    /// <summary>
    /// Only for testing this minigame alone. It does what the main game will do later:
    /// after the player goes to sleep, it starts the minigame again.
    /// Delete it from the scene when the main game is connected.
    /// </summary>
    public class ScrollMiniGameTest : MonoBehaviour
    {
        [Tooltip("The Controller object inside ScrollPaper.")]
        [SerializeField] private ScrollMiniGameController controller;

        private void OnEnable()
        {
            controller.Finished += StartAgain;
        }

        private void OnDisable()
        {
            controller.Finished -= StartAgain;
        }

        private void StartAgain()
        {
            Debug.Log("Scroll test: the player went to sleep. The scrolls are empty again.", this);
            controller.Prepare();
        }
    }
}
