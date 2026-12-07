# 3D models (KayKit, CC0)

Timber Haven uses a few ready-made low-poly models next to its own generated meshes.

## Source and licence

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

The market stall, pad frames, fences, bridges, islands, flowers and the stickman are still generated in code.

## How it works

`Editor/ModelKit.cs` places a model:

1. Loads the FBX from `ThirdParty/KayKit/Models`.
2. Measures its bounds and scales it to the wanted height or width in metres.
3. Puts its bottom centre on the given point and turns it by the given yaw (the files face +Z; yaw 180 faces the camera).
4. Gives every part one shared material, `Generated/Style/M_KayKit.mat` (URP Lit with the pack's colour atlas).
5. Removes any colliders from the model. Gameplay colliders stay the hidden boxes the builder already made.

If a model file is missing, `ModelKit.Spawn` returns null and the builder uses the old generated mesh instead,
so **Timber Haven > Build Camp Scene** still works without the pack.

## Check in Unity (not done yet)

- [ ] Build the camp scene: no errors, the models show with their colours (not pink, not white).
- [ ] Trees, rocks, sawmill and hut have the right size and stand on the ground (not floating, not sunk).
- [ ] The sawmill front and the blade face the camera; the hut door faces the helper pads.
- [ ] Wood and stone items stack neatly in the backpack.
- [ ] If the FBX import scale looks wrong, nothing needs changing: the fit uses measured bounds.

Notes: the props have no colliders, so the player can walk through them. They are placed off the walking paths.
