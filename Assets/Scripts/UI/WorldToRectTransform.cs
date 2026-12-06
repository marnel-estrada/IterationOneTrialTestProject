using UnityEngine;

namespace Game {
    /// <summary>
    /// Keeps this RectTransform positioned over a world-space Transform, as seen by the world camera.
    /// Works with Screen Space - Overlay, Screen Space - Camera and World Space canvases.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DefaultExecutionOrder(1000)] // After CameraController.LateUpdate moves the camera, so the UI doesn't lag a frame
    public class WorldToRectTransform : MonoBehaviour {
        [Tooltip("World object this UI element should sit over.")]
        [SerializeField]
        private Transform target;

        [Tooltip("Offset added to the target's world position, e.g. to float above it.")]
        [SerializeField]
        private Vector3 worldOffset;

        [Tooltip("Camera that renders the world. Uses Camera.main when empty.")]
        [SerializeField]
        private Camera worldCamera;

        private RectTransform rectTransform;
        private RectTransform canvasRect;
        private Camera uiCamera;

        public Transform Target => target;

        public void SetTarget(Transform newTarget) {
            target = newTarget;
            UpdatePosition();
        }

        private void Awake() {
            rectTransform = (RectTransform)transform;
        }

        private void OnEnable() {
            CacheReferences();
            UpdatePosition();
        }

        private void OnTransformParentChanged() {
            CacheReferences();
        }

        private void LateUpdate() {
            UpdatePosition();
        }

        private void CacheReferences() {
            if (!worldCamera) {
                worldCamera = UnityEngine.Camera.main;
            }

            // Convert against the root canvas rect rather than the parent, since the parent may not be a
            // RectTransform (e.g. Swarm's "Active Items" container is a plain Transform)
            Canvas canvas = GetComponentInParent<Canvas>();
            Canvas rootCanvas = canvas ? canvas.rootCanvas : null;
            canvasRect = rootCanvas ? (RectTransform)rootCanvas.transform : null;

            // Overlay canvases convert screen points without a camera; the others need the canvas camera
            uiCamera = rootCanvas && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? rootCanvas.worldCamera
                : null;
        }

        private void UpdatePosition() {
            if (!target || !worldCamera || !canvasRect) {
                return;
            }

            Vector3 screenPoint = worldCamera.WorldToScreenPoint(target.position + worldOffset);
            if (screenPoint.z < 0f) {
                // Target is behind the camera; its projected point would be mirrored
                return;
            }

            if (RectTransformUtility.ScreenPointToWorldPointInRectangle(canvasRect, screenPoint, uiCamera,
                    out Vector3 worldPoint)) {
                // World position on the canvas plane works regardless of the parent's type or this element's anchors
                rectTransform.position = worldPoint;
            }
        }
    }
}