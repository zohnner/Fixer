// ============================================================
// ComplicationSystem.cs
// Systems/ComplicationSystem.cs
//
// Mid-mission event injection. Complications fire at timer
// thresholds defined in TimerSystem. Each complication
// pauses the timer (via GameState.Complication), presents
// the player with a situation, and resumes when resolved.
//
// ADDING A NEW COMPLICATION:
//   1. Add its ComplicationType to EventBus.cs enum
//   2. Add a handler method here (Handle_YourComplication)
//   3. Add it to the _availableComplications list
//   4. Wire any NPC or environmental changes in the handler
//
// ATTACH TO: Mission scene manager GameObject.
//
// CLAUDE CODE NOTE:
//   Complications are not random by default — they are weighted
//   by mission type (MissionData) and current heat tier.
//   For Phase 0, TriggerRandomComplication() is fine.
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using Fixer.Utilities;
using Fixer.Core;

namespace Fixer.Systems
{
    public class ComplicationSystem : Singleton<ComplicationSystem>
    {
        // ── Inspector Fields ──────────────────────────────────
        [Header("Complication Config")]
        [SerializeField] private bool _complicationsEnabled = true;
        [SerializeField] private float _minDelayBetweenComplications = 30f; // Seconds

        [Header("Weights — Higher = More Likely")]
        [SerializeField] private int _weightEarlyArrival = 30;
        [SerializeField] private int _weightUnexpectedWitness = 25;
        [SerializeField] private int _weightSecondBody = 15;
        [SerializeField] private int _weightMissingEvidence = 20;
        [SerializeField] private int _weightClientCallIn = 10;

        // ── State ─────────────────────────────────────────────
        private float _lastComplicationTime = -999f;
        private List<ActiveComplication> _activeComplications = new List<ActiveComplication>();
        private string _currentComplicationId = null;

        // ── Unity Lifecycle ───────────────────────────────────
        private void OnEnable()
        {
            EventBus.Subscribe<ComplicationResolvedEvent>(OnComplicationResolved);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ComplicationResolvedEvent>(OnComplicationResolved);
        }

        // ── Trigger ───────────────────────────────────────────
        public void TriggerRandomComplication()
        {
            if (!_complicationsEnabled) return;
            if (Time.time - _lastComplicationTime < _minDelayBetweenComplications) return;
            if (_activeComplications.Count > 0) return; // Only one at a time for now

            ComplicationType type = PickWeightedComplication();
            TriggerComplication(type);
        }

        public void TriggerComplication(ComplicationType type)
        {
            string id = $"{type}_{System.Guid.NewGuid().ToString()[..8]}";
            _currentComplicationId = id;
            _lastComplicationTime = Time.time;

            var complication = new ActiveComplication { Id = id, Type = type };
            _activeComplications.Add(complication);

            Debug.Log($"[ComplicationSystem] Triggering: {type} (ID: {id})");

            EventBus.Publish(new ComplicationTriggeredEvent
            {
                complicationId = id,
                complicationType = type
            });

            // Handle the actual in-world effect
            switch (type)
            {
                case ComplicationType.EarlyArrival:     Handle_EarlyArrival(id);       break;
                case ComplicationType.UnexpectedWitness: Handle_UnexpectedWitness(id); break;
                case ComplicationType.SecondBody:        Handle_SecondBody(id);        break;
                case ComplicationType.MissingEvidence:   Handle_MissingEvidence(id);   break;
                case ComplicationType.ClientCallIn:      Handle_ClientCallIn(id);      break;
                case ComplicationType.AlarmTriggered:    Handle_AlarmTriggered(id);    break;
            }
        }

        // ── Complication Handlers ─────────────────────────────

        private void Handle_EarlyArrival(string id)
        {
            Debug.Log("[ComplicationSystem] EARLY ARRIVAL: Law enforcement arriving early.");

            // TODO: Reduce timer significantly
            TimerSystem.Instance?.RemoveTime(60f);

            // TODO: Spawn NPC cop outside building
            // TODO: Gray gets notification via encrypted message (audio + HUD)

            EventBus.Publish(new ShowNotificationEvent
            {
                message = "ALERT: Police unit reported in the area.",
                priority = NotificationPriority.High,
                duration = 4f
            });
        }

