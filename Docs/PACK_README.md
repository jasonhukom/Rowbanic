# Rowbanic: The Depression Arc — Asset & Content Pack (v0.2, pixel-art placeholders)

Drop the `Assets/` folder of this zip into your Unity 6 (6000.3.3f1) project. Everything is **placeholder art generated procedurally**, so Antigravity (or you) can replace any file later by keeping the same filename.

> **Read this first (honest notes)**
> * This pack was built in an isolated workspace. I did **not** read your repo's README, so the chapter JSON schema and voice guide below are *my own* (voice guide inferred from your video thumbnails + brief). If your `StoryDirector`/`DialogueRunner` use different field names, only the JSON keys need mapping — see "Chapter JSON schema".
> * I did **not** watch the YouTube links or pull transcripts. Inspiration = the six thumbnails you showed (castle-head Rowbanic, Rob vs Seek, sun hostage, G-X glove, tie/girlfriend quest, depression arc). All dialogue is original; no transcript lines are copied.
> * The C# editor scripts were **written but not compiled** here (no Unity available). Expect to fix a typo or two on first import; they locate your project's types by name via reflection, so they don't need to reference your assemblies.
> * **v0.2:** Rowbanic was redrawn from your concept art and pixilart sprites (black head, cyan crown, two white eye panels, black body, cyan chest orb, cyan-striped arms/legs; cyan = `#00B7EF`). All portraits are now true pixel art (64×64 grid scaled ×8). Your reference images are in `Docs/Reference/`.
> * `rowbanic_irl.png` is a **placeholder**: pink dashed CapCut-style box around a generic silhouette. Swap in your own facecam cutout (keep the filename). No real person's likeness is included.

## 1. Folder layout

```
Assets/Rowbanic/
  Runtime/    RowbanicStoryBinding, SimpleDirectionalSpriteAnimator, SpriteLoopAnimator, YSortSprite, RowbanicSafeAreaFallback (+ asmdef)
  Editor/     RowbanicAssetImporter, RowbanicSceneBuilder (+ asmdef)
  GameAssets/
    Art/
      Sprites/Characters/   .png  walk sheets + idles
      Sprites/Portraits/    .png  512x512 dialogue portraits (+ rowbanic_irl)
      Sprites/Props|Items|Icons|Effects/   .png
      Sprites/UI/           .png  9-slice panels, buttons, logo, HUD
      Sprites/MobileControls/ .png OnScreenStick / OnScreenButton art
      Tilemaps/             .png  tileset (32 tiles) + preview renders
      Backgrounds/          .jpg  menu + chapter backdrops
      Backgrounds/Thumbnails/ .jpg 1920x1080 chapter thumbnails (5% safe margins)
      Backgrounds/Parallax/ .png  tileable layers for the menu
      Skyboxes/             .jpg  2048x1024 panoramic skies
    Resources/Data/Chapters/  ch00..ch04 .json
    Resources/Data/Maps/      chXX_map.json + tileset_index.json
Tools/   generate_all.py (+ gen_*.py, build_chapters.py): regenerate or tweak everything
Docs/    asset_manifest.csv (every image: path, size, note) + Reference/ (your concept art, not for import)
```

File-type rule you asked for: **.png** = sprites/UI/icons, **.jpg** = backgrounds/skyboxes/thumbnails (the two parallax/overlay exceptions are .png because they need transparency).

## 2. Quick start in Unity

1. Copy `Assets/Rowbanic` into your project. Unity imports the art; `RowbanicAssetImporter` auto-configures it (Point filter, 32 PPU for pixel art, sheet slicing, 9-slice borders). If textures were imported before the script compiled: **Rowbanic ▸ Reimport Art With Rowbanic Settings**.
2. Open `Assets/Rowbanic/Editor/RowbanicSceneBuilder.cs` and check the on-screen control paths at the top (`StickPath`, `InteractPath`, …) against `InputSystem_Actions.inputactions`.
3. **Rowbanic ▸ Build All Chapter Scenes** → scenes appear in `GameAssets/Scenes/Chapters/` and are added to Build Settings. Read the Console report for anything it could not wire.
4. Project Settings ▸ Graphics ▸ Transparency Sort Mode = *Custom Axis (0,1,0)* is recommended (props/characters also carry `YSortSprite`).

