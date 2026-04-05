// ============================================================
// GameManager.cs
// Core/GameManager.cs
//
// Central game state machine. Owns the current GameState and
// drives transitions. All other systems listen to state changes
// via EventBus rather than polling GameManager directly.
//
// ATTACH TO: A persistent GameObject in the first scene.
//            Tag it "GameManager".
//
// DEPENDENCIES:
//   - EventBus (static, no reference needed)
//   - All major systems subscribe to state events via EventBus
//
// CLAUDE CODE NOTE:
//   To trigger a state change from another system, use:
//     GameManager.Instance.TransitionTo(GameState.Debrief);
//   Never set CurrentState directly from outside this class.
// ============================================================

using UnityEngine;
using Fixer.Utilities;

namespace Fixer.Core
{
    public class GameManager : Singleton<GameManager>
    {
        // ── State ─────────────────────────────────────────────
        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public string CurrentMissionId { get; private set; }

        // ── Session Stats (reset each mission) ────────────────
        public float MissionStartTime { get; private set; }
        public int ComplicationsTriggered { get; private set; }
        public int ComplicationsResolved { get; private set; }

        // ── Unity Lifecycle ───────────────────────────────────
        protected override void Awake()
        {
            base.Awake();
            Debug.Log("[GameManager] Initialized.");
        }

        private void OnEnable()
        {
            EventBus.Subscribe<MissionCompletedEvent>(OnMissionCompleted);
            EventBus.Subscribe<MissionFailedEvent>(OnMissionFailed);
            EventBus.Subscribe<ComplicationTriggeredEvent>(OnComplicationTriggered);
            EventBus.Subscribe<ComplicationResolvedEvent>(OnComplicationResolved);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<MissionCompletedEvent>(OnMissionCompleted);
            EventBus.Unsubscribe<MissionFailedEvent>(OnMissionFailed);
            EventBus.Unsubscribe<ComplicationTriggeredEvent>(OnComplicationTriggered);
            EventBus.Unsubscribe<ComplicationResolvedEvent>(OnComplicationResolved);
        }

        // ── State Machine ─────────────────────────────────────
        public void TransitionTo(GameState newState)
        {
            if (newState == CurrentState)
            {
                Debug.LogWarning($"[GameManager] Already in state {CurrentState}. Transition ignored.");
                return;
            }

            if (!IsValidTransition(CurrentState, newState))
            {
                Debug.LogWarning($"[GameManager] Invalid transition: {CurrentState} → {newState}");
                return;
            }

            GameState previousState = CurrentState;
            CurrentState = newState;

            Debug.Log($"[GameManager] State: {previousState} → {newState}");
            HandleStateEntry(newState);
        }

        private bool IsValidTransition(GameState from, GameState to)
        {
            return (from, to) switch
            {
                (GameState.MainMenu,      GameState.SafeHouse)    => true,
                (GameState.SafeHouse,     GameState.Briefing)     => true,
                (GameState.Briefing,      GameState.Recon)        => true,
                (GameState.Recon,         GameState.Active)       => true,
                (GameState.Active,        GameState.Complication) => true,
                (GameState.Active,        GameState.Extraction)   => true,
                (GameState.Active,        GameState.MissionFailed)=> true,
                (GameState.Complication,  GameState.Active)       => true,
                (GameState.Complication,  GameState.MissionFailed)=> true,
                (GameState.Extraction,    GameState.Debrief)      => true,
                (GameState.Debrief,       GameState.SafeHouse)    => true,
                (GameState.MissionFailed, GameState.SafeHouse)    => true,
                // Pausing is always valid from active gameplay states
                (GameState.Active,        GameState.Paused)       => true,
                (GameState.Paused,        GameState.Active)       => true,
                _ => false
            };
        }

        private void HandleStateEntry(GameState state)
        {
            switch (state)
            {
                case GameState.Recon:
                    MissionStartTime = Time.time;
                    ComplicationsTriggered = 0;
                    ComplicationsResolved = 0;
                    EventBus.Publish(new MissionStartedEvent { missionId = CurrentMissionId });
                    break;

                case GameState.Active:
                    // TimerSystem will receive this and start counting
                    break;

                case GameState.Extraction:
                    // Signal that cleaning phase is over
                    break;

                case GameState.Debrief:
                    // DebriefSystem calculates and presents results
                    break;

                case GameState.SafeHouse:
                    EventBus.ClearAll(); // Clean up mission subscriptions
                    ReRegisterCoreEvents();
                    break;
            }
        }

        // ── Mission Control ───────────────────────────────────
        public void StartMission(string missionId)
        {
            CurrentMissionId = missionId;
            TransitionTo(GameState.Briefing);
        }

        public void BeginRecon()
        {
            TransitionTo(GameState.Recon);
        }

        public void BeginActivePhase()
        {
            TransitionTo(GameState.Active);
        }

        public void TriggerExtraction()
        {
            if (CurrentState == GameState.Active)
                TransitionTo(GameState.Extraction);
        }

        // ── Event Handlers ────────────────────────────────────
        private void OnMissionCompleted(MissionCompletedEvent evt)
        {
            Debug.Log($"[GameManager] Mission complete. Evidence Rating: {evt.evidenceRating:P0}");
            TransitionTo(GameState.Debrief);
        }

        private void OnMissionFailed(MissionFailedEvent evt)
        {
            Debug.Log($"[GameManager] Mission failed. Reason: {evt.failReason}");
            TransitionTo(GameState.MissionFailed);
        }

        private void OnComplicationTriggered(ComplicationTriggeredEvent evt)
        {
            ComplicationsTriggered++;
            if (CurrentState == GameState.Active)
                TransitionTo(GameState.Complication);
        }

        private void OnComplicationResolved(ComplicationResolvedEvent evt)
        {
            ComplicationsResolved++;
            if (CurrentState == GameState.Complication)
                TransitionTo(GameState.Active);
        }

        // ── Helpers ───────────────────────────────────────────
        private void ReRegisterCoreEvents()
        {
            EventBus.Subscribe<MissionCompletedEvent>(OnMissionCompleted);
            EventBus.Subscribe<MissionFailedEvent>(OnMissionFailed);
            EventBus.Subscribe<ComplicationTriggeredEvent>(OnComplicationTriggered);
            EventBus.Subscribe<ComplicationResolvedEvent>(OnComplicationResolved);
        }

        public bool IsInMission()
        {
            return CurrentState is GameState.Recon
                or GameState.Active
                or GameState.Complication
                or GameState.Extraction;
        }

        public bool IsTimerRunning()
        {
            return CurrentState == GameState.Active;
        }
    }
}
