# Milestone 6: beginner guide

New players are shown what to do next, so the first minutes are never confusing.

## What's new

- **Objective line** in the HUD under the backpack count, e.g. "Buy a bigger backpack: 9 more coins", "Sell your load at the market", "Open the Stone Quarry: stand on the pad".
- **Bouncing yellow arrow** over where to go: the nearest tree or rock, the market, or the pad to pay on.
- **Small yellow arrow on the ground** beside the stickman pointing there (hidden when you are close).
- Goals, in order: bigger backpack → Stone Quarry → sawmill → first helper → Pine Grove. Goals already reached (old saves too) are skipped. After the last one the guide disappears for good.
- For the current goal: pay as soon as you have the coins; go and sell when the backpack is full or its load covers what is missing; otherwise gather.
- Code: `Scripts/Guide/GuidePlanner.cs` (pure rules, unit tested) and `Scripts/Guide/BeginnerGuide.cs` (plans 4 times a second, no allocations per frame). Arrow meshes are in `CampScenery` (palette material, no shadows).

## Update an existing project

1. Pull the branch.
2. Run **Timber Haven > Build Camp Scene** again.

## Checklist to try in Unity

- [ ] New game (Settings > Reset progress): the line says "Buy a bigger backpack: 15 more coins" and the arrow bounces over a tree.
- [ ] With a few logs on your back and enough value to reach 15 coins, the arrow moves to the market.
- [ ] With 15 coins, the arrow moves to the Backpack pad; after buying, the next goal is the Stone Quarry.
- [ ] The ground arrow points the right way while walking and hides near the target.
- [ ] After the Pine Grove is bought, the line and arrows are gone, also after restarting the game.
- [ ] The text fits on a narrow phone and is readable on grass.

## Verified and not verified

- Verified in the cloud: everything compiles. 28 logic tests (6 new guide tests), 5 route tests and 54 geometry tests pass outside Unity. One guide test (goal ids exist in the default balance) needs Unity to run.
- The preview image is a browser render with the same meshes; the objective text is drawn by the browser, not TextMeshPro.
- Not verified: nothing has run in Unity yet (Milestones 1 to 6).
