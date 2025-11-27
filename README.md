# One Day Project: 3D Chess
3D Chess Game made in Unity.

![Board Screenshot](board.png)

<p float="left">
  <img src="white_move.png" width="32%" />
  <img src="black_move.png" width="32%" /> 
  <img src="black_horse_move_.png" width="32%" />
</p>

Unity version: 2017.1.0f3

Chess assets by Gameplan VFX https://www.assetstore.unity3d.com/en/#!/content/93915

How to run
-
- Open Unity Hub and add the folder `3D-Chess-Unity` as a project (recommended Unity version: `2017.1.0f3`).
- Open `Assets/Scenes/main_scene.unity` and press Play.

Notes about the repo
-
- The project includes Unity-generated folders like `Library/` and `Temp/`. Those are large and should be excluded from version control (the provided `.gitignore` already lists them).
- To enable the built-in AI, add the `AIPlayer` component to a GameObject in the scene (for example, the `BoardManager` GameObject). Configure `isWhiteAI` to choose which side AI plays (default: black).

Upgrades included in this patch
-
- Smooth piece movement: piece moves are now animated instead of instant.
- Programmatic move API: `BoardManager.MoveChessmanFromTo(fromX,fromY,toX,toY)` allows scripted moves (used by AI and drag/drop).
- Simple AI: `Assets/Scripts/AIPlayer.cs` picks a legal random move. This is a starting point; it can be extended to minimax.

Next suggestions
-
- Add `AIPlayer` to the `BoardManager` GameObject in the scene and set `isWhiteAI` as desired.
- If you want a stronger AI, I can implement a minimax/alpha-beta engine that simulates moves on a lightweight board representation.
