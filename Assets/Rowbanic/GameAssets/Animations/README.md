# Animations (Placeholder Staging Folder)

This folder is reserved for character, NPC, and prop animation assets in **Rowbanic: Story Mode**.

## Expected Deliverables (for Asset Agent)
- `AnimatorController` assets (`anim_protagonist.controller`, `anim_npc_base.controller`)
- `AnimationClip` assets (`idle_down`, `idle_up`, `idle_side`, `walk_down`, `walk_up`, `walk_side`, `interact`, `attack`)
- Sprite-sheet slice configurations targeting 2D URP (`64` Pixels Per Unit recommended)

## Integration Hook
- `TopDownPlayerController2D` automatically drives optional Animator parameters (`MoveX`, `MoveY`, `Speed`, `IsMoving`, `IsSprinting`) when an `Animator` component is attached to the player prefab.
