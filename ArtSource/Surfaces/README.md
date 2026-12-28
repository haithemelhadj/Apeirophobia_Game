# Roll Call surface library

Start each new model with a material breakdown. Use the model's real scale, give distinct surfaces their own roughness and normal detail, and check the result under the dormitory's cold window light and warm lanterns. Match wear to use. Keep highlights on the cap hardware and fastenings small enough to preserve the silhouette.

## Shared maps

The four seamless 512 × 512 maps in `Assets/Art/Surfaces` are linear data with mipmaps and repeat wrapping. Red and green store tangent-space normal X and Y remapped to 0–1. Blue stores perceptual roughness. Alpha modulates the base colour around 0.5. In Unity derive smoothness as one minus blue. Keep sRGB and alpha transparency off. These packed maps require a shader that reads this layout.

| Map | Intended surface | Metallic |
| --- | --- | --- |
| Melton | Brushed coat wool and cap panels | 0 |
| RibKnit | Knitted scarf with raised ribs | 0 |
| Calfskin | Gloves, boots and leather tabs | 0 |
| Brass | Worn hardware with patchy tarnish | 1 |

Run `python ArtSource/Surfaces/build_surfaces.py` with NumPy and OpenCV to regenerate the four PNGs. This overwrites those four outputs. Add a new surface when the existing library does not fit a model.

## Theo

The editable source is `ArtSource/Theo/Theo_NightPorter.blend`. Use the existing Blender exporter in that folder. Append `-- --model-only` to the documented Blender invocation to keep the locomotion FBXs unchanged.

The Night Porter shader uses URP metallic lighting, a tunable window bounce and grazing wool sheen. It takes its base colour from linear vertex colours. UV0 carries detail coordinates in metres, with 3.5 repeats per metre by default. UV1 is named FinishAO in Blender. X holds a constant finish number per polygon and Y carries baked occlusion from 0 to 1. Preserve the second UV channel on import and calculate tangents. Keep finish boundaries split. Check these attributes on any new geometry before exporting.

| UV1.x | Finish |
| --- | --- |
| 0 | Melton |
| 1 | Calfskin |
| 2 | Brass |
| 3 | RibKnit |
| 4 | Hair |
| 5 | Eyes |
| 6 | Boot sole |
| 7 | Shadowed face |

The character shader supports scarf deformation through a renderer property block. The greatcoat uses five Blender shape keys driven by TheoGait. Keep their names Billow, Brake, SweepL, SweepR and KneeFold. Keep the trouser cuffs out of KneeFold. Inspect the hem while sneaking, during a reversal and after releasing sprint. Check the silhouette from both cameras and compare close and gameplay views for shimmering, clipping and excessive shine.