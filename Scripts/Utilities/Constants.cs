// ============================================================
// Constants.cs
// Utilities/Constants.cs
//
// All magic numbers, tags, layer names, and scene names
// in one place. Reference these instead of hardcoding strings.
//
// CLAUDE CODE NOTE:
//   When adding a new tag or layer in Unity, add it here too.
//   Never use raw strings for tags/layers in gameplay code.
// ============================================================

namespace Fixer.Utilities
{
    public static class Tags
    {
        public const string PLAYER          = "Player";
        public const string GAME_MANAGER    = "GameManager";
        public const string EVIDENCE        = "Evidence";
        public const string WITNESS         = "Witness";
        public const string INTERACTABLE    = "Interactable";
        public const string HIDDEN_EVIDENCE = "HiddenEvidence";
        public const string VAN             = "Van";
        public const string EXIT_POINT      = "ExitPoint";
    }

    public static class Layers
    {
        public const string GROUND          = "Ground";
        public const string INTERACTABLE    = "Interactable";
        public const string NPC             = "NPC";
        public const string ENVIRONMENT     = "Environment";
        public const string CAMERA_BLOCKER  = "CameraBlocker";
        public const string IGNORE_RAYCAST  = "Ignore Raycast";
    }

    public static class Scenes
    {
        public const string MAIN_MENU       = "MainMenu";
        public const string SAFE_HOUSE      = "SafeHouse";
        public const string LOADING         = "LoadingScreen";

        // Mission scenes — keep in sync with MissionData.sceneToLoad
        public const string MISSION_APARTMENT   = "Mission_Apartment";
        public const string MISSION_WAREHOUSE   = "Mission_Warehouse";
        public const string MISSION_HOTEL_ROOM  = "Mission_HotelRoom";
        public const string MISSION_OFFICE      = "Mission_Office";
    }

    public static class AnimParams
    {
        // GrayController animator parameters (for future animator integration)
        public const string IS_MOVING       = "IsMoving";
        public const string IS_CROUCHING    = "IsCrouching";
        public const string IS_SPRINTING    = "IsSprinting";
        public const string SPEED           = "Speed";
        public const string INTERACT        = "Interact";
    }

    public static class GameConfig
    {
        // Evidence
        public const float DEFAULT_INTERACTION_RANGE    = 2.5f;
        public const float UV_SCANNER_RANGE             = 8f;

        // Heat
        public const int   MAX_HEAT                     = 100;
        public const float HEAT_TIER1_THRESHOLD         = 20f;
        public const float HEAT_TIER2_THRESHOLD         = 40f;
        public const float HEAT_TIER3_THRESHOLD         = 60f;
        public const float HEAT_TIER4_THRESHOLD         = 80f;

        // Scoring
        public const float PERFECT_RATING_THRESHOLD     = 1.0f;
        public const float GOOD_RATING_THRESHOLD        = 0.7f;
        public const float POOR_RATING_THRESHOLD        = 0.5f;
        public const float MAX_PAY_MULTIPLIER           = 2.0f;

        // Client Trust
        public const int   TRUST_MAX                    = 100;
        public const int   TRUST_MIN                    = 0;
        public const int   TRUST_JOB_MINIMUM            = 20;
        public const int   TRUST_ALLIANCE_THRESHOLD     = 85;

        // Timer
        public const float DEFAULT_MISSION_TIME         = 600f;
        public const float RECON_WINDOW_TIME            = 90f;
        public const float WARNING_THRESHOLD_SECONDS    = 120f;
        public const float CRITICAL_THRESHOLD_SECONDS   = 60f;
    }

    public static class SaveKeys
    {
        public const string HEAT_VALUE      = "HeatValue";
        public const string HEAT_TIER       = "HeatTier";
        public const string FUNDS           = "PlayerFunds";
        public const string TOTAL_MISSIONS  = "TotalMissions";
        public const string VOL_MASTER      = "Vol_Master";
        public const string VOL_MUSIC       = "Vol_Music";
        public const string VOL_AMBIENCE    = "Vol_Ambience";
        public const string VOL_SFX         = "Vol_SFX";
        public const string CAM_SENS_X      = "Cam_SensX";
        public const string CAM_SENS_Y      = "Cam_SensY";
        public const string CAM_INVERT_Y    = "Cam_InvertY";
    }
}
