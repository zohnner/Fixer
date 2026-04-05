// ============================================================
// EvidenceManager.cs
// Evidence/EvidenceManager.cs
//
// Tracks all EvidenceItems in the current mission.
// Calculates the evidence rating at debrief.
// Tells UV scanner which items to highlight.
//
// ATTACH TO: A persistent manager GameObject in mission scenes.
//
// CLAUDE CODE NOTE:
//   EvidenceItems self-register via RegisterEvidence() on Start.
//   You do not need to manually assign them in the Inspector.
//   After adding a new evidence prefab to the scene, it will
//   automatically be tracked.
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using Fixer.Utilities;

namespace Fixer.Evidence
{
    public class EvidenceManager : Singleton<EvidenceManager>
    {
        // ── State ─────────────────────────────────────────────
        private readonly List<EvidenceItem> _allEvidence = new List<EvidenceItem>();
        private readonly List<EvidenceItem> _collectedEvidence = new List<EvidenceItem>();

        private bool _uvScannerActive = false;

        // ── Properties ───────────────────────────────────────
        public int TotalEvidenceCount => _allEvidence.Count;
        public int CollectedCount => _collectedEvidence.Count;
        public int RemainingCount => TotalEvidenceCount - CollectedCount;

        // Evidence rating: 0.0 (nothing collected) to 1.0 (all collected)
        public float EvidenceRating => TotalEvidenceCount == 0
            ? 1f
            : (float)CollectedCount / TotalEvidenceCount;

        // ── Unity Lifecycle ───────────────────────────────────
        private void OnEnable()
        {
            EventBus.Subscribe<EvidenceCollectedEvent>(OnEvidenceCollected);
            EventBus.Subscribe<EvidenceDestroyedEvent>(OnEvidenceDestroyed);
            EventBus.Subscribe<ToolActivatedEvent>(OnToolActivated);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EvidenceCollectedEvent>(OnEvidenceCollected);
            EventBus.Unsubscribe<EvidenceDestroyedEvent>(OnEvidenceDestroyed);
            EventBus.Unsubscribe<ToolActivatedEvent>(OnToolActivated);
        }

        // ── Registration ──────────────────────────────────────
        public void RegisterEvidence(EvidenceItem item)
        {
            if (!_allEvidence.Contains(item))
            {
                _allEvidence.Add(item);
                Debug.Log($"[EvidenceManager] Registered: {item.EvidenceId} | Total: {_allEvidence.Count}");
            }
        }

        public void UnregisterEvidence(EvidenceItem item)
        {
            _allEvidence.Remove(item);
        }

        // ── Event Handlers ────────────────────────────────────
        private void OnEvidenceCollected(EvidenceCollectedEvent evt)
        {
            EvidenceItem item = _allEvidence.Find(e => e.EvidenceId == evt.evidenceId);
            if (item != null && !_collectedEvidence.Contains(item))
            {
                _collectedEvidence.Add(item);
                Debug.Log($"[EvidenceManager] Collected: {evt.evidenceId} | {CollectedCount}/{TotalEvidenceCount}");

                CheckAllCollected();
            }
        }

        private void OnEvidenceDestroyed(EvidenceDestroyedEvent evt)
        {
            EvidenceItem item = _allEvidence.Find(e => e.EvidenceId == evt.evidenceId);
            if (item != null && !_collectedEvidence.Contains(item))
            {
                _collectedEvidence.Add(item);
                CheckAllCollected();
            }
        }

        private void OnToolActivated(ToolActivatedEvent evt)
        {
            if (evt.toolType == ToolType.UVScanner)
                ToggleUVScanner(!_uvScannerActive);
        }

        // ── UV Scanner ───────────────────────────────────────
        public void ToggleUVScanner(bool active)
        {
            _uvScannerActive = active;
            foreach (EvidenceItem item in _allEvidence)
            {
                if (!item.IsCollected)
                    item.SetUVHighlight(active);
            }
            Debug.Log($"[EvidenceManager] UV Scanner: {(active ? "ON" : "OFF")}");
        }

        // ── Proximity Helpers (for UV scanner range) ─────────
        public List<EvidenceItem> GetEvidenceInRange(Vector3 position, float radius)
        {
            List<EvidenceItem> nearby = new List<EvidenceItem>();
            foreach (EvidenceItem item in _allEvidence)
            {
                if (!item.IsCollected && Vector3.Distance(position, item.transform.position) <= radius)
                    nearby.Add(item);
            }
            return nearby;
        }

        public EvidenceItem GetNearestEvidence(Vector3 position, float maxDistance = float.MaxValue)
        {
            EvidenceItem nearest = null;
            float nearestDist = maxDistance;

            foreach (EvidenceItem item in _allEvidence)
            {
                if (item.IsCollected) continue;
                float dist = Vector3.Distance(position, item.transform.position);
                if (dist < nearestDist)
                {
                    nearestDist = dist;
                    nearest = item;
                }
            }
            return nearest;
        }

        // ── Completion Check ─────────────────────────────────
        private void CheckAllCollected()
        {
            if (RemainingCount == 0)
            {
                Debug.Log("[EvidenceManager] All evidence collected!");
                EventBus.Publish(new AllEvidenceCollectedEvent());
            }
        }

        // ── Summary (for Debrief) ────────────────────────────
        public EvidenceSummary GetSummary()
        {
            Dictionary<EvidenceType, int> total = new Dictionary<EvidenceType, int>();
            Dictionary<EvidenceType, int> collected = new Dictionary<EvidenceType, int>();

            foreach (EvidenceItem item in _allEvidence)
            {
                if (!total.ContainsKey(item.EvidenceType)) total[item.EvidenceType] = 0;
                total[item.EvidenceType]++;
            }

            foreach (EvidenceItem item in _collectedEvidence)
            {
                if (!collected.ContainsKey(item.EvidenceType)) collected[item.EvidenceType] = 0;
                collected[item.EvidenceType]++;
            }

            return new EvidenceSummary
            {
                TotalCount = TotalEvidenceCount,
                CollectedCount = CollectedCount,
                Rating = EvidenceRating,
                ByType_Total = total,
                ByType_Collected = collected
            };
        }

        // ── Reset (between missions) ──────────────────────────
        public void Reset()
        {
            _allEvidence.Clear();
            _collectedEvidence.Clear();
            _uvScannerActive = false;
            Debug.Log("[EvidenceManager] Reset.");
        }
    }

    // ── Data container for debrief scoring ───────────────────
    [System.Serializable]
    public class EvidenceSummary
    {
        public int TotalCount;
        public int CollectedCount;
        public float Rating;
        public Dictionary<EvidenceType, int> ByType_Total;
        public Dictionary<EvidenceType, int> ByType_Collected;
    }
}
