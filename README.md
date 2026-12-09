# Rowbanic: Story Mode

A cross-platform **2D Adventure / RPG Story Mode** game template written in **C#** for **Unity 6 (`6000.3.3f1`)**, supporting **PC (Windows/macOS/Linux)** and **Mobile (Android/iOS)** out of the box.

> **Note for Asset / Art / Audio Agents:**  
> All runtime assets currently use valid **placeholder** PNG, WAV, and JSON files under [`Assets/Rowbanic/GameAssets/`](Assets/Rowbanic/GameAssets/README.md). Replace those placeholders in-place (preserving filenames and `.meta` files) or update [`AssetCatalog.cs`](Assets/Rowbanic/Scripts/Runtime/Core/AssetCatalog.cs). See [`ASSET_MANIFEST.json`](Assets/Rowbanic/GameAssets/ASSET_MANIFEST.json) for the full asset inventory.

---

## Features

- **Cross-Platform Input (PC & Mobile)**
  - Unified [`IGameInputSource`](Assets/Rowbanic/Scripts/Runtime/Input/IGameInputSource.cs) backed by Unity's New Input System ([`InputSystem_Actions.inputactions`](Assets/InputSystem_Actions.inputactions)).
  - **PC**: `WASD` / Arrow keys to move, `Shift` to sprint, `E` to interact, `Enter` / Left Click for action/advance, `Esc` to pause, plus full Gamepad support.
  - **Mobile**: [`MobileControlsOverlay`](Assets/Rowbanic/Scripts/Runtime/Input/MobileControlsOverlay.cs) provides an on-screen virtual thumbstick (`OnScreenStick`) and touch action buttons (`OnScreenButton` for Interact, Action, Sprint, and Menu/Pause) that automatically display on touch/mobile devices (or can be toggled to `AlwaysShow` in **Settings** for testing on PC).
- **Responsive Safe-Area UI**
  - `CanvasScaler` (`1920x1080` reference, `MatchWidthOrHeight = 0.5`) paired with [`SafeAreaFitter`](Assets/Rowbanic/Scripts/Runtime/UI/SafeAreaFitter.cs) to respect mobile notches and rounded screen edges while staying full-screen on PC.
- **Story Mode, Chapters & Branching Dialogue**
  - [`StoryDirector`](Assets/Rowbanic/Scripts/Runtime/Story/StoryDirector.cs) manages ordered chapters, unlock prerequisites, quest objectives, and story flags loaded from JSON (`Assets/Rowbanic/GameAssets/Resources/Data/Chapters/`) or `ScriptableObject` assets.
  - [`DialogueRunner`](Assets/Rowbanic/Scripts/Runtime/Dialogue/DialogueRunner.cs) drives typewriter narrative sequences, speaker portraits, conditional branching choices, and automatic story flag/objective updates.
- **Top-Down 2D Gameplay Starter**
  - [`TopDownPlayerController2D`](Assets/Rowbanic/Scripts/Runtime/Gameplay/TopDownPlayerController2D.cs), [`InteractionDetector2D`](Assets/Rowbanic/Scripts/Runtime/Gameplay/InteractionDetector2D.cs), [`StoryNpcInteractable`](Assets/Rowbanic/Scripts/Runtime/Gameplay/StoryNpcInteractable.cs), [`StoryTriggerZone2D`](Assets/Rowbanic/Scripts/Runtime/Gameplay/StoryTriggerZone2D.cs), [`ChapterExitPortal`](Assets/Rowbanic/Scripts/Runtime/Gameplay/ChapterExitPortal.cs), and [`CameraFollow2D`](Assets/Rowbanic/Scripts/Runtime/Gameplay/CameraFollow2D.cs).
- **Cross-Platform Save/Load & Settings**
  - [`SaveSystem`](Assets/Rowbanic/Scripts/Runtime/Persistence/SaveSystem.cs) writes versioned JSON save slots (`Application.persistentDataPath/Saves/`) atomically with corruption resilience.
  - [`SettingsService`](Assets/Rowbanic/Scripts/Runtime/Persistence/SettingsService.cs) persists audio volumes, dialogue typewriter speed, and touch-control visibility mode.

---

## Project Structure

```text
Rowbanic/
├── Assets/
│   ├── InputSystem_Actions.inputactions    # Unified PC/Gamepad/Touch Input System asset
│   ├── Rowbanic/
│   │   ├── Editor/                         # Editor setup & asset validation tools
│   │   ├── GameAssets/                     # <-- Placeholder assets folder for asset agent
│   │   │   ├── ASSET_MANIFEST.json         # Machine-readable placeholder asset checklist
│   │   │   ├── README.md                   # Handoff rules & asset specs
│   │   │   ├── Resources/                  # Runtime-loadable placeholders (Art, Audio, Data)
│   │   │   ├── Animations/                 # Staging folder for Animator/AnimationClips
│   │   │   ├── Fonts/                      # Staging folder for custom .ttf/.otf fonts
│   │   │   ├── Prefabs/                    # Staging folder for finalized prefabs
│   │   │   └── VFX/                        # Staging folder for 2D URP particles/shaders
│   │   ├── Scenes/
│   │   │   ├── Boot.unity                  # Service initialization entry scene
│   │   │   ├── MainMenu.unity              # Main Menu, Chapter Select, Settings
│   │   │   └── Chapter01_Prologue.unity    # Starter playable Story Mode chapter
│   │   ├── Scripts/Runtime/                # Modular C# assemblies (Rowbanic.Runtime)
│   │   └── Tests/EditMode/                 # NUnit unit tests (Rowbanic.Tests.EditMode)
├── Packages/manifest.json
├── ProjectSettings/
├── LICENSE                                 # MIT License
└── README.md
```

---

## Getting Started

1. **Open in Unity Hub / Unity 6:**
   - Install **Unity `6000.3.3f1`** (add **Windows/macOS/Linux Build Support** for PC and **Android Build Support** / **iOS Build Support** for Mobile).
   - Open this repository folder in Unity Hub.
2. **Play Immediately:**
   - Open `Assets/Rowbanic/Scenes/Boot.unity` (or `MainMenu.unity` / `Chapter01_Prologue.unity`) and press **Play**.
   - Any scene can be started independently—[`GameBootstrapper`](Assets/Rowbanic/Scripts/Runtime/Core/GameBootstrapper.cs) and the scene entrypoints initialize required services and starter objects automatically.
3. **Editor Utilities:**
   - **Rowbanic -> Setup -> Sync Build Settings Scenes** ensures `Boot`, `MainMenu`, and `Chapter01_Prologue` are registered in Build Settings.
   - **Rowbanic -> Setup -> Validate Placeholder Assets** verifies all expected `Resources` sprites and audio clips load cleanly.
4. **Run Tests:**
   - Open **Window -> General -> Test Runner -> EditMode** and click **Run All**.

---

## License

Licensed under the [MIT License](LICENSE).
