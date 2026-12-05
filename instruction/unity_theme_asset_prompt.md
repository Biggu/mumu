# Unity puzzle game — reusable theme asset prompt

I'm making a 2D top-down puzzle game in Unity. Use this brief as the project specification. Follow the scope in **Current request** at the end. If I ask you to repeat or plan the task, reply in text and wait before creating assets.

## Art direction

- Create original **cartoon pixel art** with crisp, stepped pixel edges, bold dark outlines around trees and decorations, large simple color clusters, and a limited palette. Use soft upper-left lighting consistently across each theme.
- Use a **64 × 64 px gameplay grid**. View terrain tops, tree canopies, and decorations from straight overhead. A terrain sprite also shows one flat rectangular front face directly below the square top. Keep both faces the same width and aligned. Avoid isometric angles, visible side walls, gradients, and vector-style smoothing.
- Keep terrain patterns simpler than the decorations. Use restrained detail on the front faces and clean tile edges so large groups of tiles look cohesive. Avoid heavy perimeter outlines that form a visible grid.
- Keep backgrounds quiet. Use a flat themed surface with sparse, tiny marks and enough clear space for the game board. Keep trees, plants, props, and prominent textures off the background. If I provide a visual reference, use it for style and create original artwork.

## Filenames and sprite slots

Use a **six-digit, zero-padded theme ID** followed by an underscore and the slot, as in `000001_0.png`, `000001_1.png`, and `000001_bg.png`. A complete theme has **14 individual PNG files**.

| Slot | Purpose and artwork | Canvas |
|---|---|---|
| `_0` | **Untouched**, a walkable tile the player has yet to pass. Meadow uses bare warm dirt with a few embedded pebbles. Adapt the surface to other themes while keeping corners clean and free of grass or moss tufts. | 64 × 96 px |
| `_1` | **Touched**, a walkable tile the player has already passed. Give its top a clearly different color from `_0`, comparable to Meadow's warm brown dirt versus green grass. Keep it quiet enough for the path the game draws over it. Use the same front face as `_0`. | 64 × 96 px |
| `_2` | **Tree canopy 1**, foliage only. Sways in the shader. | 61–169 × 92–281 px |
| `_3` | **Tree canopy 2**, foliage only. Sways in the shader. | 67–169 × 92–281 px |
| `_4` | **Tree canopy 3**, foliage only. Sways in the shader. | 67–169 × 102–281 px |
| `_5` | **Tree canopy 4**, foliage only. Sways in the shader. | 61–169 × 92–281 px |
| `_6`–`_9` | **Four floor decorations**. They stay still and can be placed on obstructed tiles or the inner ring. Choose theme-appropriate rocks, flowers, mushrooms, shrubs, or small props. | 48–169 × 48–281 px |
| `_10` | **Water**, which cannot be tapped or entered. Use a bottom-aligned sprite whose surface and front seam read slightly lower than the neighboring terrain. | 64 × 96 px |
| `_11` | **Blocked ground**, the base under a decoration. Make it much darker than the untouched tile and give it a clearly different pattern, such as broad cracked stone. It must read as impassable beside `_0`. The game also applies a dark-gray tint. | 64 × 96 px |
| `_12` | **Bridge**, a walkable plank crossing over water. Match the land tile height and keep the crossing legible. | 64 × 96 px |
| `_bg` | **Animated background**, with four equal frames in a horizontal row. The underlying surface stays pixel-identical across frames. Animate only a few tiny sparkle dots. | 1024 × 256 px, four 256 × 256 px frames |

## Important generation rules

1. **Terrain geometry.** Standard terrain has a **64 × 64 px top face** over a **64 × 32 px front face**. Keep the front darker and low-detail, with subtle texture and sparse embedded marks where appropriate. The existing water convention uses **8 transparent rows at the top**, then a **64 px surface** and a **24 px front**. Keep the bottom of the water aligned with the bottom of neighboring tiles.
2. **Touched versus untouched.** Compare the two sprites side by side at game size. Pick a visibly different hue or color family, with a value difference where helpful. Keep touched surfaces distinct from water and blocked ground too. Apply this to every theme, including night themes. If I ask for a contrast-only patch, recolor only the touched top face where needed, preserving its pattern, exact front-face pixels, dimensions, and alpha.
3. **Trees.** All four tall slots are tree crowns, including in non-forest themes. Draw four distinct canopy silhouettes with transparent backgrounds. Use leafy or needle foliage as appropriate, with no visible trunks, bark, woody branches, or roots. I'll add a separate leafless tree sprite underneath later. A centered **128 × 128 px** canvas is a good default. These foliage sprites are used on the outer ring.
4. **Floor decorations.** A centered **64 × 64 px** transparent canvas is a good default. Keep the object compact, with room around the silhouette for placement. Match the trees' strong outlines and simplified shading.
5. **Night variants.** IDs `000020`–`000033` correspond to daytime IDs `000001`–`000014`, respectively. Keep the silhouettes and geometry recognizable and use cooler, darker night palettes. Check the terrain state colors after the night recolor so the gameplay distinctions remain clear.

## Theme IDs

| ID | Theme | ID | Theme |
|---|---|---|---|
| 000001 | meadow (そうげん) | 000020 | night meadow |
| 000002 | summer | 000021 | night summer |
| 000003 | winter | 000022 | night winter |
| 000004 | autumn | 000023 | night autumn |
| 000005 | spring | 000024 | night spring |
| 000006 | sakura | 000025 | night sakura |
| 000007 | desert | 000026 | night desert |
| 000008 | cake | 000027 | night cake |
| 000009 | pudding | 000028 | night pudding |
| 000010 | city | 000029 | night city |
| 000011 | village | 000030 | night village |
| 000012 | sea | 000031 | night sea |
| 000013 | ice | 000032 | night ice |
| 000014 | office | 000033 | night office |
| 000015 | space | | |
| 000016 | underwater | | |
| 000017 | moon_forest | | |
| 000018 | castle | | |
| 000019 | mountain | | |

## Export and delivery

- Export crisp **RGBA PNGs** with real alpha where needed. Avoid baked checkerboards, white halos, labels, watermarks, decorative borders, and unintended shadows outside the sprite. A sheet is fine during production. Export each slot as its own PNG, with `_bg` as the single four-frame strip.
- Deliver a ZIP containing the requested theme folders, named `theme_000001/`, `theme_000002/`, and so on. For a touched-only patch, place only each requested `{themeId}_1.png` inside its corresponding folder. Example: `theme_000001/000001_1.png`.
- Verify the exact file names, requested scope, dimensions, alpha, and ZIP integrity. Compare `_0`, `_1`, `_10`, and `_11` side by side at game size. Check the water inset and verify that each background has four separate frames with only the sparkle pixels changing.
- Unity import settings: **Sprite (2D and UI)**, **64 pixels per unit**, **Point** filtering, **no compression**, alpha enabled, and mipmaps disabled.
- **Do not show sample images or previews in the chat unless I ask.** For asset delivery, return the ZIP link and a brief summary.

If I attach the existing exports, use `000001_meadow_cartoon.zip`, `themes_000002-000005_cartoon.zip`, and `themes_000006-000033_cartoon.zip` as the base packs. Apply `themes_000001-000033_touched_patch.zip` over those packs for the latest touched tiles.

## Current request

[Replace this line with the themes, files, or changes you want the AI to work on.]
