# Repository Guidelines

## Project Structure

This is a Unity 6 project (`6000.3.3f1`). Game code and content live in `Assets/Rowbanic/`: scenes are in `Scenes/`, runtime C# code in `Scripts/Runtime/` (grouped by feature), editor utilities in `Editor/`, and EditMode tests in `Tests/EditMode/`. Game content and Resources data are under `GameAssets/`. Unity settings are in `ProjectSettings/`; package dependencies are declared in `Packages/manifest.json`.

## Build, Test, and Development

- Open the repository in Unity 6 (`6000.3.3f1`) and press Play from `Assets/Rowbanic/Scenes/Boot.unity` to run the game.
- Run EditMode tests in Unity via **Window > General > Test Runner > EditMode**.
- For headless tests, use the installed editor: `Unity.exe -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode-results.xml -quit`.
- Build players through **File > Build Profiles** in Unity. The checked-in `.csproj` and `.sln` files are generated for IDE support; do not treat them as the source of project configuration.

## Coding Style and Naming

Use C# with four-space indentation and braces on their own lines, matching nearby files. Use PascalCase for types and methods, and descriptive PascalCase test names such as `SaveAndLoad_RoundTripsProgressAndFlags`. Keep namespaces under `Rowbanic` and its feature namespaces. Match existing serialized-data naming when editing models. No repository-wide formatter or linter is configured; keep changes consistent with adjacent code.

## Testing Guidelines

Add NUnit EditMode tests under `Assets/Rowbanic/Tests/EditMode/`, with filenames ending in `Tests.cs` and test methods marked `[Test]`. Cover behavior and edge cases affected by a change; no fixed coverage threshold is configured. Run the EditMode suite before submitting code changes when possible.

## Commits and Pull Requests

Recent commits use short, imperative subjects (for example, “Add chapter navigation…”). Keep each commit focused and describe the change directly. Pull requests should explain the user-visible or technical change, list relevant tests or manual checks, and link an issue when applicable. Include screenshots for visual or UI changes.

## Unity Asset Changes

Keep Unity `.meta` files alongside assets and include them when adding, moving, or editing assets. Preserve existing GUIDs by moving assets through Unity when possible. Avoid committing generated `Library/`, `Temp/`, `Logs/`, or `UserSettings/` content.
