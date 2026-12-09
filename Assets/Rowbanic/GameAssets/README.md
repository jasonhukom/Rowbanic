# Rowbanic: Story Mode — Asset Placeholder & Handoff Guide

This folder (`Assets/Rowbanic/GameAssets/`) is the staging area for all art, audio, narrative JSON data, fonts, animations, prefabs, and VFX for **Rowbanic: Story Mode**.

Currently, every runtime asset is populated with a **valid, working placeholder** (`.png`, `.wav`, `.json`) so the C# codebase compiles, renders, plays audio, and runs on both **PC** and **Mobile** out-of-the-box.

## How the Asset Agent Should Replace Placeholders

1. **Preserve Filenames & `.meta` Files (Recommended):**
   - Replace the placeholder `.png` / `.wav` / `.json` files inside `Resources/` **in-place** with the same filename (keep `.meta` files untouched so Unity GUIDs do not break).
   - See `ASSET_MANIFEST.json` for the complete machine-readable list of placeholder items, exact paths, and recommended dimensions/formats.
2. **Or Rename / Expand via `AssetCatalog`:**
   - If you remove `_placeholder` suffixes or add new characters/chapters/dialogues, update the key constants in `Assets/Rowbanic/Scripts/Runtime/Core/AssetCatalog.cs` (or assign assets directly in the Unity Inspector).

## Folder Layout

- `Resources/Art/Characters/` — Overworld character & NPC sprites (`64` PPU default)
- `Resources/Art/Environment/` — Ground tiles, walls, props, and chapter portals (`64` PPU default)
- `Resources/Art/Portraits/` — Dialogue speaker portraits (`256x256` or `512x512` recommended)
- `Resources/Art/UI/` — Game logo banner, 9-slice panel frames, mobile touch joystick & action buttons
- `Resources/Audio/BGM/` — Looping background music tracks
- `Resources/Audio/SFX/` — UI, dialogue typewriter, interaction, and completion sound effects
- `Resources/Data/Chapters/` — Chapter JSON definitions loaded automatically by `StoryDirector`
- `Resources/Data/Dialogue/` — Dialogue sequence JSON definitions loaded automatically by `DialogueRunner`
- `Animations/` — Placeholder staging folder for `AnimatorController` and `AnimationClip` assets
- `Fonts/` — Placeholder staging folder for `.ttf` / `.otf` typography
- `Prefabs/` — Placeholder staging folder for custom player/NPC/UI prefabs
- `VFX/` — Placeholder staging folder for 2D URP particle & shader effects
