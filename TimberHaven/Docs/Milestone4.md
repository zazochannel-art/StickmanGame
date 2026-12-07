# Milestone 4: look, sound and menus

## What's new

**Look**
- Low-poly, faceted shapes made in code (`Editor/MeshKit.cs`, saved under `Generated/Meshes`): lumpy autumn crowns with a second small crown, pines from three stacked 7-sided cones, rough rocks, 6-sided trunks.
- About 140 decorations on the meadow outside the fences: pines, round trees, bushes, flower patches, pebbles. Same layout every rebuild; no colliders.
- Slightly greener meadow; rounded HUD panels.

**Feedback**
- Particles (`Scripts/Fx/FxManager.cs`, one shared particle system): wood chips or stone dust on every hit (yours and the helpers'), a golden ring when an upgrade levels up, a ring plus burst where an area is bought.
- Coins fly from the market to the coin counter when items are sold (`Scripts/UI/CoinFlyFx.cs`).
- Sound effects (`Scripts/Audio/`): chop, stone clack, pick-up, coin, paying tick, level-up arpeggio, unlock chord, button click. They are **generated from maths at start-up** (`SfxSynth`), so there are no audio files yet; recorded sounds can replace any of them in the `Audio` object's Inspector (Overrides). Helpers are quieter the further away they are and silent past 10 m.
- All of this is driven from one place, `Scripts/Core/GameFeedback.cs`, which listens to game events.

**Menus**
- Title screen at launch: TIMBER HAVEN, PLAY, Settings. The game is paused behind it.
- Pause button (II) top-right opens Settings: Sound on/off (remembered), Reset progress (tap twice to confirm), Close.
- The red "Reset save" dev button is gone.

**Camera** (from the preview check): higher and wider so a tall phone shows more of the camp.

## Not included (on purpose, not faked)
- No music yet.
- No vibration: Unity's built-in Android vibrate is one long buzz with no strength control; doing it well needs a native plugin.
- No real art assets; everything is still made from code.

## Update an existing project

1. Pull the branch.
2. Run **Timber Haven > Build Camp Scene** again.

## Checklist to try in Unity

- [ ] Scene builds with no Console errors; `Generated/Meshes` gets the crown, cone, rock, bush and particle meshes.
- [ ] Trees and rocks look faceted (flat-shaded), not smooth spheres; nothing looks inside-out (missing faces).
- [ ] The meadow outside is dotted with trees, bushes and flowers, none inside the fences.
- [ ] Title screen shows on Play; PLAY starts the game; Settings opens and Close returns to the title.
- [ ] II button pauses with Settings; Sound OFF silences everything and stays off after restarting.
- [ ] Reset progress needs two taps and restarts with zero coins.
- [ ] Hitting a tree: chips fly and a chop sounds; rocks give grey dust and a clack.
- [ ] Selling: coins fly to the counter with a coin sound (not a wall of noise when selling fast).
- [ ] Paying on a pad ticks; levelling up plays the arpeggio with a golden ring; buying an area plays a chord with a burst.
- [ ] Phone (portrait): the camera shows a good part of the camp.

## Verified and not verified

- Verified in the cloud: everything compiles; 22 logic test cases pass (including the new sound tests: every sound is short, not silent, not clipping, same every time). The sounds were also written to WAV files so you can listen to them (`timber-haven-sounds.zip` in the project files).
- Preview images were made with a browser copy of the scene (same positions, sizes, colours, mesh kinds; decoration spots differ). They are not Unity screenshots.
- Not verified: nothing has run in Unity yet (Milestones 1 to 4). Things most likely to need a tweak: particle material (URP "Particles/Unlit" must show vertex colours), mesh face direction, sound volumes.
