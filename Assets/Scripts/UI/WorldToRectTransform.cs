using UnityEngine;

namespace Game
{
    /// <summary>
    /// Keeps this RectTransform positioned over a world-space Transform, as seen by the world camera.
    /// Works with Screen Space - Overlay, Screen Space - Camera and World Space canvases.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DefaultExecutionOrder(1000)] // After CameraController.LateUpdate moves the camera, so the UI doesn't lag a frame
    public class WorldToRectTransform : MonoBehaviour
    {
        [Tooltip("World object this UI element should sit over.")]
        [SerializeField] private Transform target;

        [Tooltip("Offset added to the target's world position, e.g. to float above it.")]
        [SerializeField] private Vector3 worldOffset;

        [Tooltip("Camera that renders the world. Uses Camera.main when empty.")]
        [SerializeField] private UnityEngine.Camera worldCamera;

        private RectTransform rectTransform;
        private RectTransform parentRect;
        private UnityEngine.Camera uiCamera;

        public Transform Target => target;

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            UpdatePosition();
        }

        private void Awake()
        {
            rectTransform = (RectTransform)transform;
        }

        private void OnEnable()
        {
            CacheReferences();
            UpdatePosition();
        }

        private void OnTransformParentChanged()
        {
            CacheReferences();
        }

        private void LateUpdate()
        {
            UpdatePosition();
        }

        private void CacheReferences()
        {
            if (!worldCamera)
            {
                worldCamera = UnityEngine.Camera.main;
            }

            parentRect = transform.parent as RectTransform;

            // Overlay canvases convert screen points without a camera; the others need the canvas camera
            var canvas = GetComponentInParent<Canvas>();
            var rootCanvas = canvas ? canvas.rootCanvas : null;
            uiCamera = rootCanvas && rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? rootCanvas.worldCamera
                : null;
        }

        private void UpdatePosition()
        {
            if (!target || !worldCamera || !parentRect)
            {
                return;
            }

            var screenPoint = worldCamera.WorldToScreenPoint(target.position + worldOffset);
            if (screenPoint.z < 0f)
            {
                // Target is behind the camera; its projected point would be mirrored
                return;
            }

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screenPoint, uiCamera, out var localPoint))
            {
                // Local position in the parent's space works regardless of this element's anchors
                rectTransform.localPosition = new Vector3(localPoint.x, localPoint.y, rectTransform.localPosition.z);
            }
        }
    }
}
