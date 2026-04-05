// ============================================================
// GrayController.cs
// Player/GrayController.cs
//
// Third-person character controller for Gray.
// Handles movement, crouching, and footstep audio.
// Does NOT handle interaction (see PlayerInteraction.cs)
// Does NOT handle camera (see CameraController.cs)
//
// ATTACH TO: Gray prefab root GameObject.
//
// REQUIRED COMPONENTS:
//   - CharacterController (Unity built-in)
//   - CameraController (sibling or child script)
//
// INSPECTOR SETUP:
//   - Assign _cameraTransform to the Camera's Transform
//   - Footstep AudioSources go in _footstepSources array
//
// CLAUDE CODE NOTE:
//   Movement is relative to camera facing, not world space.
//   This means WASD always moves in the direction the camera
//   is looking — standard third-person feel.
// ============================================================

using UnityEngine;
using Fixer.Utilities;
using Fixer.Core;

namespace Fixer.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class GrayController : MonoBehaviour
    {
        // ── Inspector Fields ──────────────────────────────────
        [Header("Movement Speeds")]
        [SerializeField] private float _walkSpeed = 3.5f;
        [SerializeField] private float _crouchSpeed = 1.8f;
        [SerializeField] private float _sprintSpeed = 6f;
        [SerializeField] private float _rotationSpeed = 10f;

        [Header("Physics")]
        [SerializeField] private float _gravity = -9.81f;
        [SerializeField] private float _groundCheckDistance = 0.3f;
        [SerializeField] private LayerMask _groundMask;

        [Header("Crouch")]
        [SerializeField] private float _standHeight = 1.8f;
        [SerializeField] private float _crouchHeight = 1.0f;
        [SerializeField] private float _crouchTransitionSpeed = 8f;

        [Header("Footsteps")]
        [SerializeField] private float _footstepIntervalWalk = 0.5f;
        [SerializeField] private float _footstepIntervalSprint = 0.3f;
        [SerializeField] private AudioClip[] _footstepClips;
        [SerializeField] private AudioSource _footstepSource;

        [Header("References")]
        [SerializeField] private Transform _cameraTransform;

        // ── State ─────────────────────────────────────────────
        private CharacterController _characterController;
        private Vector3 _velocity;
        private bool _isGrounded;
        private bool _isCrouching = false;
        private bool _isSprinting = false;
        private float _currentHeight;
        private float _footstepTimer = 0f;
        private bool _isMoving = false;
        private bool _inputLocked = false;

        // ── Properties ───────────────────────────────────────
        public bool IsCrouching => _isCrouching;
        public bool IsSprinting => _isSprinting;
        public bool IsMoving => _isMoving;
        public Vector3 Velocity => _velocity;
        public float NoiseLevel => _isCrouching ? 0.3f
            : _isSprinting ? 1.0f : 0.6f;   // Used by WitnessSystem

        // ── Unity Lifecycle ───────────────────────────────────
        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            _currentHeight = _standHeight;
        }

        private void OnEnable()
        {
            // Lock input during non-active game states
            EventBus.Subscribe<MissionStartedEvent>(OnMissionStarted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<MissionStartedEvent>(OnMissionStarted);
        }

        private void Update()
        {
            if (_inputLocked) return;
            if (!GameManager.Instance.IsInMission()) return;

            HandleGroundCheck();
            HandleMovement();
            HandleCrouch();
            HandleFootsteps();
            ApplyGravity();
        }

        // ── Ground Check ──────────────────────────────────────
        private void HandleGroundCheck()
        {
            _isGrounded = Physics.CheckSphere(
                transform.position,
                _groundCheckDistance,
                _groundMask
            );

            if (_isGrounded && _velocity.y < 0f)
                _velocity.y = -2f;
        }

        // ── Movement ──────────────────────────────────────────
        private void HandleMovement()
        {
            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");
            _isSprinting = Input.GetKey(KeyCode.LeftShift) && !_isCrouching;

            Vector3 inputDirection = new Vector3(horizontal, 0f, vertical).normalized;
            _isMoving = inputDirection.magnitude > 0.1f;

            if (!_isMoving) return;

            // Move relative to camera direction
            Vector3 camForward = _cameraTransform.forward;
            Vector3 camRight = _cameraTransform.right;
            camForward.y = 0f;
            camRight.y = 0f;
            camForward.Normalize();
            camRight.Normalize();

            Vector3 moveDirection = camForward * inputDirection.z + camRight * inputDirection.x;

            float speed = _isCrouching ? _crouchSpeed
                : _isSprinting ? _sprintSpeed : _walkSpeed;

            _characterController.Move(moveDirection * speed * Time.deltaTime);

            // Rotate Gray to face move direction smoothly
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                _rotationSpeed * Time.deltaTime
            );
        }

        // ── Crouch ───────────────────────────────────────────
        private void HandleCrouch()
        {
            if (Input.GetKeyDown(KeyCode.LeftControl))
                _isCrouching = !_isCrouching;

            float targetHeight = _isCrouching ? _crouchHeight : _standHeight;
            _currentHeight = Mathf.Lerp(
                _currentHeight,
                targetHeight,
                _crouchTransitionSpeed * Time.deltaTime
            );

            _characterController.height = _currentHeight;
            _characterController.center = new Vector3(0, _currentHeight / 2f, 0);
        }

        // ── Gravity ───────────────────────────────────────────
        private void ApplyGravity()
        {
            _velocity.y += _gravity * Time.deltaTime;
            _characterController.Move(_velocity * Time.deltaTime);
        }

        // ── Footsteps ─────────────────────────────────────────
        private void HandleFootsteps()
        {
            if (!_isMoving || !_isGrounded) return;
            if (_footstepSource == null || _footstepClips.Length == 0) return;

            float interval = _isSprinting ? _footstepIntervalSprint : _footstepIntervalWalk;
            if (_isCrouching) interval *= 1.5f;

            _footstepTimer -= Time.deltaTime;
            if (_footstepTimer <= 0f)
            {
                _footstepTimer = interval;
                AudioClip clip = _footstepClips[Random.Range(0, _footstepClips.Length)];

                // Volume based on movement type — crouching is quieter
                float volume = _isCrouching ? 0.3f : _isSprinting ? 1.0f : 0.6f;
                _footstepSource.PlayOneShot(clip, volume);
            }
        }

        // ── Input Lock (cutscenes, briefings) ─────────────────
        public void LockInput(bool locked)
        {
            _inputLocked = locked;
            if (locked) _isMoving = false;
        }

        // ── Event Handlers ────────────────────────────────────
        private void OnMissionStarted(MissionStartedEvent evt)
        {
            _inputLocked = false;
        }

        // ── Debug ─────────────────────────────────────────────
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(transform.position, _groundCheckDistance);
        }
    }
}
