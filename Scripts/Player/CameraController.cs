// ============================================================
// CameraController.cs
// Player/CameraController.cs
//
// Third-person orbit camera for Gray.
// Camera orbits a pivot point above Gray's shoulders.
// Collision detection prevents camera clipping into geometry.
// Zoom adjusts automatically when indoors vs outdoors.
//
// ATTACH TO: A child GameObject of Gray named "CameraPivot".
//            Place this pivot at shoulder height (~1.5 units up).
//            The actual Camera should be a child of this pivot.
//
// HIERARCHY:
//   Gray (GrayController, PlayerInteraction, ToolManager)
//   └── CameraPivot (CameraController)   ← this script
//       └── MainCamera (Camera component)
//
// CLAUDE CODE NOTE:
//   Mouse sensitivity and invert settings are saved to
//   PlayerPrefs. Expose them in a settings screen.
//   Camera does NOT control Gray's movement direction —
//   that's handled in GrayController using _cameraTransform.
// ============================================================

using UnityEngine;

namespace Fixer.Player
{
    public class CameraController : MonoBehaviour
    {
        // ── Inspector Fields ──────────────────────────────────
        [Header("Mouse Settings")]
        [SerializeField] private float _mouseSensitivityX = 3f;
        [SerializeField] private float _mouseSensitivityY = 2f;
        [SerializeField] private bool _invertY = false;

        [Header("Orbit Limits")]
        [SerializeField] private float _minVerticalAngle = -30f;   // Look down limit
        [SerializeField] private float _maxVerticalAngle = 60f;    // Look up limit

        [Header("Distance")]
        [SerializeField] private float _defaultDistance = 3f;
        [SerializeField] private float _minDistance = 1f;
        [SerializeField] private float _maxDistance = 6f;
        [SerializeField] private float _scrollZoomSpeed = 2f;
        [SerializeField] private float _distanceSmoothTime = 0.1f;

        [Header("Collision")]
        [SerializeField] private float _collisionRadius = 0.3f;
        [SerializeField] private LayerMask _collisionMask;
        [SerializeField] private float _collisionPadding = 0.2f;

        [Header("Smoothing")]
        [SerializeField] private float _rotationSmoothTime = 0.05f;
        [SerializeField] private float _pivotFollowSpeed = 12f;

        [Header("References")]
        [SerializeField] private Transform _target;        // Gray's transform
        [SerializeField] private Transform _cameraRig;     // The actual camera

        // ── State ─────────────────────────────────────────────
        private float _yaw = 0f;      // Horizontal rotation
        private float _pitch = 0f;   // Vertical rotation
        private float _currentDistance;
        private float _targetDistance;
        private float _distanceVelocity;

        private float _currentYaw;
        private float _currentPitch;
        private float _yawVelocity;
        private float _pitchVelocity;

        private bool _cursorLocked = true;

        // ── Prefs Keys ────────────────────────────────────────
        private const string PREF_SENS_X = "Cam_SensX";
        private const string PREF_SENS_Y = "Cam_SensY";
        private const string PREF_INVERT_Y = "Cam_InvertY";

        // ── Unity Lifecycle ───────────────────────────────────
        private void Awake()
        {
            LoadSettings();
            _currentDistance = _defaultDistance;
            _targetDistance = _defaultDistance;
            _currentYaw = transform.eulerAngles.y;
            _currentPitch = transform.eulerAngles.x;
            _yaw = _currentYaw;
            _pitch = _currentPitch;
        }

        private void Start()
        {
            LockCursor(true);
        }

        private void LateUpdate()
        {
            // LateUpdate ensures camera moves AFTER Gray's position is updated
            if (_target == null) return;

            HandleMouseInput();
            HandleZoom();
            ApplyCameraTransform();
        }

        // ── Input ─────────────────────────────────────────────
        private void HandleMouseInput()
        {
            if (!_cursorLocked) return;

            float mouseX = Input.GetAxis("Mouse X") * _mouseSensitivityX;
            float mouseY = Input.GetAxis("Mouse Y") * _mouseSensitivityY * (_invertY ? 1f : -1f);

            _yaw += mouseX;
            _pitch = Mathf.Clamp(_pitch + mouseY, _minVerticalAngle, _maxVerticalAngle);
        }

        private void HandleZoom()
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll != 0f)
                _targetDistance = Mathf.Clamp(_targetDistance - scroll * _scrollZoomSpeed,
                                              _minDistance, _maxDistance);
        }

        // ── Transform Application ─────────────────────────────
        private void ApplyCameraTransform()
        {
            // Smooth rotation
            _currentYaw   = Mathf.SmoothDampAngle(_currentYaw,   _yaw,   ref _yawVelocity,   _rotationSmoothTime);
            _currentPitch = Mathf.SmoothDampAngle(_currentPitch, _pitch, ref _pitchVelocity, _rotationSmoothTime);

            // Follow target
            transform.position = Vector3.Lerp(
                transform.position,
                _target.position + Vector3.up * 1.5f,
                _pivotFollowSpeed * Time.deltaTime
            );
            transform.rotation = Quaternion.Euler(_currentPitch, _currentYaw, 0f);

            // Collision-corrected distance
            float actualDistance = GetCollisionCorrectedDistance();
            _currentDistance = Mathf.SmoothDamp(
                _currentDistance,
                actualDistance,
                ref _distanceVelocity,
                _distanceSmoothTime
            );

            // Position camera behind pivot
            if (_cameraRig != null)
                _cameraRig.localPosition = new Vector3(0f, 0f, -_currentDistance);
        }

        // ── Collision ─────────────────────────────────────────
        private float GetCollisionCorrectedDistance()
        {
            Vector3 pivotPosition = transform.position;
            Vector3 desiredCameraPosition = pivotPosition + transform.rotation * Vector3.back * _targetDistance;

            if (Physics.SphereCast(
                pivotPosition,
                _collisionRadius,
                (desiredCameraPosition - pivotPosition).normalized,
                out RaycastHit hit,
                _targetDistance,
                _collisionMask))
            {
                return Mathf.Max(hit.distance - _collisionPadding, _minDistance);
            }

            return _targetDistance;
        }

        // ── Cursor Management ─────────────────────────────────
        public void LockCursor(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void Update()
        {
            // Toggle cursor with Tab for UI interaction
            if (Input.GetKeyDown(KeyCode.Tab))
                LockCursor(!_cursorLocked);
        }

        // ── Settings ──────────────────────────────────────────
        public void SetSensitivity(float x, float y)
        {
            _mouseSensitivityX = x;
            _mouseSensitivityY = y;
            PlayerPrefs.SetFloat(PREF_SENS_X, x);
            PlayerPrefs.SetFloat(PREF_SENS_Y, y);
        }

        public void SetInvertY(bool invert)
        {
            _invertY = invert;
            PlayerPrefs.SetInt(PREF_INVERT_Y, invert ? 1 : 0);
        }

        private void LoadSettings()
        {
            _mouseSensitivityX = PlayerPrefs.GetFloat(PREF_SENS_X, 3f);
            _mouseSensitivityY = PlayerPrefs.GetFloat(PREF_SENS_Y, 2f);
            _invertY = PlayerPrefs.GetInt(PREF_INVERT_Y, 0) == 1;
        }

        // ── External Access ───────────────────────────────────
        // GrayController needs the camera's forward direction for movement
        public Vector3 Forward => _cameraRig != null
            ? _cameraRig.forward
            : transform.forward;
    }
}
