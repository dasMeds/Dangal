using UnityEngine;
using UnityEngine.InputSystem;

namespace Dangal.CameraControl
{
    /// <summary>
    /// Orthographic isometric camera controller with smooth pan, zoom, bounded rotation,
    /// focus on hex/unit, reset, and battlefield bounds clamping.
    /// </summary>
    public class IsometricCameraController : MonoBehaviour
    {
        [Header("Camera Rig")]
        public UnityEngine.Camera TargetCamera;
        public Vector3 DefaultPosition = new Vector3(0f, 0f, 0f);
        public float DefaultYaw = 45f;
        public float PitchAngle = 38f;
        public float DefaultOrthoSize = 6.2f;

        [Header("Zoom")]
        public float MinOrthoSize = 3.2f;
        public float MaxOrthoSize = 11.5f;
        public float ZoomSpeed = 1.2f;

        [Header("Pan & Rotation")]
        public float PanSpeed = 10f;
        public float DragPanSpeed = 0.015f;
        public float RotationSpeed = 70f;
        public float MinYaw = 15f;
        public float MaxYaw = 75f;
        public float SmoothTime = 10f;

        [Header("Bounds")]
        public Vector2 BoundsMin = new Vector2(-10f, -10f);
        public Vector2 BoundsMax = new Vector2(10f, 10f);

        private Vector3 _targetPivot;
        private float _targetYaw;
        private float _targetOrthoSize;
        private bool _isDragging;
        private Vector2 _lastMousePos;
        private float _shakeTimer;
        private float _shakeIntensity;

        private void Awake()
        {
            if (TargetCamera == null)
                TargetCamera = GetComponentInChildren<UnityEngine.Camera>() ?? UnityEngine.Camera.main;

            if (TargetCamera != null)
            {
                TargetCamera.orthographic = true;
                TargetCamera.nearClipPlane = -25f;
                TargetCamera.farClipPlane = 60f;
            }

            ResetCameraImmediate();
        }

        public void ConfigureBounds(Bounds mapBounds)
        {
            BoundsMin = new Vector2(mapBounds.min.x, mapBounds.min.z);
            BoundsMax = new Vector2(mapBounds.max.x, mapBounds.max.z);
        }

        public void ResetCamera()
        {
            _targetPivot = DefaultPosition;
            _targetYaw = DefaultYaw;
            _targetOrthoSize = DefaultOrthoSize;
        }

        public void ResetCameraImmediate()
        {
            ResetCamera();
            transform.position = _targetPivot;
            transform.rotation = Quaternion.Euler(PitchAngle, _targetYaw, 0f);
            if (TargetCamera != null)
            {
                TargetCamera.orthographicSize = _targetOrthoSize;
                TargetCamera.transform.localPosition = new Vector3(0f, 0f, -18f);
                TargetCamera.transform.localRotation = Quaternion.identity;
            }
        }

        public void TriggerMicroShake(float intensity = 0.12f, float duration = 0.25f)
        {
            float scale = Dangal.Core.DisplaySettingsManager.ScreenShakeMultiplier;
            if (scale <= 0.01f) return;
            _shakeIntensity = intensity * scale;
            _shakeTimer = duration;
        }

        public void FocusOnPosition(Vector3 worldPos, float? zoomSize = null)
        {
            _targetPivot = ClampToBounds(new Vector3(worldPos.x, 0f, worldPos.z));
            if (zoomSize.HasValue)
                _targetOrthoSize = Mathf.Clamp(zoomSize.Value, MinOrthoSize, MaxOrthoSize);
        }

        private void Update()
        {
            HandleKeyboardInput();
            HandleMouseInput();

            transform.position = Vector3.Lerp(transform.position, _targetPivot, Time.deltaTime * SmoothTime);
            Quaternion targetRot = Quaternion.Euler(PitchAngle, _targetYaw, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * SmoothTime);

            if (TargetCamera != null)
            {
                TargetCamera.orthographicSize = Mathf.Lerp(TargetCamera.orthographicSize, _targetOrthoSize, Time.deltaTime * SmoothTime);
                if (_shakeTimer > 0f)
                {
                    _shakeTimer -= Time.deltaTime;
                    Vector3 jitter = Random.insideUnitSphere * _shakeIntensity;
                    jitter.z = 0f;
                    TargetCamera.transform.localPosition = new Vector3(0f, 0f, -18f) + jitter;
                }
                else
                {
                    TargetCamera.transform.localPosition = new Vector3(0f, 0f, -18f);
                }
            }
        }

        private void HandleKeyboardInput()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            Vector3 move = Vector3.zero;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move += Vector3.forward;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move += Vector3.back;
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move += Vector3.left;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move += Vector3.right;

            if (move.sqrMagnitude > 0.001f)
            {
                Vector3 forwardXZ = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                Vector3 rightXZ = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
                Vector3 worldDelta = (forwardXZ * move.z + rightXZ * move.x).normalized * (PanSpeed * Time.deltaTime);
                _targetPivot = ClampToBounds(_targetPivot + worldDelta);
            }

            if (kb.qKey.isPressed)
                _targetYaw = Mathf.Clamp(_targetYaw - RotationSpeed * Time.deltaTime, MinYaw, MaxYaw);
            if (kb.eKey.isPressed)
                _targetYaw = Mathf.Clamp(_targetYaw + RotationSpeed * Time.deltaTime, MinYaw, MaxYaw);

            if (kb.rKey.wasPressedThisFrame)
                ResetCamera();
        }

        private void HandleMouseInput()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _targetOrthoSize = Mathf.Clamp(_targetOrthoSize - Mathf.Sign(scroll) * ZoomSpeed, MinOrthoSize, MaxOrthoSize);
            }

            if (mouse.middleButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame)
            {
                _isDragging = true;
                _lastMousePos = mouse.position.ReadValue();
            }
            else if (mouse.middleButton.wasReleasedThisFrame || mouse.rightButton.wasReleasedThisFrame)
            {
                _isDragging = false;
            }

            if (_isDragging)
            {
                Vector2 cur = mouse.position.ReadValue();
                Vector2 delta = cur - _lastMousePos;
                _lastMousePos = cur;

                Vector3 forwardXZ = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                Vector3 rightXZ = Vector3.ProjectOnPlane(transform.right, Vector3.up).normalized;
                Vector3 worldDelta = (-rightXZ * delta.x - forwardXZ * delta.y) * DragPanSpeed * (_targetOrthoSize / DefaultOrthoSize);
                _targetPivot = ClampToBounds(_targetPivot + worldDelta);
            }
        }

        private Vector3 ClampToBounds(Vector3 pos)
        {
            pos.x = Mathf.Clamp(pos.x, BoundsMin.x, BoundsMax.x);
            pos.z = Mathf.Clamp(pos.z, BoundsMin.y, BoundsMax.y);
            pos.y = 0f;
            return pos;
        }
    }
}
