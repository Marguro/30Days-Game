using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ShapeDrawing
{
    /// <summary>
    /// Reads the mouse or a finger and reports where it is on the drawing area.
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

        // The mouse or touchscreen that started this line.
        private Pointer dragPointer;

        private readonly List<RaycastResult> uiHits = new List<RaycastResult>();

        private void Start()
        {
            if (GetCamera() == null)
                Debug.LogWarning("Shape Drawing: this scene has no camera tagged MainCamera, so drawing won't work.", this);
        }

        private void Update()
        {
            if (GetCamera() == null)
                return;

            if (isDragging)
                UpdateDrag();
            else
                CheckForPress();
        }

        private void CheckForPress()
        {
            Pointer pointer = FindPressedPointer();
            if (pointer == null)
                return;

            // A press on a button or an open window is not meant for the drawing.
            if (IsOverUI(pointer.position.ReadValue()))
                return;

            dragPointer = pointer;
            StartDrag(GetLocalPosition(pointer));

            // A very quick tap can start and end in the same frame.
            if (!pointer.press.isPressed)
                StopDrag();
        }

        // Looks at every mouse and touchscreen. Pointer.current is only the one used last,
        // so it could miss a finger when the mouse moves at the same moment.
        private Pointer FindPressedPointer()
        {
            foreach (InputDevice device in InputSystem.devices)
            {
                if (device is Pointer pointer && pointer.press.wasPressedThisFrame)
                    return pointer;
            }

            return null;
        }

        private bool IsOverUI(Vector2 screenPosition)
        {
            if (EventSystem.current == null)
                return false;

            var eventData = new PointerEventData(EventSystem.current) { position = screenPosition };
            EventSystem.current.RaycastAll(eventData, uiHits);
            return uiHits.Count > 0;
        }

        // Stay with the pointer that started the line, so moving the mouse can't interrupt a finger.
        private void UpdateDrag()
        {
            // "added" turns false when the device is disconnected.
            if (dragPointer.added && dragPointer.press.isPressed)
                ContinueDrag(GetLocalPosition(dragPointer));
            else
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

        /// <summary>Screen position → position on the drawing area, so it works wherever the drawing is placed.</summary>
        private Vector2 GetLocalPosition(Pointer pointer)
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
