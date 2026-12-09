# Prefabs (Placeholder Staging Folder)

This folder is reserved for finalized game prefabs for **Rowbanic: Story Mode**.

## Recommended Prefabs
- `Player.prefab` (`TopDownPlayerController2D`, `InteractionDetector2D`, `Rigidbody2D`, `BoxCollider2D`, `SpriteRenderer`)
- `NpcBase.prefab` (`StoryNpcInteractable`, `CircleCollider2D` trigger, `SpriteRenderer`)
- `ChapterPortal.prefab` (`ChapterExitPortal`, `CircleCollider2D` trigger, `SpriteRenderer`)
- `StoryHudCanvas.prefab` (`SafeAreaFitter`, `HudController`, `DialogueView`, `PauseMenuController`, `MobileControlsOverlay`)

## Notes
- Starter scenes currently instantiate clean runtime defaults via `SceneAutoBuilder` if custom prefabs are not assigned yet.
- You can also generate editable scene hierarchies via the Unity Editor menu: **Rowbanic -> Setup -> Bake Starter Scenes**.
