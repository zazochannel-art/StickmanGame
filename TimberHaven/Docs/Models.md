# 3D models (KayKit and Kenney, CC0)

Timber Haven uses ready-made low-poly models next to its own generated meshes. All of them are CC0.

## KayKit: source and licence

- Pack: **KayKit Medieval Hexagon Pack 1.0** by Kay Lousberg (www.kaylousberg.com)
- Downloaded from: https://github.com/KayKit-Game-Assets/KayKit-Medieval-Hexagon-Pack-1.0 (the `fbx(unity)` folder)
- Licence: **CC0 1.0** (public domain). Free for personal and commercial use, including Google Play.
  Credit is not required, but the README credits Kay Lousberg anyway.
- Files: `Assets/TimberHaven/ThirdParty/KayKit/` (`Models/*.fbx`, `Textures/hexagons_medieval.png`, `LICENSE.txt`).

Only the 15 models the game uses were copied, not the whole pack.

## Where each model is used

| Model | Used for | Size in the scene |
|---|---|---|
| tree_single_A | Camp trees (logs) | 3.4 to 3.9 m tall |
| tree_single_B | Pine grove trees | 4.3 to 4.9 m tall |
| rock_single_E, rock_single_C | Quarry boulders (stone) | 2.3 m wide |
| rock_single_A | Small rock next to each boulder | 0.8 m wide |
| building_lumbermill_yellow | Sawmill building (the spinning blade stays) | 3.2 m wide, front to the camera |
| building_home_A_yellow | Helper hut, door towards the helper pads | 2.6 m wide |
| resource_lumber | Wood item in the backpack and piles | 0.62 m wide |
| resource_stone | Stone item in the backpack | 0.27 m tall |
| barrel, crate_A_big, crate_B_small, sack, tent, wheelbarrow | Props around the market, sawmill and hut | 0.6 to 1.9 m |

## Kenney: source and licence

- Packs: **Survival Kit**, **Cube Pets** and **Nature Kit** by Kenney (www.kenney.nl)
- Downloaded from: https://github.com/shorepine/kenney (a mirror of the whole Kenney library as .glb files), `3d/survival`, `3d/cube-pets`, `3d/nature`
- Licence: **CC0 1.0** (see `ThirdParty/Kenney/LICENSE.txt`). Credit not required; the README credits Kenney.
- Converted from .glb to .obj (positions, UVs, normals) with a small script, because Unity does not import .glb without an extra package.
  The Nature Kit uses plain material colours instead of a texture, so those colours were baked into `Nature/Textures/palette.png`
  (one 8x8-pixel cell per colour) and the UVs point at the matching cell.
- Files: `Assets/TimberHaven/ThirdParty/Kenney/<Survival|CubePets|Nature>/Models/*.obj` and `Textures/`.

| Model | Used for |
|---|---|
| Survival: tool-axe, tool-axe-upgraded, tool-pickaxe, tool-pickaxe-upgraded | Tool in the stickman's hand: axe for trees, pickaxe for rocks, metal versions from Axe upgrade level 2 (`ToolLook`); helpers hold the axe |
| Survival: resource-planks | Plank item (sawmill output, backpack) |
| Survival: chest, campfire-pit, workbench, signpost, bucket | Props: by the hut, at the sawmill, by both gates |
| Nature: tree_oak_fall, tree_fat_fall, tree_default_fall | Autumn trees in island corners (look only, not gatherable) |
| Nature: log_stackLarge, stump_round, mushroom_redGroup | Props |
| Cube Pets: bunny, chick, beaver, deer, fox | Animals that hop around near their spot (`AnimalWander`), no gameplay effect |

The market stall, pad frames, fences, bridges, islands, flowers and the stickman are still generated in code.

## How it works

`Editor/ModelKit.cs` places a model. A plain name (`tree_single_A`) is a KayKit model; a path (`Kenney/Survival/tool-axe`) points at another pack.

1. Loads the .fbx or .obj from `ThirdParty/<pack>/Models`.
2. Measures its bounds and scales it to the wanted height or width in metres.
3. Puts its bottom centre on the given point and turns it by the given yaw (the files face +Z; yaw 180 faces the camera).
4. Gives every part one shared material per pack, `Generated/Style/M_<pack>.mat` (URP Lit with the pack's colour texture).
5. Removes any colliders from the model. Gameplay colliders stay the hidden boxes the builder already made.

If a model file is missing, `ModelKit.Spawn` returns null and the builder uses the old generated mesh instead,
so **Timber Haven > Build Camp Scene** still works without the pack.

## Check in Unity (not done yet)

- [ ] Build the camp scene: no errors, the models show with their colours (not pink, not white).
- [ ] Trees, rocks, sawmill and hut have the right size and stand on the ground (not floating, not sunk).
- [ ] The sawmill front and the blade face the camera; the hut door faces the helper pads.
- [ ] Wood and stone items stack neatly in the backpack.
- [ ] The axe sits in the hand with the head pointing down; it turns into a pickaxe at a rock and into the metal tools after Axe level 2.
- [ ] Animals hop around and stay on their island.
- [ ] The autumn trees and props don't block the paths (they have no colliders).
- [ ] If the FBX import scale looks wrong, nothing needs changing: the fit uses measured bounds.

Notes: the props have no colliders, so the player can walk through them. They are placed off the walking paths.
