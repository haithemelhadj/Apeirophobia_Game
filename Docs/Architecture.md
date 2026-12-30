# Runtime map

## Roll Call

Open `Assets/_Scenes/Gameplay/RollCall.unity` directly. Its authored roots separate camera and lighting, Theo, the repeatable dormitory, puzzle objects and the library. During play, the two adjacent dormitory copies keep the doorways continuous. Answering roll call reveals the reading room in the next bay.

| Location | Contents |
| --- | --- |
| `Assets/_Scripts/RollCall` | RollCall coordinates TheoMotor, TheoCamera, TheoGait, TheoContact, PaperSignal and LibraryThreshold. ReadingRoom handles the two chairs, local sounds and lighting |
| `Assets/Art/RollCall` | Dormitory surfaces, daybreak and the Ward models, including the library and inspection lamp |
| `Assets/Character/NightPorter`, `Assets/Character/TheoLocomotion` | Theo and movement assets |
| `Assets/Audio/RollCall` | Chapter audio |
| `ArtSource/Dormitory` | Blender sources and export scripts outside Unity's import tree |
| `Assets/Legacy` | Original environment art, models, materials, timelines and UI |
| `Assets/_Scripts/Legacy` | Previously loose gameplay and menu scripts |
| `Assets/Settings/Rendering` | Render pipeline assets, renderer and volume profile |

### Demo flow and saving

[DemoMenu](../Assets/_Scripts/RollCall/DemoMenu.cs) owns title, play, pause, confirmations, settings, credits and the final roll call. [DemoMenuView](../Assets/_Scripts/RollCall/DemoMenuView.cs) draws them in the game view. The title frames the existing dormitory. Pause freezes scaled time and the audio listener, with menu sounds on an independent source. The keyboard and mouse share the same selection state. Reading a note takes priority over opening Pause.

The highest entrance reached is saved in `Apeirophobia.RollCall.v1.room` in PlayerPrefs. Keep the ten DemoRoom IDs stable. Volume, sensitivity and the standalone display preference have separate keys. RollCall.BeginAt resets the run, reconstructs the route up to the chosen room and positions Theo at its entrance. In-room catches still use each puzzle’s local retries.

The tower’s final Safe state starts a timed camera move, captions, two knocks and a look back. Play Again starts a fresh run. [DemoBuild](../Assets/_Scripts/Editor/DemoBuild.cs) builds just RollCall.unity for Windows x64 while preserving the graduation game’s scene list.

### Steady Follow

[TheoCamera](../Assets/_Scripts/RollCall/TheoCamera.cs) tracks a point in the room. The point moves only when Theo leaves a central zone in depth or along the corridor. A damped follower drives the camera from that point. Repeated doorways shift both points by the same offset. Retries and Continue reset them. The side lens stays at 31 degrees. Wider rooms change the camera distance along the route, with a matching adjustment to linear fog and far clipping. The tower uses a fixed view. Orbit, the menu and the ending release the extra fog distance.

### Prompts and notes

`SchoolHud` draws the worn 021 tag and its pencil marks from the puzzle state. The current interaction supplies a world position for the mark. `RollCall` projects it through the active camera and keeps contextual controls on the tag. The toy drawings follow the serialized order of the train, top and boat. The scene uses Koch Antiqua for Theo’s notes and Lumios Typewriter for the school records.

`FoldedLetter` caches the front and backlit artwork. During inspection, L toggles the lantern reveal on the trunk letter and Tab toggles clear text without moving the camera. Both styles respect the reveal. The library card and seating plan share the school stationery. The last slip uses a short handwritten insert while Theo keeps moving.

### The Lantern Keeper

`LibraryThreshold` owns one `Librarian` for the reading room. It listens to `TheoFoley.Planted` while roll call is complete and the book remains unread. The gait and runner surface affect hearing independently of audio volume. The sound of climbing the returns bin and the first impact of a thrown marble also attract attention. The Keeper pauses, walks toward the last sound, searches there and returns to his interrupted route. A direct sighting takes priority over a distraction.

In the reading room, the pendant marks the middle of the island. `LanternKeeper.Reachable` projects sounds, sightings and steps onto the rectangular patrol around it. `NextCorner` routes around the shorter end. Keep the patrol clearances in sync with the island colliders if the shelves move. In later rooms the Keeper uses separate lane limits. `LibraryRoutes.ShowPath` feeds the same player position to both shelf renderers. Their cutaway in Ward finishes affects only pixels between Theo and the camera.

