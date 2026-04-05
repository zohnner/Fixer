// ============================================================
// ClientManager.cs
// Clients/ClientManager.cs
//
// Tracks all client relationships and manages job availability.
// Relationship state persists between missions.
// Clients react to: evidence rating, heat tier, rival conflicts.
//
// RELATIONSHIP AXES:
//   Trust (0-100):   Do they believe Gray will deliver?
//   Debt (-50 to 50): Positive = Gray owes them. Negative = they owe Gray.
//   Knowledge (0-100): How much does Gray know that could hurt them?
//
// TRUST CHANGES:
//   +10  Perfect job (100% evidence rating)
//   +5   Good job (>70% evidence rating)
//   -10  Poor job (<50% evidence rating)
//   -20  Missing a body
//   -5   Heat spike after their job
//   +3   Resolving a complication without incident
//
// ATTACH TO: Persistent manager GameObject.
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using Fixer.Utilities;
using Fixer.Data;

namespace Fixer.Clients
{
    public class ClientManager : Singleton<ClientManager>
    {
        // ── State ─────────────────────────────────────────────
        private Dictionary<string, ClientRelationship> _relationships
            = new Dictionary<string, ClientRelationship>();

        // ── Unity Lifecycle ───────────────────────────────────
        private void OnEnable()
        {
            EventBus.Subscribe<MissionCompletedEvent>(OnMissionCompleted);
            EventBus.Subscribe<HeatChangedEvent>(OnHeatChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<MissionCompletedEvent>(OnMissionCompleted);
            EventBus.Unsubscribe<HeatChangedEvent>(OnHeatChanged);
        }

        // ── Registration ──────────────────────────────────────
        public void RegisterClient(ClientData clientData)
        {
            if (_relationships.ContainsKey(clientData.clientId)) return;

            var relationship = new ClientRelationship(clientData);
            _relationships[clientData.clientId] = relationship;
            Debug.Log($"[ClientManager] Registered client: {clientData.clientName}");
        }

        // ── Relationship Access ───────────────────────────────
        public ClientRelationship GetRelationship(string clientId)
        {
            return _relationships.TryGetValue(clientId, out var rel) ? rel : null;
        }

        public ClientRelationship GetRelationship(ClientData clientData)
        {
            return GetRelationship(clientData.clientId);
        }

        public bool HasClient(string clientId) => _relationships.ContainsKey(clientId);

        // ── Trust Modification ────────────────────────────────
        public void ModifyTrust(string clientId, int delta, string reason = "")
        {
            if (!_relationships.TryGetValue(clientId, out var rel)) return;

            int previousTrust = rel.Trust;
            rel.ModifyTrust(delta);

            EventBus.Publish(new ClientRelationshipChangedEvent
            {
                clientId = clientId,
                trustDelta = delta,
                newTrustLevel = rel.Trust
            });

            Debug.Log($"[ClientManager] {rel.ClientName} trust: {previousTrust} → {rel.Trust} ({reason})");

            // Handle rival penalties
            ApplyRivalPenalties(clientId, delta > 0);
        }

        public void ModifyDebt(string clientId, int delta)
        {
            if (_relationships.TryGetValue(clientId, out var rel))
                rel.ModifyDebt(delta);
        }

        public void AddKnowledge(string clientId, int amount)
        {
            if (_relationships.TryGetValue(clientId, out var rel))
                rel.AddKnowledge(amount);
        }

        // ── Rival Penalty Logic ───────────────────────────────
        private void ApplyRivalPenalties(string clientId, bool trustGained)
        {
            if (!_relationships.TryGetValue(clientId, out var rel)) return;
            if (rel.ClientData?.rivals == null) return;

            foreach (ClientData rival in rel.ClientData.rivals)
            {
                if (_relationships.TryGetValue(rival.clientId, out var rivalRel))
                {
                    int penalty = trustGained ? -3 : 2; // Working for enemies = bad; failing = slight relief
                    rivalRel.ModifyTrust(penalty);
                    Debug.Log($"[ClientManager] Rival penalty applied to {rival.clientName}: {penalty}");
                }
            }
        }

        // ── Job Availability ──────────────────────────────────
        public bool IsJobAvailable(MissionData mission)
        {
            if (mission.client == null) return true;

            var rel = GetRelationship(mission.client.clientId);
            if (rel == null) return false;
            if (rel.IsBurned) return false;
            if (Systems.HeatSystem.Instance?.CurrentTier < mission.minHeatTierToUnlock) return false;

            return rel.Trust >= 20; // Minimum trust to receive jobs
        }

        // ── Post-Mission Trust Update ─────────────────────────
        private void OnMissionCompleted(MissionCompletedEvent evt)
        {
            // TODO: Get current mission's client ID from GameManager/MissionLoader
            string currentClientId = ""; // Placeholder — wire to MissionLoader

            if (string.IsNullOrEmpty(currentClientId)) return;

            int trustChange = evt.evidenceRating switch
            {
                >= 1.0f => 10,
                >= 0.7f => 5,
                >= 0.5f => 0,
                >= 0.3f => -10,
                _ => -20
            };

            if (evt.complicationsResolved > 0)
                trustChange += evt.complicationsResolved * 3;

            ModifyTrust(currentClientId, trustChange,
                $"Job completion (rating: {evt.evidenceRating:P0})");
        }

        private void OnHeatChanged(HeatChangedEvent evt)
        {
            if (evt.newTier > evt.previousTier)
            {
                // Heat spike hurts all active client relationships slightly
                foreach (var rel in _relationships.Values)
                {
                    if (!rel.IsBurned)
                        rel.ModifyTrust(-2);
                }
            }
        }

        // ── Persistence ───────────────────────────────────────
        public void SaveRelationships()
        {
            foreach (var kvp in _relationships)
                kvp.Value.Save();
        }

        public void LoadRelationships()
        {
            foreach (var kvp in _relationships)
                kvp.Value.Load();
        }
    }

