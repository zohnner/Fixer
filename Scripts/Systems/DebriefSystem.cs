// ============================================================
// DebriefSystem.cs
// Systems/DebriefSystem.cs
//
// Calculates and presents post-mission results.
// Scores evidence rating, time bonus, complications handled.
// Applies heat to HeatSystem. Calculates client payout.
// Triggers the Debrief UI screen.
//
// ATTACH TO: Mission scene manager or persistent manager.
//
// SCORING FORMULA:
//   Base Pay          = MissionData.basePay
//   Evidence Bonus    = basePay * evidenceRating
//   Time Bonus        = up to 20% of basePay if under half time
//   Complication Bonus = 5% per complication resolved
//   TOTAL             = capped at basePay * 2.0
// ============================================================

using UnityEngine;
using Fixer.Utilities;
using Fixer.Systems;

namespace Fixer.Systems
{
    public class DebriefSystem : Singleton<DebriefSystem>
    {
        private void OnEnable()
        {
            EventBus.Subscribe<MissionCompletedEvent>(OnMissionCompleted);
            EventBus.Subscribe<TimerExpiredEvent>(OnTimerExpired);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<MissionCompletedEvent>(OnMissionCompleted);
            EventBus.Unsubscribe<TimerExpiredEvent>(OnTimerExpired);
        }

        // ── Generate Report ───────────────────────────────────
        public DebriefReport GenerateReport(float basePay, int witnessesUnresolved)
        {
            EvidenceSummary evidence = EvidenceManager.Instance?.GetSummary()
                ?? new EvidenceSummary { Rating = 0f };

            float timeRemaining = TimerSystem.Instance?.RemainingTime ?? 0f;
            float totalTime = TimerSystem.Instance?.TotalTime ?? 1f;

            int complicationsResolved = Core.GameManager.Instance?.ComplicationsResolved ?? 0;
            int complicationsTriggered = Core.GameManager.Instance?.ComplicationsTriggered ?? 0;

            // -- Scoring --
            float evidenceBonus = basePay * evidence.Rating;
            float timeBonus = 0f;
            if (timeRemaining / totalTime > 0.5f)
                timeBonus = basePay * 0.2f;

            float complicationBonus = basePay * 0.05f * complicationsResolved;
            float totalPay = Mathf.Min(basePay + evidenceBonus + timeBonus + complicationBonus,
                                       basePay * 2.0f);

            // -- Heat --
            HeatSystem.Instance?.ApplyDebriefHeat(evidence, witnessesUnresolved);

            // -- Letter Grade --
            string grade = evidence.Rating switch
            {
                >= 1.0f => "S",
                >= 0.85f => "A",
                >= 0.70f => "B",
                >= 0.55f => "C",
                >= 0.40f => "D",
                _ => "F"
            };

            var report = new DebriefReport
            {
                EvidenceRating = evidence.Rating,
                Grade = grade,
                TotalEvidence = evidence.TotalCount,
                CollectedEvidence = evidence.CollectedCount,
                TimeRemaining = timeRemaining,
                ComplicationsTriggered = complicationsTriggered,
                ComplicationsResolved = complicationsResolved,
                WitnessesUnresolved = witnessesUnresolved,
                BasePay = basePay,
                EvidenceBonus = evidenceBonus,
                TimeBonus = timeBonus,
                ComplicationBonus = complicationBonus,
                TotalPay = totalPay
            };

            Debug.Log($"[DebriefSystem] Report generated. Grade: {grade} | Pay: ${totalPay:F0}");
            return report;
        }

        private void OnMissionCompleted(MissionCompletedEvent evt)
        {
            // TODO: Pull basePay from current MissionData ScriptableObject
            float basePay = 5000f; // Placeholder
            var report = GenerateReport(basePay, 0);
            // TODO: Pass report to DebriefUI for display
        }

        private void OnTimerExpired(TimerExpiredEvent evt)
        {
            float basePay = 5000f;
            var report = GenerateReport(basePay, 0);
            // Timer expiry = mission failed, but debrief still shows
        }
    }

    // ── Report Data Container ─────────────────────────────────
    [System.Serializable]
    public class DebriefReport
    {
        public float EvidenceRating;
        public string Grade;
        public int TotalEvidence;
        public int CollectedEvidence;
        public float TimeRemaining;
        public int ComplicationsTriggered;
        public int ComplicationsResolved;
        public int WitnessesUnresolved;
        public float BasePay;
        public float EvidenceBonus;
        public float TimeBonus;
        public float ComplicationBonus;
        public float TotalPay;
    }
}
