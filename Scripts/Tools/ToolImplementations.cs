// ============================================================
// ToolImplementations.cs
// Tools/ToolImplementations.cs
//
// Concrete tool implementations extending ToolBase.
// Each tool overrides OnActivate() to implement its behavior.
//
// UV SCANNER:  Reveals biological/hidden evidence nearby
// CLEANING KIT: Required to collect biological evidence
// TECH KIT:    Wipes/clones digital devices
// REPAIR KIT:  Fixes environmental evidence (holes, locks)
// BIOHAZARD BAG: Required to collect physical evidence (bodies)
// ============================================================

using UnityEngine;
using Fixer.Utilities;
using Fixer.Evidence;

namespace Fixer.Tools
{
    // ==========================================================
    // UV SCANNER
    // ==========================================================
    public class UVScanner : ToolBase
    {
        [Header("UV Scanner Config")]
        [SerializeField] private float _scanRadius = 8f;
        [SerializeField] private Light _uvLight;

        private bool _scannerOn = false;

        public override void OnEquip()
        {
            base.OnEquip();
            // Scanner starts off, activate with click
        }

        public override void OnUnequip()
        {
            base.OnUnequip();
            // Turn off UV when unequipped
            if (_scannerOn) Deactivate();
        }

        protected override void OnActivate()
        {
            _scannerOn = !_scannerOn;

            if (_uvLight != null)
                _uvLight.enabled = _scannerOn;

            // Tell EvidenceManager to toggle highlights
            EvidenceManager.Instance?.ToggleUVScanner(_scannerOn);

            Debug.Log($"[UVScanner] {(_scannerOn ? "ON" : "OFF")}");
        }

        protected override void OnDeactivate()
        {
            _scannerOn = false;
            if (_uvLight != null) _uvLight.enabled = false;
            EvidenceManager.Instance?.ToggleUVScanner(false);
        }

        private void Deactivate()
        {
            _scannerOn = false;
            if (_uvLight != null) _uvLight.enabled = false;
            EvidenceManager.Instance?.ToggleUVScanner(false);
        }
    }

    // ==========================================================
    // CLEANING KIT
    // ==========================================================
    public class CleaningKit : ToolBase
    {
        [Header("Cleaning Kit Config")]
        [SerializeField] private float _cleaningSpeedMultiplier = 1f;

        // Cleaning Kit is passive — it unlocks BiologicalEvidence interaction
        // when equipped. No active effect needed beyond being the equipped tool.

        protected override void OnActivate()
        {
            // Left click while cleaning kit equipped = no direct action
            // Cleaning happens via PlayerInteraction → EvidenceItem.Collect()
            Debug.Log("[CleaningKit] Ready — approach biological evidence to clean.");
        }

        public float GetCleaningSpeed() => _cleaningSpeedMultiplier;
    }

    // ==========================================================
    // TECH KIT
    // ==========================================================
    public class TechKit : ToolBase
    {
        [Header("Tech Kit Config")]
        [SerializeField] private float _wipeTime = 4f;      // Time to wipe a device
        [SerializeField] private float _cloneTime = 6f;     // Time to clone data from device

        private bool _inCloneMode = false;

        protected override void OnActivate()
        {
            // Toggle between wipe and clone mode
            _inCloneMode = !_inCloneMode;
            Debug.Log($"[TechKit] Mode: {(_inCloneMode ? "CLONE" : "WIPE")}");

            EventBus.Publish(new ShowNotificationEvent
            {
                message = $"Tech Kit: {(_inCloneMode ? "Clone Mode" : "Wipe Mode")}",
                priority = NotificationPriority.Low,
                duration = 2f
            });
        }

        public bool IsInCloneMode => _inCloneMode;
        public float GetOperationTime() => _inCloneMode ? _cloneTime : _wipeTime;
    }

    // ==========================================================
    // REPAIR KIT
    // ==========================================================
    public class RepairKit : ToolBase
    {
        [Header("Repair Kit Config")]
        [SerializeField] private float _repairSpeedMultiplier = 1f;

        protected override void OnActivate()
        {
            Debug.Log("[RepairKit] Ready — approach environmental damage to repair.");
        }

        public float GetRepairSpeed() => _repairSpeedMultiplier;
    }

    // ==========================================================
    // BIOHAZARD BAG
    // ==========================================================
    public class BiohazardBag : ToolBase
    {
        [Header("Bag Config")]
        [SerializeField] private int _bagCapacity = 3;  // How many items fit before bag must go to van
        private int _currentContents = 0;

        public bool HasCapacity => _currentContents < _bagCapacity;
        public int CurrentContents => _currentContents;
        public int Capacity => _bagCapacity;

        protected override void OnActivate()
        {
            Debug.Log($"[BiohazardBag] Bag capacity: {_currentContents}/{_bagCapacity}");
        }

        public void AddItem()
        {
            if (!HasCapacity)
            {
                EventBus.Publish(new ShowNotificationEvent
                {
                    message = "Bag full — return to the van.",
                    priority = NotificationPriority.High,
                    duration = 3f
                });
                return;
            }
            _currentContents++;
            Debug.Log($"[BiohazardBag] Item added: {_currentContents}/{_bagCapacity}");
        }

        public void EmptyBag()
        {
            _currentContents = 0;
            Debug.Log("[BiohazardBag] Bag emptied into van.");
        }
    }

    // ==========================================================
    // CAMERA (Gray's personal documentation tool)
    // Used in missions where Gray needs to photograph evidence
    // before destroying it (for client records).
    // ==========================================================
    public class GrayCamera : ToolBase
    {
        [Header("Camera Config")]
        [SerializeField] private int _filmCount = 24;
        private int _photosRemaining;

        protected override void Awake()
        {
            base.Awake();
            _photosRemaining = _filmCount;
        }

        protected override void OnActivate()
        {
            if (_photosRemaining <= 0)
            {
                Debug.Log("[GrayCamera] No film remaining.");
                return;
            }

            // TODO: Trigger screenshot/capture mechanic
            _photosRemaining--;
            Debug.Log($"[GrayCamera] Photo taken. Remaining: {_photosRemaining}/{_filmCount}");
        }
    }
}
