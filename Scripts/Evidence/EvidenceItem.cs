// ============================================================
// EvidenceItem.cs
// Evidence/EvidenceItem.cs
//
// Base class for all evidence objects in the game world.
// Attach this (or a subclass) to any GameObject that Gray
// can collect, destroy, or interact with as evidence.
//
// SUBCLASSES (create one per evidence category):
//   BloodEvidence.cs       → Biological
//   BodyEvidence.cs        → Physical
//   WeaponEvidence.cs      → Physical
//   PhoneEvidence.cs       → Digital
//   CameraEvidence.cs      → Digital
//   BulletHoleEvidence.cs  → Environmental
//
// PREFAB SETUP:
//   - Add a Collider (set as Trigger) for interaction detection
//   - Add a Renderer (MeshRenderer or SkinnedMesh)
//   - This script auto-registers with EvidenceManager on Start
//
// CLAUDE CODE NOTE:
//   Override OnCollect() and OnDestroy() in subclasses to add
//   type-specific behavior (e.g., BloodEvidence needs a cleaning
//   animation before it's "collected").
// ============================================================

using UnityEngine;
using Fixer.Utilities;
using Fixer.Core;

namespace Fixer.Evidence
{
    public class EvidenceItem : MonoBehaviour
    {
        // ── Inspector Fields ──────────────────────────────────
        [Header("Evidence Identity")]
        [SerializeField] private string _evidenceId;
        [SerializeField] private EvidenceType _evidenceType = EvidenceType.Physical;
        [SerializeField] private string _displayName = "Evidence";
        [SerializeField] [TextArea] private string _description;

        [Header("Interaction")]
        [SerializeField] private float _interactionDistance = 2f;
        [SerializeField] private float _timeToCollect = 2f;    // Seconds player must hold interact
        [SerializeField] private bool _requiresSpecificTool = false;
        [SerializeField] private ToolType _requiredTool = ToolType.None;

        [Header("UV Visibility")]
        [SerializeField] private bool _visibleUnderUV = true;  // Glows when UV scanner is active
        [SerializeField] private Color _uvHighlightColor = Color.red;

        [Header("Weight / Van Space")]
        [SerializeField] private float _weight = 1f;           // Affects van capacity

        // ── State ─────────────────────────────────────────────
        public bool IsCollected { get; private set; } = false;
        public bool IsHighlighted { get; private set; } = false;

        // ── References ────────────────────────────────────────
        private Renderer _renderer;
        private Material _originalMaterial;
        private Material _uvMaterial;

        // ── Properties ───────────────────────────────────────
        public string EvidenceId => _evidenceId;
        public EvidenceType EvidenceType => _evidenceType;
        public string DisplayName => _displayName;
        public float TimeToCollect => _timeToCollect;
        public float Weight => _weight;
        public bool RequiresSpecificTool => _requiresSpecificTool;
        public ToolType RequiredTool => _requiredTool;
        public float InteractionDistance => _interactionDistance;

        // ── Unity Lifecycle ───────────────────────────────────
        private void Awake()
        {
            // Auto-generate ID if not set
            if (string.IsNullOrEmpty(_evidenceId))
                _evidenceId = $"{_evidenceType}_{gameObject.name}_{GetInstanceID()}";

            _renderer = GetComponentInChildren<Renderer>();

            if (_renderer != null)
                _originalMaterial = _renderer.material;
        }

        private void Start()
        {
            // Register with EvidenceManager
            EvidenceManager.Instance?.RegisterEvidence(this);
        }

        private void OnDestroy()
        {
            EvidenceManager.Instance?.UnregisterEvidence(this);
        }

        // ── UV Highlighting ───────────────────────────────────
        public void SetUVHighlight(bool active)
        {
            if (!_visibleUnderUV || _renderer == null) return;
            IsHighlighted = active;

            if (active)
            {
                // In production: swap to emissive UV material
                // For prototype: tint the material
                _renderer.material.color = _uvHighlightColor;
            }
            else
            {
                _renderer.material.color = Color.white;
            }
        }

        // ── Collection ────────────────────────────────────────
        // Called by PlayerInteraction when the player completes
        // the hold-to-collect interaction.
        public virtual void Collect()
        {
            if (IsCollected)
            {
                Debug.LogWarning($"[EvidenceItem] {_evidenceId} already collected.");
                return;
            }

            if (_requiresSpecificTool)
            {
                // ToolManager check — expand this in ToolManager.cs
                Debug.Log($"[EvidenceItem] {_evidenceId} requires {_requiredTool}.");
            }

            IsCollected = true;
            OnCollect();

            EventBus.Publish(new EvidenceCollectedEvent
            {
                evidenceId = _evidenceId,
                evidenceType = _evidenceType,
                worldPosition = transform.position
            });

            SetUVHighlight(false);
            gameObject.SetActive(false);
        }

        // Override in subclasses for type-specific behavior
        protected virtual void OnCollect()
        {
            Debug.Log($"[EvidenceItem] Collected: {_displayName} ({_evidenceType})");
        }

        // ── Destruction (alternative to collect) ─────────────
        // Some evidence is destroyed in place (burn, pour chemical, etc.)
        public virtual void Destroy()
        {
            if (IsCollected) return;
            IsCollected = true;

            OnDestroyed();

            EventBus.Publish(new EvidenceDestroyedEvent
            {
                evidenceId = _evidenceId,
                evidenceType = _evidenceType
            });

            Destroy(gameObject);
        }

        protected virtual void OnDestroyed()
        {
            Debug.Log($"[EvidenceItem] Destroyed: {_displayName} ({_evidenceType})");
        }

        // ── Debug ─────────────────────────────────────────────
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _interactionDistance);
        }
    }
}
