# Milestone 1: core loop

## What it contains

| Area | Files |
|------|-------|
| Coins, upgrades, balance | `Scripts/Economy/` (`Wallet`, `UpgradeState`, `UpgradeDefinition`, `GameBalance`, `UpgradeIds`) |
| Saving | `Scripts/Save/` (JSON in PlayerPrefs, key `timberhaven.save.v1`), `Scripts/Core/GameManager.cs` |
| Player | `Scripts/Player/` (`PlayerMover`, `VirtualJoystick`, `CarryStack`, `PlayerHarvester`) |
| Items | `Scripts/Items/` (`StackItem` flight animation, `ItemPool`) |
| World | `Scripts/World/` (`ResourceNode`, `SellZone`, `UpgradePad`, `PlayerZone`) |
| Camera, HUD | `Scripts/CameraRig/CameraFollow.cs`, `Scripts/UI/` |
| Scene builder | `Editor/CampBuilder.cs` (menu **Timber Haven > Build Camp Scene**; was `Milestone1Builder` before Milestone 2) |
| Tests | `Tests/EditMode/` (wallet, upgrade costs and payments, save round-trip) |

All folders are under `Assets/TimberHaven/`.

### How the loop works

1. Walk next to a tree or rock: the stickman hits it automatically and the logs or stones fly onto the pile on his back.
2. The pile has a limit (Backpack upgrade). When full, the HUD shows **FULL** and gathering stops.
3. Walk onto the green **SELL** pad: items fly off one by one, each pays coins (wood 2, stone 5).
4. Stand on a dark upgrade pad: coins are paid in small chunks and the yellow bar fills. Leave any time; progress is kept.
   - **Backpack**: +4 items per level (8 to 40)
   - **Boots**: +0.5 m/s per level (4.5 to 7.5)
   - **Axe**: +1 item per hit (1 to 5)
5. Trees and rocks shrink to stumps when empty and grow back (9 s and 14 s).
6. Coins, upgrade levels, partial payments and the pile on your back are saved, about one second after each change and when the app is paused or closed.

All prices and values can be changed in `Assets/TimberHaven/Generated/GameBalance.asset`.

## Setup (once)

1. Unity Hub > New project > **Universal 3D** template, Unity **6.3 LTS**.
2. Create the project in the repository's `TimberHaven/` folder (project name `TimberHaven`, location = the repo folder), or create it anywhere and copy `TimberHaven/Assets/TimberHaven` into its `Assets` folder. Echo Run lives at the repository root and is a separate Unity project; don't open the root for Timber Haven.
3. Open the project. If Unity asks to enable the new Input System backends, click **Yes** (the template already uses it).
4. **Window > TextMeshPro > Import TMP Essential Resources** > Import.
5. Menu **Timber Haven > Build Camp Scene**. It creates `Assets/TimberHaven/Scenes/Camp.unity`, the materials and the balance asset, and adds the scene to Build Settings.
6. Press Play. In the Editor, move with WASD or arrow keys, or drag with the mouse to use the joystick.

To start over: **Settings > Reset progress** in the game (tap twice), or **Timber Haven > Reset Save Data**. (Milestone 1 had a red dev button for this; Milestone 4 replaced it.)

## Checklist to try in Unity

- [ ] The scene builds with no errors in the Console.
- [ ] WASD and mouse-drag joystick both move the stickman; he turns to face where he walks.
- [ ] Standing next to a tree: it shakes, logs fly onto the back pile, the tree shrinks to a stump after 4 logs and grows back.
- [ ] Rocks give stones, slower than trees. (Since Milestone 2 rocks are in the Stone Quarry, which you buy first.)
- [ ] The pile leans when walking and the HUD shows `count/capacity`, then `FULL` at 8.
- [ ] On the SELL pad items fly to the counter and coins go up (wood +2, stone +5).
- [ ] On an upgrade pad the yellow bar fills and coins go down; walking straight across does not spend coins.
- [ ] After buying Backpack 1 the limit becomes 12; Boots make you faster; Axe gives 2 items per hit.
- [ ] Stop Play and press Play again: coins, upgrades and the pile on your back are still there.
- [ ] **Window > General > Test Runner > EditMode > Run All**: all tests pass.
- [ ] Optional: build to an Android phone and check the joystick by touch.

## Verified and not verified

- Verified in the cloud: all scripts (runtime, editor, tests) compile against Unity engine/editor assemblies, Input System 1.11 and uGUI/TextMeshPro sources. 8 of the 9 EditMode tests were run outside Unity and pass (the 9th needs Unity to create a ScriptableObject).
- Not verified: nothing has been run inside Unity yet, so behaviour, feel, camera angle, sizes and the generated scene are untested. Shapes are placeholders.

## Known limits

- Placeholder art made from cubes, spheres and capsules; no sound yet (Milestone 4).
- UI text is in English.
- Resources and pads are found by distance, not physics triggers, which keeps setup simple; fine for a camp of this size.
