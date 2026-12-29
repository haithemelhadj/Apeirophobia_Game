# Apeirophobia · Current state

**Start here when resuming the rework.** Read [game design](GAME_DESIGN.md) and [art direction](ART_DIRECTION.md) before proposing changes. Use the [runtime map](Architecture.md) for implementation details and the [Play Mode checklist](Testing.md) for regression tests.

| Item | Baseline |
| --- | --- |
| Branch | `ReworkedApeirophobia` |
| Last verified gameplay revision | [e3b2752 · The Clockwork Landing](https://github.com/haithemelhadj/Apeirophobia_Game/commit/e3b27525d7f36ee94c2c5f8c63e69a3b2b8dbede) · 2026-12-29 |
| Editor | Unity 6000.3.24f1 · [version file](../ProjectSettings/ProjectVersion.txt) |
| Start | Open [RollCall.unity](../Assets/_Scenes/Gameplay/RollCall.unity) directly and press Play. The original menu and build order still select the graduation game. |
| Playable endpoint | C3.1 · The Clockwork Landing. Use E at the top left door for the replay card. |
| Next approved direction | C3.2 · The Drowned Stair, then C3.3 · The Coat That Waited. Both are concepts. |

## Where Theo is

Theo found a second paper bird in 023's satchel and heard a reply before his own hand touched the speaking tube. Beyond 023, walking through a door alone winds the clock back. He holds it for the approaching steps. Upstairs he waits through two knocks and a pause. “This time I waited.” His friend remains unseen.

[![The second wait in Unity Play Mode](References/ClockDoor.png)](References/ClockDoor.png)

## Most recent verification

- **Route.** In Unity 6000.3.24f1, a temporary harness staged the story on the Empty Lift’s upper landing. Simulated keyboard input covered the Listening Wall, door 023 and all four tower landings in one Play Mode session.
- **Retries.** A catch preserved the pipe repair. Repeating a lure shortened the distraction. A wrong echo answer allowed a replay and another answer.
- **Tower.** An early crossing rewound the clock. Quick releases at both waiting doors let Theo retry in place. A completed wait survived reversing a flight and choosing the wrong door. Holding through the interrupted steps opened the exit. R restored the dormitory and cleared the waits. See [manual checks](Testing.md#roll-call-playthrough).
- **Presentation.** Checked the side view and the orbit view at the entrance. The lower landing is dark at wide framing. Recheck Theo’s silhouette there during the next lighting pass.
- **Result.** Compilation passed. The final Unity session reported zero console errors. Play Mode, automatic ticking and background running are off. No standalone rework build or full dormitory-to-tower run this milestone. The harness stays local.

## Next session

1. Confirm the Unity checkout, branch, local changes and tested gameplay revision. Preserve unrelated changes.
2. Review the [Drowned Stair concept](References/DrownedStair-Concept.png), [current tower](References/Clockwork.png) and [chosen sequence](GAME_DESIGN.md#chosen-continuation). Offer three options for new decisions and wait for the user's choice. Include pictures before new modeling decisions.
3. When authorized, connect the exit in [ClockworkLanding](../Assets/_Scripts/RollCall/ClockworkLanding.cs) through [PromisePassage](../Assets/_Scripts/RollCall/PromisePassage.cs). The tower’s Safe state currently finishes the chapter. Test the handoff from the second wait, including a wrong door, backtracking, orbit view and restart.
4. Keep the reflection clue legible at gameplay distance. Save the [cloakroom](References/Coat-Concept.png) for C3.3.

## Keeping these files current

Review all three guides at the beginning and end of each project task. Update the affected files with the work they describe. Leave unchanged facts alone.

| When something changes | What to update |
| --- | --- |
| Visual direction, model, material, animation, interface or camera | [ART_DIRECTION.md](ART_DIRECTION.md) with the approved reference, relevant constraints and a representative in-game comparison when available. |
| Story, puzzle, patrol, controls or progression | [GAME_DESIGN.md](GAME_DESIGN.md) with the chosen behavior. Keep ideas, approvals and implemented behavior distinct. |
| Progress, testing, regressions, blocker or next step | This file with the playable endpoint, last verified gameplay revision, test starting point, results, outstanding risks and next task. Replace stale information. |
| Runtime ownership or verification steps | [Architecture.md](Architecture.md) and [Testing.md](Testing.md) as applicable. |

Before a major push, check the links, images and claims against the scene, source and actual test results. Keep the gameplay revision pinned to the tested code. Record a new hash after the gameplay commit exists, or label uncommitted changes as pending. A documentation-only commit leaves that baseline intact. Never present a concept as a screenshot or an Editor check as a player build.
