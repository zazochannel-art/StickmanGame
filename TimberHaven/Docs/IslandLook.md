# Island look (after Milestone 4)

The camp now looks like the reference picture: cartoon grass islands with layered earth cliffs standing in turquoise water.

## What changed

- **Three islands.** The camp, the Stone Quarry and the grove are separate islands in the sea (water at y = -3.5, so the cliffs stand 3.5 m tall). The quarry moved 3 m east (x 15..31) and the grove 3 m north (z 15..29); positions are in `Scripts/Visuals/CampLayout` (inside `CampScenery.cs`).
- **Plank bridges with rope railings** cross the 3 m straits at the two fence openings. Each has a deck collider and an invisible wall on each side, so nobody falls into the water.
- **Island visuals** come from `Scripts/Visuals/StyleGeometry.cs` (shared style code, same as the Echo Run visual-style branch): rounded grass cap, layered pink-brown earth, white foam and grey rocks at the water line. The walkable ground is still a plain box collider whose top is at y = 0.
- **Post-and-rope fences** (`CampScenery.RopeFence`) instead of pickets. The colliders are unchanged.
- **Plank gates** in the openings until an area is bought.
- **Round green trees** in the camp and bigger ones on the grove island; **soft grey boulders** in the quarry. They still shake and shrink when gathered.
- **Decor** with no colliders: flowers and grass tufts along the fences, bushes in the corners, pebbles in the quarry, mushrooms and a log in the camp, yellow flags at the market, at the far end of each bridge and on the sawmill.
- **Around the camp**: 12 small tree islands, 3 floating islands, pale low-poly mountains, a procedural sky and fog (`Editor/IslandStyle.cs`). The old meadow and its decorations are gone.
- **Light and colour**: warm sun, soft blue ambient light, URP post-processing (neutral tonemapping, a little more saturation and contrast, faint bloom and vignette).
- **Buildings and pads made of wood** (`CampScenery`): the helper hut and the sawmill are log cabins with gable roofs (mossy green and red), the market is a plank stall with a red and white striped awning and crates, and every pad has a log frame with corner posts. Pads keep their colours (wood = upgrade, blue = unlock, sand = market). The old boxes stay only as invisible colliders.
- **Water**: lighter turquoise with a finer light cell pattern (repeats every 14 m).

All island scenery shares one material (a 32x32 palette texture), so it batches well on phones. Generated assets go to `Assets/TimberHaven/Generated/Style`.

## Update an existing project

1. Pull the branch.
2. Run **Timber Haven > Build Camp Scene** again. Saves stay valid: no ids changed.

## Checklist to try in Unity

- [ ] Scene builds with no Console errors; `Generated/Style` holds the palette, water texture, materials, sky and post-processing profile.
- [ ] Three grass islands with brown cliffs in blue water; nothing looks inside-out (missing faces).
- [ ] The water's light cell pattern drifts slowly in Play mode.
- [ ] You can walk across both bridges once the area is bought, and cannot fall off the bridge sides or walk off any island.
- [ ] Gates block the bridges until the area is bought, then disappear.
- [ ] Helpers still walk to the quarry and grove over the bridges and come back to sell.
- [ ] Market pile still lands on the counter top; the sawmill blade spins in front of the roof, not inside it.
- [ ] Trees and rocks still shake, shrink and regrow.
- [ ] The camera view on a phone shows grass, water and cliffs, with the sky only at the far edge.
- [ ] Frame rate on a mid-range Android phone stays smooth (look at shadows first if not).

## Verified and not verified

- Verified in the cloud: everything compiles. 22 logic tests, 5 route tests and 53 geometry tests (every scenery mesh is valid: index ranges, unit normals, nothing pokes outside its island; the fence stays on its line; the islands, gaps and bridge openings line up) pass outside Unity.
- The preview images are a browser render of the **same meshes**, exported from the real `StyleGeometry` code with the same seeds as the builder, plus a hand copy of the pads, buildings and stickmen. They are not Unity screenshots: Unity's lighting, shadows and post-processing will look a little different.
- Not verified: nothing has run in Unity yet (Milestones 1 to 4 and this change).
