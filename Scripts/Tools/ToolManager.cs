// ============================================================
// ToolManager.cs + ToolBase.cs
// Tools/ToolManager.cs
//
// Manages Gray's equipment loadout.
// Player switches between tools with scroll wheel or 1-6 keys.
// Only one tool can be active at a time.
//
// TOOL FLOW:
//   ToolManager holds a list of available ToolBase subclasses.
//   EquipTool(type) → deactivates current → activates new one.
//   Active tool modifies what interactions are available
//   (PlayerInteraction checks CanInteract(currentToolType)).
//
// ADDING A NEW TOOL:
//   1. Create a class extending ToolBase
//   2. Add its ToolType to the EventBus.cs enum
//   3. Assign its prefab in ToolManager's _toolSlots array
//   4. Update CanInteract() in relevant IInteractable classes
//
// ATTACH TO: Gray prefab root.
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using Fixer.Utilities;

namespace Fixer.Tools
{
    // ==========================================================
    // TOOL BASE CLASS
    // ==========================================================
    public abstract class ToolBase : MonoBehaviour
    {
        [Header("Tool Identity")]
        [SerializeField] protected ToolType _toolType;
        [SerializeField] protected string _displayName;
        [SerializeField] protected string _description;
        [SerializeField] protected Sprite _icon;

        [Header("Usage")]
        [SerializeField] protected bool _hasCharges = false;
        [SerializeField] protected int _maxCharges = -1;  // -1 = infinite
        protected int _currentCharges;

        public ToolType ToolType => _toolType;
        public string DisplayName => _displayName;
        public string Description => _description;
        public Sprite Icon => _icon;
        public bool IsActive { get; private set; }
        public int Charges => _currentCharges;
        public bool HasChargesRemaining => !_hasCharges || _currentCharges > 0;

        protected virtual void Awake()
        {
            _currentCharges = _maxCharges;
        }

        public virtual void OnEquip()
        {
            IsActive = true;
            gameObject.SetActive(true);
            Debug.Log($"[ToolBase] Equipped: {_displayName}");
        }

        public virtual void OnUnequip()
        {
            IsActive = false;
            gameObject.SetActive(false);
            OnDeactivate();
        }

        public virtual void Activate()
        {
            if (!HasChargesRemaining)
            {
                Debug.Log($"[ToolBase] {_displayName} has no charges remaining.");
                return;
            }
            OnActivate();
            EventBus.Publish(new ToolActivatedEvent { toolType = _toolType });

            if (_hasCharges && _maxCharges > 0)
                _currentCharges--;
        }

        protected abstract void OnActivate();
        protected virtual void OnDeactivate() { }
    }

    // ==========================================================
    // TOOL MANAGER
    // ==========================================================
    public class ToolManager : MonoBehaviour
    {
        [Header("Tool Slots")]
        [SerializeField] private ToolBase[] _toolSlots = new ToolBase[6];
        [SerializeField] private KeyCode[] _toolHotkeys =
        {
            KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3,
            KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6
        };

        private ToolBase _activeTool = null;
        private int _activeIndex = -1;

        public ToolType ActiveToolType => _activeTool?.ToolType ?? ToolType.None;
        public ToolBase ActiveTool => _activeTool;

        private void Update()
        {
            HandleHotkeyInput();
            HandleScrollInput();
            HandleActiveToolInput();
        }

        private void HandleHotkeyInput()
        {
            for (int i = 0; i < _toolHotkeys.Length; i++)
            {
                if (Input.GetKeyDown(_toolHotkeys[i]) && i < _toolSlots.Length)
                {
                    if (_toolSlots[i] != null)
                        EquipTool(i);
                }
            }
        }

        private void HandleScrollInput()
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll == 0f) return;

            int direction = scroll > 0 ? -1 : 1;
            int nextIndex = (_activeIndex + direction + _toolSlots.Length) % _toolSlots.Length;

            // Skip empty slots
            int attempts = 0;
            while (_toolSlots[nextIndex] == null && attempts < _toolSlots.Length)
            {
                nextIndex = (nextIndex + direction + _toolSlots.Length) % _toolSlots.Length;
                attempts++;
            }

            if (_toolSlots[nextIndex] != null)
                EquipTool(nextIndex);
        }

        private void HandleActiveToolInput()
        {
            if (_activeTool == null) return;

            if (Input.GetMouseButtonDown(0))  // Left click = activate tool
                _activeTool.Activate();
        }

        public void EquipTool(int index)
        {
            if (index == _activeIndex) return;

            _activeTool?.OnUnequip();
            _activeIndex = index;
            _activeTool = _toolSlots[index];
            _activeTool?.OnEquip();

            if (_activeTool != null)
            {
                EventBus.Publish(new ToolEquippedEvent { toolType = _activeTool.ToolType });
                Debug.Log($"[ToolManager] Equipped: {_activeTool.DisplayName}");
            }
        }

        public void EquipTool(ToolType type)
        {
            for (int i = 0; i < _toolSlots.Length; i++)
            {
                if (_toolSlots[i]?.ToolType == type)
                {
                    EquipTool(i);
                    return;
                }
            }
            Debug.LogWarning($"[ToolManager] Tool not found: {type}");
        }

        public bool HasTool(ToolType type)
        {
            foreach (var tool in _toolSlots)
                if (tool?.ToolType == type) return true;
            return false;
        }
    }
}
