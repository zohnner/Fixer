# FIXER — Unity Project

**Genre:** Stealth / Puzzle / Crime Sim (3D, Third Person)
**Engine:** Unity 6 LTS
**Language:** C# (.NET)
**Dev:** Solo

---

## CLAUDE CODE USAGE

This project is designed to be developed with Claude as a coding partner.
When prompting Claude Code, always include:
1. Which system you are working in (e.g. "Evidence System")
2. The relevant script names
3. What behavior you want to add or fix
4. Any errors from the Unity console

**Example prompt:**
> "I'm working in the Evidence System. EvidenceManager.cs and EvidenceItem.cs are the relevant files.
> When the player picks up a BloodEvidence item, the UV scanner should stop highlighting it.
> Currently it stays highlighted after pickup. Here is the error: [paste error]"

---

## PROJECT STRUCTURE

```
Assets/_Project/
├── Scripts/
│   ├── Core/           # GameManager, SceneLoader, GameState, EventBus
│   ├── Player/         # GrayController, PlayerInteraction, CameraController
│   ├── Evidence/       # EvidenceItem, EvidenceManager, all evidence types
│   ├── Systems/        # Timer, Heat, Complication, Debrief systems
│   ├── Tools/          # ToolManager, UVScanner, CleaningKit, TechKit
│   ├── Clients/        # ClientManager, ClientRelationship
│   ├── Witnesses/      # WitnessController, WitnessManager
│   ├── UI/             # UIManager, HUDController, DebriefUI
│   ├── Audio/          # AudioManager
│   ├── Data/           # ScriptableObjects: MissionData, ClientData, etc.
│   └── Utilities/      # Singleton, Extensions, Constants
├── Scenes/
│   ├── MainMenu
│   ├── SafeHouse       # Hub world
│   └── Missions/       # One scene per mission location
├── Prefabs/
│   ├── Evidence/
│   ├── Player/
│   ├── NPC/
│   └── UI/
├── Materials/
├── Audio/
│   ├── Music/
│   ├── Ambience/
│   └── SFX/
├── Models/
│   ├── Environment/
│   ├── Props/
│   └── Characters/
└── UI/
    ├── Fonts/
    └── Icons/
```

---

## CORE SYSTEMS OVERVIEW

| System | Script(s) | Purpose |
|---|---|---|
| Game State | GameManager, GameState | Central state machine, mission lifecycle |
| Event Bus | EventBus | Decoupled system communication |
| Evidence | EvidenceManager, EvidenceItem | Tracks all evidence, handles pickup/destroy |
| Timer | TimerSystem | Mission countdown, complication triggers |
| Heat | HeatSystem | City-wide police attention tracker |
| Tools | ToolManager, ToolBase subclasses | Player equipment, active tool logic |
| Clients | ClientManager, ClientRelationship | Faction relationships, job assignment |
| Witnesses | WitnessManager, WitnessController | NPC witness AI and resolution |
| Complications | ComplicationSystem | Mid-mission event injection |
| Debrief | DebriefSystem | Post-mission scoring and consequence |
| Audio | AudioManager | Centralized sound with pooling |
| UI | UIManager, HUDController | All interface elements |

---

## SETUP INSTRUCTIONS

1. Create new Unity project: **3D Core** template
2. Copy all scripts into `Assets/_Project/Scripts/` matching folder structure above
3. Create folder structure in Assets manually or via the Editor
4. In Unity: Edit → Preferences → External Tools → set VS Code
5. Add `GameManager` to an empty GameObject in your first scene
6. Tag that GameObject: `GameManager`
7. Run the scene — console should show: `[GameManager] Initialized`

---

## NAMING CONVENTIONS

| Type | Convention | Example |
|---|---|---|
| Classes | PascalCase | EvidenceManager |
| Methods | PascalCase | HandlePickup() |
| Private fields | _camelCase | _currentHeat |
| Public properties | PascalCase | CurrentHeat |
| Constants | UPPER_SNAKE | MAX_HEAT_TIER |
| Events | On + PascalCase | OnEvidenceCollected |
| ScriptableObjects | PascalCase + Data | MissionData |
| Prefabs | PascalCase | BloodEvidence_Prefab |
| Scenes | PascalCase | Mission_Apartment |

---

## PHASE 0 CHECKLIST

- [ ] Unity project created, folder structure set up
- [ ] All scripts imported, no compile errors
- [ ] GameManager initializes on play
- [ ] One test scene: empty room with a BloodEvidence prefab
- [ ] Player can walk around (GrayController working)
- [ ] UV scanner highlights evidence
- [ ] Player can pick up evidence (triggers EvidenceManager)
- [ ] Timer counts down
- [ ] Debrief screen shows evidence rating on timer expiry
