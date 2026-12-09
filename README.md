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

- `Assets/Rowbanic/Scenes/` — Boot, main menu, and four chapter scenes
- `Assets/Rowbanic/Scripts/Runtime/` — movement, interaction, dialogue, save system, HUD, and campaign setup
- `Assets/Rowbanic/GameAssets/Resources/Art/` — character, environment, portrait, and UI sprites
- `Assets/Rowbanic/GameAssets/Resources/Data/Chapters/` — chapter progression and objectives
- `Assets/Rowbanic/GameAssets/Resources/Data/Dialogue/` — branching dialogue for each chapter

Story data is loaded from Unity `Resources`, and progress is saved to `Application.persistentDataPath/Saves/`.

## License

Licensed under the [MIT License](LICENSE).
