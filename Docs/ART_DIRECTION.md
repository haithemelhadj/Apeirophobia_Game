# Apeirophobia · Art direction

[Current state](CURRENT_STATE.md) · [Game design](GAME_DESIGN.md) · [Runtime map](Architecture.md)

Theo should look small enough to disappear behind the furniture. Give the player enough light to see his hands, the object he wants and the risk of reaching it. Leave enough darkness to wonder who else is in the room.

## Visual anchors

The images below are existing project references. The painted concepts describe the intended composition. The Play Mode captures show what the player actually sees. Open the full image when judging proportions or lighting.

| Approved Empty Lift concept | Empty Lift in Unity |
| --- | --- |
| ![Two suspended cars over a flooded shaft](References/EmptyLift-Concept.png) | ![Both decks, the gauge and the brake in side view](References/EmptyLift.png) |

Preserve the height difference, the circle of the sheave, the empty space between the cars and the pool of light on the satchel. The Unity version adds a green brake sector, two load indicators and a retractable crossing so players can read the puzzle. Judge the composition with the HUD visible.

| Dormitory · Play Mode | Drowned Pump Room · Play Mode |
| --- | --- |
| ![Theo and the original doll chair in cold window light](References/Dormitory.png) | ![The Keeper on a catwalk above Theo in shallow water](References/PumpRoom.png) |

The dormitory sets the scale and the quiet. The pump room shows how to keep that feeling in a larger industrial space. Theo and the Keeper occupy different heights. The orange lantern, red wheel and pale bird have separate silhouettes.

## What carries across rooms

- **Theo.** Keep the navy cap and coat, pale hair, worn shoes and red scarf. The scarf should read against both cool shadows and warm machinery. Give stops, turns and reaches a shift of weight. Let fabric settle after his body. Use hesitation, a backward glance and flinching sparingly.
- **The Keeper.** Preserve the hunched mass, slow turns, audible weight and low lantern. Its flame carries a compact, round pool of light. The current reading room uses a 1.85 m radius. A camera cutaway must leave gameplay cover intact.
- **023.** Keep the friend unseen. A second place setting, a knock, a crease in a paper bird or a weight moving alone can carry a scene. Keep the unexplained double unseen as well.
- **Materials.** Start with worn dark wood, faded fabrics, glazed green tile, chipped enamel, iron, aged brass and damp paper. Put wear at handles, corners, feet and waterlines. Vary roughness by material. Preserve broad shapes at gameplay distance.
- **Light.** Use blue-green window light and cool haze for depth. Local amber light should have a visible source. Keep the window frames stable as the camera moves. Recess panes, avoid coplanar faces and check transparent effects from both views.
- **Composition.** Use foreground cover, a clear playable path and background depth. Make repeated furniture tell a story through placement and wear. The original doll and chair stay together. Cloth should rest on the bed and clear the frame.
- **Reference.** Use Little Nightmares as a reference for scale, restraint and animation timing. Keep the characters, spaces, props and story specific to Apeirophobia.

## Camera and interface

**Steady Follow** keeps the side camera still for small changes of direction and crouching. Hold a fixed lens and angle during play. Follow only beyond the central zone, with extra distance on the approach to tall puzzles. Keep the Keeper, clues and Theo readable together. Save the final camera move for after control ends. Keep the orbit view usable. Check both sides of a doorway, the foreground path and the view behind tall furniture. Stage changes outside the player's view. Test a quick reversal.

![Steady Follow during the dormitory run in Play Mode](References/SteadyRun.png)

The satchel is a useful framing test. Let Theo finish the reach, step aside and reveal both birds. Keep the route and carriers visible throughout. The [earlier close-up](References/TwoBirds.png) shows the detail of the birds. Keep the 021 school tag, pencil mark and contextual action legible without covering the clue. Personal writing uses Koch Antiqua. School records use Lumios Typewriter. Preserve the clear-text toggle and the lantern reveal.

The [original lift exit capture](References/LiftExit.png) records the lighting and scale before the landing opened into the Listening Wall.

## Reading room

| Foreground aisle | Rear aisle |
| --- | --- |
| [![Theo passing the Keeper on the near side of the island](References/CentralStacks.png)](References/CentralStacks.png) | [![Theo visible behind the shelves and the Keeper](References/RearAisle.png)](References/RearAisle.png) |

