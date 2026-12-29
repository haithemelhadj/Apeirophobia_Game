# Local verification

Run commands from the directory containing Assets, Packages and ProjectSettings. Open the project in its recorded Unity version first. The CLI must report this project as ready.

```powershell
unity status --project-path .
unity command console status
unity command script recompile
unity command script recompile_status
unity command console status
```

Wait for completed or up_to_date. Require compilationFailed false. Capture the initial cursor before Play Mode and use `unity command console get -- --since <cursor> --level error` to isolate new problems. A clean compile alone does not validate the scenes.

## Roll Call playthrough

1. Open `Assets/_Scenes/Gameplay/RollCall.unity`. Check both camera modes, and approach and leave the clock. Its ticks should fade with Theo’s distance.
2. Try opening the green trunk before taking the key. It must stay locked. Pick up the three toys in any order, listen for the patrol after the first pickup and read each memory. Check that getting caught or crossing a doorway preserves collected items and does not reshuffle the rest. Restart with R to test new placements.
   - Check the books, the recess behind the bedside furniture and the foreground luggage. Look from both directions. No dedicated toy lights should be visible. Move in depth with W/S. Check that E picks up the toy without triggering the luggage squeeze.
   - Stay beside the first bed through the end of the third memory. Confirm it stays there, even after a patrol catch. Walk through either doorway and check for a continuous camera move and the original chair and doll in place of the bed. Try the left exit and watch the right edge of the frame. An immediate reversal should return to the same visible bed. Once the old bed leaves view, double back and check that the chair remains. Reach under the doll and collect the brass key once.
   - Check the pencil mark at the target in both views. The tag should check off the matching toy on contact, then show the key. Confirm a restart clears the checks.
   - Unlock the trunk from the clasp side. Open the drawer. L should reveal the boarded window and knock instructions. Toggle Tab before and after lighting the paper. Ensure the camera stays put and clear text respects the reveal. Close with E, reopen with N, then close the note and drawer. Push the trunk under the bird, climb and offer it at 023.
   - Wait at least five seconds before leaving. Only 023 should knock. E at the moon bed should do nothing.
   - Cross either doorway. The empty room should have no extra toys, supports or chair lights. Check the second knock, lit crescent and moving mobile. Knock back at 021 and answer after the silence. One crossing is sufficient.
   - Repeat from the other direction and double back before answering. The moon knock should play once. Restart with R and check that the chair is hidden, the key is gone and the toys are back.
3. Check the optional borrowing card. Verify the overdue stamp sits on row 023 in both type styles. The book is locked. Approach the cart in the foreground and use Space, or move into the background and crouch under the shelf. Release C halfway through and check Theo stays low until clear. Check both camera views.
   - Watch one quiet round from the borrowing desk. He should stop at the chairs, turn back and straighten a book at the low shelf. Check that both routines can be interrupted. Compare his boot and key sounds from the desk and the aisle. Switching camera should preserve loudness at the same distance.
   - Trigger an alert in the open. Watch for the head tilt, lantern lift and brace before a short pursuit. Break sight behind a shelf and listen for the long exhale. The Keeper should stop while winded and check the last sighting before resuming his rounds. On alternate serious searches he should start away and check nearby cover. Verify the camera cutaway does not reveal Theo to him.
   - Compare running, walking and creeping on the same approach. Approach from behind the Keeper. He should turn toward a distant run before he hears a walk. Crouched steps should leave the patrol alone. Wait in direct light while crouched and verify it can catch Theo.
   - Press F before the returns bin. Watch where the marble lands. Confirm the Keeper pauses, walks toward the impact, searches, then resumes his patrol. Check the light forms a compact pool around the moving glass with no directional beam. Pressing F again during the cooldown should have no effect. Check both directions of travel.
   - Crouch under the sorting desk, release C and wait for a sweep. Check the near side of the freestanding shelf from both cameras. Theo should remain hidden when furniture blocks the light, even if the camera fades the shelf.
