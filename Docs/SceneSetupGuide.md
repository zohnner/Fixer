# FIXER — Scene Setup & Unity Wiring Guide

## HOW TO WIRE UP YOUR FIRST TEST SCENE

Follow this exactly. Every GameObject name and tag matters.

---

## STEP 1 — Create the Scene

File → New Scene → Basic (Built-in)
Save as: `Assets/_Project/Scenes/Test_Apartment.unity`

---

## STEP 2 — Build the Room

Create a simple box room for testing:
- Floor: 3D Object → Cube, scale (10, 0.1, 10), position (0, 0, 0)
- Walls: 4x Cubes scaled and placed around the floor
- Tag the floor and walls as `Ground` (create this tag in Tags & Layers)
- Create a Layer called `Ground` and assign it to floor/walls
- Create a Layer called `Interactable` for evidence objects

---

## STEP 3 — Manager GameObjects

Create an empty GameObject named `_Managers`. Add these as children:

| Child Name        | Script to Add          |
|---|---|
| GameManager       | GameManager.cs         |
| EvidenceManager   | EvidenceManager.cs     |
| TimerSystem       | TimerSystem.cs         |
| HeatSystem        | HeatSystem.cs          |
| ComplicationSystem| ComplicationSystem.cs  |
| DebriefSystem     | DebriefSystem.cs       |
| WitnessManager    | WitnessManager.cs      |
| ClientManager     | ClientManager.cs       |
| AudioManager      | AudioManager.cs        |
| SceneLoader       | SceneLoader.cs         |

None of these need to be `DontDestroyOnLoad` manually —
`Singleton<T>` handles that automatically.

---

## STEP 4 — Gray (Player) Prefab

Create empty GameObject named `Gray`. Position: (0, 1, 0).

Add components to Gray root:
- `CharacterController` (Height: 1.8, Radius: 0.3, Center Y: 0.9)
- `GrayController.cs`
- `PlayerInteraction.cs`
- `ToolManager.cs`

Tag `Gray` as `Player` (create this tag).

### Gray hierarchy:
```
Gray  [GrayController, PlayerInteraction, ToolManager]
├── CameraRig  [CameraController]
│   └── Main Camera  [Camera, AudioListener]
├── Model  (placeholder cube for now, scale 0.5 x 1.6 x 0.5)
└── FootstepSource  [AudioSource, no clip]
```

### Wiring GrayController:
- `_cameraTransform` → drag the `Main Camera` transform
- `_groundMask` → select the `Ground` layer
- `_footstepSource` → drag `FootstepSource` AudioSource

### Wiring CameraController (on CameraRig):
- `_target` → drag `Gray` transform
- `_obstructionMask` → select `Ground` layer + any wall layers

### Wiring PlayerInteraction:
- `_cameraTransform` → drag `Main Camera` transform
- `_interactionMask` → select `Interactable` layer

---

## STEP 5 — Test Evidence Object

Create a test BloodEvidence object:

1. 3D Object → Quad (or Cube), place on the floor
2. Name it `BloodEvidence_Test`
3. Add `BloodEvidence.cs` component
4. Set Inspector values:
   - Evidence Id: `blood_001`
   - Evidence Type: `Biological`
   - Display Name: `Blood Pool`
   - Time To Collect: `3`
   - Visible Under UV: `✓`
   - UV Highlight Color: Red
5. Add a Collider set as **Trigger** (Box Collider → Is Trigger: ✓)
6. Set GameObject Layer to `Interactable`

---

## STEP 6 — UIManager / Canvas

Create a Canvas (UI → Canvas):
- Render Mode: Screen Space — Overlay
- Add `UIManager.cs` to the Canvas GameObject

Create these UI children on the Canvas:

```
Canvas  [UIManager]
├── HUD_Screen
│   ├── TimerText        [TextMeshProUGUI]
│   ├── EvidenceCount    [TextMeshProUGUI]
│   ├── HeatText         [TextMeshProUGUI]
│   ├── ToolName         [TextMeshProUGUI]
│   └── InteractionPrompt
│       ├── PromptText   [TextMeshProUGUI]
│       └── ProgressBar  [Slider]
├── Debrief_Screen       (hidden by default)
└── Pause_Screen         (hidden by default)
```

Wire UIManager Inspector fields to each element.

---

## STEP 7 — First Play Test

Hit Play. Open Console. You should see:

```
[GameManager] Initialized.
[EvidenceManager] Registered: blood_001 | Total: 1
[Singleton] Created new instance of TimerSystem.
... (other system inits)
```

### Test the loop manually:
1. Call `GameManager.Instance.StartMission("test")` from a test script
2. Call `GameManager.Instance.BeginRecon()` 
3. Call `GameManager.Instance.BeginActivePhase()` → timer starts
4. Walk Gray near the blood evidence → interaction prompt appears
5. Hold E → progress bar fills → evidence collected
6. Console: `[EvidenceManager] Collected: blood_001 | 1/1`
7. Console: `[EvidenceManager] All evidence collected!`

---

## COMMON ERRORS & FIXES

| Error | Fix |
|---|---|
| `NullReferenceException` in GrayController | `_cameraTransform` not assigned in Inspector |
| Gray falls through floor | CharacterController center Y not set, or Ground layer not in `_groundMask` |
| Evidence not registering | Script not on the GameObject, or `EvidenceManager` not in scene |
| UV scanner does nothing | `EvidenceManager` not finding items — check layer/tag |
| Timer never starts | `GameManager.BeginActivePhase()` not called |
| `[Singleton] Duplicate` warnings | Two instances of a manager in scene — delete one |

---

## LAYER SETUP REFERENCE

Go to: Edit → Project Settings → Tags and Layers

| Layer Slot | Name | Used By |
|---|---|---|
| 6 | Ground | Floor, walls — GrayController ground check |
| 7 | Interactable | All evidence, witnesses, interactive props |
| 8 | NPC | Witness NPCs |
| 9 | UI | (Unity default) |

---

## NEXT STEPS AFTER SCENE WORKS

1. Add a second evidence type (WeaponEvidence) — confirm both register
2. Wire Timer to UIManager — confirm countdown displays
3. Walk Gray off timer — confirm MissionFailed triggers
4. Add a WitnessController NPC — confirm detection cone works
5. Equip UV Scanner via ToolManager — confirm evidence highlights
