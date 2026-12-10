# Rowbanic: The Depression Arc

A cross-platform 2D story adventure built with Unity 6 (`6000.3.3f1`). Play as Rowbanic, explore each chapter, talk to the cast, make choices, and use the Action button to break free during the finale.

## Campaign

1. **The Girlfriend Quest** — A ten-like bet leads to an Instagram message, a Minecraft village visit, an awkward invitation, and a conversation with IRL Rowbanic. Choices let Rowbanic respect Luna's answer or try a harmless pixel prank and apologize.
2. **Held Hostage by the Sun** — Mr. Sun challenges Rowbanic to Geometry Dash's *Sunshine*. Cross the 6–64% checkpoints, find the puppy distraction, choose the auto joke or practise, then reach 100%.
3. **The Confrontation** — A short hallway interlude after the blue-hand door slam. Check the room, find the clue, and decide to face the mystery with friends. This is an original bridge built from the information available in the project brief.
4. **The Depression Arc Finale** — Accept support, find the Energy Cube, and confront Seek. Press Action three times to break out of the vortex, then reunite at home.

The source notes identify videos for Chapters 00 and 03 as unavailable. This build uses the ten-like setup described in Chapter 01 and does not claim to recreate unseen video events.

## Play

Open the project in Unity 6 (`6000.3.3f1`) and press Play from `Assets/Rowbanic/Scenes/Boot.unity`.

- **Move:** WASD or arrow keys
- **Interact:** E
- **Action / dialogue:** Enter, left click, or the on-screen Action button
- **Sprint:** Shift
- **Pause:** Escape or the on-screen Menu button
- **Mobile:** Use the on-screen stick and buttons

Choose **Minecraft** or **Roblox** in the main menu's character dropdown. The choice is saved and follows Rowbanic into each chapter.

## Project Structure

- `Assets/Rowbanic/Scenes/` — Boot and MainMenu entry scenes (plus legacy story scenes)
- `Assets/Rowbanic/GameAssets/Scenes/Chapters/` — Generated playable chapter scenes (`Ch00_Prologue`, `Ch01_GirlfriendQuest`, `Ch02_SunHostage`, `Ch03_Confrontation`, `Ch04_DepressionFinale`)
- `Assets/Rowbanic/Scripts/Runtime/` — Core movement, interaction, dialogue, save system, HUD, and chapter scene runtime controller (`Rowbanic.Runtime`)
- `Assets/Rowbanic/Runtime/` — Pack helper components (`RowbanicStoryBinding`, `SimpleDirectionalSpriteAnimator`, `SpriteLoopAnimator`, `YSortSprite`, `RowbanicSafeAreaFallback` in `Rowbanic.PackTools.Runtime`)
- `Assets/Rowbanic/Editor/` — Pack asset importer, art catalog builder, and chapter scene builder (`Rowbanic.PackTools.Editor`; legacy editor tools live under `Assets/Rowbanic/Editor/Legacy/`)
- `Assets/Rowbanic/GameAssets/Art/` — Pixel-art sprites (32 PPU, Point filter, uncompressed):
  - `Sprites/Characters/` — `_walk_s32x32.png` (4×4 sheets: down, left, right, up), `_idle.png`, `_idle_s64x64.png`
  - `Sprites/Portraits/` — 512×512 portraits (`rowbanic_*`, `rob_*`, `mina_*`, `sun_*`, `seek_*`, `slap_noob_neutral`, `chat_neutral`, `rowbanic_irl`)
  - `Sprites/Props/`, `Items/`, `Icons/`, `Effects/`, `UI/` (9-slice `_nine<N>`), `MobileControls/`
  - `Tilemaps/` — `rowbanic_tileset_s32x32.png` (8×4 = 32 tiles)
  - `Backgrounds/` (`*.jpg`, `Thumbnails/*.jpg`, `Parallax/*.png`) and `Skyboxes/` (`*.jpg`)
- `Assets/Rowbanic/GameAssets/Resources/` — Unity `Resources` (`PackArtCatalog.asset`, legacy `Art/`, `Data/Chapters/`, `Data/Dialogue/`, `Data/Maps/`)
- `Tools/` — Procedural generators (`generate_all.py`), raw pack chapter sources (`Tools/pack_source/Chapters/`), and schema converter (`Tools/convert_pack_chapters.py`)
- `Docs/` — Asset manifest (`asset_manifest.csv`) and pack reference notes (`Docs/PACK_README.md`; `Docs/Reference/` is untracked/excluded from builds)

