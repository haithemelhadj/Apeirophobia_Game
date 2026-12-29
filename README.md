# Apeirophobia

A dark-themed 3D puzzle platformer built in Unity. Explore fractured memories and symbolic spaces inside the mind of a child undergoing hypnosis. This team end-of-studies project combines atmosphere, exploration, stealth and surreal storytelling.

[Original graduation game on itch.io](https://kuruttakao.itch.io/apeirophobia) · [Portfolio case study](https://haithem-portfolio.vercel.app/projects/apeirophobia/)

![Apeirophobia demo title in Unity](Docs/References/DemoTitle.png)

## Play the rework

On `ReworkedApeirophobia`, open [RollCall.unity](Assets/_Scenes/Gameplay/RollCall.unity) in Unity 6000.3.24f1 and press Play. Choose **New Game** or **Continue** in the live dormitory. This standalone chapter follows Theo from the dormitory through the library to his final roll call. **Escape** opens the pause menu. Continue restores the last room entrance.

Use **Apeirophobia → Build Windows demo** to build `Builds/RollCall/Apeirophobia.exe`. Keep the entire output directory together. The original menu and build order still launch the graduation project.

Use **WASD** to walk, **Shift** to run, **C** to crouch and **E** to interact. Hold **F** to push the trunk and use **Space** to climb. In the reading room, tap **F** to toss a marble when the prompt appears. Wait for the Lantern Keeper to turn toward the impact. Hold **C** and slip under the sorting desk or behind the shelf. He can still see a crouching Theo in the open. When he inhales and lifts the lantern, get behind cover. A short rush leaves him winded. Listen for the exhale and watch for him to double back. After the arch repeats, use **E** to disturb the Keeper’s routines. Watch what he puts back and which job takes priority. In the frosted gallery, the windows remember Theo’s footsteps. Beyond the paired desks, look for a book the Keeper can’t leave out of place. Past the archive, hold **F** by the brass plate and wait for the footsteps. Follow the prints and stay quiet near the place settings. Beyond the serving hatch, use **E** on the red valve and hold **F** at the cart handle. Return to the wheel once the load is in place. Crouch under the main pipe, then use the heat shields and steam to slip past the Keeper.

At the intake, use **E** at the red wheel. Step toward the foreground with **S** to enter the lowered basin. Hold **C** to wade quietly or move when the pump is loud. Follow the paper bird. Once the gate rises, use **Space** at the ladder.

Beyond the pump room, crouch behind the iron screens and wait for the Keeper to turn away. Use **E** to carry each weight to the lift. Hold **F** by the brake and release when the needle enters the green band. Cross the bridge and check the satchel.

At the Listening Wall, follow the hiss. Hold **C** to pass under the low pipe, then **E** to take the missing sleeve and refit it. Use the speaking tubes to distract the Keeper. **Space** takes the stairs. Once the return valve is open, listen to each pipe. Use **E** to replay a knock and **F** to answer.

Beyond 023, follow the wet shoeprints. Hold **F** at a clock tower door to wait or use **E** to go through. At the stair edge use **Space** to ascend and **E** to descend.

**Q** looks back, **N** revisits the trunk letter, **Tab** switches camera and **R** asks before restarting the checkpoint. While reading, press **L** to lift or lower the trunk letter at the lantern, **Tab** to switch type and **E** to put the paper away. The pencil mark shows the active object. Bed tag 021 tracks the items Theo needs in the current puzzle.

## Continuing the rework

Start with [Current state](Docs/CURRENT_STATE.md) for the last verified gameplay revision and release checks. Read [Game design](Docs/GAME_DESIGN.md) for Theo’s story and mechanics, and [Art direction](Docs/ART_DIRECTION.md) for approved concepts and Unity captures. These guides contain story and puzzle spoilers.

Use the [project map](Docs/Architecture.md) and [Play Mode checklist](Docs/Testing.md) during development. Review the three guides at each milestone and [update them alongside the work](Docs/CURRENT_STATE.md#keeping-these-files-current).

## My contribution

I worked on game design and gameplay programming in a three-person academic team.

- Designed and built **the third level in full**, and maintained parts of the other levels.
- Implemented player movement and interactions, including buffered jumps, coyote time and variable jump height.
- Developed patrol, chase and search AI, enemy field-of-view feedback and boss chase behavior.
- Iterated on encounters, playtesting and gameplay fixes.

This is shared team work, not a solo game. Art, audio and other project systems include contributions from teammates and asset creators.

## About the game

Navigate dream-like environments filled with puzzles, platforming challenges and abstract representations of fear. The mood leans into psychological tension rather than jump scares, using lighting, space and sound to convey unease. Themes include trauma and recovery, memory and perception, and navigating fear through symbolism.

### Gameplay

- 3D platforming and environmental puzzles.
- Stealth encounters with readable enemy awareness.
- Narrative symbolism and surreal level transitions.
- A boss chase combining traversal and pursuit.

## Design and implementation

**Movement** uses a Rigidbody, camera-relative input, a ground check and separate states for jumping, crouching, pushing, hanging and climbing. The repository includes different generations of jump logic. The active controller does not implement every jump feature explored during development.

**Readable detection:** a raycast-based dynamic mesh visualizes enemy field of view. The raycast count does not automatically adapt to hardware performance.

**Level ownership:** I built level three and contributed maintenance elsewhere; the whole game was developed collaboratively.

## Trailer

[![Apeirophobia Trailer](https://img.youtube.com/vi/ot_q-WIebbc/0.jpg)](https://www.youtube.com/watch?v=ot_q-WIebbc)

## Open the Unity project

1. Clone this repository.
2. Use **Unity 6000.3.24f1** for this restored working copy. The pre-upgrade revision `3132609` used Unity 2022.3.18f1.
3. Add the repository root in Unity Hub and allow packages and assets to import.
4. Open `Assets/_Scenes/Ui/MainMenu.unity`, enter Play Mode and click Play. The public itch.io link above is the original release.
5. For optional local automation, run `unity status --project-path .` in the repository root. Unity Pipeline 1.2.0 is included in the package manifest.

`Assets/` contains the game content and scripts, `Packages/` records package dependencies, and `ProjectSettings/` contains the Unity project configuration. Preserve asset `.meta` files when moving or editing project content.

## Restoration

The original story, levels, controls and menus are available through the original scene flow.

- [Architecture and migration notes](Docs/Architecture.md)
- [How to verify the project](Docs/Testing.md)
- [Design review notes](Docs/Rework.md)

## Screenshots

![Apeirophobia level two](Level2.png)

![Apeirophobia level three](Level3.png)

![Another view of level three](Level31.png)

## Credits and license

The student team combined game design, Unity development, 3D art, sound and narrative work. See the repository contributors and in-project credits for attribution. The repository includes an MIT license; third-party assets may have their own terms.