The central bookcases should hide Theo from the lantern while leaving the Keeper’s shoulders visible above the books. Keep both ends clear. When Theo is behind the island, reveal just his silhouette and a little floor around him. Both sections must behave as one continuous piece of cover. The cart and crawl passage sit off the main path at the book end.

## Empty Lift finishes

[![Theo behind the iron screens with the two weights and the brake dial visible in Play Mode](References/LiftFinishes.png)](References/LiftFinishes.png)

Keep the cool lights clear of the iron uprights. Warm light should pick up the oak grain on both weight stands, even as the Keeper walks away. The stands use [WeightShelf](../Assets/Art/RollCall/Ward/WeightShelf.mat) so their finish can be tuned independently of the rest of the woodwork.

The green enamel sits flat over a dark border. Its half-angle of 9.21° follows the brake tolerance of 0.22 m over 1.6 m of travel for a 67° needle sweep. If those values change, update the [dial source](../ArtSource/EmptyLift/empty_lift.py) and check both ends of the marking from the screens and the platform.

## The Listening Wall and the landing

| C2 · The Listening Wall | C3 · The Landing That Waited |
| --- | --- |
| ![Copper speaking tubes under three service doors](References/ListeningWall-Concept.png) | ![Repeated doors, impossible stairs and wet footprints](References/Landing-Concept.png) |

Both images above are approved concepts. The capture below shows C2 in Play Mode. Keep the gauge clear of the high railing, the low crawl path in front of the stairs and the door lamps visible above the horns. The Keeper crosses behind the balustrade. Look for the pale bird at Theo’s height.

![Listening Wall with the three horns and the Keeper in Unity](References/ListeningWall.png)

## The Landing That Waited

| C3.1 · Clockwork concept | Clockwork Landing in Unity Play Mode |
| --- | --- |
| ![Clock, stairs and the first door](References/Clockwork-Concept.png) | ![Clock and four doors in Unity](References/Clockwork.png) |

The wide camera shows the dial and stairs. Hold the composition while Theo braces either door. The flight runs behind Theo, leaving the wet soles visible in the wedge of light. The four dormitory clock sounds return at a lower pitch and quieten during the wait.

[Earlier framing of the second door](References/ClockDoor.png)

| C3.2 · Drowned Stair concept | C3.3 · Coat That Waited concept |
| --- | --- |
| ![The door reflected in black floodwater](References/DrownedStair-Concept.png) | ![A wet coat in the school cloakroom](References/Coat-Concept.png) |

These two images are reserved for a possible second part. Retain the cold rain light, amber door and unseen child across the sequence. Check [current state](CURRENT_STATE.md) before extending the scene.

## Demo menus and ending

![The live dormitory behind the title](References/DemoTitle.png)

Use the real dormitory, a slowly moving camera, the swaying paper birds, soft rain and the escapement. Keep the left side dark under Koch Antiqua lettering and the school typewriter labels. Check the folded bird divider and selection mark at multiple resolutions. The last roll call keeps the lens with Theo at the upper threshold. Let the second knock and his glance carry the reveal.

![Theo turns at the upper door in Play Mode](References/FinalRollCall.png)

## Making and reviewing a model

1. Find the approved picture. For a new model direction, present three visual options and wait for the user's choice. Reuse an approved choice while its scope still matches.
2. Use Blender MCP. Keep the editable source in [ArtSource](../ArtSource/) and the runtime export under [RollCall art](../Assets/Art/RollCall/). Check scale against Theo, moving pivots, normals, contact points and collision separately.
3. Use PBR materials appropriate to the model. The service rooms use [Scullery](../Assets/Art/RollCall/Ward/Scullery.shader) with sRGB corner colour, metallic in UV0.x and smoothness in UV0.y. Special values above one select emissive finishes. Preserve those channels on reimport. See [the Keeper material notes](Architecture.md#the-lantern-keeper) for his separate texture setup.
4. Compare the concept with Play Mode at the entrance, during interaction and after the room changes. Inspect silhouette, hand contact, feet, clipping, flicker, cover and the light source. Record meaningful differences and unresolved problems in [current state](CURRENT_STATE.md).
5. Update this guide when an approved visual rule or reference changes. Save selected captures under `Docs/References/` and label concepts and gameplay separately. Keep temporary exports and alternate takes out of Git.
