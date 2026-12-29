# Apeirophobia · Current state

**Start here when resuming the rework.** Read [game design](GAME_DESIGN.md) and [art direction](ART_DIRECTION.md) before proposing changes. Use the [runtime map](Architecture.md) for implementation details and the [Play Mode checklist](Testing.md) for regression tests.

| Item | Baseline |
| --- | --- |
| Branch | `ReworkedApeirophobia` |
| Last verified gameplay revision | [23906f4 · The Listening Wall](https://github.com/haithemelhadj/Apeirophobia_Game/commit/23906f4e1bca037accd0fe032a84bea14790cb79) · 2026-12-29 |
| Editor | Unity 6000.3.24f1 · [version file](../ProjectSettings/ProjectVersion.txt) |
| Start | Open [RollCall.unity](../Assets/_Scenes/Gameplay/RollCall.unity) directly and press Play. The original menu and build order still select the graduation game. |
| Playable endpoint | Level 3, C2 · The Listening Wall. Go through the lit door marked 023 with E to reach the replay prompt. |
| Next approved direction | C3 · The Landing That Waited. The concept is approved. Gameplay is still to be built. |

## Where Theo is

Theo answered roll call alone, set a place for 023 and recovered the second folded bird in the Empty Lift. Beyond the lift, he repairs the speaking tubes and uses them to draw the Keeper away. One reply pauses like a person listening. When Theo answers, a knock comes back before he touches the horn. “I came back.” The friend remains unseen.

[![The three pipes and the Keeper in Unity Play Mode](References/ListeningWall.png)](References/ListeningWall.png)

## Most recent verification

- **Route.** The final Unity Play Mode run staged the story on the pump catwalk. Simulated keyboard input took Theo through the weight gallery, lift, bridge, satchel, ladder and the entire Listening Wall in one session.
- **Retries.** Holding the brake too long rewound the lift. Releasing in green allowed a crossing in both directions. The low pipe blocked upright movement. Theo crawled under it, brought the sleeve back and repaired the line. A noisy approach upstairs triggered a catch and returned him downstairs with the sleeve fitted.
- **Stealth.** Calling the same pipe twice shortened the distraction. Theo still had time to climb, sneak across and turn the valve. Preserve the sightlines to the gauge and the crawl route. Standing still to operate the wheel should be quiet.
- **Reply.** Tested all three pipes, a wrong answer, replay, the early knock, door 023 and R back to the dormitory. The wall returned to its dormant state with no replies recorded. Compilation passed and Unity reported zero console errors. Play Mode, background running and automatic ticking are off.
- **Limits.** No standalone rework build or dormitory-to-door run this milestone. The temporary input harness stays outside version control. See the [manual checks](Testing.md#roll-call-playthrough).

## Next session

1. Confirm the Unity checkout, branch, local changes and verified gameplay revision. Preserve unrelated work.
2. Compare [the landing concept](References/Landing-Concept.png) with [the current room](References/ListeningWall.png) and review the [chosen continuation](GAME_DESIGN.md#chosen-continuation). Offer three options for any new design decision and wait for the selection. Include pictures before modeling.
3. When authorized, inspect [PromisePassage](../Assets/_Scripts/RollCall/PromisePassage.cs), [ListeningWall](../Assets/_Scripts/RollCall/ListeningWall.cs) and [RollCall](../Assets/_Scripts/RollCall/RollCall.cs). The wall's Safe stage currently completes the chapter. Test the new handoff from below the pipes through door 023, including a catch, backtracking and R.
4. Keep the friend's presence indirect. Leave the final resolution open.

## Keeping these files current

Review all three guides at the beginning and end of each project task. Update the affected files with the work they describe. Leave unchanged facts alone.

| When something changes | What to update |
| --- | --- |
| Visual direction, model, material, animation, interface or camera | [ART_DIRECTION.md](ART_DIRECTION.md) with the approved reference, relevant constraints and a representative in-game comparison when available. |
| Story, puzzle, patrol, controls or progression | [GAME_DESIGN.md](GAME_DESIGN.md) with the chosen behavior. Keep ideas, approvals and implemented behavior distinct. |
| Progress, testing, regressions, blocker or next step | This file with the playable endpoint, last verified gameplay revision, test starting point, results, outstanding risks and next task. Replace stale information. |
| Runtime ownership or verification steps | [Architecture.md](Architecture.md) and [Testing.md](Testing.md) as applicable. |

Before a major push, check the links, images and claims against the scene, source and actual test results. Keep the gameplay revision pinned to the tested code. Record a new hash after the gameplay commit exists, or label uncommitted changes as pending. A documentation-only commit leaves that baseline intact. Never present a concept as a screenshot or an Editor check as a player build.