    // ==========================================================
    // CLIENT RELATIONSHIP (per-client data container)
    // ==========================================================
    [System.Serializable]
    public class ClientRelationship
    {
        public ClientData ClientData { get; private set; }
        public string ClientName => ClientData?.clientName ?? "Unknown";

        // ── Axes ─────────────────────────────────────────────
        public int Trust { get; private set; }
        public int Debt { get; private set; }      // + = Gray owes, - = they owe Gray
        public int Knowledge { get; private set; } // How much Gray knows about them

        // ── Flags ─────────────────────────────────────────────
        public bool IsBurned { get; private set; } = false;
        public bool IsAllied { get; private set; } = false;

        // ── Constructor ───────────────────────────────────────
        public ClientRelationship(ClientData data)
        {
            ClientData = data;
            Trust = data.startingTrust;
            Debt = data.startingDebt;
            Knowledge = 0;
        }

        // ── Modification ──────────────────────────────────────
        public void ModifyTrust(int delta)
        {
            Trust = Mathf.Clamp(Trust + delta, 0, 100);

            // Burn threshold
            if (Trust <= 0 && !IsBurned)
            {
                IsBurned = true;
                Debug.LogWarning($"[ClientRelationship] {ClientName} is BURNED. No more jobs.");
            }

            // Alliance threshold
            IsAllied = Trust >= 85;
        }

        public void ModifyDebt(int delta)
        {
            Debt = Mathf.Clamp(Debt + delta, -50, 50);
        }

        public void AddKnowledge(int amount)
        {
            Knowledge = Mathf.Clamp(Knowledge + amount, 0, 100);
        }

        // ── Standing Labels ───────────────────────────────────
        public string TrustLabel => Trust switch
        {
            >= 85 => "Allied",
            >= 65 => "Trusted",
            >= 40 => "Neutral",
            >= 20 => "Wary",
            > 0   => "Hostile",
            _     => "BURNED"
        };

        // ── Persistence ───────────────────────────────────────
        private string SaveKey => $"Client_{ClientData?.clientId}";

        public void Save()
        {
            if (ClientData == null) return;
            PlayerPrefs.SetInt($"{SaveKey}_Trust", Trust);
            PlayerPrefs.SetInt($"{SaveKey}_Debt", Debt);
            PlayerPrefs.SetInt($"{SaveKey}_Knowledge", Knowledge);
            PlayerPrefs.SetInt($"{SaveKey}_Burned", IsBurned ? 1 : 0);
        }

        public void Load()
        {
            if (ClientData == null) return;
            Trust = PlayerPrefs.GetInt($"{SaveKey}_Trust", ClientData.startingTrust);
            Debt = PlayerPrefs.GetInt($"{SaveKey}_Debt", ClientData.startingDebt);
            Knowledge = PlayerPrefs.GetInt($"{SaveKey}_Knowledge", 0);
            IsBurned = PlayerPrefs.GetInt($"{SaveKey}_Burned", 0) == 1;
        }
    }
}
