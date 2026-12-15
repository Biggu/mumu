# Shared character atlas kit

Use one `character_atlas.json` with any compatible character texture. The rig, atlas rectangles, pivots, draw order, and motion clips live in that JSON.

| ID | PNG | Use |
| --- | --- | --- |
| `c_000000` | `c_000000.png` | Blank construction template with circles, ovals, and simple limbs |
| `c_000001` | `c_000001.png` | Toothless retro pug |
| `c_000002` | `c_000002.png` | French bulldog |
| `c_000003` | `c_000003.png` | Grumpy kitten |
| `c_000004` | `c_000004.png` | Toy robot dog |

All five PNGs are transparent RGBA, 512 × 512, with 69 fixed regions. The draft colors identify roles: blue heads, green torsos, orange legs and paws, pink ears, purple tails, and translucent green seam fills. The same region ID can be referenced by more than one slot. A slot pivot is relative to the top-left of that region.

## Use the 512 × 512 kit

Use the compact JSON and compact textures together. The 69 rectangles were repacked and the artwork was resized to 45.70% of the old linear resolution. Pivots, bone offsets, and translation keyframes were converted to the new source-pixel units. Set the pixels-per-unit value to 117 (available as `coordinateSystem.suggestedPixelsPerUnit`) to preserve the earlier character size in your world. Use each slot's recorded scale to compensate for whole-pixel rounding in small atlas rectangles.

All idle directions now use a 2.4-second loop with visible breathing and head movement. The side and rear rigs add tail motion. The side rig adds an ear flick and the front rig adds a small paw tap. The right-side idle mirrors the left. The other clip timings and rotation keys carry over. Two optional side regions in the French bulldog atlas are transparent.

## Create another character PNG

1. Pick the next ID, for example `c_000005`. Start with `c_000000.png` for placement and `c_000001.png` for an example of how the layers overlap. Have `character_atlas.json` available for the exact pixel rectangles and pivot locations.
2. Work one view or a few parts at a time. Use the **level camera angle** associated with the part ID. Keep the same color palette, outline thickness, and proportions across the character. The side rig has separate ears. The front/rear pose heads carry their own ear artwork. Draw facial details in the corresponding head for the side and front views. Keep the rear head facing away.
3. Place each cutout on a blank transparent **512 × 512** canvas using its JSON `rect`. Keep the same orientation and align the connector to the existing slot pivot. Add enough fill around the connection for motion, with exterior outlines and clean attachment edges. For the seam-fill regions, use the neighboring torso color where a joint would otherwise open a gap. Keep all artwork inside its rectangle and leave the two-pixel gutters transparent.
4. Export as RGBA PNG named `c_000005.png`. For AI-generated art, crop and place each cutout yourself or use a packing script with the JSON coordinates. Image generation can shift cell boundaries even when the prompt gives exact dimensions. Use the manifest rectangles as the final placement authority.
5. Register the new ID and texture in your loader, or add `"c_000005": "c_000005.png"` to `compatibleAtlases`. Check the atlas dimensions and preview every facing and clip. Pay particular attention to floating limbs, joint seams, and artwork spilling into adjacent regions.

### Copyable prompt for generating artwork

Upload the template PNG, shared JSON, and any character reference you want the image tool to follow. Replace the bracketed description and choose the part IDs for this batch.

> Design a transparent 2D side-scroller cutout for [character description]. Use c_000000.png as the construction guide and character_atlas.json as the source of the region IDs and pivots. Create artwork for [list of part IDs] only. Match the required view: left side profile for side/, straight toward the viewer for front/, and straight away for rear/. Use a level camera and keep the same art style across all parts. Keep each cutout independent, with transparent space around it. Leave flat fill at joining edges so the parts can overlap without dark seams. Keep the required face and ear details in the head artwork unless the rig has a separate part for them. Provide clean cutouts in the requested order. I will position them in the fixed atlas rectangles with the JSON.

## Playback and Unity import

| View | Playback keys |
| --- | --- |
| Side left | `idle_left`, `walk_left`, `run_left` |
| Side right | `idle_right`, `walk_right`, `run_right` |
| Front | `idle_front`, `walk_front`, `run_front`, `sit_front`, `happy_front` |
| Rear | `idle_rear`, `walk_rear`, `run_rear`, `sit_rear`, `happy_rear` |

1. Resolve the image using `compatibleAtlases[characterId]` or pass the texture directly. `atlas.path` is the default texture. The manifest is a custom input to your Unity generator.
2. Resolve `playback[key].clip`, then the clip's `rig`. Build its bones in array order and attach the selected texture regions in `slotsBackToFront` order. Switching between front or rear poses may install a different rig. The side view uses one setup and the playback route mirrors the complete rig for the right side.
3. The atlas uses a top-left pixel origin. For a Unity sprite rectangle use `Rect(x, atlasHeight - y - height, width, height)`. For the normalized bottom-left pivot use `(pivotX / width, 1 - pivotY / height)`. Convert bone or slot positions to `(x / 117, -y / 117)` and clockwise angles to negative Unity angles. For a centered Spine region, use the pivot-to-center offset `(width / 2 - pivotX, height / 2 - pivotY)` before applying slot scale and rotation.
4. Position and rotation keys are deltas from setup, measured in seconds and interpolated linearly. Use zero delta for absent channels, wrap looping clips by their duration, and apply `flipX` above the complete rig. The loops are in place, so the game controller supplies world movement.
