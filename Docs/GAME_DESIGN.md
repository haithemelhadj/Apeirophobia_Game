# Apeirophobia · Game design

[Current state](CURRENT_STATE.md) · [Art direction](ART_DIRECTION.md) · [Play Mode checks](Testing.md)

**The central question is whether Theo kept his promise to wait for his friend.** The player should understand why that matters by playing the chapter, even if they have never seen the trailer.

## Story boundaries

The original graduation game explores a child's fractured memories under hypnosis. In the rework, Theo is 021. His missing friend is associated with 023. They planned to leave together. Theo remembers the promise, the things they shared and the feeling that he let go too soon.

Keep the friend's fate unresolved. Theo's recollection can be unreliable. The footsteps that resemble his own, the replies from 023 and the physical Lantern Keeper serve different purposes. The player can outsmart the Keeper. The source of the other footsteps remains open to interpretation.

| Motif | How the player discovers it |
| --- | --- |
| Two knocks | A call, a pause and a reply establish a familiar interval. Later a reply can arrive first. Timing carries meaning. |
| 021 and 023 | A bed, a card, a chair and a place setting give the numbers a personal history. The two desks both marked 021 deliberately break the pattern. |
| Paper birds | Theo offers one, follows one across the water and finds a pair at the lift. Keep the folds recognizable across rooms. |
| Holding a place | Set the missing plate, hold the fire door and wait for footsteps. Let the player feel the urge to leave early. |

## Design principles

1. **Give Theo a physical task.** Ask the player to use the depth of the room, move something, listen, climb or hide. Give each return trip a changed condition.
2. **Teach the rule through the room.** A mechanism should show its state. Give an important sound a visible consequence. The green dial sector, moving platforms and catch sound teach the same brake timing.
3. **Make danger readable.** Let the player see a patrol turn, hear an approaching boot or notice a pause in the machinery. Crouching helps. Cover, distance, timing and the room's rules decide safety.
4. **Make the familiar unreliable.** Establish a normal pattern before changing it. Allow silence after a discovery. Avoid narrating an answer the player can infer.
5. **Preserve earned progress.** Give each catch a clear retry point. Keep solved steps unless reversing a step is part of the puzzle. A full restart restores the whole chapter.

The usual loop is to notice a clue, test the room, make a route, take a risk and return to something that has changed. A memory should follow a meaningful action. Keep the player in control wherever possible.

## Chapter progression

| Place | Player action and story consequence |
| --- | --- |
| Dormitory | Search at different depths for the train, top and boat. Each recalls a memory. The next doorway reveals the original doll chair. Find the key, open and push the trunk, climb and offer the bird at 023. Cross once more for 021's knock and answer roll call alone. |
| Reading room | Choose either aisle around the central stacks. Lure the Keeper to one side with a marble or switch sides at an end. Fetch the seating plan, unlock the red book and carry it to the table for chair 023. The cart and crawl passage are optional. The two reading lights and the reply establish a pattern. |
| Shifting stacks and paired desks | Exploit the Keeper's routines. Hearing Theo's own steps replayed through the windows makes the apparent follower uncertain. The paired plates respond as if someone has stayed behind. |
| Forbidden archive | Distract the Keeper, borrow the key, unlock the grille, read the register and return the key. |
| The Promise and serving hatch | Hold the door for approaching footsteps. Follow the prints, sneak past the tables, retrieve the spare plate and set a place for 023. |
| A · The Banked Fire | Release the brake, push the coal cart into place and return to the valve. Cross behind shields while steam conceals movement. |
| B · The Drowned Pump Room | Drain the basin, follow the bird, release the float and wade back. Crouch or move under pump noise. Refill to raise the gate, climb and pass the steam jet. |
| C1 · The Empty Lift | Sneak between screens, deliver two weights and release the brake at alignment. Cross the bridge and open the satchel. Theo remembers, “We packed for two.” A knock answers from the other car. |
| C2 · The Listening Wall | Crawl under the service main, retrieve the sleeve and repair the connection. Draw the Keeper away, climb to open the return valve, then come back and compare the three replies. Answer the one that waits. The knock arrives before Theo touches the horn. |
| C3.1 · The Clockwork Landing | Wait for the unseen steps at the bottom door. The next trail doubles back. At the second right-hand door, wait through the two knocks and the silence that follows. The top door opens. |

## Demo ending

The Clockwork Landing closes the playable story. The player has kept Theo's promise by waiting. At the top door the clock stops, the camera approaches Theo, and the dormitory exchange returns in captions. “021?” “Present.” “023?” Two knocks come from beside him. Theo looks back. The screen fades before the player sees anyone else.

Leaving alone reverses the clock. A completed wait advances the minute hand by a third of a turn and moves the paper bird. Releasing early lets Theo retry in place. A wrong door preserves a completed wait.

Keep the identity of the person answering open. The demo stands on its own. Two concepts remain available for a possible Part 2.

- **The Drowned Stair** uses floodwater to reflect a lit door where the real landing is dark. The discrepancy suggests a route.
- **The Coat That Waited** recalls the dormitory with a wet coat, two hooks and a folded bird.

## Controls and feedback

| Input | Intent |
| --- | --- |
| WASD, Shift, C | Move in depth and along the route, run, crouch. Keep crouched footsteps quiet. There is no need for a separate crouch-start sound. |
| E | Reach, take, place or operate. Apply the change when the hand meets the object. |
| F | Contextual physical action such as pushing, bracing or easing the brake. Tap to toss a marble in the reading room or answer a chosen pipe after testing all three. |
| Space, Q | Climb at an eligible obstacle, look back. At the tower stairs use Space to ascend and E to descend. At a door hold F to wait or press E to enter. |
| N, L, Tab | Revisit the trunk letter, hold it to the lantern, or switch reading style. Outside a note, Tab switches camera. |
| Escape | Close an open document first. Otherwise pause and release the cursor. |
| R | Confirm a restart from the last saved entrance. |

Steady Follow is the default side view. Short turns, crouching and waiting keep the room still. Holding a door, sprinting and chases leave the lens and angle alone. Tab gives the player manual orbit control with a constant field of view.

The title and pause menus support mouse input, arrows or WASD, Enter and Escape. Continue loads the last saved entrance. Patrol catches can return Theo to a nearer place during play. New Game replaces the saved entrance after confirmation.

The tag shows the next available action and relevant items. Let footsteps follow gait and surface. Let the clock fade with distance. Keep mechanical cues distinct from the two knocks and allow a quiet interval for listening.

## Design decisions and portfolio evidence

For a new design decision, give three distinct options and wait for the user's choice. Include pictures before creating a new Blender model. Record the chosen direction here and label unresolved details. A proposal becomes playable only after implementation and verification.

The portfolio targets gameplay programmer and Unity developer roles. Show a mechanic, an edge case and the tested recovery. Good examples include footstep replay, the Keeper's response to cover and noise, and keeping Theo grounded on moving platforms. Credit the original team and distinguish the rework from the [original release](../README.md#my-contribution).