4. Sneak to the reading table and take the seating plan. Step into the beam at a distance. Check that the Keeper gives chase and that Theo can escape by breaking sight. Let him get close and stay through the grab to test the catch. Confirm the strip stays on Theo’s tag. Try Tab while using the clasp and check the selected wheel stays put. Cross back to the red book. Use A/D to choose a wheel and W/S to turn it. Try a wrong code, leave with Esc, then check that the digits persist. Enter 341 and press E to collect the book.
5. Cross again with the book. Run near the Keeper and check that he investigates. Check that a catch preserves the book, and that solid cover protects him. Check the Keeper, footsteps, lantern and marble prompt disappear after reading the right page. Restart to verify the patrol resets. The far doors should stay dark until the story is complete.
6. Open the book. Leave the reading area between knocks and return. Each knock should extinguish one candle, first 021 and then 023. Check that pressing E at the book cannot skip the reply.
7. Approach chair 023 and press E. Theo should knock, step away from the table corner and see the paper bird. Walk straight back to the book with A in side view. Read the right page.
8. Watch for the chair sliding back, the page turning and the light under the doors. Revisit the optional card and check that both entries now have a return date.
9. Approach the lit doors. After the panels slide apart, walk under the 023 sign. Pause in the moonlight and listen for one more step. Try moving slowly, sprinting and crouching.
10. Continue past the first staircase. Check the shelf sliding behind Theo and the lights going out. Cross the next arch, then the one beyond it. The third crossing should return Theo to the second bay. Check that the climb and crawl routes have swapped sides. Try the opposite crossing. Look up at the table and chairs.
   - On returning, wait for the Keeper to straighten the chair. Open the drawer or pull the chair away. He should come and put it back. Check that looking back alone cannot open the index.
   - Put out the lamp at 023 with E. Watch the ladder move. Without the bell, he should relight the lamp and roll the ladder back. Repeat and ring the bell at the arch. Stay crouched along the foreground until you reach the brake, cross to the back wall and stand to release it. The Keeper should wait at the bell for 21 seconds on the first call with the lamp out and at least 18 seconds on repeat calls.
   - Let the Keeper catch Theo before releasing the brake. Check that Theo returns to the repeated arch on the lamp side, the lamp is lit, the ladder covers the brake and the Keeper straightens the chair again. After releasing the brake, another catch must leave it released.
11. Walk into the blocking bookcase. After Theo stops and hears the other step, press Q or turn to look back. The bookcase should clear the aisle and rotate against the wall. Check the exit in both camera modes. The final sound should come from ahead.
12. Cross the double doors into the copy room. Crouch all the way to the second window and stop. The grille must stay closed. Walk several paces, then stop near that window on the foreground side and hold C. The glass should play back up to six actual steps. Look for the Keeper to turn around, investigate the first bay and knock twice. Try standing in his path on a separate attempt. A catch before the opening should clear the phrase and let Theo record another one.
13. Wait for the shutter to rise and the second lamp to turn on. Cross the grille and listen for one familiar shoe ahead. Check both 021 plates, both camera modes and the absence of a visible follower.
14. Go past the paired desks. Walk across both plates without interacting. The weights and lamps should respond individually and the door should remain closed.
15. Stand on either plate and press E. Listen for the reply. Leave the plate and check that it rises briefly, then settles back down. Step on the other plate to release the door. Repeat in the opposite order on a new run. Try leaving before the reply, returning to the first plate and switching camera views.
16. Beyond the gate, check that the lamp goes out behind Theo. The empty chair should slide out with the scarf and slip. Press E to read the slip or continue without reading.
17. Take the book by the archive entrance. Approach the cart standing and press Space to climb over. At the returns stand, press E, crouch and move toward the camera. Stay low until the Keeper bends over the book. Stand on the near side and release movement. Press E just as the key prompt appears. The automatic step to his belt should stay at walking speed and never trigger a running footfall. Walk to the lock at the back wall beneath the last lamp.
18. Unlock the grille and walk back to the Keeper on his near side. Slip the key back, read the register inside the archive and cross the threshold. Also try reading before returning the key. The exit requires both. On a separate attempt let the Keeper notice the missing key and disturb the book again. Verify that an opened grille stays open after a catch.
19. The archive doors should slide apart without fading. At the closing door, move to the brass plate on the back side and hold F. Release after one knock and try again. Hold through both knocks and the passing shoes, then release. Try the Tab camera in the corridor. Check the scarf, the heavy steps and the lights going dark behind Theo. Wait for a catch, then run to the footprints.
20. Check the glazing while moving past the windows in both camera modes. Look for flicker near the lower panels and duplicated ironwork at the archive. Follow the prints. Use Space to climb the trunks, then C to get under the shelf. Listen at the scratched door. Walk onto the boards slowly to test the reset and sprint across on the next try. The first safe floor should stop a return to the broken span. The window pattern should disappear from the gap.
21. Crawl under the table. Sprint past the place settings to test the noise retry. Sneak past 023 and climb the service cart. Take the spare plate from the far table with E. Check the wheeled trolley parks between the tables. Check for steam above the serving hatch and the blue rim on the carried plate. Return to 023, set the plate and pull out the chair with E. Watch Theo step aside. The spoon moves, the other chairs slide and a shadow rises behind the window. Check a capture during the escape preserves the completed dinner puzzle, then run through the service grille.
22. Escape past the service grille. The fire doors should part without a scene change. Look at the gauge, cart handprints and rail alignment in both views. Release the brake at the red wheel with E. Push from the left with F, pause and resume. Check the wheels stop, the cart stays where it was and the gate stays shut until the cart is docked and the red wheel is turned back.
23. Pass the cart on the foreground side and crouch beneath the hot pipe. Run across the exposed grates during a quiet interval. A catch should preserve the cart and gate. Hide low behind the metal plates and cross while steam is venting. Check for a single pair of knocks on entry. The service doors should open after the last plate.
24. Check that high water stops Theo. Drain the basin at the red wheel and step toward the foreground. Sprint through the shallows while the pump is quiet. A catch should return Theo to the bank without refilling the pool. Follow the bird while crouching, stand and release the float. Repeat the noise check on the return trip. Theo should return to the float with the pin still open.
25. Wade back quietly and refill the basin. Watch the float rise and the gate open. Climb the ladder with Space. Check that steam blocks the walkway, then cross during the pause. Listen for the answering knock and check for the replay card at the far exit.
26. Use R to restart. Check that the cart, service doors, gauge, grille, patrol, water level, float, gate and sound loops reset. No prints should remain. Check the archive is shut, the lamps are back on, the boards are level, the plate and chairs have returned and the service grille is down. The book should be back, the records grille closed and the new encounter prompts gone. Both new doors should close and the weights, lights and chair should reset. Check the grille is down and the second lamp dark. Confirm the doors are shut, ceiling furniture is hidden and the first carriage and lamps have reset. Check that the toys, patrol, strip, clasp and carts reset. Check that the library is hidden, both candles are reset and the card is overdue on the next visit. Check the Unity console for new errors.

