# ClueQuest VR

A Unity VR museum mystery investigation game built for **Unity 6 (`6000.6.5f1`)** with **OpenXR**, **XR Interaction Toolkit**, **Universal Render Pipeline (URP)**, and **Unity Input System**, with built-in VR and desktop fallback controls.

## Quick Start (Clone & Run)

1. **Clone the repository:**
   ```bash
   git clone https://github.com/dd8992761-code/ClueQuestVR.git
   ```
2. **Open in Unity Hub:**
   - Add the cloned `ClueQuestVR` folder in **Unity Hub**.
   - Open it with **Unity `6000.6.5f1`**.
   - Unity will automatically restore all packages from `Packages/manifest.json` and `Packages/packages-lock.json`.
3. **Run the game:**
   - Open `Assets/Scenes/MainMenu.unity` and press **Play** (any chapter scene can also be launched directly because `GameManager` auto-initializes before scene load).

## Chapters & Scenes

### Build Scenes (`Assets/Scenes/`)
1. **Main Menu** (`Assets/Scenes/MainMenu.unity`) — Procedural 3D museum hall, glowing diamond centerpiece, Start / Continue / How to Play / Settings menu.
2. **Chapter 1 — Museum** (`Assets/Scenes/Chapter1_Museum.unity`) — Explore the museum, inspect exhibits, and collect clues (`MuseumScene.cs`).
3. **Chapter 2 — Security Office** (`Assets/Scenes/Chapter2_SecurityOffice.unity`) — Security office investigation and computer terminal puzzle (`OfficeScene.cs`, `ComputerPuzzle.cs`).
4. **Chapter 3 — CCTV** (`Assets/Scenes/Chapter3_CCTV.unity`) — Review CCTV feeds and collect video evidence (`Chapter3Scene.cs`, `CCTVMonitorController.cs`, `CCTVEvidence.cs`).

### Additional Runtime Chapters (`Assets/Scripts/`)
- **Chapter 4 — Identify Suspect** (`Assets/Scripts/Chapter4/Chapter4Manager.cs`) — Suspect briefing and evidence review (`Chapter4_IdentifySuspect`).
- **Chapter 5 — Final Reveal** (`Assets/Scripts/Chapter5/Chapter5Manager.cs`) — Final confrontation and diamond recovery (`Chapter5_FinalReveal`).

## Project Structure

```text
├── Assets/
│   ├── Editor/            # Editor utilities & build profile setup (ClueQuestEditor.cs)
│   ├── Materials/         # Generated materials
│   ├── Models/            # Generated meshes
│   ├── Prefabs/           # Project prefabs
│   ├── Resources/         # Input actions, audio & voice assets
│   ├── Scenes/            # MainMenu, Chapter1_Museum, Chapter2_SecurityOffice, Chapter3_CCTV
│   ├── Scripts/           # Core game, procedural world/UI builders, VR rig, and Chapters 3–5
│   ├── Settings/          # URP, XR & Android build profile settings
│   ├── Textures/          # Project textures
│   ├── UI/                # UI assets
│   ├── XR/ & XRI/         # OpenXR & XR Interaction Toolkit configuration
├── Packages/              # Unity Package Manager manifest & lockfile
└── ProjectSettings/       # Unity 6000.6.5f1 project & build settings
```

## Controls

### VR Mode (OpenXR / Quest)
- **Left Thumbstick:** Move
- **Right Thumbstick:** Snap turn (45°) or smooth turn
- **XR Controllers / Hands:** Raycast & grab/select interactables via `VRRig` and `XRIInteractionIntegration` (with optional `VRMobileControls` on-screen fallback when controllers are disconnected)

### Desktop (PC) Mode
- **Move:** `W` / `A` / `S` / `D` or `Up` / `Down` arrows
- **Sprint:** `Left Shift` or `Right Shift`
- **Look / Turn:** Mouse look (when cursor is locked) or `Left` / `Right` arrows

## Key Dependencies (`Packages/manifest.json`)
- `com.unity.xr.interaction.toolkit` (`3.6.1`)
- `com.unity.xr.openxr` (`1.18.0`)
- `com.unity.xr.management` (`4.7.0`)
- `com.unity.inputsystem` (`1.20.0`)
- `com.unity.render-pipelines.universal` (`17.6.0`)
- `com.unity.ugui` (`2.6.0`)
