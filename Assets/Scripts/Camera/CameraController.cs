using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using I1.Utils;
using I1.Utils.InputHelper;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using Debug = UnityEngine.Debug;
using Game;

namespace I1.Camera
{
    public class CameraController : MonoBehaviourSingletonBase<CameraController>
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ResetInstance();
        }

        [Serializable]
        public class CameraIntendInfo
        {
            public float radius;
            public float radiusDamp;
            
            public float targetFov;
            
            [FormerlySerializedAs("targetLenseShift")] public Vector2 targetLensShift;
            
            public Vector3 targetPosition;
            public Vector3 positionDamp;
            
            public Vector3 targetPositionDamp;
            
            public Vector3 cameraVelocity;
            public Vector3 cameraVelocityDamp;
            public Vector3 bounceForce;
        }
        
        [SerializeField] private Vector2 xRotCap = new Vector2(0, 360);
        
        [SerializeField] private Vector2 yRotCap = new Vector2(0, 360);
        
        [SerializeField] private Vector2 rotation = new Vector2(45, 0);
        [SerializeField] private AnimationCurve rotationSmoothTimeCurve;
        
        [SerializeField] private Vector2 radiusCap;
        
        [SerializeField] private float radius;
        
        [SerializeField] private AnimationCurve fovSmoothTimeCurve;
        [SerializeField] private AnimationCurve lenseShiftSmoothTimeCurve;
        
        [SerializeField] private float xTiltWhenZoomed;
        
        [SerializeField] private float xTiltWithXPos;
        
        [SerializeField] private new UnityEngine.Camera camera;
        
        [SerializeField] private bool panningEnabled;
        [SerializeField] private bool zoomEnabled;
        [SerializeField] private bool clickEnabled;

        [Tooltip("Layers that tap raycasts can hit.")]
        [SerializeField] private LayerMask tapLayers;

        [SerializeField] private float tapMaxDistance = 500f;
        
        [SerializeField] private float radiusSmoothTime;
        [SerializeField] private float positionSmoothTime;
        [SerializeField] private float velocitySmoothTime;
        [SerializeField] private float scrollSensitivity;
        [SerializeField] private CameraIntendInfo IntendInfo = new CameraIntendInfo();
        [SerializeField] private List<Collider> cameraBounds;
        
        private InputTracker inputTracker;
        private Plane groundPlane => new Plane(new Vector3(0, 1, 0).normalized, transform.position);
        private Vector3 previousPosition;
        private bool ignoreBounds;
        [SerializeField] private float maxSlowdownDistance = 10f; // The maximum distance outside the bounds where the camera movement will be slowed down
        [SerializeField] private float bounceIntensity = 1f; // Adjust this value to control the intensity of the bounce
        
        
        public float ZoomPercentage => radius / radiusCap.x;
        
        public void SetZoomPercentage(float zoomPercentage)
        {
            IntendInfo.radius = radiusCap.x * zoomPercentage;
        }
        
        public void AllowUserPanning(bool _enabled)
        {
            panningEnabled = _enabled;
        }
        
        
        public void AllowUserZoom(bool _enabled)
        {
            zoomEnabled = _enabled;
        }
        
        public void AllowUserClick(bool _enabled)
        {
            clickEnabled = _enabled;
        }
        
        private UnityEngine.Camera mainCamera;
        public UnityEngine.Camera MainCamera => mainCamera;
        
        private void Awake()
        {
            mainCamera = UnityEngine.Camera.main;
            inputTracker = new InputTracker();
            SetTargetPosition(transform.position);
        }

        protected override bool MarkAsDontDestroyOnLoad => false;

        private bool IsPositionInsideBounds(Vector3 position)
        {
            if (ignoreBounds)
            {
                return true;
            }
            
            foreach (var collider in cameraBounds)
            {
                var bounds = collider.bounds;
                if (bounds.Contains(position))
                {
                    return true;
                }
            }
            
            return false;
        }
        
        Coroutine followTargetRoutine;
        
        public void FollowTarget(Transform target)
        {
            SetPanning(false);
            SetInputDisabled(true);
            
            followTargetRoutine = StartCoroutine(FollowTargetRoutine(target));
        }
        
        public void StopFollowingTarget()
        {
            SetPanning(true);
            SetInputDisabled(false);
            
            if (followTargetRoutine != null)
            {
                StopCoroutine(followTargetRoutine);
            }
        }
        
        private IEnumerator FollowTargetRoutine(Transform target)
        {
            while (true)
            {
                SetTargetPosition(target.position);
                yield return null;
            }
        }
        
        private void HandlePanning()
        {
            if (panningEnabled && inputTracker.PanningInput(out var screenInputPosition, out var screenInputDelta))
            {
                HandleDragging(screenInputPosition, screenInputDelta);
            }
            else
            {
                SmoothPanMovement();
            }
        }
        
        private void HandleDragging(Vector3 screenInputPosition, Vector3 screenInputDelta)
        {
            screenInputDelta *= scrollSensitivity;
            
            var currentScreenInputRay = camera.ScreenPointToRay(screenInputPosition);
            var previousScreenInputRay = camera.ScreenPointToRay(screenInputPosition - screenInputDelta);
            
            var currentScreenInputValid = groundPlane.Raycast(currentScreenInputRay, out var currentScreenInputHitDistance);
            var previousScreenInputValid = groundPlane.Raycast(previousScreenInputRay, out var previousScreenInputHitDistance);
            
            if (currentScreenInputValid && previousScreenInputValid)
            {
                var currentInputWorldPosition = currentScreenInputRay.GetPoint(currentScreenInputHitDistance);
                var previousInputWorldPosition = previousScreenInputRay.GetPoint(previousScreenInputHitDistance);
                
                var worldInputDelta = currentInputWorldPosition - previousInputWorldPosition;
                
                var nextTargetPosition = IntendInfo.targetPosition + worldInputDelta;
                
                if (!IsPositionInsideBounds(nextTargetPosition))
                {
                    var closestPointOnBounds = GetClosestPointOnBounds(nextTargetPosition);
                    var distanceToBoundary = Vector3.Distance(nextTargetPosition, closestPointOnBounds);
                    var slowdownFactor = Mathf.Clamp01(1 - distanceToBoundary / maxSlowdownDistance);
                    
                    // Calculate the direction from the closest point to the next target position
                    var directionToBoundary = (nextTargetPosition - closestPointOnBounds).normalized;
                    
                    // Calculate the dot product to determine if the input delta is moving away from the boundary
                    var dotProduct = Vector3.Dot(worldInputDelta.normalized, directionToBoundary);
                    
                    // Apply the slowdown factor only if the input delta is moving away from the boundary
                    if (dotProduct > 0)
                    {
                        worldInputDelta *= slowdownFactor;
                    }
                    
                    // Recalculate the next target position with the adjusted delta
                    nextTargetPosition = IntendInfo.targetPosition + worldInputDelta;
                }
                
                IntendInfo.targetPosition = nextTargetPosition;
                IntendInfo.cameraVelocity = IntendInfo.positionDamp;
                IntendInfo.cameraVelocityDamp = Vector3.zero;
                IntendInfo.targetPositionDamp = Vector3.zero;
            }
        }
        
        private void SmoothPanMovement()
        {
            if (!IsPositionInsideBounds(IntendInfo.targetPosition))
            {
                var closestPointOnBounds = GetClosestPointOnBounds(IntendInfo.targetPosition);
                var bounceDirection = (closestPointOnBounds - IntendInfo.targetPosition);
                
                // There used to be times Time.deltaTime, that results in bounce velocity being dependent on the framerate  
                // this will be inconsistent for different fps and on very low fps it shoots the camera outside the bounds
                // I just put * 0.0166f instead because that is Time.deltaTime at 60fps 
                IntendInfo.cameraVelocity = bounceDirection * bounceIntensity * 0.0166f;
            }
            
            IntendInfo.cameraVelocity = Vector3.SmoothDamp(IntendInfo.cameraVelocity, Vector3.zero, ref IntendInfo.cameraVelocityDamp, velocitySmoothTime);
            IntendInfo.targetPosition += IntendInfo.cameraVelocity * Time.deltaTime;
        }
        
        private Vector3 GetClosestPointOnBounds(Vector3 targetPosition)
        {
            var minDistance = float.MaxValue;
            Vector3 bestPoint = default;
            foreach (var cameraBound in cameraBounds)
            {
                var closestPoint = cameraBound.ClosestPoint(targetPosition);
                var distance = Vector3.Distance(targetPosition, closestPoint);
                
                if (distance < minDistance)
                {
                    minDistance = distance;
                    bestPoint = closestPoint;
                }
            }
            
            return bestPoint;
        }
        
        private void HandleHold()
        {
            // TODO: N/A
        }
        
        private void HandlePressed()
        {
            if (inputTracker.PressedInput(out var pressPos))
            {
                // TODO: N/A
            }
        }
        
        private void HandleReleased()
        {
            if (inputTracker.ReleasedInput(out var releasePos))
            {
                // TODO: N/A
            }
        }
        
        private void HandleClicked()
        {
            if (clickEnabled && inputTracker.ClickedInput(out var clickPos))
            {
                Transform tapped = null;

                // Triggers are included so tap areas can be trigger colliders that never block agents
                var ray = mainCamera.ScreenPointToRay(clickPos);
                if (Physics.Raycast(ray, out var hit, tapMaxDistance, tapLayers, QueryTriggerInteraction.Collide))
                {
                    var tappable = hit.collider.GetComponentInParent<ITappable>();
                    if (tappable != null)
                    {
                        tappable.Tap();
                        tapped = ((Component)tappable).transform;
                    }
                }

                // Sent after Tap() so a panel opened by this tap sees it as a tap on its own target
                GameSignals.WORLD_TAPPED.Dispatch(new WorldTapped(tapped));
            }
        }
        
        private void HandleZoom()
        {
            if (inputTracker.ZoomingInput(out var screenInputPosition, out var zoomFactor))
            {
                var newRadius = Math.Clamp(IntendInfo.radius * zoomFactor, radiusCap.x, radiusCap.y);
                var actualZoomFactor = IntendInfo.radius / newRadius;
                IntendInfo.radius = newRadius;
            }
        }
        
        
        private void Update()
        {
            inputTracker?.UpdateInputData();
            HandlePanning();
            
            HandleClicked();
            HandleHold();
            HandlePressed();
            HandleReleased();
            
            UpdatePosition();
            HandleZoom();
        }
        
        private void UpdatePosition()
        {
            transform.position = Vector3.SmoothDamp(transform.position, IntendInfo.targetPosition, ref IntendInfo.positionDamp, positionSmoothTime);
        }
        
        void LateUpdate()
        {
            if (rotation.x < 0)
            {
                rotation.x += (float)Math.PI * 2f;
            }
            
            rotation.x = BouncyMoveTowards(rotation.x, Mathf.Clamp(rotation.x, xRotCap.x, xRotCap.y), rotationSmoothTimeCurve);
            rotation.y = BouncyMoveTowards(rotation.y, Mathf.Clamp(rotation.y, yRotCap.x, yRotCap.y), rotationSmoothTimeCurve);
            
            IntendInfo.radius = Math.Clamp(IntendInfo.radius, radiusCap.x, radiusCap.y);
            radius = Mathf.SmoothDamp(radius, IntendInfo.radius, ref IntendInfo.radiusDamp, radiusSmoothTime);
            
            // Rotation
            var xTilt = (1 - (radius - radiusCap.x) / (radiusCap.y - radiusCap.x)) * xTiltWhenZoomed + transform.position.x * xTiltWithXPos;
            var spherePos = Quaternion.Euler(rotation.x + xTilt, rotation.y, 0f) * (radius * Vector3.back);
            camera.transform.position = BouncyMoveTowards(camera.transform.position, transform.position + spherePos, rotationSmoothTimeCurve);
            camera.fieldOfView = BouncyMoveTowards(camera.fieldOfView, IntendInfo.targetFov, fovSmoothTimeCurve);
            camera.lensShift = BouncyMoveTowards(camera.lensShift, IntendInfo.targetLensShift, lenseShiftSmoothTimeCurve);
            camera.transform.LookAt(transform.position);
        }
        
        public float BouncyMoveTowards(float from, float to, AnimationCurve speed)
        {
            return Mathf.Lerp(from, to, speed.Evaluate(Time.deltaTime));
        }
        
        public Vector3 BouncyMoveTowards(Vector3 from, Vector3 to, AnimationCurve speed)
        {
            return Vector3.Lerp(from, to, speed.Evaluate(Time.deltaTime));
        }
        
        public void SetTargetPosition(Vector3 position)
        {
            IntendInfo.targetPosition = position;
        }
        
        public void SetTargetLenseShift(Vector2 lenseShift)
        {
            IntendInfo.targetLensShift = lenseShift;
        }
        
        public Vector2 GetTargetLenseShift()
        {
            return IntendInfo.targetLensShift;
        }
        
        public void SetPanning(bool enabled)
        {
            panningEnabled = enabled;
        }
        
        public void SetTargetFov(float fov)
        {
            IntendInfo.targetFov = fov;
        }
        
        public void SetRadiusCap(Vector2 radiusCap)
        {
            this.radiusCap = radiusCap;
        }
        
        public void SetRotation(Vector2 rotation)
        {
            this.rotation = rotation;
        }
        
        public Vector2 GetRotation()
        {
            return rotation;
        }
        
        public float GetRadius()
        {
            return radius;
        }
        
        public void SetRadius(float newRadius)
        {
            radius = newRadius;
        }
        
        public void SetInputDisabled(bool disabled)
        {
            AllowUserPanning(!disabled);
            AllowUserZoom(!disabled);
            AllowUserClick(!disabled);
        }
        
        public void SetIgnoreBounds(bool ignore)
        {
            ignoreBounds = ignore;
        }
        
        public float SetSmoothPosition(float smoothTime = 0.15f)
        {
            float previous = positionSmoothTime;
            positionSmoothTime = smoothTime;
            return previous;
        }
    }
}