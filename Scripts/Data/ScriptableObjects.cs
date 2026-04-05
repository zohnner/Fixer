// ============================================================
// ScriptableObjects.cs
// Data/ScriptableObjects.cs
//
// All ScriptableObject definitions for data-driven design.
// Create instances via: Assets → Create → Fixer → [Type]
//
// HOW TO USE:
//   Right-click in Project window → Create → Fixer → Mission Data
//   Fill in the Inspector fields
//   Assign to the MissionLoader in your mission scene
//
// CLAUDE CODE NOTE:
//   ScriptableObjects are the config layer. All mission-specific
//   values (time, pay, evidence list, complications) come from
//   MissionData. Never hardcode these in scripts.
// ============================================================

using System.Collections.Generic;
using UnityEngine;
using Fixer.Utilities;

namespace Fixer.Data
{
    // ==========================================================
    // MISSION DATA
    // ==========================================================
    [CreateAssetMenu(fileName = "New MissionData", menuName = "Fixer/Mission Data")]
    public class MissionData : ScriptableObject
    {
        [Header("Identity")]
        public string missionId;
        public string missionTitle;
        [TextArea(3, 6)]
        public string briefingText;        // What the client says
        [TextArea(2, 4)]
        public string clientInstructions;  // Specific instructions for this job

        [Header("Client")]
        public ClientData client;
        public string sceneToLoad;         // Unity scene name

        [Header("Timer")]
        public float missionTimeSeconds = 600f;   // Base time (modified by heat tier)
        public float reconWindowSeconds = 90f;

        [Header("Economy")]
        public float basePay = 5000f;
        public float payMultiplierPerfect = 2.0f;  // Max pay multiplier

        [Header("Difficulty")]
        public int minHeatTierToUnlock = 0;  // Heat tier required to get this job
        public bool isStoryMission = false;
        public MissionDifficulty difficulty = MissionDifficulty.Medium;

        [Header("Complications")]
        public bool complicationsEnabled = true;
        public List<ComplicationType> forcedComplications = new List<ComplicationType>();
        // Forced complications trigger at specific times regardless of thresholds

        [Header("Forced Complication Triggers (parallel list)")]
        [Tooltip("Time remaining (seconds) when each forced complication fires.")]
        public List<float> forcedComplicationTriggerTimes = new List<float>();

        [Header("Audio")]
        public AudioClip briefingAudioClip;    // Distorted client voice
        public AudioClip ambientLoopClip;      // Location atmosphere

        [Header("Narrative")]
        public bool advancesMainStory = false;
        [TextArea(2, 4)]
        public string debriefNarration;        // Post-mission text shown in debrief
    }

    public enum MissionDifficulty
    {
        Tutorial,
        Easy,
        Medium,
        Hard,
        Expert
    }

    // ==========================================================
    // CLIENT DATA
    // ==========================================================
    [CreateAssetMenu(fileName = "New ClientData", menuName = "Fixer/Client Data")]
    public class ClientData : ScriptableObject
    {
        [Header("Identity")]
        public string clientId;
        public string clientName;          // Display name (may be alias)
        public string factionName;
        public Sprite clientIcon;          // Abstract icon — never a face

        [Header("Relationship Defaults")]
        [Range(0, 100)]
        public int startingTrust = 50;
        [Range(-50, 50)]
        public int startingDebt = 0;       // Positive = Gray owes them, negative = they owe Gray

        [Header("Pay Scale")]
        public float payMultiplier = 1.0f;  // 1.5 = 50% more than base pay

        [Header("Personality — Affects Dialogue")]
        public ClientPersonality personality = ClientPersonality.Professional;

        [Header("Available Resolutions")]
        [Tooltip("Which witness resolution options this client enables.")]
        public List<WitnessResolution> unlockedResolutions = new List<WitnessResolution>();

        [Header("Unlock Conditions")]
        public int trustRequiredForBetterJobs = 70;
        public bool isLockedAtStart = false;

        [Header("Faction Relations")]
        [Tooltip("Clients in this list are rivals — working for them reduces trust with this client.")]
        public List<ClientData> rivals = new List<ClientData>();
    }

    public enum ClientPersonality
    {
        Professional,   // Short, business-like comms
        Paranoid,       // Lots of conditions, changes instructions
        Desperate,      // Higher pay, sloppier jobs
        Cold,           // Never thanks you, high expectations
        Unknown         // The Widow — no personality data
    }

    // ==========================================================
    // TOOL DATA
    // ==========================================================
    [CreateAssetMenu(fileName = "New ToolData", menuName = "Fixer/Tool Data")]
    public class ToolData : ScriptableObject
    {
        public string toolName;
        public ToolType toolType;
        [TextArea]
        public string description;
        public Sprite icon;
        public float baseCost = 500f;

        [Header("Upgrades")]
        public List<ToolUpgrade> upgrades = new List<ToolUpgrade>();
    }

    [System.Serializable]
    public class ToolUpgrade
    {
        public string upgradeName;
        [TextArea]
        public string description;
        public float cost;
        public float effectValue;  // Depends on tool (speed, range, capacity, etc.)
    }

    // ==========================================================
    // SAFE HOUSE DATA
    // ==========================================================
    [CreateAssetMenu(fileName = "New SafeHouseData", menuName = "Fixer/Safe House Data")]
    public class SafeHouseData : ScriptableObject
    {
        [Header("Rooms")]
        public bool hasWorkshop = false;      // Tool crafting/upgrading
        public bool hasCommunicationsRoom = false;  // Better client intel
        public bool hasEvidenceVault = false;  // Store sensitive evidence for leverage
        public bool hasEscapeTunnel = false;   // Emergency extraction

        [Header("Van")]
        public int vanCapacityUnits = 10;       // How many evidence units fit
        public bool hasOdorMasking = false;     // Reduces roadside inspection risk
        public bool hasSecretCompartment = false;

        [Header("Finances")]
        public float currentFunds = 0f;
        public float totalEarned = 0f;
        public float totalSpent = 0f;
    }

    // ==========================================================
    // CALDWELL MAP DATA (city-wide state)
    // ==========================================================
    [CreateAssetMenu(fileName = "New CaldwellMapData", menuName = "Fixer/City Map Data")]
    public class CaldwellMapData : ScriptableObject
    {
        [Header("Districts")]
        public List<DistrictData> districts = new List<DistrictData>();
    }

    [System.Serializable]
    public class DistrictData
    {
        public string districtName;
        [TextArea]
        public string description;
        public bool isLocked;           // Locked by heat tier or story
        public int heatTierToUnlock;
        public List<string> availableMissionIds;
    }
}