The single point light follows the animated flame. Its 1.85 metre radius also bounds detection, subject to a clear line to Theo. Contact within 0.69 metres still matters, including beside the Keeper. Sustained exposure starts a brace followed by a burst of up to 1.27 seconds. The Keeper estimates direction from consecutive visible positions, with the lead limited to 0.58 metres. On losing sight he stops updating that estimate. After a burst or a missed grab he needs 1.85 seconds to recover. He investigates the last visible position and on alternate serious searches checks the nearest of two cover points. A marble search never triggers this extra check. The grab checks distance and cover again after its windup. The camera can fade the shelf without changing its collision. Exposure builds more slowly when crouched. Breaking sight reduces exposure. A catch resets the patrol and marble while the seating plan and book stay with Theo. Reading the right page ends the reading room patrol.

`LanternKeeper` follows the reading aisle between the returns cart and the end of the sorting desk. Its corridor limits and turning point are relative to the aisle centre. Recheck them when moving furniture. The animation mixer advances a cycle per 1.18 metres of patrol or 1.92 metres of pursuit and fires footsteps on half strides. The neck leads turns. At the table he counts the empty seats. On the way back he reaches to the low shelf. These gestures do not move puzzle objects. The Keeper shader uses a screen-space cutaway where he stands between the camera and Theo.

`KeeperFoley` has four channels for footfalls, keys, cloth and breath. The side camera sits far from Theo, so each channel uses horizontal camera-relative panning and gain based on Theo’s distance to the Keeper. Full gain applies inside 0.75 metres, fading to silence at 7.25 metres. The twelve mono effects in `Assets/Audio/RollCall/Keeper` come from original Sound recordings of bootfalls, brass keys with fabric movement and wordless breathing. The boots add wood resonance and a delayed sole contact.

`ArtSource/LanternKeeper` contains the packed Blender scene and the Blender 5 generator. Run the generator in a clean Blender session in a staging directory. The 30 fps FBX timeline contains Listen (0–90), Rounds (91–139), Pursue (140–170), Inspect (171–249), Seize (250–278), Hush (279–315), Attendance (316–424), Shelve (425–511), Spent (512–584), Brace (585–606) and Pivot (607–636). The scene clip order follows the Motion enum. Listen, Rounds, Pursue, Inspect and Pivot loop. Keep the Generic avatar and clip ranges when reimporting. Verify the material remaps for the LK_ slots, especially Wick. The grain map carries colour, the normal map adds surface detail, and the mask stores metal wear in red and smoothness in alpha.

### Library interactions

`LibraryThreshold` owns the book and gates the progression from the shelf to the table, chair 023 and the right page. `ReadingRoom` uses the original 1.33-second interval for its pair of knocks. `TheoContact.StartReach` invokes a callback at hand contact and can step Theo out of a recess before returning control. The reading sequence pauses outside the table area until Theo returns. The borrowing card is optional.

Run `ArtSource/Audio/reading_room.py` with Python, NumPy and SciPy to regenerate the draft and chair scrape. Run `ArtSource/Dormitory/keepsakes.py` in Blender 5 background mode to regenerate the enamel tags, bobbin and wax.

### Small treasures and night rounds

`DormitoryKeepsakes` places a wooden engine, a humming top and a sailboat in three parts of the dormitory. Each run shuffles the toys and chooses one of two spots by the first bed, one of two behind the bedside furniture and one of three by the foreground luggage. The toys use the room’s lighting. Theo must step off the runner to reach them. The placement stays fixed through patrol catches and doorway crossings. Each pickup uses the hand contact callback and recalls a different moment.

After the third pickup, `RollCall` prepares the original `WaitingChair` and doll in both adjoining rooms. The first bed stays in the current room until Theo walks through either doorway. `DormitoryKeepsakes.CrossThreshold` records this return independently of the memory timer and patrol resets. When Theo leaves to the left, the old bed stays visible behind him until it clears the camera frustum. Retracing that crossing while the bed is visible takes him back to the same room. The doorway copies of toys and supports have no active colliders or pickup logic. The key position comes from that chair’s collider. Reaching under the doll gives Theo the key. `TheoContact` checks for it before letting him unlock the trunk. Opening the drawer reveals the letter and lowers the bird.

