# Bigger map: Autumn Forest and Stone Cliffs

The map grows from 3 to 5 islands. Both new islands are bought with coins, like the quarry and the grove.

| Island | Where | Size | Unlock pad | Cost | Content |
|---|---|---|---|---|---|
| Autumn Forest | South of the camp, bridge at x -4..0 | 22 x 16 m (x -14..8, z -31..-15) | Camp, by the south gate (-2, -9.8) | 450 | 20 autumn trees, 8 logs each, regrow 14 s |
| Stone Cliffs | East of the quarry, bridge at z 0..4 | 18 x 20 m (x 34..52, z -8..12) | In the quarry, by its east gate (28.8, 2) | 700 | 8 big rocks, 5 stone each, regrow 16 s |

- Layout constants: `CampLayout.Forest`, `CampLayout.Cliffs`, `ForestOpeningX`, `CliffsOpeningZ` (tests check the gaps, openings and that no islands overlap).
- Unlock ids `autumn_forest` and `stone_cliffs` (stored in saves). Old saves get them through `GameBalance.AddMissingDefaults()` when the scene is rebuilt.
- Beginner guide: two more goals after the Pine Grove.
- Helpers: new doorways, so helpers can gather in both islands. The cliffs route goes through the quarry along z = 2.
- Decor: flowers, autumn trees, campfire, log stack, signposts, a bunny and a hog on the new islands; the decor islands in the sea are placed around the bigger map.
- Costs and yields are first guesses; change them in the GameBalance asset.

## Check in Unity (not done yet)

- [ ] Rebuild the scene (**Timber Haven > Build Camp Scene**); both new islands, bridges and gates appear.
- [ ] With enough coins, both pads open their island: gate and LOCKED sign go away, trees or rocks appear.
- [ ] You can walk over both bridges and can't fall into the water.
- [ ] Helpers reach the forest and the cliffs and come back to sell.
- [ ] The guide shows "Open the Autumn Forest" and then "Open the Stone Cliffs" after the Pine Grove.
