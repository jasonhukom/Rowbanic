# Fonts (Placeholder Staging Folder)

This folder is reserved for custom UI and dialogue typography for **Rowbanic: Story Mode**.

## Expected Deliverables (for Asset Agent)
- `.ttf` or `.otf` font files (and TextMeshPro SDF Font Assets once TMP Essential Resources are imported).
- Recommended:
  - `font_title.ttf` (Display / Title / Chapter Headers)
  - `font_body.ttf` (Dialogue & Readable HUD Copy, crisp on both PC 1080p+ and Mobile DPI)

## Current Runtime Fallback
- Until a custom font is placed under `Assets/Rowbanic/GameAssets/Resources/Fonts/font_body.ttf`, `UiHelpers` falls back cleanly to Unity's built-in `LegacyRuntime.ttf` so no blank text occurs.
