// ============================================================
// HeatSystem.cs
// Systems/HeatSystem.cs
//
// Tracks city-wide police attention (Heat) across missions.
// Heat persists between missions — it is NOT reset each job.
// Higher heat = tighter timers, more complications, some
// locations locked out.
//
// HEAT TIERS:
//   Tier 0 (0–19)   = Cold    — No pressure
//   Tier 1 (20–39)  = Warm    — Police asking questions
//   Tier 2 (40–59)  = Hot     — Active investigation
//   Tier 3 (60–79)  = Scorching — Task force formed
//   Tier 4 (80–100) = Blown   — Identity compromised, game over state
//
// ATTACH TO: Persistent GameManager object or its own manager.
//
// CLAUDE CODE NOTE:
//   Heat changes trigger HeatChangedEvent which UIManager
//   and ComplicationSystem listen to. Never manipulate
//   _heatValue directly from outside — use AddHeat/RemoveHeat.
// ============================================================

using UnityEngine;
using Fixer.Utilities;

namespace Fixer.Systems
{
    public class HeatSystem : Singleton<HeatSystem>
    {
        // ── Constants ─────────────────────────────────────────
        public const int MAX_HEAT = 100;
        public const int MIN_HEAT = 0;
        public const int TIER_1_THRESHOLD = 20;
        public const int TIER_2_THRESHOLD = 40;
        public const int TIER_3_THRESHOLD = 60;
        public const int TIER_4_THRESHOLD = 80;

        // ── Inspector Fields ──────────────────────────────────
        [Header("Heat Config")]
        [SerializeField] private float _heatDecayRate = 0.5f;   // Heat lost per day (in-game)
        [SerializeField] private bool _heatDecaysOverTime = true;

        [Header("Heat Costs — Evidence Left Behind")]
        [SerializeField] private int _heatPerBody = 25;
        [SerializeField] private int _heatPerWeapon = 10;
        [SerializeField] private int _heatPerBloodPool = 8;
        [SerializeField] private int _heatPerDigitalEvidence = 12;
        [SerializeField] private int _heatPerWitness = 15;

        [Header("Heat Reductions")]
        [SerializeField] private int _heatReductionPerBribe = 5;
        [SerializeField] private int _heatReductionPerfectJob = 10;

        // ── State ─────────────────────────────────────────────
        private float _heatValue = 0f;
        private int _currentTier = 0;

        // ── Properties ───────────────────────────────────────
        public float HeatValue => _heatValue;
        public int CurrentTier => _currentTier;
        public bool IsBlown => _currentTier >= 4;

        public string TierName => _currentTier switch
        {
            0 => "Cold",
            1 => "Warm",
            2 => "Hot",
            3 => "Scorching",
            4 => "Blown",
            _ => "Unknown"
        };

        // ── Unity Lifecycle ───────────────────────────────────
        private void OnEnable()
        {
            EventBus.Subscribe<MissionCompletedEvent>(OnMissionCompleted);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<MissionCompletedEvent>(OnMissionCompleted);
        }

        // ── Heat Manipulation ─────────────────────────────────
        public void AddHeat(float amount, string reason = "")
        {
            float previous = _heatValue;
            _heatValue = Mathf.Clamp(_heatValue + amount, MIN_HEAT, MAX_HEAT);

            Debug.Log($"[HeatSystem] +{amount} heat ({reason}) | {previous:F0} → {_heatValue:F0}");
            CheckTierChange(Mathf.RoundToInt(previous));
        }

        public void RemoveHeat(float amount, string reason = "")
        {
            float previous = _heatValue;
            _heatValue = Mathf.Clamp(_heatValue - amount, MIN_HEAT, MAX_HEAT);

            Debug.Log($"[HeatSystem] -{amount} heat ({reason}) | {previous:F0} → {_heatValue:F0}");
            CheckTierChange(Mathf.RoundToInt(previous));
        }

        // ── Tier Management ───────────────────────────────────
        private void CheckTierChange(int previousHeat)
        {
            int newTier = GetTierForHeat(_heatValue);

            if (newTier != _currentTier)
            {
                int oldTier = _currentTier;
                _currentTier = newTier;

                EventBus.Publish(new HeatChangedEvent
                {
                    previousTier = oldTier,
                    newTier = newTier,
                    heatValue = _heatValue
                });

                Debug.Log($"[HeatSystem] TIER CHANGE: {oldTier} → {newTier} ({TierName})");

                if (newTier >= 4)
                    HandleBlownState();
            }
        }

