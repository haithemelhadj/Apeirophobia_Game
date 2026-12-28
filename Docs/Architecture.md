# Runtime map

## Scene flow

| Build index | Scene in Assets/_Scenes | Purpose |
| --- | --- | --- |
| 0 | Ui/MainMenu | Entry and return |
| 1 | Gameplay/Aziz Scene | Exploration and environmental interactions |
| 2 | Gameplay/Library | Stealth and traversal |
| 3 | Gameplay/Runner Scene | Timed entrance and boss pursuit |
| 4 | Ui/Credits | Team credits |
| 5 | Ui/settings | Legacy settings |

`Assets/level2gate.cs` names Library directly. `Assets/GoNextScene.cs` advances one build index on player contact. AnotherMainMenu is disabled. Check the active build profile when changing any transitions.

## Runtime dependencies

- **Input** — The gameplay controller instantiates `PLayer_Inputs` from `Assets/_Input settings/PLayer_Inputs.cs`. Its embedded action definitions contain the gameplay bindings. The .inputactions files on disk currently differ. Regenerating the wrapper without reconciling them would lose bindings.
- **Player** — `_Scripts/_Used Scripts/PlayerMovementTest1.cs` owns the Rigidbody, camera-relative movement, animator, jump, ladders, ledges, pushing and item selection. `SetGroundedEvent` receives animation events. Check prefab overrides before tuning serialized values.
- **Enemy** — `_Scripts/Ai/AiAgentTry3.cs` combines navigation, a field-of-view mesh, patrol points, last sighting and pursuit. `PointInfo` holds waits. The runner entry switches the enemy into continuous pursuit and redirects the Cinemachine camera.
- **Recovery** — `_Scripts/Enviroment/CheckpointScript.cs` supplies a transform to `_Scripts/UI/PauseMenuManager.cs`. Time scale, cursor and player state must agree on pause, death and scene loads.
- **Rendering** — URP 17, Cinemachine 2, uGUI and TextMesh Pro. Recheck materials, volumes, embedded video and camera output after upgrades. Preserve the original art, music and credits.

## Upgrade notes

Baseline commit `3132609` targeted Unity 2022.3.18f1. Unity 6 updated packages, project settings and several Rigidbody APIs. Old TMP examples assumed two-component UV0 data. VertexZoom and TMP_TextSelector_B now retain all components from TMP and use the matching mesh upload API. Avoid replacing the examples wholesale because that also affects their asset references.

Unity 6.3 also checks the legacy URP flag during player builds. The upgraded global settings asset now uses Render Graph. The editor helper in `AgentScripts/EnableRenderGraph.cs` records the one-time repair. It is outside Assets and does not ship in the player.

The checkpoint script now resolves the active player and its pause manager if a scene reference is absent. This avoids the null reference on entry to Runner Scene. The original level sequence, UI and input bindings remain the baseline for a future design review.