## Regression checklist

| Surface | Expected behavior |
| --- | --- |
| Main menu | Observe the title video, click Play to load Aziz Scene and check the Settings return path. |
| Player | Move relative to the camera and jump from the ground. Record the behavior of early and late presses without assuming a grace window. |
| Interactions | Crouch under a low obstacle, push, release, collect and climb a ladder. Check exit states and animation. |
| Library | Compare a player behind a wall with one in front of it. The guard should lose sight, investigate, then resume patrol. |
| Chase | Allow the opening reveal. Move after control returns, get caught and retry twice. Check camera, speed, gravity and boss position. |
| Pause | Pause during movement, resume and return to menu. No actions should leak into a paused game. Start another chapter after death. |
| Progression | Complete all three levels in order, reach credits and return to the menu. |

## Movement sound checks

Walk, sprint, crouch and stop in Roll Call and the three original gameplay scenes. Use the original Shift and left Ctrl toggles in the older levels. Listen for short light footfalls, a quicker run and softer crouched steps. Check that standing, sliding against a barrier without travelling, changing rooms, jumping and climbing do not trigger walking sounds. Crouch and stand without moving. Neither action should trigger audio. Walk while crouched and check for quiet shoe contacts. Try the latch, drawer and climb in Roll Call.

## Windows build

Use the enabled scenes in ProjectSettings/EditorBuildSettings.asset. With the Windows target active run `unity command build run -- --confirm true --output-path Builds/Restored/Apeirophobia.exe`. Poll `unity command build status` until completed. Check the result, executable, data directory and player log. Test from a clean launch outside the editor before sharing. Keep build output local.

## Restoration check on Unity 6000.3.24f1

The restored Windows x64 build completed with zero errors and two CS0162 warnings. The local executable is `Builds/Restored/Apeirophobia.exe`. Keep its runtime folders and DLLs beside it. Unity Pipeline 1.2.0 connected to the editor. The player was built without the Pipeline runtime.

- **Editor** — MainMenu opened Settings and returned. The Play action loaded Aziz Scene. Library, Runner Scene and Credits were loaded directly for smoke testing. All three gameplay scenes had a grounded player, an active camera and a guard on the NavMesh. Runner Scene registered lvl3Entrance. Capture opened the loss menu and returning to MainMenu restored the time scale and cleared gameOver. No console errors occurred during this pass.
- **Standalone** — A 24-second local launch initialized graphics, input, physics and video, with no logged exceptions or errors. The process was closed after the check. The entire game was not played through.
- **Known warnings** — `PlayerMovementTest1.cs` has existing unconditional returns in CameraSystem and LedgeClimb. The controller was preserved. Windows video playback reported timestamp adjustment for the opening video and a possible color shift in the credits. Check video timing and color visually before a release.
- **Still unverified** — completing the puzzles and traversal in order, all checkpoint retries, the full escape, and the ending reached through natural play.