        private int GetTierForHeat(float heat)
        {
            if (heat >= TIER_4_THRESHOLD) return 4;
            if (heat >= TIER_3_THRESHOLD) return 3;
            if (heat >= TIER_2_THRESHOLD) return 2;
            if (heat >= TIER_1_THRESHOLD) return 1;
            return 0;
        }

        // ── Post-Mission Heat Calculation ─────────────────────
        public void ApplyDebriefHeat(EvidenceSummary summary, int witnessesUnresolved)
        {
            int heatAdded = 0;
            float missedRatio = 1f - summary.Rating;

            // Bodies are the most damning
            if (summary.ByType_Total.ContainsKey(EvidenceType.Physical))
            {
                int bodiesMissed = summary.ByType_Total[EvidenceType.Physical]
                    - (summary.ByType_Collected.ContainsKey(EvidenceType.Physical)
                        ? summary.ByType_Collected[EvidenceType.Physical] : 0);
                heatAdded += bodiesMissed * _heatPerBody;
            }

            // Digital evidence (phones, cameras)
            if (summary.ByType_Total.ContainsKey(EvidenceType.Digital))
            {
                int digitalMissed = summary.ByType_Total[EvidenceType.Digital]
                    - (summary.ByType_Collected.ContainsKey(EvidenceType.Digital)
                        ? summary.ByType_Collected[EvidenceType.Digital] : 0);
                heatAdded += digitalMissed * _heatPerDigitalEvidence;
            }

            // Biological (blood)
            if (summary.ByType_Total.ContainsKey(EvidenceType.Biological))
            {
                int bioMissed = summary.ByType_Total[EvidenceType.Biological]
                    - (summary.ByType_Collected.ContainsKey(EvidenceType.Biological)
                        ? summary.ByType_Collected[EvidenceType.Biological] : 0);
                heatAdded += bioMissed * _heatPerBloodPool;
            }

            // Witnesses
            heatAdded += witnessesUnresolved * _heatPerWitness;

            // Perfect job bonus
            if (summary.Rating >= 1.0f)
                RemoveHeat(_heatReductionPerfectJob, "Perfect job bonus");

            if (heatAdded > 0)
                AddHeat(heatAdded, "Evidence left behind");
        }

        // ── Timer Modifier (Heat affects mission timers) ──────
        public float GetTimerModifier()
        {
            return _currentTier switch
            {
                0 => 1.0f,    // Normal
                1 => 0.9f,    // 10% less time
                2 => 0.75f,   // 25% less time
                3 => 0.60f,   // 40% less time
                4 => 0.0f,    // Can't take missions when blown
                _ => 1.0f
            };
        }

        // ── Blown State ───────────────────────────────────────
        private void HandleBlownState()
        {
            Debug.LogWarning("[HeatSystem] BLOWN — Gray's identity may be compromised.");
            // TODO: Trigger narrative event, safe house lockdown
            // TODO: Special mission to reduce heat below tier 4
            EventBus.Publish(new ShowNotificationEvent
            {
                message = "HEAT CRITICAL — Your identity may be compromised.",
                priority = NotificationPriority.Critical,
                duration = 5f
            });
        }

        // ── Event Handlers ────────────────────────────────────
        private void OnMissionCompleted(MissionCompletedEvent evt)
        {
            // Evidence summary is applied separately via ApplyDebriefHeat
            // This handles the time-bonus heat reduction
            if (evt.evidenceRating >= 1.0f)
                RemoveHeat(_heatReductionPerfectJob, "Clean sweep");
        }

        // ── Bribe System Interface ────────────────────────────
        public bool SpendBribe()
        {
            RemoveHeat(_heatReductionPerBribe, "Bribe paid");
            return true;
        }

        // ── Persistence (save/load between sessions) ──────────
        public void SaveHeat()
        {
            PlayerPrefs.SetFloat("HeatValue", _heatValue);
            PlayerPrefs.SetInt("HeatTier", _currentTier);
        }

        public void LoadHeat()
        {
            _heatValue = PlayerPrefs.GetFloat("HeatValue", 0f);
            _currentTier = PlayerPrefs.GetInt("HeatTier", 0);
            Debug.Log($"[HeatSystem] Loaded heat: {_heatValue} (Tier {_currentTier})");
        }

        public void ResetHeat()
        {
            _heatValue = 0f;
            _currentTier = 0;
            PlayerPrefs.DeleteKey("HeatValue");
            PlayerPrefs.DeleteKey("HeatTier");
            Debug.Log("[HeatSystem] Heat reset.");
        }
    }
}
