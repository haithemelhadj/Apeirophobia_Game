# Apeirophobia · Current state

**Start here when resuming the rework.** Read [game design](GAME_DESIGN.md) and [art direction](ART_DIRECTION.md) before proposing changes. Use the [runtime map](Architecture.md) for implementation details and the [Play Mode checklist](Testing.md) for regression tests.

| Item | Baseline |
| --- | --- |
| Branch | `ReworkedApeirophobia` |
| Last verified gameplay revision | [ddc7d35 · Final roll call and live menus](https://github.com/haithemelhadj/Apeirophobia_Game/commit/ddc7d351ffee1e98ebed591a8ffa4bd0f2b5f2ba) · 2026-12-30 |
| Editor | Unity 6000.3.24f1 · [version file](../ProjectSettings/ProjectVersion.txt) |
| Start | Open [RollCall.unity](../Assets/_Scenes/Gameplay/RollCall.unity) directly and press Play. The original menu and build order still select the graduation game. |
| Playable endpoint | The last door on the Clockwork Landing triggers [the final roll call](GAME_DESIGN.md#demo-ending). Credits, Play Again, Main Menu and Quit follow. |
| Build | **Apeirophobia → Build Windows demo** creates `Builds/RollCall/Apeirophobia.exe`. Keep player files together. |
| Scope | Portfolio demo. The Drowned Stair and the Coat That Waited are optional sequel ideas. |

## Where Theo is

Theo finally waited for the missing footsteps. At the top door, he answers for 021. The two knocks answer 023 from beside him. The player sees Theo turn, and the source stays out of frame.

[![The dormitory title in Unity Play Mode](References/DemoTitle.png)](References/DemoTitle.png)

## Most recent verification

- **Menus.** A local Play Mode harness used keyboard and mouse input. Tested New Game, Continue, volume and sensitivity, Controls, Credits, cancelling Quit, pause and resume, checkpoint restart and returning to the title. Pause held scaled time and suspended scene sound.
- **Saves.** Continue restored the landing across Play Mode sessions. Staged each later entrance individually and walked on its floor. Rechecked the stacks after correcting sound activation. Saves restore room entrances. Local retries during play keep their existing rules.
- **Ending.** Starting from Continue at the tower, completed both waits and all three flights, crossed the exit, checked the caption sequence and both knock events, and reviewed the turn and fade. Credits returned to the end screen. Play Again cleared both waits and returned to the dormitory. Compilation passed and the final Play Mode test logged no new console errors.
- **Windows.** Windows x64 build succeeded. The standalone player launched in a hidden window without logged errors during the startup check. The game flow was exercised in the editor. Verified the local ZIP’s 187 files and excluded Burst debugging data. Play Mode, automatic ticking and background running are off.

## Next session

1. Verify the checkout and review the [test route](Testing.md#roll-call-playthrough). The full dormitory-to-ending route has not been played in one sitting since the menus were added.
2. Prioritize a complete Windows playthrough before distribution. Check windowed and fullscreen layouts, cold saves, quiet sound cues and Theo’s silhouette on the lower landing in both camera modes. Preserve the original graduation game.
3. Offer three choices for new design decisions. Include pictures before new modeling work.

## Keeping these files current

Review all three guides at the beginning and end of each project task. Update the affected files with the work they describe. Leave unchanged facts alone.

| When something changes | What to update |
| --- | --- |
| Visual direction, model, material, animation, interface or camera | [ART_DIRECTION.md](ART_DIRECTION.md) with the approved reference, relevant constraints and a representative in-game comparison when available. |
| Story, puzzle, patrol, controls or progression | [GAME_DESIGN.md](GAME_DESIGN.md) with the chosen behavior. Keep ideas, approvals and implemented behavior distinct. |
| Progress, testing, regressions, blocker or next step | This file with the playable endpoint, last verified gameplay revision, test starting point, results, outstanding risks and next task. Replace stale information. |
| Runtime ownership or verification steps | [Architecture.md](Architecture.md) and [Testing.md](Testing.md) as applicable. |

Before a major push, check the links, images and claims against the scene, source and actual test results. Keep the gameplay revision pinned to the tested code. Record a new hash after the gameplay commit exists, or label uncommitted changes as pending. A documentation-only commit leaves that baseline intact. Never present a concept as a screenshot or an Editor check as a player build.
