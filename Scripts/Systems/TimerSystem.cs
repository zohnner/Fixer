// ============================================================
// TimerSystem.cs
// Systems/TimerSystem.cs
//
// Mission countdown timer. Starts when GameState → Active.
// Ticks every frame and publishes TimerTickEvent.
// Triggers ComplicationSystem at defined thresholds.
// Ends the mission (TimerExpiredEvent) at zero.
//
// ATTACH TO: Mission scene manager GameObject.
//
// CONFIGURATION:
//   Set mission time via MissionData ScriptableObject.
//   Complication thresholds are % of total time remaining.
//   e.g., 0.75f triggers a complication at 75% time left.
//
// CLAUDE CODE NOTE:
//   Timer only runs during GameState.Active.
//   It pauses automatically during Complication state.
//   Do not call Update() manually — uses Unity's built-in loop.
// ============================================================

using UnityEngine;
using Fixer.Utilities;
using Fixer.Core;

namespace Fixer.Systems
{
    public class TimerSystem : Singleton<TimerSystem>
    {
        // ── Inspector Fields ──────────────────────────────────
        [Header("Timer Config")]
        [SerializeField] private float _defaultMissionTime = 600f;  // 10 minutes
        [SerializeField] private float _reconWindowTime = 90f;       // Recon phase window

        [Header("Complication Thresholds")]
        [Tooltip("Fraction of time remaining when complications trigger. 0.75 = 75% time left.")]
        [SerializeField] private float[] _complicationThresholds = { 0.75f, 0.50f, 0.25f };

        [Header("UI Urgency Colors")]
        [SerializeField] private Color _normalColor = Color.white;
        [SerializeField] private Color _warningColor = Color.yellow;
        [SerializeField] private Color _criticalColor = Color.red;
        [SerializeField] private float _warningThreshold = 120f;     // Seconds
        [SerializeField] private float _criticalThreshold = 60f;

        // ── State ─────────────────────────────────────────────
        private float _totalTime;
        private float _remainingTime;
        private bool _isRunning = false;
        private bool _isPaused = false;
        private bool[] _thresholdsTriggered;

        // ── Properties ───────────────────────────────────────
        public float RemainingTime => _remainingTime;
        public float TotalTime => _totalTime;
        public float FractionRemaining => _totalTime > 0 ? _remainingTime / _totalTime : 0f;
        public bool IsRunning => _isRunning;
        public bool IsExpired => _remainingTime <= 0f;

        public string FormattedTime
        {
            get
            {
                int minutes = Mathf.FloorToInt(_remainingTime / 60f);
                int seconds = Mathf.FloorToInt(_remainingTime % 60f);
                return $"{minutes:00}:{seconds:00}";
            }
        }

        public Color CurrentTimerColor
        {
            get
            {
                if (_remainingTime <= _criticalThreshold) return _criticalColor;
                if (_remainingTime <= _warningThreshold) return _warningColor;
                return _normalColor;
            }
        }

        // ── Unity Lifecycle ───────────────────────────────────
        private void OnEnable()
        {
            EventBus.Subscribe<MissionStartedEvent>(OnMissionStarted);
            EventBus.Subscribe<TimerExtendedEvent>(OnTimerExtended);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<MissionStartedEvent>(OnMissionStarted);
            EventBus.Unsubscribe<TimerExtendedEvent>(OnTimerExtended);
        }

        private void Update()
        {
            if (!_isRunning || _isPaused) return;
            if (!GameManager.Instance.IsTimerRunning()) return;

            _remainingTime -= Time.deltaTime;
            _remainingTime = Mathf.Max(0f, _remainingTime);

            CheckComplicationThresholds();

            EventBus.Publish(new TimerTickEvent
            {
                remainingSeconds = _remainingTime,
                totalSeconds = _totalTime
            });

            if (_remainingTime <= 0f)
                ExpireTimer();
        }

        // ── Control ───────────────────────────────────────────
        public void StartTimer(float duration = -1f)
        {
            _totalTime = duration > 0 ? duration : _defaultMissionTime;
            _remainingTime = _totalTime;
            _isRunning = true;
            _isPaused = false;
            _thresholdsTriggered = new bool[_complicationThresholds.Length];

            EventBus.Publish(new TimerStartedEvent { totalSeconds = _totalTime });
            Debug.Log($"[TimerSystem] Timer started: {_totalTime}s ({FormattedTime})");
        }

        public void PauseTimer()
        {
            _isPaused = true;
            Debug.Log("[TimerSystem] Timer paused.");
        }

        public void ResumeTimer()
        {
            _isPaused = false;
            Debug.Log("[TimerSystem] Timer resumed.");
        }

        public void StopTimer()
        {
            _isRunning = false;
            Debug.Log("[TimerSystem] Timer stopped.");
        }

        public void AddTime(float seconds)
        {
            _remainingTime += seconds;
            _remainingTime = Mathf.Min(_remainingTime, _totalTime); // Don't exceed total
            Debug.Log($"[TimerSystem] +{seconds}s added. Remaining: {FormattedTime}");
        }

        public void RemoveTime(float seconds)
        {
            _remainingTime -= seconds;
            _remainingTime = Mathf.Max(0f, _remainingTime);
            Debug.Log($"[TimerSystem] -{seconds}s removed. Remaining: {FormattedTime}");
        }

        // ── Complication Threshold Checks ─────────────────────
        private void CheckComplicationThresholds()
        {
            if (_thresholdsTriggered == null) return;

            for (int i = 0; i < _complicationThresholds.Length; i++)
            {
                if (!_thresholdsTriggered[i] && FractionRemaining <= _complicationThresholds[i])
                {
                    _thresholdsTriggered[i] = true;
                    Debug.Log($"[TimerSystem] Complication threshold hit: {_complicationThresholds[i]:P0}");
                    ComplicationSystem.Instance?.TriggerRandomComplication();
                }
            }
        }

        // ── Expiry ────────────────────────────────────────────
        private void ExpireTimer()
        {
            _isRunning = false;
            Debug.Log("[TimerSystem] Timer expired!");
            EventBus.Publish(new TimerExpiredEvent());
            EventBus.Publish(new MissionFailedEvent { failReason = "Time expired" });
        }

        // ── Event Handlers ────────────────────────────────────
        private void OnMissionStarted(MissionStartedEvent evt)
        {
            // Timer doesn't start until GameState.Active (Recon → Active transition)
            // GameManager.BeginActivePhase() triggers that
        }

        private void OnTimerExtended(TimerExtendedEvent evt)
        {
            AddTime(evt.secondsAdded);
        }

        // ── Recon Window ─────────────────────────────────────
        // Recon phase has its own non-mission countdown
        private float _reconTimeRemaining;
        private bool _reconRunning = false;

        public void StartReconWindow()
        {
            _reconTimeRemaining = _reconWindowTime;
            _reconRunning = true;
            Debug.Log($"[TimerSystem] Recon window started: {_reconWindowTime}s");
        }

        public float ReconTimeRemaining => _reconTimeRemaining;
    }
}