`NightRounds` starts the inspection lamp after the first pickup. It stops when the drawer opens and resumes while Theo carries the bird. Getting caught sends him back to cover without losing his finds. The low route along the footboards and crouching protect him.

Offering the bird triggers one knock at bed 023. The moon bed stays silent until Theo crosses a doorway and enters the empty ward. A single knock from 021, a lit crescent and a movement of the mobile cue Theo to knock back. Silence follows before he can answer roll call. Neither returning to the doorway nor waiting at the old bed replays the knock.

### Book clasp and return carts

`LibraryRoutes` owns the lock, seating strip and two crossings. `LibraryThreshold` still owns the red book and reading-room story. While inspecting the plan or turning the wheels, input goes to the page and stops moving Theo. Opening the clasp resumes the original pickup animation. The carts use the same hand and climb animation as the dormitory trunk. The bridge clearance and Theo’s headroom check keep him crouched underneath. The cart and bridge in the second bay exchange positions during the fold. Foreground obstacles fade when they block the camera.

Regenerate the toys and key with `ArtSource/Dormitory/small_treasures.py`. The chair and doll still use the original NightWard mesh. Regenerate the carts and clasp from `ArtSource/Dormitory/night_rounds.py` with Blender 5 in background mode. Keep each cart’s width, clearance and landing distances in sync with the scene colliders.

### Closed stacks

`ClosedStacks` lives under the library in the Roll Call scene. The arch and repeat markers define one bay. Crossing the second marker moves Theo back by the distance between the two, retaining his speed, camera offset and overshoot. The reading room remains reachable. A shelf closes across the route while off camera. On the second visit, `KeeperRules` directs the same Keeper along a bounded track. The chair and drawer are repeatable distractions with shorter service times after reuse. Extinguishing the catalogue lamp calls him to roll the ladder. Ringing the service bell interrupts the repair when the ladder reaches its stop, exposing the shelf brake. Sneak away on the near side and release the brake at the back wall. The brake latches across captures. Stop, wait for the trailing footfall and look back to release the shelf. The last doors open onto the copy room.

The sound sources track actual distance travelled and time at rest. The second cadence has gaps and falls silent when Theo looks back. There is no pursuer model or pathfinding agent. The rear bookcase moves within its recess and the blocking case retracts before it pivots. Check these clearances when resizing the gallery.

Regenerate the doorway, staircase, window, enamel sign and lamp with `ArtSource/Dormitory/closed_stacks.py` in Blender 5 background mode. `ArtSource/Audio/stack_audio.py` creates the unseen follower’s heavy heels and the carriage sound with NumPy and SciPy.

### The copy room

`CopyRoom` listens for Theo’s last six footfalls past the double doors. It remembers the clips, pitches, levels and times, with no microphone input. When Theo stops at the middle window after at least two uncrouched steps in that phrase, the steps move through the three panes. The first audible walking or running contact draws the Keeper toward the first pane. Intervals are limited to 0.15–0.85 seconds. The shutter rises once the phrase has ended and the Keeper has moved past the middle pane. The second reading lamp comes on and one more footfall plays ahead. Both desks carry 021. Theo’s double stays unseen. Regenerate the cabinets, windows, lamps and number plates with `ArtSource/Dormitory/copy_room.py` in Blender 5.

### Counterweights

`CounterweightRoom` takes over at the doors beyond the two desks. Both stations have a moving treadle, a pilot light, a brass grille and a counterweight. Either station can be first. A reach makes the first knock on hand contact. The reply follows the reading room interval. As Theo leaves, the plate comes back up briefly before the listener takes over, using the last shoe sample and pitch from Theo’s approach. The other plate opens the door when both weights are down. The mechanism latches until restart, so Theo can leave his plate and backtrack safely.

The empty chair moves as a unit with the red scarf and the optional slip. Reading it is independent of progression. The room has no second actor. Regenerate the models with `ArtSource/Dormitory/counterweight.py` in Blender 5 background mode.

### The forbidden archive

`NightShift` assigns the same Lantern Keeper to the windows and then to the archive beyond the paired desks. The patrol is relative to each room. `Librarian` continues to handle hearing, visibility, close contact and pursuit. Disturbing the returns stand redirects his patrol. Theo can crouch behind him on the foreground side, then reach for the key while he sorts. Running can interrupt the routine.

