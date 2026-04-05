// ============================================================
// PlayerInteraction.cs
// Player/PlayerInteraction.cs
//
// Handles all player-initiated interactions with the world.
// Detects interactable objects in range, shows prompts,
// and manages hold-to-interact progress.
//
// ATTACH TO: Gray prefab (same object as GrayController).
//
// HOW INTERACTIONS WORK:
//   1. Each frame, raycast from camera toward crosshair
//   2. If an IInteractable is hit within range, show prompt
//   3. Player holds E to interact
//   4. Progress bar fills over _holdTime seconds
//   5. On completion, call IInteractable.Interact()
//
// TO MAKE AN OBJECT INTERACTABLE:
//   Implement the IInteractable interface on any MonoBehaviour.
//   The object's Collider will be detected automatically.
//
// CLAUDE CODE NOTE:
//   EvidenceItems implement IInteractable.
//   WitnessControllers implement IInteractable.
//   Environmental objects (cameras, locks) implement IInteractable.
// ============================================================

using UnityEngine;
using Fixer.Utilities;
using Fixer.Core;

namespace Fixer.Player
{
    // ── Interface ─────────────────────────────────────────────
    public interface IInteractable
    {
        string InteractionPrompt { get; }
        float HoldTime { get; }
        bool CanInteract(ToolType currentTool);
        void Interact();
        void OnHoverEnter();
        void OnHoverExit();
    }

    // ── Component ─────────────────────────────────────────────
    public class PlayerInteraction : MonoBehaviour
    {
        // ── Inspector Fields ──────────────────────────────────
        [Header("Interaction Config")]
        [SerializeField] private float _interactionRange = 2.5f;
        [SerializeField] private LayerMask _interactionMask;
        [SerializeField] private Transform _cameraTransform;

        [Header("Input")]
        [SerializeField] private KeyCode _interactKey = KeyCode.E;

        // ── State ─────────────────────────────────────────────
        private IInteractable _currentTarget = null;
        private float _holdProgress = 0f;
        private bool _isHolding = false;

        // ── Properties ───────────────────────────────────────
        public IInteractable CurrentTarget => _currentTarget;
        public float HoldProgress => _currentTarget != null
            ? _holdProgress / _currentTarget.HoldTime : 0f;
        public bool IsInteracting => _isHolding;

        // ── References ────────────────────────────────────────
        private ToolManager _toolManager;

        // ── Unity Lifecycle ───────────────────────────────────
        private void Awake()
        {
            _toolManager = GetComponent<ToolManager>();
        }

        private void Update()
        {
            if (!GameManager.Instance.IsInMission()) return;
            if (GameManager.Instance.CurrentState == GameState.Complication) return;

            DetectInteractable();
            HandleInteractInput();
        }

        // ── Detection ─────────────────────────────────────────
        private void DetectInteractable()
        {
            Ray ray = new Ray(_cameraTransform.position, _cameraTransform.forward);

            if (Physics.Raycast(ray, out RaycastHit hit, _interactionRange, _interactionMask))
            {
                IInteractable interactable = hit.collider.GetComponent<IInteractable>();

                if (interactable != null)
                {
                    ToolType currentTool = _toolManager?.ActiveToolType ?? ToolType.None;

                    if (interactable.CanInteract(currentTool))
                    {
                        SetTarget(interactable);
                        return;
                    }
                }
            }

            // Nothing in range
            ClearTarget();
        }

        private void SetTarget(IInteractable target)
        {
            if (_currentTarget != target)
            {
                _currentTarget?.OnHoverExit();
                _currentTarget = target;
                _currentTarget?.OnHoverEnter();
                _holdProgress = 0f;

                // Publish interaction prompt for UI
                EventBus.Publish(new ShowNotificationEvent
                {
                    message = $"[E] {target.InteractionPrompt}",
                    priority = NotificationPriority.Low,
                    duration = 0f // Persistent while in range
                });
            }
        }

        private void ClearTarget()
        {
            if (_currentTarget != null)
            {
                _currentTarget.OnHoverExit();
                _currentTarget = null;
                _holdProgress = 0f;
                _isHolding = false;
            }
        }

        // ── Interaction Input ─────────────────────────────────
        private void HandleInteractInput()
        {
            if (_currentTarget == null) return;

            if (Input.GetKey(_interactKey))
            {
                _isHolding = true;
                _holdProgress += Time.deltaTime;

                if (_holdProgress >= _currentTarget.HoldTime)
                {
                    CompleteInteraction();
                }
            }
            else
            {
                // Released early — reset progress
                if (_isHolding)
                {
                    _isHolding = false;
                    _holdProgress = 0f;
                }
            }
        }

        private void CompleteInteraction()
        {
            Debug.Log($"[PlayerInteraction] Interacted with: {_currentTarget}");
            _currentTarget.Interact();

            // Reset
            _holdProgress = 0f;
            _isHolding = false;
            _currentTarget = null;
        }

        // ── Debug ─────────────────────────────────────────────
        private void OnDrawGizmosSelected()
        {
            if (_cameraTransform == null) return;
            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(_cameraTransform.position,
                           _cameraTransform.forward * _interactionRange);
        }
    }
}