Progress is saved to `Application.persistentDataPath/Saves/` via `SaveSystem` (persisting flags, items, stats, completed objectives/chapters, and scene/player position). Graphics & URP `Renderer2D` use Transparency Sort Mode `Custom Axis (0, 1, 0)` alongside `YSortSprite`.

## Regenerating Assets, Data, and Scenes

1. **Regenerate procedural art, maps, and raw pack chapters** (requires Python 3 with Pillow):
   ```bash
   python3 Tools/generate_all.py
   ```
2. **Convert & validate pack chapters for Unity `StoryDirector` / `DialogueRunner`**:
   ```bash
   python3 Tools/convert_pack_chapters.py
   ```
   Validates every node `next`, `choices[].next`, `branches[].next`, NPC/zone start nodes, declared flags (`flagsDefault`), portrait PNGs (`Sprites/Portraits/`), item PNGs (`Sprites/Items/`), and backgrounds, then writes `Resources/Data/Chapters/*.json` and `Resources/Data/Dialogue/pack_*.json`.
3. **Rebuild art imports, art catalog, and chapter scenes in Unity**:
   - **Rowbanic > Reimport Art With Rowbanic Settings** — applies 32 PPU Point compression-free import settings, 4×4 character slicing (`16` sprites), 32-tile slicing, and 9-slice borders (`_nine<N>`).
   - **Rowbanic > Rebuild Pack Art Catalog** — indexes `GameAssets/Art/` sprites into `Resources/PackArtCatalog.asset` so portraits, items, and backgrounds resolve at runtime cleanly on PC and Mobile.
   - **Rowbanic > Build All Chapter Scenes** — generates `Assets/Rowbanic/GameAssets/Scenes/Chapters/Ch00..Ch04.unity` (with `CanvasScaler` `1920x1080` match `0.5`, `SafeAreaFitter`, `MobileControlsOverlay`, `InputSystem_Actions.inputactions` bindings, and `PackChapterSceneController`), configures `Custom Axis (0, 1, 0)` sorting, and appends `Ch00..Ch04` after existing scenes in Build Settings.

## Chapter & Dialogue JSON Schema (Implemented)

* **Chapter files (`Resources/Data/Chapters/ch00..ch04.json`)** combine `StoryChapterData` (`chapterId`, `chapterNumber`, `title`, `subtitle`, `description`, `sceneName`, `nextChapterId`, `startNode`, `thumbnailResourceKey`, `requiredFlagToUnlock`, `completionFlag`, `objectives[]`, `flagDefaultsList[]`, `statDefaultsList[]`) with pack fields (`schemaVersion`, `order`, `map`, `background`, `thumbnail`, `stats{}`, `flagsDefault{}`, `characters[]`, `scene{playerSpawn, npcs[], triggerZones[], exit}`, `nodes[]`).
* **Nodes & Sequences (`Resources/Data/Dialogue/pack_<chapterId>.json`)**:
  * **Line / Node:** `lineId`, `speakerName`, `portraitResourceKey` (`""` hides the portrait frame), `text`, `nextLineId` (`"__END__"` ends conversation), `choices[]`, `branches[]`, and enter effects (`setFlagsOnDisplay[]`, `clearFlagsOnDisplay[]`, `statsOnDisplay[]`, `objectiveAdd`, `objectiveComplete`, `giveItem`, `fx`, `music`, `background`).
  * **Choices:** `choiceText`, `nextLineId`, `requireFlags[]`, `hideIfFlags[]`, `setFlags[]`, `stats[]`.
  * **Branches:** `nextLineId`, `requireFlags[]`, `hideIfFlags[]`, `minStats[]` (first matching branch wins; empty condition branch acts as default).
  * **Scene Bindings (`RowbanicStoryBinding`):** NPC `requireFlags`/`hideIfFlags`/`altStarts[]`, trigger zone `once`/`autoStart`/`onEnterSetFlags[]`, and multi-flag `ChapterExitPortal` gates (`requireFlags[]`, `nextChapterId`).

## License

Licensed under the [MIT License](LICENSE).