Book and key transfers happen on reach contact. After 22 seconds with the key away from his belt, the Keeper resumes his rounds until the book is disturbed again. A catch before unlocking returns the key. An unlocked grille stays open. Returning the key and reading the register can happen in either order after unlocking. Both conditions unlock the passage at the archive doors.

### The Promise

`PromisePassage` owns the two leaf pairs beyond the register. The archive stop stays solid until the player has filed the register and returned the key. The fire door ahead uses F. `TheoContact.BraceDoor` follows its hinge and pins both hands. Releasing before the small footsteps pass lets it shut. Waiting through the two taps and the approaching shoes triggers a cloth sound and a scarf impulse. The player can then release F and run. The camera eases toward a rear angle while the original side controls stay fixed. The player can still toggle orbit. A catch in the first chase returns Theo beyond the fire door.

### The hallway and dining room

`RememberedHall` reveals individual prints, moves the scratched door and tips the floorboards in sequence. The falling floor has a separate retry by the scratched door. At the tables, running footsteps build noise. Quiet steps and standing still let it subside. The plate transfer, spare chair, spoon and mass chair movement lead to another pursuit. The service doors lead directly to the boiler house. The legacy Runner Scene still belongs to the original menu route.

The two materials using `Traces.shader` render the chalky soles and the shadow behind the window. The school furniture, doors and foley reuse existing project assets. The double remains unseen. The new service props use `ServingHatch.fbx`. `Scullery.shader` reads sRGB vertex paint and a metalness and smoothness pair from UV0. Values above one in the first channel mark lamps. `NightAir.shader` carries the animated steam and filters the fine streaks on the glass.

The editable meshes and background Blender 5 export script are under `ArtSource/ServingHatch`. The FBX uses local origins so each object can be placed separately. The eleven window bays have recessed panes and interrupted rails to prevent z-fighting. The archive keeps one active fanlight at the join. The falling span disables its projected light when the floor drops.

### The Banked Fire

The service doors open once the escape at the dining tables is complete. `BankedFire` owns a separate checkpoint beyond the gate. The red wheel releases the wagon brake. Docking the loaded wagon holds the bypass down so the same wheel can feed pressure to the gate. Partial pushes retain the cart position. The gate remains open on retries.

A second instance of the Lantern Keeper rig walks the rear service aisle. The three heat shields break his sight line when Theo crouches. Between them, a vent cycle briefly conceals movement and masks the footfalls from `TheoFoley.Planted`. An unmasked step directs an investigation to its source. Sustained exposure or loud running sends Theo back to the first shield. No recording or microphone input is involved.

`ArtSource/BankedFire` holds the Blender source, the Blender 5 export script and the generator for two original ambient loops. The unit-scale model uses the same painted metal and enamel shader as the serving hatch. The firebox uses its own UV finish code so its flicker stays independent of the lamps. The service doors open into the flooded intake.

### The Drowned Pump Room

After the last boiler plate, `PromisePassage` passes control to `DrownedPump`. The inlet wheel drains the pool. The paper bird drifts to the pinned float and returns when Theo releases it. Back at the wheel, filling the pool raises the float and the gate together. The ladder leads to a timed steam crossing and the door to the weight gallery.

The Keeper patrols the raised walkway using the elevated route in `LanternKeeper.ResetRoute`. In the shallows, `TheoFoley` foot contacts drive splashes and ripples. The pump's loud interval masks steps. Otherwise, walking and running draw the Keeper to the splash while crouched steps stay quiet. A catch returns Theo to the bank or the released float, preserving his progress.

`ArtSource/DrownedPump` contains the editable Blender file, export script and sound generator. `PumpWater` uses procedural window reflections and receives wake positions from Theo and the paper bird.

### The Empty Lift

`PromisePassage` activates `EmptyLift` when Theo reaches the end of the pump catwalk. The Keeper patrols behind the three iron screens. His facing, distance, Theo’s speed and whether Theo is crouched behind a screen determine detection. A catch returns Theo to the gallery threshold with his carried and deposited weights intact.

The brake controls one shared displacement. The two decks move in opposite directions and their heights always add up to 5.92 metres. The dial shows how far apart they are. Releasing the brake within 0.22 metres of mid-travel aligns the decks and sends the gangway forward. Missing that window rewinds the lift and preserves both weights. The ride uses authored movement while the deck colliders are disabled. Player control resumes when the surfaces are flush.

