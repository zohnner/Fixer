// ============================================================
// EventBus.cs
// Utilities/EventBus.cs
//
// Central event system for decoupled communication between
// systems. Instead of direct references, systems publish and
// subscribe to typed events.
//
// WHY THIS EXISTS:
//   The Timer shouldn't need a reference to the HeatSystem.
//   The EvidenceManager shouldn't need to know about the UI.
//   EventBus lets them communicate without coupling.
//
// USAGE — Publishing:
//   EventBus.Publish(new EvidenceCollectedEvent { evidence = item });
//
// USAGE — Subscribing (in Awake or OnEnable):
//   EventBus.Subscribe<EvidenceCollectedEvent>(OnEvidenceCollected);
//
// USAGE — Unsubscribing (in OnDestroy or OnDisable):
//   EventBus.Unsubscribe<EvidenceCollectedEvent>(OnEvidenceCollected);
//
// CLAUDE CODE NOTE:
//   When adding a new game event, define it at the bottom of
//   this file in the Events region. Keep events as simple
//   data containers (structs preferred over classes).
// ============================================================

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Fixer.Utilities
{
    public static class EventBus
    {
        private static readonly Dictionary<Type, List<Delegate>> _subscribers
            = new Dictionary<Type, List<Delegate>>();

        // ── Subscribe ─────────────────────────────────────────
        public static void Subscribe<T>(Action<T> handler)
        {
            Type type = typeof(T);
            if (!_subscribers.ContainsKey(type))
                _subscribers[type] = new List<Delegate>();

            _subscribers[type].Add(handler);
        }

        // ── Unsubscribe ───────────────────────────────────────
        public static void Unsubscribe<T>(Action<T> handler)
        {
            Type type = typeof(T);
            if (_subscribers.ContainsKey(type))
                _subscribers[type].Remove(handler);
        }

        // ── Publish ───────────────────────────────────────────
        public static void Publish<T>(T gameEvent)
        {
            Type type = typeof(T);
            if (!_subscribers.ContainsKey(type)) return;

            foreach (Delegate handler in _subscribers[type])
            {
                try
                {
                    ((Action<T>)handler)?.Invoke(gameEvent);
                }
                catch (Exception e)
                {
                    Debug.LogError($"[EventBus] Error in handler for {type.Name}: {e}");
                }
            }
        }

        // ── Clear all (call on scene unload) ──────────────────
        public static void ClearAll()
        {
            _subscribers.Clear();
            Debug.Log("[EventBus] All subscriptions cleared.");
        }
    }

    // ==========================================================
    // EVENTS — Add new events here
    // ==========================================================

    // -- Evidence Events --
    public struct EvidenceCollectedEvent
    {
        public string evidenceId;
        public EvidenceType evidenceType;
        public Vector3 worldPosition;
    }

    public struct EvidenceDestroyedEvent
    {
        public string evidenceId;
        public EvidenceType evidenceType;
    }

    public struct AllEvidenceCollectedEvent { }

    // -- Timer Events --
    public struct TimerStartedEvent
    {
        public float totalSeconds;
    }

    public struct TimerTickEvent
    {
        public float remainingSeconds;
        public float totalSeconds;
    }

    public struct TimerExpiredEvent { }

    public struct TimerExtendedEvent
    {
        public float secondsAdded;
    }

    // -- Mission Events --
    public struct MissionStartedEvent
    {
        public string missionId;
    }

    public struct MissionCompletedEvent
    {
        public float evidenceRating;    // 0.0 to 1.0
        public float timeRemaining;
        public int complicationsResolved;
    }

    public struct MissionFailedEvent
    {
        public string failReason;
    }

    // -- Heat Events --
    public struct HeatChangedEvent
    {
        public int previousTier;
        public int newTier;
        public float heatValue;
    }

    // -- Complication Events --
    public struct ComplicationTriggeredEvent
    {
        public string complicationId;
        public ComplicationType complicationType;
    }

    public struct ComplicationResolvedEvent
    {
        public string complicationId;
    }

    // -- Tool Events --
    public struct ToolEquippedEvent
    {
        public ToolType toolType;
    }

    public struct ToolActivatedEvent
    {
        public ToolType toolType;
    }

    // -- Witness Events --
    public struct WitnessSpottedPlayerEvent
    {
        public string witnessId;
    }

    public struct WitnessResolvedEvent
    {
        public string witnessId;
        public WitnessResolution resolution;
    }

    // -- Client Events --
    public struct ClientRelationshipChangedEvent
    {
        public string clientId;
        public int trustDelta;
        public int newTrustLevel;
    }

    // -- UI Events --
    public struct ShowNotificationEvent
    {
        public string message;
        public NotificationPriority priority;
        public float duration;
    }

    // ==========================================================
    // ENUMS used by events (kept here for cohesion)
    // ==========================================================

    public enum EvidenceType
    {
        Physical,       // Bodies, weapons, shell casings
        Biological,     // Blood, fingerprints, DNA
        Digital,        // Phones, cameras, hard drives
        Environmental,  // Broken locks, bullet holes, disturbed furniture
        Social          // Witnesses (handled via WitnessSystem)
    }

    public enum ComplicationType
    {
        EarlyArrival,       // Cop or someone arrives before timer expires
        UnexpectedWitness,  // New NPC appears mid-mission
        SecondBody,         // Client didn't mention everyone
        MissingEvidence,    // Evidence isn't where client said it was
        ClientCallIn,       // Client changes instructions mid-job
        AlarmTriggered      // A security system activates
    }

    public enum ToolType
    {
        None,
        UVScanner,
        CleaningKit,
        TechKit,
        RepairKit,
        BiohazardBag,
        Camera
    }

    public enum WitnessResolution
    {
        Bribed,
        Intimidated,
        Relocated,
        Discredited,
        Ignored
    }

    public enum NotificationPriority
    {
        Low,
        Medium,
        High,
        Critical
    }
}