Naming conventions the importer relies on: `name_s32x32.png` = sheet sliced into 32×32 cells, row-major from top-left, sprites named `name_0, name_1, …`; `name_nine16.png` = 9-slice with a 16 px border.

## 3. Asset inventory

| Group | Files | Notes |
|---|---|---|
| Character walk sheets (32×32 cells, 4×4: rows down/left/right/up) | `rowbanic`, `rowbanic_suit`, `rob`, `mina`, `slap_noob`, `barista`, `chat_blue/green/pink`, `swarm_clone` | pivot at feet (0.5, 0.1); `_idle.png` = frame 0 |
| Big idles (64×64, 3 frames) | `seek_idle_s64x64`, `the_sun_idle_s64x64` | |
| Portraits 512×512 | `rowbanic_{neutral,smug,panic,sad,glowup,shocked,angry,confused,suit,irl}`, `rob_{neutral,hype,worried}`, `seek_{neutral,angry}`, `sun_{smug,angry,sad}`, `mina_{happy,awkward,chatbot}`, `slap_noob_neutral`, `chat_neutral` | barista has no portrait (JSON uses `""`) |
| Items / icons (32×32 + `_x4` 128×128) | G-X glove, red tie, sunglasses, sunscreen, coffee, phone, crown, note, save crystal, coin, heart, star, aura, cringe, cloud, moon, sun, door, about, saves, options, exclaim/quest/interact markers | |
| Props | tree, bush, rock, bench, cafe table, cafe building, house, sign, lamp, flowers, fence, 3 clouds, raincloud | pivot bottom-centre |
| Effects | portal (4f), sun beam, sparkle (4f), emotes, shadow, 1920×1080 vignette | |
| UI | logo (+small), panel, plain panel, dialogue box, name plate, 4 menu button states, 2 choice states, objective banner, slider, toggle on/off, portrait frame, next arrow, chapter card frame, fade, about button, version plate, HUD bars | all 9-slice where it makes sense |
| Mobile controls | stick base/knob, buttons interact (A) / skip (B) / menu / run + pressed states | |
| Tilemap | `rowbanic_tileset_s32x32.png` (8×4 = 32 tiles) + `tileset_index.json` + 5 map layouts | maps are ASCII grids the scene builder paints |
| Backgrounds | menu day/night, ch00–ch04 (+ ch04 sunrise) | 1920×1080, pixel-art look |
| Skyboxes | day, dusk, night, overcast, sunrise | 2048×1024, use with Skybox/Panoramic (Latitude-Longitude) |
| Thumbnails | one per chapter, 1920×1080 | text kept inside a 96 px / 54 px safe margin; `_safe_area_guide` overlay for QA |

Fonts used (SIL OFL) are baked into images only (Anton, Archivo Black, Comic Relief, Cardo); none are shipped. Pick a runtime font for TextMeshPro yourself.

## 4. Chapter JSON schema (v1)

Located in `Resources/Data/Chapters/`. Top level: `chapterId, title, subtitle, order, sceneName, map, background, thumbnail, music, nextChapterId, startNode, stats{}, flagsDefault{}, objectives[], characters[], scene{}, nodes[]`.

**Node**
```json
{ "id": "n1_intro", "speaker": "Rowbanic", "portrait": "rowbanic_smug", "text": "...",
  "next": "n1_plan",
  "choices": [{ "text": "...", "next": "...", "setFlags": [], "requireFlags": [], "hideIfFlags": [], "stats": {"aura": 5} }],
  "branches": [{ "requireFlags": ["x"], "hideIfFlags": [], "minStats": {"aura": 70}, "next": "..." }],
  "onEnter": { "setFlags": [], "clearFlags": [], "stats": {}, "objectiveAdd": "", "objectiveComplete": "", "giveItem": "", "fx": "", "music": "", "background": "" },
  "end": true }
```
* A node uses **one** of `next`, `choices`, or `branches` (first matching branch wins; last branch has no conditions = default). No exit = `"end": true`.
* `portrait` = portrait file name without extension (`rowbanic_irl` is the facecam inset used for 4th-wall bits). `speaker` with empty portrait = no portrait.
* `fx` values used: `screenshake, glitch, flash_white, fade_dusk, tint_dark, sunrise, sparkle`. `giveItem` values map to `Items/*.png` names. `stats`: `aura` (the "main character" meter), `cringe`.

