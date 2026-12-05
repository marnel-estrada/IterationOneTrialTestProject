using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using System.Linq;

namespace I1.Utils.InputHelper
{
    public class InputTracker
    {
        private readonly IDeviceInput deviceInput;
        private readonly float pixelDragThreshold = 5 * Screen.dpi / 160f;

        // State
        private bool isDragging;
        private bool wasDraggingDuringClick;
        private bool isPointerOverUI;

        // Pointer Position
        private Vector3 pointerStartPosition;
        private Vector3 lastPointerPosition;
        private Vector3 currentPointerPosition;

        private bool forceOverUi;
        private bool clickStartedOverUiWithWorldUI;
        private bool clickStartedOverUiWithoutWorldUI;
        private bool isZooming;

        public InputTracker()
        {
#if UNITY_EDITOR || UNITY_STANDALONE_WIN
            deviceInput = new MouseInput();
#else
            deviceInput = new TouchInput();
#endif
        }

        public bool PressedInput(out Vector3 pos)
        {
            pos = currentPointerPosition;
            return !isPointerOverUI && deviceInput.CheckPressed();
        }

        public bool HoldingInput(out Vector3 pos)
        {
            pos = currentPointerPosition;
            return !isPointerOverUI && deviceInput.CheckHold();
        }

        public bool ReleasedInput(out Vector3 pos)
        {
            pos = currentPointerPosition;
            return !isPointerOverUI && deviceInput.CheckReleased();
        }

        public bool ZoomingInput(out Vector3 pos, out float zoomFactor)
        {
            pos = currentPointerPosition;
            zoomFactor = default;

            isZooming = !isPointerOverUI && deviceInput.CheckZoom(out zoomFactor);

            return isZooming;
        }

        public bool ClickedInput(out Vector3 pos)
        {
            pos = currentPointerPosition;

            if (isPointerOverUI)
            {
                return false;
            }

            if (clickStartedOverUiWithWorldUI)
            {
                return false;
            }

            if (wasDraggingDuringClick)
            {
                return false;
            }

            return deviceInput.CheckReleased() && !isDragging;
        }

        public bool PanningInput(out Vector3 pos, out Vector3 delta)
        {
            pos = currentPointerPosition;
            delta = Vector3.zero;

            if (!isZooming && (deviceInput.CheckHold() || deviceInput.CheckPressed()))
            {
                if (isDragging && lastPointerPosition != Vector3.zero)
                {
                    delta = lastPointerPosition - currentPointerPosition;
                }

                return true;
            }

            return false;
        }


        public void UpdateInputData()
        {
            var isPressed = deviceInput.CheckPressed();
            var isHolding = deviceInput.CheckHold();
            
            if (isPressed || isHolding)
            {
                isPointerOverUI = IsOverUI(currentPointerPosition, true);
            }            
            
            if (isPressed)
            {
                pointerStartPosition = deviceInput.CurrentPosition;
                lastPointerPosition = currentPointerPosition = deviceInput.CurrentPosition;
                clickStartedOverUiWithWorldUI = IsOverUI(currentPointerPosition, false);
                clickStartedOverUiWithoutWorldUI = IsOverUI(currentPointerPosition, true);
                wasDraggingDuringClick = false;
            }

            if (isHolding)
            {
                lastPointerPosition = currentPointerPosition;
                currentPointerPosition = deviceInput.CurrentPosition;

                if (!clickStartedOverUiWithoutWorldUI)
                {
                    isDragging = isDragging || (pointerStartPosition - currentPointerPosition).magnitude > pixelDragThreshold;
                    wasDraggingDuringClick = isDragging;
                }
            }
            else
            {
                isDragging = false;
            }
        }

        private bool IsOverUI(Vector3 screenPosition, bool ignoreWorldUI)
        {
            // Create a pointer event data
            var eventData = new PointerEventData(EventSystem.current)
            {
                position = screenPosition
            };

            // Create a list to store all the hit objects
            var results = new List<RaycastResult>();

            // Get the current event system's raycaster and raycast using the pointer event data
            EventSystem.current.RaycastAll(eventData, results);
            _ = results;
            
            var onlyGraphics = results.Where(r => r.gameObject.GetComponent<UnityEngine.UI.Graphic>() != null);
            if (ignoreWorldUI)
            {
                onlyGraphics = onlyGraphics.Where(r => r.distance < 1);
            }
            
            // If there's any hit object, then we're over a UI element
            return onlyGraphics.Any();
        }
    }
}