// ============================================================
// GameState.cs
// Core/GameState.cs
//
// Defines all possible states the game can be in.
// GameManager drives transitions between these states.
//
// STATE FLOW:
//   MainMenu → Briefing → Recon → Active → Complication
//                                        ↘ Extraction → Debrief → SafeHouse
//                                          (or MissionFailed)
// ============================================================

namespace Fixer.Core
{
    public enum GameState
    {
        MainMenu,
        SafeHouse,      // Hub between missions
        Briefing,       // Pre-mission client call
        Recon,          // Initial assessment window (timer not running)
        Active,         // Main mission phase — timer running
        Complication,   // Paused for complication resolution
        Extraction,     // Leaving the location
        Debrief,        // Post-mission scoring screen
        MissionFailed,  // Timer expired or blown cover
        Paused
    }
}
