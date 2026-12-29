# Apeirophobia · Current state

**Start here when resuming the rework.** Read [game design](GAME_DESIGN.md) and [art direction](ART_DIRECTION.md) before proposing changes. Use the [runtime map](Architecture.md) for implementation details and the [Play Mode checklist](Testing.md) for regression tests.

| Item | Baseline |
| --- | --- |
| Branch | `ReworkedApeirophobia` |
| Last verified gameplay revision | [e316e2f · The Empty Lift](https://github.com/haithemelhadj/Apeirophobia_Game/commit/e316e2f74dd96055d0dc0318b664dc7bbc93c2be) · 2026-12-29 |
| Editor | Unity 6000.3.24f1 · [version file](../ProjectSettings/ProjectVersion.txt) |
| Start | Open [RollCall.unity](../Assets/_Scenes/Gameplay/RollCall.unity) directly and press Play. The original menu and build order still select the graduation game. |
| Playable endpoint | Level 3, C1 · The Empty Lift. Climb to the upper landing and walk to the replay prompt. |
| Next approved direction | C2 · The Listening Wall, followed by C3 · The Landing That Waited. Both remain unbuilt. |

## Where Theo is

Theo has answered roll call alone, followed the clues in the library and set a place for 023. Beyond the serving hatch he crossed the boiler room and the flooded intake. He found the second folded bird inside his friend's satchel. The other car answered with a knock. The player still has no confirmation of what happened to 023.

[![Latest story beat in Unity Play Mode](References/TwoBirds.png)](References/TwoBirds.png)

## Most recent verification

The following checks belong to the Empty Lift milestone. The documentation update did not rerun Unity.

- **Route.** A Unity Play Mode test staged the story at the end of the boiler room. Simulated keyboard input then took Theo through the pump puzzle, weight gallery, lift, bridge, satchel and ladder to the replay prompt. A subsequent test started on the pump catwalk to check the final framing and retry behavior.
- **Failure cases.** A sprint triggered a catch. One deposited weight and one carried weight survived the retry. Early and late brake releases rewound the lift with its ballast intact. Releasing in the green sector extended the bridge.
- **Fixes to protect.** The transfer collider inherited a quarter turn and Theo fell through the bridge. After correction, crossing, reversing and changing depth kept his feet at about 2.98 m. The satchel requires deck height. A restart restores both safety barriers. Theo steps back during the close-up so both birds remain visible.
- **Result.** The final run reached the upper landing and reset with R. Compilation passed, the Unity console reported zero errors, Play Mode stopped and background running and automatic ticking were restored to off.
- **Coverage limits.** No standalone rework build or complete dormitory-to-lift playthrough was verified in this milestone. The temporary Play Mode harness is outside version control. See [manual checks](Testing.md#roll-call-playthrough) for repeatable steps.

## Next session

1. Confirm the working directory is the Git checkout containing `Assets`, `Packages` and `ProjectSettings`. Check the branch, local changes and latest gameplay commit. Preserve unrelated work.
2. Review the [approved Listening Wall image](References/ListeningWall-Concept.png) alongside the [lift exit in Play Mode](References/LiftExit.png). Review the [chosen sequence](GAME_DESIGN.md#chosen-continuation) and decide how the player learns which pipe reaches which door. Offer three choices for any new design decision. Wait for the selection before implementing it.
3. When that work is authorized, inspect [PromisePassage](../Assets/_Scripts/RollCall/PromisePassage.cs), [EmptyLift](../Assets/_Scripts/RollCall/EmptyLift.cs) and [RollCall](../Assets/_Scripts/RollCall/RollCall.cs). The lift's safe state currently completes the chapter. Test the replacement handoff from the satchel through the ladder, then test backtracking, a catch and R.
4. Keep the friend's presence indirect. The [landing concept](References/Landing-Concept.png) belongs after the Listening Wall. Leave the final resolution open.

## Keeping these files current

Review all three guides at the beginning and end of each project task. Update the affected files with the work they describe. Leave unchanged facts alone.

| When something changes | What to update |
| --- | --- |
| Visual direction, model, material, animation, interface or camera | [ART_DIRECTION.md](ART_DIRECTION.md) with the approved reference, relevant constraints and a representative in-game comparison when available. |
| Story, puzzle, patrol, controls or progression | [GAME_DESIGN.md](GAME_DESIGN.md) with the chosen behavior. Keep ideas, approvals and implemented behavior distinct. |
| Progress, testing, regressions, blocker or next step | This file with the playable endpoint, last verified gameplay revision, test starting point, results, outstanding risks and next task. Replace stale information. |
| Runtime ownership or verification steps | [Architecture.md](Architecture.md) and [Testing.md](Testing.md) as applicable. |

Before a major push, check the links, images and claims against the scene, source and actual test results. Keep the gameplay revision pinned to the tested code. Record a new hash after the gameplay commit exists, or label uncommitted changes as pending. A documentation-only commit leaves that baseline intact. Never present a concept as a screenshot or an Editor check as a player build.
