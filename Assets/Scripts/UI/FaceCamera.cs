using UnityEngine;

namespace Game
{
    /// <summary>
    /// Rotates this object (e.g. a World Space canvas) so it faces the camera.
    /// </summary>
    [DefaultExecutionOrder(1000)] // After CameraController.LateUpdate moves the camera, so the rotation doesn't lag a frame
    public class FaceCamera : MonoBehaviour
    {
        public enum FaceMode
        {
            // Same rotation as the camera: every canvas is parallel to the screen. Best for UI.
            MatchCameraRotation,
            // Points at the camera position: canvases turn slightly toward it at the screen edges.
            LookAtCamera
        }

        [Tooltip("Camera to face. Uses Camera.main when empty.")]
        [SerializeField] private UnityEngine.Camera targetCamera;

        [SerializeField] private FaceMode mode = FaceMode.MatchCameraRotation;

        [Tooltip("Only rotate around the world Y axis, keeping the object upright.")]
        [SerializeField] private bool lockVerticalAxis;

        private Transform cameraTransform;

        private void OnEnable()
        {
            CacheCamera();
            UpdateRotation();
        }

        private void LateUpdate()
        {
            UpdateRotation();
        }

        private void CacheCamera()
        {
            if (!targetCamera)
            {
                targetCamera = UnityEngine.Camera.main;
            }

            cameraTransform = targetCamera ? targetCamera.transform : null;
        }

        private void UpdateRotation()
        {
            if (!cameraTransform)
            {
                CacheCamera();
                if (!cameraTransform)
                {
                    return;
                }
            }

            // UI is readable when its forward points away from the camera, along the view direction
            var forward = mode == FaceMode.MatchCameraRotation
                ? cameraTransform.forward
                : transform.position - cameraTransform.position;

            var up = cameraTransform.up;
            if (lockVerticalAxis)
            {
                forward.y = 0f;
                up = Vector3.up;
            }

            if (forward.sqrMagnitude < 0.0001f)
            {
                return; // Camera is straight above/below or on top of the object; keep the last rotation
            }

            transform.rotation = Quaternion.LookRotation(forward, up);
        }
    }
}