**Scene block** (read by `RowbanicSceneBuilder`; positions are tile units = Unity units at 32 PPU, y up from bottom-left, feet position):
`playerSpawn{x,y}`, `npcs[{id,characterId,startNode,x,y,facing,solid,requireFlags,hideIfFlags,altStarts[{requireFlags,startNode}]}]`, `triggerZones[{id,startNode,x,y,w,h,once,autoStart,requireFlags,hideIfFlags,onEnterSetFlags}]`, `exit{id,x,y,requireFlags,nextChapterId}`.

Chapters: `ch00_prologue` (empty template), `ch01_girlfriend_quest` (69 nodes), `ch02_sun_hostage` (44), `ch03_confrontation` (empty template), `ch04_depression_finale` (54). `build_chapters.py` validates every `next`, NPC/zone start node and flag reference before writing.

Branch summary: ch01 — pick a wingman style, trade a slap for a tie, three ways to talk to Mina, twist: she's a chatbot (friend / minute / tutor endings). ch02 — three Sun demands in any order; asking "how are you?" makes Sol an ally (sunglasses item); sunset leads into the dark. ch04 — walk memory path, opening up to Mina's echo and Rob raises `aura`; asking the Sun for light triggers sunrise; endings `ending_full_glowup` vs `ending_slow_sunrise`.

## 5. Character voice guide (derived from your thumbnails)

* **Rowbanic (look)** — see `Docs/Reference/`: eye panels carry the emotion (slanted = angry/sad, pink = furious, tiny cyan sparkle = glow-up); no mouth.
* **Rowbanic** — hyper teen YouTuber; narrates to "chat", self-roasts, dramatic one-liners, confidence that collapses mid-sentence. Never mean to others.
* **Rob** — deadpan wingman, short sentences, secretly the heart of the squad; goes loud only when hyped.
* **Mina** — warm, polite, slightly glitchy; honest when it counts.
* **Slap Noob** — shopkeeper volume, sells violence as a "feature".
* **Sol the Sun** — royal "we", tyrant energy hiding loneliness.
* **Seek** — whispers, eye noises. **Chat** — one-line hype crowd.
* **Tone rule for the finale:** comedic but sincere. The arc resolves by reaching out; no self-harm content. Keep it that way if you expand it.

## 6. Scene builder: what it creates per chapter

Tilemap Ground + Solid (composite collider) from the map JSON · background sprite · props (y-sorted, solid ones get a foot collider) · `Player` (tag, `Rigidbody2D`, collider, `TopDownPlayerController2D`, `InteractionDetector2D`, optional `IGameInputSource` wiring) · `Main Camera` (ortho 8.4375, `CameraFollow2D` + map bounds) · NPCs with `StoryNpcInteractable` · trigger zones with `StoryTriggerZone2D` · `ChapterExitPortal` with animated portal · `StoryDirector` + `DialogueRunner` (existing prefabs are used if found) · UI Canvas (`CanvasScaler` 1920×1080, match 0.5) with a `SafeArea` child (`SafeAreaFitter`, or a built-in fallback) · mobile controls (`MobileControlsOverlay` if present, `OnScreenStick`, `OnScreenButton`, `AlwaysShow` set where supported) · EventSystem with the Input System UI module.

Every NPC/zone/exit also carries a `RowbanicStoryBinding` data component (including `altStarts`), so if one of your components has differently named fields you can read the data from there.

## 7. Regenerating / editing

`python3 Tools/generate_all.py` (needs Pillow) rebuilds all images, maps, JSON and the manifest. Edit dialogue in `Tools/build_chapters.py` (it validates before writing) or edit the JSON directly. Art is placeholder: for final art, overwrite PNG/JPG files with the same names and sizes.
