**Contributing**

- Please do not commit Unity generated folders like `Library/`, `Temp/`, or build artifacts. The repository `.gitignore` already excludes these.
- When opening the project in Unity, use the Unity Hub and the same or compatible editor version (`2017.1.0f3` recommended).
- To run the project locally: open `Assets/Scenes/main_scene.unity` and press Play in the Editor.
- If you add new scripts or change public API in `BoardManager`, make sure higher-level utilities (AI, UI) are updated accordingly.
- For AI & logic changes: prefer adding unit tests (Editor tests) for move generation to avoid regressions.

If you want me to implement CI, automated tests for move logic, or a stronger AI, tell me which to prioritize.