The satchel on the far car reveals the other bird. The gangway retracts and the car rises to a ladder. The upper landing opens onto the Listening Wall.

`ArtSource/EmptyLift` contains the Blender file and export script. The models share the scullery PBR shader. Corner colours supply the albedo and the first UV channel stores metallic and smoothness values. The bridge mesh faces the side camera. Its child collider must keep its long axis along world Z.

### The Listening Wall

`PromisePassage` transfers control from the lift to `ListeningWall` on the upper landing. The three horn indices follow the physical left-to-right layout. Each index selects the horn, its resonance source, the connected upper door, its lamp and the Keeper’s inspection target. Keep those arrays in the same order.

Refitting the sleeve sends the first pressure pulse to door 023. A knock elsewhere redirects the Keeper. His first inspection lasts up to 22 seconds including travel. Repeated use of one outlet subtracts three seconds per repeat down to 13 seconds. Running on the upper walkway breaks the distraction. A catch there keeps the repaired pipe and returns Theo to the foot of the stairs. The stair traversal switches collision between the gallery and the lower aisle.

The return valve enables the listening puzzle. The three replies follow the tap after 0.14, 0.74 and 1.33 seconds. The last interval matches the reading room. A bit mask tracks tested horns regardless of order. After all three, E repeats a test and F commits an answer. A wrong answer preserves the mask. The true reply fires at the start of the reach, before hand contact. The lit door at 023 hands off to the clock tower after Theo finishes the reach.

[ListeningWall.blend](../ArtSource/ListeningWall/ListeningWall.blend) and [listening_wall.py](../ArtSource/ListeningWall/listening_wall.py) contain the editable scene and mesh exporter. [pipe_ring.py](../ArtSource/ListeningWall/pipe_ring.py) synthesizes the copper resonance in BrassReturn.wav. The scene layers it over the existing knock sounds.

### The Clockwork Landing

[ClockworkLanding](../Assets/_Scripts/RollCall/ClockworkLanding.cs) takes control when the Listening Wall enters Safe. PromisePassage forwards input and fades and checks for the final Safe state. The tower stays inactive until the crossing. The side camera holds all four landings in one composition during play.

Floor indices run from zero at the bottom to three at the exit. Each landing owns its collisions, prints, door, light and spill. During traversal the motor follows the tread line with both sets of barriers off. Destination barriers activate as Theo steps off. Each new print is paired with a footstep. A completed wait advances the hands and the bird. A premature crossing reverses the hands and restores the checkpoint under a fade.

[Blender source](../ArtSource/ClockworkLanding/ClockworkLanding.blend) · [Exporter](../ArtSource/ClockworkLanding/clockwork.py) · [Threshold shader](../Assets/Art/RollCall/Ward/ClockThreshold.shader). The Blender script exports at local pivots before arranging the inspection scene. Preserve mesh names, Wear colours and Finish UVs for the Scullery material. The two threshold materials share a shader for the amber pane and the widening spill.

### Theo’s movement sounds

`Resources/TheoFoley.prefab` supplies both controllers with six shoe variations per gait, two coat sounds and handling cues. The shoe and coat samples in `Assets/Audio/RollCall/Theo` were edited from original Sound-generated Foley takes. Changing stance is silent. Fabric is reserved for climbing and squeezing. Tune the overall level on the prefab. In Roll Call, `TheoGait` checks foot plants against actual travel before wrapping the corridor. The runner softens the shoes. The original Rigidbody controller uses grounded horizontal travel and the configured speed for each gait. Each foot has its own voice so a pitch change leaves the previous step’s tail intact.

## Original scene flow

| Build index | Scene in Assets/_Scenes | Purpose |
| --- | --- | --- |
| 0 | Ui/MainMenu | Entry and return |
| 1 | Gameplay/Aziz Scene | Exploration and environmental interactions |
| 2 | Gameplay/Library | Stealth and traversal |
| 3 | Gameplay/Runner Scene | Timed entrance and boss pursuit |
| 4 | Ui/Credits | Team credits |
| 5 | Ui/settings | Legacy settings |

`Assets/_Scripts/Legacy/level2gate.cs` names Library directly. `Assets/_Scripts/Legacy/GoNextScene.cs` advances one build index on player contact. AnotherMainMenu is disabled. Check the active build profile when changing any transitions.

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
