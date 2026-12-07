# Milestone 2: new areas and the sawmill

## What's new

- **Bigger map.** The camp now has only autumn trees. Two fenced areas wait behind closed blue gates:
  - **Stone Quarry** (east), 80 coins: 6 rocks.
  - **Pine Grove** (north), 250 coins: 12 big pines, 6 logs each.
- **Sawmill**, 120 coins, built on a plot inside the camp:
  - Stand on **LOGS IN**: only logs are taken off your pile (stones and planks stay), up to 30 waiting.
  - The saw turns one log into one plank every 1.2 s, also while you are away, up to 30 planks.
  - Stand on **PLANKS** to load finished planks onto your back.
  - A plank sells for 6 coins, a log for 2, so the sawmill triples the value of wood.
- **Buying an area or building** works like upgrades: stand on the blue pad, coins go in chunks, the bar fills; partial payments are kept. When paid, the gate disappears, the content pops in, and the pad goes away.
- **Saving** now also keeps what's bought, partial payments toward it, and the sawmill's logs and planks. Milestone 1 saves still load.

Prices, sawmill speed and limits are in `GameBalance.asset` (Unlocks, Sawmill sections).

## Files

| Area | Files (under `Assets/TimberHaven/`) |
|------|-------|
| Bought-once logic | `Scripts/Economy/UnlockDefinition.cs`, `UnlockState.cs`, `ChunkPayment.cs` |
| Sawmill logic | `Scripts/Economy/ProcessorState.cs` (pure, tested) |
| Scene objects | `Scripts/World/UnlockPad.cs`, `PopIn.cs`, `Sawmill.cs`, `SawmillInput.cs`, `SawmillOutput.cs`, `Scripts/Items/ItemPile.cs` |
| Saving | `Scripts/Save/SaveData.cs` (version 2), `ISaveParticipant.cs`; `GameManager` and `CarryStack` updated |
| Scene builder | `Editor/CampBuilder.cs`, menu **Timber Haven > Build Camp Scene** (replaces the Milestone 1 menu) |
| Tests | `Tests/EditMode/UnlockAndSawmillTests.cs`, new cases in `SaveTests.cs` and `EconomyTests.cs` |

## Update an existing project

1. Pull the branch.
2. Nothing to do for `GameBalance.asset`: since Milestone 3 the builder adds missing upgrades and unlocks to an existing asset and keeps your values. (If plank price or sawmill numbers show 0, type them in: 6, 1.2, 30, 30.)
3. Run **Timber Haven > Build Camp Scene** again.
4. Optional: **Timber Haven > Reset Save Data** to start from zero coins.

## Checklist to try in Unity

- [ ] Scene builds with no Console errors; the quarry and grove are fenced, with blue gates and "LOCKED" written on them.
- [ ] Walking into a gate is blocked.
- [ ] Earn 80 coins from camp trees, stand on the Stone Quarry pad: bar fills, coins drop, then the gate vanishes and rocks pop in.
- [ ] Buy the Sawmill (120): the building appears with LOGS IN / PLANKS pads.
- [ ] With a mixed pile (logs and stones), LOGS IN takes only logs; the stones above drop down neatly.
- [ ] The saw spins while there are logs, planks pile up on the right, the label counts logs and planks.
- [ ] PLANKS loads planks onto the back until full; selling them gives 6 each.
- [ ] Buy the Pine Grove (250): gate opens, pines grow in one after another; a pine gives 6 logs.
- [ ] Leave halfway through paying, come back: progress is kept.
- [ ] Stop Play and Play again: bought areas stay open, the sawmill keeps its logs and planks.
- [ ] Test Runner, EditMode: all tests pass.

## Verified and not verified

- Verified in the cloud: everything compiles against Unity engine/editor assemblies, Input System 1.11 and uGUI/TextMeshPro sources. The 20 logic test cases that don't need Unity were run and pass (wallet, upgrades, unlocks, chunk payments, sawmill timing). Save tests and one balance test need Unity and were not run.
- Not verified: nothing has been run inside Unity yet (Milestone 1 included), so scene layout, the pop-in animation, the saw blade and pile looks are untested.

## Known limits

- The sawmill does not keep working while the app is closed (only while the game runs).
- Placeholder shapes; real art in Milestone 4.
