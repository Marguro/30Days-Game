using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MeldingPot
{
    /// <summary>
    /// Reads the mouse or a finger and reports where it is inside the pot.
    /// It only reports positions. It knows nothing about drawing or scoring.
    /// </summary>
    public class PointerInput : MonoBehaviour
    {
        [Tooltip("Leave empty to use the scene's Main Camera.")]
        [SerializeField] private Camera cameraOverride;

        [Tooltip("Distance between two recorded points. Smaller is smoother but makes more points.")]
        [SerializeField, Min(0.01f)] private float pointSpacing = 0.05f;

        /// <summary>The player pressed down. Gives the first point.</summary>
        public event Action<Vector2> Pressed;

        /// <summary>The player dragged far enough for a new point.</summary>
        public event Action<Vector2> Dragged;

        /// <summary>The player let go.</summary>
        public event Action Released;

        /// <summary>True while the mouse button or finger is down.</summary>
        public bool IsPressed => isDragging;

        private bool isDragging;
        private Vector2 lastPoint;

        private void Start()
        {
            if (GetCamera() == null)
                Debug.LogWarning("Melding Pot: this scene has no camera tagged MainCamera, so drawing won't work.", this);
        }

        private void Update()
        {
            // Pointer.current is the mouse or the touchscreen, whichever was used last.
            Pointer pointer = Pointer.current;
            if (pointer == null || GetCamera() == null)
                return;

            if (pointer.press.wasPressedThisFrame)
                StartDrag(GetPotPosition(pointer));
            else if (isDragging && pointer.press.isPressed)
                ContinueDrag(GetPotPosition(pointer));

            if (isDragging && !pointer.press.isPressed)
                StopDrag();
        }

        private void OnDisable()
        {
            if (isDragging)
                StopDrag();
        }

        private void StartDrag(Vector2 point)
        {
            isDragging = true;
            lastPoint = point;
            Pressed?.Invoke(point);
        }

        private void ContinueDrag(Vector2 target)
        {
            // Add evenly spaced points up to the pointer. A fast drag then records
            // as many points as a slow one, so speed won't change the score.
            while (Vector2.Distance(lastPoint, target) >= pointSpacing)
            {
                lastPoint = Vector2.MoveTowards(lastPoint, target, pointSpacing);
                Dragged?.Invoke(lastPoint);
            }
        }

        private void StopDrag()
        {
            isDragging = false;
            Released?.Invoke();
        }

        /// <summary>Screen position → position inside the pot, so it works wherever the pot is placed.</summary>
        private Vector2 GetPotPosition(Pointer pointer)
        {
            Camera cam = GetCamera();

            Vector3 screen = pointer.position.ReadValue();
            screen.z = transform.position.z - cam.transform.position.z;
            return transform.InverseTransformPoint(cam.ScreenToWorldPoint(screen));
        }

        private Camera GetCamera()
        {
            return cameraOverride != null ? cameraOverride : Camera.main;
        }
    }
}
