# Milestone 3: helpers

## What's new

- **Helper hut** on the west side of the camp, with two pads next to it:
  - **Helper** (hire): 100, 220, 484, 1065 coins, up to 4 helpers. Each one walks out of the hut when hired.
  - **Helper Bag**: how much each helper carries, 4 at first, +2 per level (5 levels, from 60 coins).
- **What a helper does**, on its own, forever:
  1. Picks the nearest tree or rock that no other helper is working on (it can use the Quarry and the Pine Grove once you've bought them).
  2. Walks there, through the fence openings, and steers around trees, rocks and buildings in the way.
  3. Gathers one item per hit, a bit slower than you (1.4× the hit time), until its bag is full or the tree is empty.
  4. Walks to the market and sells. The coins go to you.
- Helpers walk through you and through each other, so they never block you.
- Number of helpers and bag size are saved (they are upgrade levels). What a helper carries at the moment you close the game is not saved.

Tuning in `GameBalance.asset`: Helpers section (speed 3.2 m/s, hit slowdown 1.4) and the two new upgrades.

## Files

| Area | Files (under `Assets/TimberHaven/`) |
|------|-------|
| Helper behaviour | `Scripts/Helpers/Helper.cs` (state machine: choose, walk, gather, walk to market, sell) |
| Spawning | `Scripts/Helpers/HelperManager.cs` (helper count = "Helper" upgrade level) |
| Routes through openings | `Scripts/Helpers/RoutePlanner.cs` (pure), `Scripts/Helpers/Doorway.cs` |
| Changes | `ResourceNode` (claims so helpers don't share a tree), `SellZone.Sell()` (used by helpers), `GameBalance` (helper settings, `AddMissingDefaults`), `UpgradeIds` |
| Scene | `Editor/CampBuilder.cs`: hut, pads, helper template, doorways; player now starts at (0, -4) |
| Tests | `Tests/EditMode/RoutePlannerTests.cs` |

## Update an existing project

1. Pull the branch.
2. Run **Timber Haven > Build Camp Scene** again. Your `GameBalance.asset` keeps its values and gets the two new upgrades.

## Checklist to try in Unity

- [ ] The hut stands on the west side with the Helper and Helper Bag pads.
- [ ] Buying Helper 1: an orange-hatted stickman walks out and goes to the nearest tree.
- [ ] It gathers 4 logs, walks to the market, the logs fly to the counter and your coins go up.
- [ ] With 2 or more helpers, they work on different trees.
- [ ] After buying the Quarry or Pine Grove, helpers go through the opening (not into the fence) when those are the nearest free nodes.
- [ ] Helpers walk around the sawmill, hut and market counter instead of through them (they may brush past corners).
- [ ] Helper Bag upgrade makes them carry more.
- [ ] Stop and Play again: the same number of helpers comes back.

## Verified and not verified

- Verified in the cloud: everything compiles; the 20 earlier logic test cases still pass; the 5 route tests pass (run with a stand-in for Unity's Vector3, because Unity's own Vector3 can't load outside Unity).
- Not verified: nothing has run in Unity yet (Milestones 1 to 3). How well helpers steer around obstacles is the part most likely to need tuning after a first try: if one gets stuck, tell me where.

## Known limits

- Helpers don't use the sawmill yet; they only sell what they gather.
- No NavMesh: helpers steer with a simple look-ahead, which is fine in an open camp but not in a maze.
