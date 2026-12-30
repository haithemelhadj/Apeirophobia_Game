# Apeirophobia · Current state

**Start here when resuming the rework.** Read [game design](GAME_DESIGN.md) and [art direction](ART_DIRECTION.md) before proposing changes. Use the [runtime map](Architecture.md) for implementation details and the [Play Mode checklist](Testing.md) for regression tests.

| Item | Baseline |
| --- | --- |
| Branch | `ReworkedApeirophobia` |
| Last verified gameplay revision | [9ba9c2b · Central stacks](https://github.com/haithemelhadj/Apeirophobia_Game/commit/9ba9c2b14a45052b6bf5619a1958ce159260966a) · 2026-12-30 |
| Editor | Unity 6000.3.24f1 · [version file](../ProjectSettings/ProjectVersion.txt) |
| Start | Open [RollCall.unity](../Assets/_Scenes/Gameplay/RollCall.unity) directly and press Play. The original menu and build order still select the graduation game. |
| Playable endpoint | The last door on the Clockwork Landing triggers [the final roll call](GAME_DESIGN.md#demo-ending). Credits, Play Again, Main Menu and Quit follow. |
| Build | **Apeirophobia → Build Windows demo** creates `Builds/RollCall/Apeirophobia.exe`. Keep player files together. |
| Scope | Portfolio demo. The Drowned Stair and the Coat That Waited are optional sequel ideas. |

## Where Theo is

Theo finally waited for the missing footsteps. At the top door, he answers for 021. The two knocks answer 023 from beside him. The player sees Theo turn, and the source stays out of frame.

[![The dormitory title in Unity Play Mode](References/DemoTitle.png)](References/DemoTitle.png)

## Most recent verification

- **Windows package.** Built the demo at `9ba9c2b` and verified the local ZIP, including the updated camera and reading room code. No build errors. The legacy PlayerMovementTest1 script still reports two unreachable code warnings. The room tests below ran in Play Mode. The rebuilt Windows route still needs a full playthrough.

- **Reading room.** In Play Mode, used keyboard input from the library checkpoint to take the plan, unlock the book with 341, return to the table, answer 023 and reach the shifting stacks. Separate tests covered [both aisles](ART_DIRECTION.md#reading-room), opposite marble throws, sprinting around the book end to break a chase, keeping the strip after a catch, vaulting the cart and crawling back. Recheck orbit view and the second cart in the folding corridor on the next full run.

- **Empty Lift.** In Unity Play Mode, checked the gallery lighting and [brake marker](ART_DIRECTION.md#empty-lift-finishes) from the iron screens and the lift. Played from the gallery entrance through hiding, loading both weights, an early brake release, a successful retry and the crossing to the satchel. No new console errors during the run.

- **Steady Follow.** Play Mode tests covered short steps in both axes, crouching, running, reversing, two dormitory crossings and switching to orbit. Small movements produced zero measured camera displacement. Through both wraps the side lens held at 31° and rotation stayed fixed. The orbit lens held at 46° during a sprint. See [the camera checklist](Testing.md#camera-comfort-checks).
- **Wide shots.** Reviewed the room entrances, pump, lift and speaking tubes. The first tower test revealed that distance fog obscured the dial. Tested fog compensation in Play Mode, then adjusted the framing for the upper door. Checked projected door bounds at 4:3, 16:9 and 21:9. The test of all four floors with the final framing is still outstanding.
- **Editor.** A script reload during a Play Mode session cleared the runtime menu reference and caused exceptions in RollCall.Update. A fresh Play Mode session ran without new errors. Recompile out of Play Mode. Camera comfort still needs player feedback.
- **Windows before the camera update.** A local QA player used keyboard input from New Game through the dormitory, reading room, stacks, windows, paired plates and into the archive. The Keeper caught Theo and retries worked. The session reached the archive key before the player returned to the dormitory. The active renderer checks found no missing meshes or unsupported shaders. Three inactive vintage bed objects have empty mesh filters. The next complete Windows run should start from New Game with the revised camera and both room fixes.

## Next session

1. Test the tower holds, final door and final roll call in both camera views. Keep the temporary input driver out of the release. Preserve the original graduation game.
2. Complete the [Windows route](Testing.md#roll-call-playthrough) in one session. Review the seating clue, readability of the archive lock behind the grille, geometry and shaders under movement, and inactive bed components before distribution.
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
