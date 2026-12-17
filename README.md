# ClueQuest VR

A Unity VR museum mystery investigation game built with **Unity XR Interaction Toolkit**, **Input System**, and **TextMeshPro**, supporting both VR headsets and PC controls.

## Repository Contents

This repository contains the chapter cleanup backup of the ClueQuest VR museum investigation scenes, core scripts, prefabs, and build settings:

```text
├── Assets/
│   ├── ClueQuestMuseum/
│   │   └── Scripts/
│   │       ├── ClueQuestGameFlow.cs
│   │       ├── ClueQuestScaledGraphicRaycaster.cs
│   │       └── MuseumClueInteractable.cs
│   ├── MuseumArtifacts/
│   │   └── Prefabs/
│   │       └── CCTV Camera Rigs.prefab
│   └── Scenes/
│       ├── Main Menu.unity
│       ├── Mission Briefing.unity
│       ├── Museum Scene.unity
│       ├── Computer Puzzle.unity
│       ├── CCTV Investigation.unity
│       ├── Suspect Selection.unity
│       └── Final Reveal.unity
└── ProjectSettings/
    └── EditorBuildSettings.asset
```

## Investigation Flow & Scenes

Scenes included in `ProjectSettings/EditorBuildSettings.asset`:

1. **Main Menu** (`Assets/Scenes/Main Menu.unity`) — Start screen, how-to-play, and settings.
2. **Mission Briefing** (`Assets/Scenes/Mission Briefing.unity`) — Story briefing before entering the museum.
3. **Museum Scene** (`Assets/Scenes/Museum Scene.unity`) — Interactive museum exploration to discover and collect clues.
4. **Computer Puzzle** (`Assets/Scenes/Computer Puzzle.unity`) — Security code terminal puzzle.
5. **CCTV Investigation** (`Assets/Scenes/CCTV Investigation.unity`) — Review 4 CCTV camera feeds (`CCTV Camera Rigs.prefab`).
6. **Suspect Selection** (`Assets/Scenes/Suspect Selection.unity`) — Identify the culprit based on collected evidence.
7. **Final Reveal** (`Assets/Scenes/Final Reveal.unity`) — Case resolution and recovered artifact reveal.

## Core Scripts

- **`ClueQuestGameFlow.cs`** — Manages scene-aware UI screens (`Menu`, `HowTo`, `Story`, `Explore`, `Password`, `Cctv`, `Suspects`, `Reveal`, `Settings`, `Pause`), clue collection state (`PlayerPrefs`), CCTV camera previews, audio playback, and switching between VR and PC control modes.
- **`ClueQuestScaledGraphicRaycaster.cs`** — Custom `GraphicRaycaster` that scales screen pointer coordinates to the active camera's `pixelRect` in PC mode.
- **`MuseumClueInteractable.cs`** — Requires `XRSimpleInteractable` and toggles a clue's `TextMesh` reveal text when selected.

## Controls

### VR Mode
- Uses **Unity XR Interaction Toolkit** (`XRSimpleInteractable` and XR UI raycasting) to interact with museum clues and world-space UI panels.

### PC Mode
- **Move:** `W` / `A` / `S` / `D`
- **Look:** Hold **Right Mouse Button** and move the mouse
- **Inspect Clue / Interact:** **Left Click** or `E`
- **Pause / Unlock Cursor:** `Esc`

## Setup Notes

Because this backup stores the chapter scripts, scenes, CCTV prefab, and `EditorBuildSettings.asset` without `Packages/` or third-party asset packs:

1. Create or open a Unity project configured with **XR Interaction Toolkit**, **Input System**, **TextMeshPro**, and **XR Plugin Management** (OpenXR / Oculus / WindowsMR as referenced in `EditorBuildSettings.asset`).
2. Copy `Assets/` and `ProjectSettings/EditorBuildSettings.asset` into your Unity project root (alongside any shared environment assets such as `The Courtyard` if referenced by the scenes).
3. Open `Assets/Scenes/Main Menu.unity` to start from the beginning of the flow.