        private void Handle_UnexpectedWitness(string id)
        {
            Debug.Log("[ComplicationSystem] UNEXPECTED WITNESS: New NPC has entered the location.");

            // TODO: Spawn a WitnessController NPC at a predefined spawn point
            // WitnessManager should handle this — call:
            //   WitnessManager.Instance.SpawnUnexpectedWitness();

            EventBus.Publish(new ShowNotificationEvent
            {
                message = "Someone just entered the building.",
                priority = NotificationPriority.High,
                duration = 3f
            });
        }

        private void Handle_SecondBody(string id)
        {
            Debug.Log("[ComplicationSystem] SECOND BODY: Client didn't mention everyone.");

            // TODO: Reveal a hidden BodyEvidence that was inactive
            // BodyEvidence objects can start disabled and be enabled here
            // Find them via tag: GameObject.FindGameObjectsWithTag("HiddenEvidence")

            EventBus.Publish(new ShowNotificationEvent
            {
                message = "There's someone else here. The client didn't mention this.",
                priority = NotificationPriority.Critical,
                duration = 4f
            });
        }

        private void Handle_MissingEvidence(string id)
        {
            Debug.Log("[ComplicationSystem] MISSING EVIDENCE: Evidence not where client said.");

            // TODO: Remove one EvidenceItem from expected location
            // TODO: Spawn it at an alternate location OR flag it as "someone else has it"

            EventBus.Publish(new ShowNotificationEvent
            {
                message = "Something's not where it should be.",
                priority = NotificationPriority.Medium,
                duration = 3f
            });
        }

        private void Handle_ClientCallIn(string id)
        {
            Debug.Log("[ComplicationSystem] CLIENT CALL: Instructions changed.");

            // TODO: Play distorted phone audio clip
            // TODO: Display new instruction on HUD
            // TODO: This may change the mission objective (protect vs. destroy specific evidence)

            EventBus.Publish(new ShowNotificationEvent
            {
                message = "Encrypted call incoming.",
                priority = NotificationPriority.Medium,
                duration = 2f
            });
        }

        private void Handle_AlarmTriggered(string id)
        {
            Debug.Log("[ComplicationSystem] ALARM: Security system activated.");

            // TODO: Play alarm audio loop
            // TODO: Timer immediately halved — cops are definitely coming now
            TimerSystem.Instance?.RemoveTime(120f);

            // TODO: Complication resolves when alarm is disabled via TechKit

            EventBus.Publish(new ShowNotificationEvent
            {
                message = "ALARM TRIGGERED — find the panel.",
                priority = NotificationPriority.Critical,
                duration = 0f // Persistent until resolved
            });
        }

        // ── Resolution ────────────────────────────────────────
        public void ResolveCurrentComplication()
        {
            if (_currentComplicationId == null) return;

            string id = _currentComplicationId;
            _currentComplicationId = null;
            _activeComplications.RemoveAll(c => c.Id == id);

            EventBus.Publish(new ComplicationResolvedEvent { complicationId = id });
        }

        private void OnComplicationResolved(ComplicationResolvedEvent evt)
        {
            _activeComplications.RemoveAll(c => c.Id == evt.complicationId);
        }

        // ── Weighted Random Picker ────────────────────────────
        private ComplicationType PickWeightedComplication()
        {
            var pool = new List<(ComplicationType type, int weight)>
            {
                (ComplicationType.EarlyArrival,      _weightEarlyArrival),
                (ComplicationType.UnexpectedWitness,  _weightUnexpectedWitness),
                (ComplicationType.SecondBody,         _weightSecondBody),
                (ComplicationType.MissingEvidence,    _weightMissingEvidence),
                (ComplicationType.ClientCallIn,       _weightClientCallIn),
            };

            int total = 0;
            foreach (var entry in pool) total += entry.weight;

            int roll = Random.Range(0, total);
            int cumulative = 0;

            foreach (var entry in pool)
            {
                cumulative += entry.weight;
                if (roll < cumulative) return entry.type;
            }

            return ComplicationType.EarlyArrival;
        }

        // ── Inner Types ───────────────────────────────────────
        private class ActiveComplication
        {
            public string Id;
            public ComplicationType Type;
        }
    }
}
