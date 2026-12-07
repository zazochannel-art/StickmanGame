using System.Collections.Generic;
using System.IO;
using TimberHaven.CameraRig;
using TimberHaven.Audio;
using TimberHaven.Economy;
using TimberHaven.Fx;
using TimberHaven.Guide;
using TimberHaven.Helpers;
using TimberHaven.Items;
using TimberHaven.Player;
using TimberHaven.Save;
using TimberHaven.UI;
using TimberHaven.Visuals;
using TimberHaven.World;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TimberHaven.EditorTools
{
    /// <summary>
    /// Builds the camp scene from code: camp island with trees, market and upgrade pads; a stone quarry
    /// island, a sawmill and a grove island bought with coins; the stickman, camera, HUD and joystick.
    /// The island look (water, cliffs, rope fences, bridges) comes from <see cref="IslandStyle"/>.
    /// Re-run it after updating the code.
    /// </summary>
    public static class CampBuilder
    {
        private const string Root = "Assets/TimberHaven/Generated";
        private const string ScenePath = "Assets/TimberHaven/Scenes/Camp.unity";
        private const string BalancePath = Root + "/GameBalance.asset";

        private static readonly Dictionary<string, Material> s_materials = new Dictionary<string, Material>();
        /// <summary>The shared palette material of all island scenery (set at the start of each build).</summary>
        private static Material s_style;

        [MenuItem("Timber Haven/Build Camp Scene")]
        public static void BuildCampScene()
        {
            if (!CheckTextMeshPro()) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder(Root);
            EnsureFolder(Root + "/Materials");
            EnsureFolder("Assets/TimberHaven/Scenes");
            s_materials.Clear();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var balance = LoadOrCreateBalance();

            var style = IslandStyle.LoadOrCreateAssets();
            s_style = style.Style;
            ModelKit.Reset();
            var gm = new GameObject("GameManager").AddComponent<GameManager>();
            SetField(gm, "balance", balance);

            BuildItemPool();
            var cam = BuildCamera();
            IslandStyle.SetUpEnvironment(style, cam);
            var hud = BuildHud(out var joystick, out var coinText, out var coinPunch, out var stackText, out var coinIcon, out var settingsButton);
            var player = BuildPlayer(joystick, cam.transform);
            SetField(cam.GetComponent<CameraFollow>(), "target", player.transform);

            var counter = hud.AddComponent<CoinCounter>();
            SetField(counter, "text", coinText);
            SetField(counter, "punchTarget", coinPunch);
            var stackCounter = hud.AddComponent<StackCounter>();
            SetField(stackCounter, "stack", player);
            SetField(stackCounter, "text", stackText);

            // Flying coins sit on top of the HUD.
            var flyLayer = UiRect("CoinFly", hud.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var coinFly = flyLayer.gameObject.AddComponent<CoinFlyFx>();
            SetField(coinFly, "target", coinIcon);
            SetField(coinFly, "coinSprite", AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"));
            BuildMenus(settingsButton);

            // Sound, particles, and the glue that plays them on game events.
            new GameObject("Audio").AddComponent<AudioManager>();
            BuildFx();
            var feedback = new GameObject("GameFeedback").AddComponent<GameFeedback>();
            SetField(feedback, "player", player);
            SetField(feedback, "coinFly", coinFly);

            // ---- Islands, bridges and fences. Camp: x,z in [-12, 12]. The quarry island lies east of it and
            // the grove island north of it, each across a 3 m strait with a plank bridge (see CampLayout).
            var scenery = new GameObject("Scenery").transform;
            WalkableIsland(scenery, "CampIsland", CampLayout.Camp, 11);
            WalkableIsland(scenery, "QuarryIsland", CampLayout.Quarry, 23);
            WalkableIsland(scenery, "GroveIsland", CampLayout.Grove, 37);
            Bridge(scenery, "QuarryBridge", new Vector3(CampLayout.Camp.z, 0f, CampLayout.QuarryOpeningZ), true, 5);
            Bridge(scenery, "GroveBridge", new Vector3(CampLayout.GroveOpeningX, 0f, CampLayout.Camp.w), false, 6);
            // The bigger map: a forest island south of the camp and a cliffs island east of the quarry.
            WalkableIsland(scenery, "ForestIsland", CampLayout.Forest, 41);
            WalkableIsland(scenery, "CliffsIsland", CampLayout.Cliffs, 53);
            Bridge(scenery, "ForestBridge", new Vector3(CampLayout.ForestOpeningX, 0f, CampLayout.Forest.w), false, 7);
            Bridge(scenery, "CliffsBridge", new Vector3(CampLayout.Quarry.z, 0f, CampLayout.CliffsOpeningZ), true, 8);

            var fences = new GameObject("Fences").transform;
            // Camp, with an opening east (z 0..4) to the quarry, north (x 0..4) to the grove and south (x -4..0) to the forest.
            var camp = CampLayout.Camp;
            FenceLine(fences, camp, new Vector3(-12f, 0f, -12f), new Vector3(12f, 0f, -12f), new Vector2(8f, 12f));
            FenceLine(fences, camp, new Vector3(-12f, 0f, -12f), new Vector3(-12f, 0f, 12f));
            FenceLine(fences, camp, new Vector3(-12f, 0f, 12f), new Vector3(12f, 0f, 12f), new Vector2(12f, 16f));
            FenceLine(fences, camp, new Vector3(12f, 0f, -12f), new Vector3(12f, 0f, 12f), new Vector2(12f, 16f));
            // Quarry island (x 15..31, z -6..10), opening west at z 0..4.
            var q = CampLayout.Quarry;
            FenceLine(fences, q, new Vector3(q.x, 0f, q.y), new Vector3(q.z, 0f, q.y));
            FenceLine(fences, q, new Vector3(q.x, 0f, q.w), new Vector3(q.z, 0f, q.w));
            FenceLine(fences, q, new Vector3(q.z, 0f, q.y), new Vector3(q.z, 0f, q.w), new Vector2(6f, 10f));
            FenceLine(fences, q, new Vector3(q.x, 0f, q.y), new Vector3(q.x, 0f, q.w), new Vector2(0f - q.y, 4f - q.y));
            // Grove island (x -12..4, z 15..29), opening south at x 0..4.
            var g = CampLayout.Grove;
            FenceLine(fences, g, new Vector3(g.x, 0f, g.y), new Vector3(g.x, 0f, g.w));
            FenceLine(fences, g, new Vector3(g.z, 0f, g.y), new Vector3(g.z, 0f, g.w));
            FenceLine(fences, g, new Vector3(g.x, 0f, g.w), new Vector3(g.z, 0f, g.w));
            FenceLine(fences, g, new Vector3(g.x, 0f, g.y), new Vector3(g.z, 0f, g.y), new Vector2(0f - g.x, 4f - g.x));

            // Forest island (x -14..8, z -31..-15), opening north at x -4..0.
            var f = CampLayout.Forest;
            FenceLine(fences, f, new Vector3(f.x, 0f, f.y), new Vector3(f.z, 0f, f.y));
            FenceLine(fences, f, new Vector3(f.x, 0f, f.y), new Vector3(f.x, 0f, f.w));
            FenceLine(fences, f, new Vector3(f.z, 0f, f.y), new Vector3(f.z, 0f, f.w));
            FenceLine(fences, f, new Vector3(f.x, 0f, f.w), new Vector3(f.z, 0f, f.w), new Vector2(-4f - f.x, 0f - f.x));
            // Cliffs island (x 34..52, z -8..12), opening west at z 0..4.
            var c = CampLayout.Cliffs;
            FenceLine(fences, c, new Vector3(c.x, 0f, c.y), new Vector3(c.z, 0f, c.y));
            FenceLine(fences, c, new Vector3(c.x, 0f, c.w), new Vector3(c.z, 0f, c.w));
            FenceLine(fences, c, new Vector3(c.z, 0f, c.y), new Vector3(c.z, 0f, c.w));
            FenceLine(fences, c, new Vector3(c.x, 0f, c.y), new Vector3(c.x, 0f, c.w), new Vector2(0f - c.y, 4f - c.y));

            var eastGate = Gate("QuarryGate", new Vector3(11.6f, 0f, 2f), true);
            var southGate = Gate("ForestGate", new Vector3(CampLayout.ForestOpeningX, 0f, -11.6f), false);
            var cliffsGate = Gate("CliffsGate", new Vector3(q.z - 0.4f, 0f, CampLayout.CliffsOpeningZ), true);
            var forestSign = AreaSign("ForestSign", CampLayout.Center(f) + Vector3.up * 0.1f, cam.transform);
            var cliffsSign = AreaSign("CliffsSign", CampLayout.Center(c) + Vector3.up * 0.1f, cam.transform);
            var northGate = Gate("GroveGate", new Vector3(2f, 0f, 11.6f), false);
            var quarrySign = AreaSign("QuarrySign", CampLayout.Center(q) + Vector3.up * 0.1f, cam.transform);
            var groveSign = AreaSign("GroveSign", CampLayout.Center(g) + Vector3.up * 0.1f, cam.transform);

            // ---- Camp content (free from the start).
            // Spots the flowers and bushes keep away from: (x, z, radius).
            var keepClear = new List<Vector3>
            {
                new Vector3(-6f, -6.5f, 3f), new Vector3(2f, -8.5f, 1.8f), new Vector3(5.5f, -8.5f, 1.8f), new Vector3(9f, -8.5f, 1.8f),
                new Vector3(-6.1f, -2.5f, 1.8f), new Vector3(-2.6f, -2.5f, 1.8f), new Vector3(-9.6f, -2f, 2.2f),
                new Vector3(9.8f, 2f, 1.8f), new Vector3(5f, 5.5f, 4.2f), new Vector3(2f, 9.8f, 1.8f), new Vector3(0f, -4f, 1.5f),
                new Vector3(12f, 2f, 2.8f), new Vector3(15f, 2f, 2.8f), new Vector3(2f, 12f, 2.8f), new Vector3(2f, 15f, 2.8f),
                new Vector3(CampLayout.Center(q).x, CampLayout.Center(q).z, 2.5f), new Vector3(CampLayout.Center(g).x, CampLayout.Center(g).z, 2.5f),
                new Vector3(-2f, -9.8f, 1.8f), new Vector3(-2f, -12f, 2.8f), new Vector3(-2f, -15f, 2.8f), new Vector3(28.8f, 2f, 1.8f),
                new Vector3(31f, 2f, 2.8f), new Vector3(34f, 2f, 2.8f),
                new Vector3(CampLayout.Center(f).x, CampLayout.Center(f).z, 2.5f), new Vector3(CampLayout.Center(c).x, CampLayout.Center(c).z, 2.5f),
            };
            var campTrees = new GameObject("CampTrees").transform;
            int i = 0;
            for (float x = -9f; x <= -2.9f; x += 3f)
            for (float z = 2.5f; z <= 8.6f; z += 3f)
            {
                var at = new Vector3(x + (i % 2) * 0.6f, 0f, z);
                CampTree(campTrees, at, i++);
                keepClear.Add(new Vector3(at.x, at.z, 1.1f));
            }

            var market = BuildMarket(new Vector3(-6f, 0f, -7.5f), player, cam.transform);
            BuildUpgradePad(UpgradeIds.Capacity, new Vector3(2f, 0f, -8.5f), player, cam.transform);
            BuildUpgradePad(UpgradeIds.Speed, new Vector3(5.5f, 0f, -8.5f), player, cam.transform);
            BuildUpgradePad(UpgradeIds.Tool, new Vector3(9f, 0f, -8.5f), player, cam.transform);

            // ---- Things bought with coins. Their content starts inactive.
            var quarry = new GameObject("QuarryContent").transform;
            var rockSpots = new[]
            {
                new Vector3(19f, 0f, -2f), new Vector3(22.5f, 0f, 5f), new Vector3(26f, 0f, 0f),
                new Vector3(28f, 0f, 6f), new Vector3(20f, 0f, 6.5f), new Vector3(25.5f, 0f, -3.5f),
            };
            int r = 0;
            foreach (var p in rockSpots)
            {
                Rock(quarry, p, r++);
                keepClear.Add(new Vector3(p.x, p.z, 1.6f));
            }

            var grove = new GameObject("GroveContent").transform;
            for (float x = -9.5f; x <= 1.6f; x += 3.6f)
            for (float z = 18f; z <= 26.1f; z += 3.5f)
            {
                GroveTree(grove, new Vector3(x, 0f, z), i++);
                keepClear.Add(new Vector3(x, z, 1.4f));
            }

            var forest = new GameObject("ForestContent").transform;
            int ft = 0;
            for (float z = -18.5f; z >= -28.2f; z -= 3.2f)
            for (float x = -11f; x <= 5.1f; x += 4f)
            {
                var at = new Vector3(x + (ft / 5 % 2) * 1.2f, 0f, z);
                AutumnTree(forest, at, ft++);
                keepClear.Add(new Vector3(at.x, at.z, 1.5f));
            }

            var cliffs = new GameObject("CliffsContent").transform;
            var bigRockSpots = new[]
            {
                new Vector3(38f, 0f, -4f), new Vector3(43f, 0f, -5.5f), new Vector3(48.5f, 0f, -3f), new Vector3(37.5f, 0f, 5f),
                new Vector3(43f, 0f, 1f), new Vector3(48f, 0f, 5.5f), new Vector3(40.5f, 0f, 9.5f), new Vector3(46f, 0f, 9.8f),
            };
            int br = 0;
            foreach (var p in bigRockSpots)
            {
                BigRock(cliffs, p, br++);
                keepClear.Add(new Vector3(p.x, p.z, 2f));
            }

            var sawmill = BuildSawmill(new Vector3(5f, 0f, 5f), player, cam.transform);

            BuildUnlockPad(UnlockIds.Quarry, new Vector3(9.8f, 0f, 2f), player, cam.transform,
                new[] { quarry.gameObject }, new[] { eastGate, quarrySign });
            BuildUnlockPad(UnlockIds.Sawmill, new Vector3(5f, 0f, 4f), player, cam.transform,
                new[] { sawmill }, new GameObject[0]);
            BuildUnlockPad(UnlockIds.PineGrove, new Vector3(2f, 0f, 9.8f), player, cam.transform,
                new[] { grove.gameObject }, new[] { northGate, groveSign });
            BuildUnlockPad(UnlockIds.AutumnForest, new Vector3(CampLayout.ForestOpeningX, 0f, -9.8f), player, cam.transform,
                new[] { forest.gameObject }, new[] { southGate, forestSign });
            BuildUnlockPad(UnlockIds.StoneCliffs, new Vector3(q.z - 2.2f, 0f, CampLayout.CliffsOpeningZ), player, cam.transform,
                new[] { cliffs.gameObject }, new[] { cliffsGate, cliffsSign });

            // ---- Helpers: hut on the west side, hire and bag pads next to it, doorways for their routes.
            var doorways = new[]
            {
                BuildDoorway("QuarryDoorway", new Vector3(10.6f, 0f, 2f), new Vector3(q.x + 1.6f, 0f, 2f), new Vector2(q.x, q.y), new Vector2(q.z, q.w)),
                BuildDoorway("GroveDoorway", new Vector3(2f, 0f, 10.6f), new Vector3(2f, 0f, g.y + 1.6f), new Vector2(g.x, g.y), new Vector2(g.z, g.w)),
                BuildDoorway("ForestDoorway", new Vector3(CampLayout.ForestOpeningX, 0f, -10.6f), new Vector3(CampLayout.ForestOpeningX, 0f, f.w - 1.6f), new Vector2(f.x, f.y), new Vector2(f.z, f.w)),
                // The cliffs are reached through the quarry: the straight line along z = 2 passes both openings.
                BuildDoorway("CliffsDoorway", new Vector3(10.6f, 0f, CampLayout.CliffsOpeningZ), new Vector3(c.x + 1.6f, 0f, CampLayout.CliffsOpeningZ), new Vector2(c.x, c.y), new Vector2(c.z, c.w)),
            };
            BuildHelpers(new Vector3(-9.6f, 0f, -2f), market, doorways, player, cam.transform);
            BuildGuide(player, market, hud.transform);

            BuildProps(scenery, keepClear);
            BuildScenery(scenery, style, keepClear, sawmill.transform);

            quarry.gameObject.SetActive(false);
            grove.gameObject.SetActive(false);
            forest.gameObject.SetActive(false);
            cliffs.gameObject.SetActive(false);
            sawmill.SetActive(false);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuild(ScenePath);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = player.gameObject;
            Debug.Log("Timber Haven: Camp scene built at " + ScenePath + ". Press Play.");
        }

        [MenuItem("Timber Haven/Reset Save Data")]
        public static void ResetSave()
        {
            new PlayerPrefsSaveStore().Clear();
            Debug.Log("Timber Haven: save data deleted.");
        }

        // ---------------------------------------------------------------- world

        /// <summary>
        /// A walkable island: a 1 m thick box collider whose top is at y = 0, and the cartoon island visual
        /// (grass cap, earth cliff, foam and rocks at the water line) around it.
        /// </summary>
        private static void WalkableIsland(Transform parent, string name, Vector4 rect, int seed)
        {
            Vector2 size = CampLayout.Size(rect);
            var ground = new GameObject(name + "Ground").AddComponent<BoxCollider>();
            ground.transform.SetParent(parent, false);
            ground.transform.position = CampLayout.Center(rect) + Vector3.down * 0.5f;
            ground.size = new Vector3(size.x, 1f, size.y);
            ground.gameObject.isStatic = true;
            IslandStyle.Island(parent, name, rect, seed, s_style);
        }

        /// <summary>
        /// Plank bridge with rope railings across the strait, starting at the camp edge <paramref name="start"/>
        /// and running +X (<paramref name="alongX"/>) or +Z. Deck collider plus a wall on each side.
        /// </summary>
        private static void Bridge(Transform parent, string name, Vector3 start, bool alongX, int seed)
        {
            Vector3 dir = alongX ? Vector3.right : Vector3.forward;
            Vector3 side = alongX ? Vector3.forward : Vector3.right;
            float gap = CampLayout.BridgeGap, width = CampLayout.OpeningWidth;
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = start + dir * (gap * 0.5f);

            var deck = root.gameObject.AddComponent<BoxCollider>();
            deck.center = Vector3.down * 0.5f;
            deck.size = alongX ? new Vector3(gap + 0.6f, 1f, width) : new Vector3(width, 1f, gap + 0.6f);
            foreach (float s in new[] { -1f, 1f })
            {
                var wall = new GameObject("Railing").AddComponent<BoxCollider>();
                wall.transform.SetParent(root, false);
                wall.transform.localPosition = side * (s * (width * 0.5f + 0.15f)) + Vector3.up;
                wall.size = alongX ? new Vector3(gap + 0.6f, 2f, 0.3f) : new Vector3(0.3f, 2f, gap + 0.6f);
            }

            // The planks reach 0.5 m onto each island and sit a hair above the grass.
            float length = gap + 1f;
            var mesh = new MeshData();
            mesh.Append(StyleGeometry.RopeBridge(length, width, seed), Vector3.zero, alongX ? 90f : 0f, Vector3.one);
            IslandStyle.CreateMeshObject(root, "Planks", start - dir * 0.5f + Vector3.up * 0.04f, mesh, s_style, true, ShadowCastingMode.On);
        }

        /// <summary>
        /// A straight fence from a to b (along X or Z) on the edge of <paramref name="island"/>.
        /// <paramref name="gap"/> (x = from, y = to, measured from a) leaves an opening. Each solid part gets one
        /// box collider on the edge; the posts and ropes stand 0.4 m inside it, clear of the rounded corners.
        /// </summary>
        private static void FenceLine(Transform root, Vector4 island, Vector3 a, Vector3 b, Vector2? gap = null)
        {
            const float inset = 0.4f;
            float length = Vector3.Distance(a, b);
            Vector3 dir = (b - a).normalized;
            bool alongX = Mathf.Abs(dir.x) > 0.5f;

            var parts = new List<Vector2>();
            if (gap.HasValue)
            {
                if (gap.Value.x > 0f) parts.Add(new Vector2(0f, gap.Value.x));
                if (gap.Value.y < length) parts.Add(new Vector2(gap.Value.y, length));
            }
            else parts.Add(new Vector2(0f, length));

            Vector3 Inside(Vector3 p) => new Vector3(
                Mathf.Clamp(p.x, island.x + inset, island.z - inset), 0f, Mathf.Clamp(p.z, island.y + inset, island.w - inset));

            var mesh = new MeshData();
            foreach (var part in parts)
            {
                float len = part.y - part.x;
                Vector3 from = a + dir * part.x, to = a + dir * part.y;
                Vector3 mid = (from + to) * 0.5f;

                var wall = new GameObject("Wall").AddComponent<BoxCollider>();
                wall.transform.SetParent(root, false);
                wall.transform.position = mid + Vector3.up;
                wall.size = alongX ? new Vector3(len + 0.3f, 2f, 0.5f) : new Vector3(0.5f, 2f, len + 0.3f);
                wall.gameObject.isStatic = true;

                Vector3 v0 = Inside(from), v1 = Inside(to);
                mesh.Append(CampScenery.RopeFence(v0, v1, 2f, Mathf.RoundToInt(v0.x * 31f + v0.z * 17f)), Vector3.zero, 0f, Vector3.one);
            }
            IslandStyle.CreateMeshObject(root, "RopeFence", Vector3.zero, mesh, s_style, true, ShadowCastingMode.On);
        }

        /// <summary>A closed plank gate filling a 4 m opening; removed when the area behind it is bought.</summary>
        private static GameObject Gate(string name, Vector3 center, bool alongZ)
        {
            var gate = new GameObject(name);
            gate.transform.position = center;
            var col = gate.AddComponent<BoxCollider>();
            col.center = Vector3.up;
            col.size = alongZ ? new Vector3(0.5f, 2f, 4f) : new Vector3(4f, 2f, 0.5f);

            var mesh = new MeshData();
            mesh.Append(StyleGeometry.PlankDoor(3.8f, 1.5f, 0.22f, name.Length), Vector3.zero, alongZ ? 90f : 0f, Vector3.one);
            IslandStyle.CreateMeshObject(gate.transform, "PlankDoor", center + Vector3.up * 0.75f, mesh, s_style, false, ShadowCastingMode.On);
            return gate;
        }

        private static GameObject AreaSign(string name, Vector3 pos, Transform cam)
        {
            var root = new GameObject(name).transform;
            root.position = pos;
            var t = Label(root, "LOCKED", Vector3.zero, cam, 9f);
            t.color = new Color(1f, 1f, 1f, 0.75f);
            return root.gameObject;
        }

        /// <summary>Round cartoon tree in the camp: logs, quick to regrow.</summary>
        private static void CampTree(Transform parent, Vector3 pos, int index)
        {
            var visual = NodeRoot(parent, "Tree", pos, out var node, 0.3f);
            if (ModelKit.Spawn(visual, "tree_single_A", Vector3.zero, index * 47f, ModelKit.Fit.Height, 3.4f + (index % 3) * 0.25f) == null)
                NodeMesh(visual, "Tree", StyleGeometry.Tree(100 + index), 0.85f, index * 47f);
            SetNode(node, ResourceType.Wood, 4, 0.45f, 9f, 1.7f, 1.2f);
        }

        /// <summary>Big tree on the grove island: more logs per tree, slower to regrow.</summary>
        private static void GroveTree(Transform parent, Vector3 pos, int index)
        {
            var visual = NodeRoot(parent, "BigTree", pos, out var node, 0.35f);
            if (ModelKit.Spawn(visual, "tree_single_B", Vector3.zero, index * 61f, ModelKit.Fit.Height, 4.3f + (index % 3) * 0.3f) == null)
                NodeMesh(visual, "Tree", StyleGeometry.Tree(500 + index), 1.1f, index * 61f);
            SetNode(node, ResourceType.Wood, 6, 0.4f, 12f, 1.8f, 1.4f);
        }

        /// <summary>Autumn tree on the forest island: many logs per tree.</summary>
        private static void AutumnTree(Transform parent, Vector3 pos, int index)
        {
            var visual = NodeRoot(parent, "AutumnTree", pos, out var node, 0.35f);
            string[] models = { "Kenney/Nature/tree_oak_fall", "Kenney/Nature/tree_fat_fall", "Kenney/Nature/tree_default_fall" };
            if (ModelKit.Spawn(visual, models[index % 3], Vector3.zero, index * 71f, ModelKit.Fit.Height, 3.8f + (index % 4) * 0.25f) == null)
                NodeMesh(visual, "Tree", StyleGeometry.Tree(700 + index), 1.1f, index * 71f);
            SetNode(node, ResourceType.Wood, 8, 0.4f, 14f, 1.9f, 1.4f);
        }

        /// <summary>Big boulder on the cliffs island: more stone per rock, slower to come back.</summary>
        private static void BigRock(Transform parent, Vector3 pos, int index)
        {
            var visual = NodeRoot(parent, "BigRock", pos, out var node, 0.9f);
            if (ModelKit.Spawn(visual, index % 2 == 0 ? "rock_single_C" : "rock_single_E", Vector3.zero, index * 67f, ModelKit.Fit.Width, 3f) != null)
                ModelKit.Spawn(visual, "rock_single_A", new Vector3(1.5f, 0f, -0.8f), index * 29f, ModelKit.Fit.Width, 1f);
            else
            {
                var mesh = new MeshData();
                mesh.Append(StyleGeometry.Rock(800 + index), new Vector3(0f, 0.65f, 0f), 0f, new Vector3(1.4f, 1.3f, 1.2f));
                NodeMesh(visual, "Boulder", mesh, 1f, index * 67f);
            }
            SetNode(node, ResourceType.Stone, 5, 0.6f, 16f, 2.3f, 1f);
        }

        private static void Rock(Transform parent, Vector3 pos, int index)
        {
            var visual = NodeRoot(parent, "Rock", pos, out var node, 0.6f);
            string big = index % 2 == 0 ? "rock_single_E" : "rock_single_C";
            if (ModelKit.Spawn(visual, big, Vector3.zero, index * 53f, ModelKit.Fit.Width, 2.3f) != null)
            {
                ModelKit.Spawn(visual, "rock_single_A", new Vector3(1.1f, 0f, -0.6f), index * 31f, ModelKit.Fit.Width, 0.8f);
                SetNode(node, ResourceType.Stone, 3, 0.65f, 14f, 1.8f, 0.8f);
                return;
            }
            var mesh = new MeshData();
            mesh.Append(StyleGeometry.Rock(300 + index), new Vector3(0f, 0.45f, 0f), 0f, new Vector3(0.95f, 0.9f, 0.85f));
            mesh.Append(StyleGeometry.Rock(400 + index), new Vector3(0.75f, 0.18f, -0.45f), 30f, Vector3.one * 0.42f);
            NodeMesh(visual, "Boulder", mesh, 1f, index * 53f);
            SetNode(node, ResourceType.Stone, 3, 0.65f, 14f, 1.8f, 0.8f);
        }

        /// <summary>
        /// KayKit props (tent, barrels, crates, sacks, wheelbarrow) around the market, the sawmill and the hut.
        /// Look only: no colliders, placed off the walking paths. Skipped if the pack is missing.
        /// </summary>
        private static void BuildProps(Transform scenery, List<Vector3> keepClear)
        {
            var props = new GameObject("Props").transform;
            props.SetParent(scenery, false);
            void Prop(string model, float x, float z, float yaw, ModelKit.Fit fit, float size, float clear)
            {
                if (ModelKit.Spawn(props, model, new Vector3(x, 0f, z), yaw, fit, size, true) != null)
                    keepClear.Add(new Vector3(x, z, clear));
            }
            // Market at (-6, -7.5): goods stacked beside the stall.
            Prop("barrel", -8.4f, -9.2f, 0f, ModelKit.Fit.Height, 0.9f, 0.7f);
            Prop("barrel", -8.9f, -8.4f, 40f, ModelKit.Fit.Height, 0.9f, 0.7f);
            Prop("crate_A_big", -3.7f, -9.3f, 15f, ModelKit.Fit.Height, 0.9f, 0.8f);
            Prop("crate_B_small", -3.4f, -8.3f, -20f, ModelKit.Fit.Height, 0.6f, 0.6f);
            Prop("sack", -4.3f, -10.2f, 0f, ModelKit.Fit.Height, 0.6f, 0.5f);
            // Sawmill at (5, 5): a wheelbarrow and a crate behind the plank pile.
            Prop("wheelbarrow", 8.8f, 7.9f, -60f, ModelKit.Fit.Width, 1.5f, 1f);
            Prop("crate_B_small", 8.3f, 9.2f, 10f, ModelKit.Fit.Height, 0.6f, 0.6f);
            // Hut at (-9.6, -2): a tent and a barrel behind it, by the west shore.
            Prop("tent", -10.2f, -5.6f, 30f, ModelKit.Fit.Width, 1.9f, 1.3f);
            Prop("barrel", -11f, 0.4f, 0f, ModelKit.Fit.Height, 0.9f, 0.6f);

            // Kenney survival and nature kits.
            Prop("Kenney/Survival/chest", -8.6f, -6.1f, 90f, ModelKit.Fit.Width, 1f, 0.8f);
            Prop("Kenney/Survival/campfire-pit", -8.2f, -4.6f, 0f, ModelKit.Fit.Width, 1.1f, 0.8f);
            Prop("Kenney/Survival/workbench", 9.6f, 6.4f, -90f, ModelKit.Fit.Width, 1.5f, 1f);
            Prop("Kenney/Nature/log_stackLarge", 1.2f, 7f, 90f, ModelKit.Fit.Width, 1.8f, 1.1f);
            Prop("Kenney/Survival/signpost", 10.4f, -0.6f, -90f, ModelKit.Fit.Height, 1.5f, 0.5f);
            Prop("Kenney/Survival/signpost", 0.4f, 10.4f, 180f, ModelKit.Fit.Height, 1.5f, 0.5f);
            Prop("Kenney/Survival/bucket", -10.9f, -0.5f, 0f, ModelKit.Fit.Height, 0.45f, 0.4f);
            Prop("Kenney/Nature/stump_round", 6.2f, -4.8f, 0f, ModelKit.Fit.Width, 0.8f, 0.6f);
            Prop("Kenney/Nature/mushroom_redGroup", -11f, 10.6f, 0f, ModelKit.Fit.Width, 0.8f, 0.5f);
            // Autumn trees in the corners (look only; the gatherable trees stay the pines).
            Prop("Kenney/Nature/tree_oak_fall", -10.5f, 10f, 0f, ModelKit.Fit.Height, 3.6f, 1.4f);
            Prop("Kenney/Nature/tree_fat_fall", 10.4f, 10.3f, 40f, ModelKit.Fit.Height, 3.2f, 1.4f);
            Prop("Kenney/Nature/tree_default_fall", 10.6f, -5f, 80f, ModelKit.Fit.Height, 3.4f, 1.2f);
            Prop("Kenney/Nature/tree_oak_fall", 3f, 27.6f, 20f, ModelKit.Fit.Height, 3.8f, 1.4f);
            Prop("Kenney/Nature/tree_fat_fall", 29.5f, 8.5f, 0f, ModelKit.Fit.Height, 3.2f, 1.4f);
            Prop("Kenney/Nature/stump_round", 16.5f, 8.8f, 30f, ModelKit.Fit.Width, 0.8f, 0.6f);
            Prop("Kenney/Nature/mushroom_redGroup", -10.8f, 28f, 0f, ModelKit.Fit.Width, 0.8f, 0.5f);
            // Forest and cliffs islands.
            Prop("Kenney/Survival/campfire-pit", 6.5f, -17f, 0f, ModelKit.Fit.Width, 1.1f, 0.8f);
            Prop("Kenney/Nature/log_stack", 4.2f, -16.6f, 0f, ModelKit.Fit.Width, 1.3f, 0.9f);
            Prop("Kenney/Nature/mushroom_redGroup", -13f, -29.8f, 0f, ModelKit.Fit.Width, 0.8f, 0.5f);
            Prop("Kenney/Nature/stump_round", -12.8f, -16.4f, 0f, ModelKit.Fit.Width, 0.8f, 0.5f);
            Prop("Kenney/Survival/signpost", -4.4f, -16.4f, 0f, ModelKit.Fit.Height, 1.5f, 0.5f);
            Prop("Kenney/Survival/signpost", 35.4f, -0.6f, -90f, ModelKit.Fit.Height, 1.5f, 0.5f);
            Prop("Kenney/Nature/stump_round", 50.6f, -6.6f, 0f, ModelKit.Fit.Width, 0.9f, 0.6f);
            Prop("Kenney/Nature/tree_fat_fall", 50.5f, 10.5f, 0f, ModelKit.Fit.Height, 3.4f, 1.4f);
            Prop("crate_A_big", 35.5f, -6.5f, 20f, ModelKit.Fit.Height, 0.9f, 0.8f);

            // Animals that hop around (Kenney cube pets).
            Animal(props, "Kenney/CubePets/animal-bunny", 7.5f, -3f, 0.7f, 2.5f);
            Animal(props, "Kenney/CubePets/animal-chick", 3.9f, -10.6f, 0.5f, 1f);
            Animal(props, "Kenney/CubePets/animal-bunny", -9.5f, -17.2f, 0.7f, 1.5f);
            Animal(props, "Kenney/CubePets/animal-hog", 6f, -29f, 0.8f, 1.2f);
            Animal(props, "Kenney/CubePets/animal-beaver", 29f, -4.2f, 0.7f, 1.2f);
            Animal(props, "Kenney/CubePets/animal-deer", -6f, 27.5f, 1.1f, 1.5f);
            Animal(props, "Kenney/CubePets/animal-fox", 2.5f, 21.5f, 0.8f, 1.5f);
        }

        private static void Animal(Transform parent, string model, float x, float z, float height, float radius)
        {
            if (!ModelKit.Has(model)) return;
            var root = new GameObject(ModelKit.Name(model)).transform;
            root.SetParent(parent, false);
            root.position = new Vector3(x, 0f, z);
            root.rotation = Quaternion.Euler(0f, (x * 37f + z * 53f) % 360f, 0f);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root, false);
            ModelKit.Spawn(visual, model, Vector3.zero, 0f, ModelKit.Fit.Height, height);
            var wander = root.gameObject.AddComponent<AnimalWander>();
            SetField(wander, "visual", visual);
            SetField(wander, "radius", radius);
        }

        /// <summary>A palette-material mesh as a child of <paramref name="parent"/> (not static: pads and buildings get switched on and off).</summary>
        private static GameObject StyleMesh(Transform parent, string name, Vector3 localPos, MeshData mesh) =>
            IslandStyle.CreateMeshObject(parent, name, parent.TransformPoint(localPos), mesh, s_style, false, ShadowCastingMode.On);

        /// <summary>Shows a style mesh under a resource node's visual (which shakes and shrinks, so not static).</summary>
        private static void NodeMesh(Transform visual, string name, MeshData mesh, float scale, float yaw)
        {
            var go = IslandStyle.CreateMeshObject(visual, name, visual.position, mesh, s_style, false, ShadowCastingMode.On);
            go.transform.localScale = Vector3.one * scale;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>
        /// Flowers, grass tufts, bushes, pebbles, a mushroom, a log and yellow flags on the islands (no colliders),
        /// then the sea, scenery islands, floating islands and mountains around them, sky and post-processing.
        /// Same seed every time, so rebuilding gives the same layout.
        /// </summary>
        private static void BuildScenery(Transform scenery, IslandStyle.Assets style, List<Vector3> keepClear, Transform sawmill)
        {
            var rng = new System.Random(1234);
            Swatch[] heads = { Swatch.FlowerYellow, Swatch.FlowerPurple, Swatch.FlowerWhite };
            bool Clear(float x, float z)
            {
                foreach (var k in keepClear)
                    if ((x - k.x) * (x - k.x) + (z - k.y) * (z - k.y) < k.z * k.z) return false;
                return true;
            }

            foreach (var island in new[] { CampLayout.Camp, CampLayout.Quarry, CampLayout.Grove, CampLayout.Forest, CampLayout.Cliffs })
            {
                var mesh = new MeshData();
                Vector2 size = CampLayout.Size(island);
                // A strip of flowers just inside the fence, and a few in the open.
                int edge = Mathf.RoundToInt((size.x + size.y) * 2f / 1.6f), inner = Mathf.RoundToInt(size.x * size.y / 30f);
                for (int n = 0, tries = 0; n < edge + inner && tries < 2000; tries++)
                {
                    float x, z;
                    if (n < edge)
                    {
                        float d = StyleGeometry.Range(rng, 0.75f, 1.5f);
                        switch (rng.Next(4))
                        {
                            case 0: x = island.x + d; z = StyleGeometry.Range(rng, island.y + 0.8f, island.w - 0.8f); break;
                            case 1: x = island.z - d; z = StyleGeometry.Range(rng, island.y + 0.8f, island.w - 0.8f); break;
                            case 2: z = island.y + d; x = StyleGeometry.Range(rng, island.x + 0.8f, island.z - 0.8f); break;
                            default: z = island.w - d; x = StyleGeometry.Range(rng, island.x + 0.8f, island.z - 0.8f); break;
                        }
                    }
                    else
                    {
                        x = StyleGeometry.Range(rng, island.x + 2f, island.z - 2f);
                        z = StyleGeometry.Range(rng, island.y + 2f, island.w - 2f);
                    }
                    if (!Clear(x, z)) continue;
                    MeshData prop = rng.Next(3) == 0 ? StyleGeometry.GrassTuft(rng.Next()) : StyleGeometry.Flower(heads[rng.Next(heads.Length)]);
                    mesh.Append(prop, new Vector3(x, 0f, z), StyleGeometry.Range(rng, 0f, 360f), Vector3.one);
                    n++;
                }
                // Bushes in the corners.
                foreach (var corner in new[] { new Vector2(island.x + 1.4f, island.y + 1.4f), new Vector2(island.z - 1.4f, island.y + 1.4f),
                             new Vector2(island.x + 1.4f, island.w - 1.4f), new Vector2(island.z - 1.4f, island.w - 1.4f) })
                {
                    if (Clear(corner.x, corner.y))
                        mesh.Append(StyleGeometry.Bush(rng.Next()), new Vector3(corner.x, 0f, corner.y), StyleGeometry.Range(rng, 0f, 360f), Vector3.one);
                }
                IslandStyle.CreateMeshObject(scenery, "IslandDecor", Vector3.zero, mesh, s_style, true, ShadowCastingMode.On);
            }

            // Loose stones on the quarry island, a mushroom and a log in the camp.
            var props = new MeshData();
            for (int n = 0, tries = 0; n < 10 && tries < 300; tries++)
            {
                var qr = CampLayout.Quarry;
                float x = StyleGeometry.Range(rng, qr.x + 1.5f, qr.z - 1.5f), z = StyleGeometry.Range(rng, qr.y + 1.5f, qr.w - 1.5f);
                if (!Clear(x, z)) continue;
                props.Append(StyleGeometry.Rock(rng.Next()), new Vector3(x, 0.05f, z), StyleGeometry.Range(rng, 0f, 360f), Vector3.one * StyleGeometry.Range(rng, 0.18f, 0.3f));
                n++;
            }
            props.Append(StyleGeometry.Mushroom(), new Vector3(-10.4f, 0f, 10.4f), 20f, Vector3.one);
            props.Append(StyleGeometry.Mushroom(), new Vector3(-9.7f, 0f, 10.9f), 75f, Vector3.one * 0.6f);
            props.Append(StyleGeometry.Log(2.2f, 0.3f), new Vector3(8.5f, 0f, 10.6f), 8f, Vector3.one);
            // Yellow flags mark the market and the far ends of the bridges.
            props.Append(StyleGeometry.Flag(2.8f), new Vector3(-8.1f, 0f, -5.4f), 0f, Vector3.one);
            props.Append(StyleGeometry.Flag(2.6f), new Vector3(CampLayout.Quarry.x + 0.8f, 0f, -0.6f), 0f, Vector3.one);
            props.Append(StyleGeometry.Flag(2.6f), new Vector3(-0.6f, 0f, CampLayout.Grove.y + 0.8f), 0f, Vector3.one);
            IslandStyle.CreateMeshObject(scenery, "Props", Vector3.zero, props, s_style, true, ShadowCastingMode.On);

            // The sawmill's flag only shows once it is built.
            var flag = new MeshData();
            flag.Append(StyleGeometry.Flag(3f), Vector3.zero, 0f, Vector3.one);
            IslandStyle.CreateMeshObject(sawmill, "Flag", sawmill.position + new Vector3(-1.9f, 0f, 2.6f), flag, s_style, false, ShadowCastingMode.On);

            // The world around the camp.
            var world = new IslandStyle.Area { MinX = CampLayout.Forest.x, MinZ = CampLayout.Forest.y, MaxX = CampLayout.Cliffs.z, MaxZ = CampLayout.Grove.w };
            var islands = new List<Vector4> { CampLayout.Camp, CampLayout.Quarry, CampLayout.Grove, CampLayout.Forest, CampLayout.Cliffs };
            var middle = new Vector3((world.MinX + world.MaxX) * 0.5f, 0f, (world.MinZ + world.MaxZ) * 0.5f);
            IslandStyle.AddDecorIslands(scenery, world, islands, s_style, rng, count: 12, spread: 38f, clearance: 7f);
            IslandStyle.AddFloatingIslands(scenery, world, islands, s_style, rng, count: 3, spread: 34f, clearance: 14f);
            IslandStyle.AddMountains(scenery, middle, 150f, s_style, rng);
            IslandStyle.AddWater(scenery, middle, style.Water);
            IslandStyle.AddPostProcessing();
        }

        private static void BuildFx()
        {
            var go = new GameObject("Fx");
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 1f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.gravityModifier = 1.4f;
            main.maxParticles = 600;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            string path = Root + "/Materials/Particles.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = MeshKit.Blob("Particle", 1, 0f, 0);
            go.AddComponent<FxManager>();
        }

        private static Transform NodeRoot(Transform parent, string name, Vector3 pos, out ResourceNode node, float colliderRadius)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.radius = colliderRadius;
            col.height = 2f;
            col.center = Vector3.up;
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root, false);
            node = root.gameObject.AddComponent<ResourceNode>();
            SetField(node, "visual", visual);
            return visual;
        }

        private static void SetNode(ResourceNode node, ResourceType type, int yield, float hitInterval, float regrow, float radius, float dropHeight)
        {
            SetField(node, "type", type);
            SetField(node, "yield", yield);
            SetField(node, "hitInterval", hitInterval);
            SetField(node, "regrowSeconds", regrow);
            SetField(node, "interactRadius", radius);
            SetField(node, "dropHeight", dropHeight);
        }

        private static GameObject BuildSawmill(Vector3 at, CarryStack player, Transform cam)
        {
            var root = new GameObject("Sawmill").transform;
            root.position = at;
            var wood = Mat("Counter", new Color(0.71f, 0.53f, 0.35f));

            var building = new GameObject("Building").transform;
            building.SetParent(root, false);
            // Box collider only; the log cabin mesh is the look.
            Prim(PrimitiveType.Cube, "Base", building, new Vector3(0f, 0.6f, 1.2f), new Vector3(3f, 1.2f, 2f), wood).GetComponent<MeshRenderer>().enabled = false;
            // The KayKit lumber mill (front turned to the camera); the procedural log cabin if the pack is missing.
            if (ModelKit.Spawn(building, "building_lumbermill_yellow", new Vector3(0f, 0f, 1.3f), 180f, ModelKit.Fit.Width, 3.2f) == null)
                StyleMesh(building, "Cabin", new Vector3(0f, 0f, 1.2f), CampScenery.LogCabin(3f, 2f, 1.2f, 0.25f, false, Swatch.MushroomRed));
            // The pivot spins around its Z axis; the disc inside is tipped so it faces the camera.
            var bladePivot = new GameObject("BladePivot").transform;
            bladePivot.SetParent(building, false);
            bladePivot.localPosition = new Vector3(0f, 1.25f, -0.3f);
            var disc = Prim(PrimitiveType.Cylinder, "Blade", bladePivot, Vector3.zero, new Vector3(1.1f, 0.03f, 1.1f), Mat("Steel", new Color(0.8f, 0.82f, 0.86f)), false);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Prim(PrimitiveType.Cube, "Tooth", bladePivot, new Vector3(0f, 0.5f, -0.02f), new Vector3(0.12f, 0.15f, 0.05f), Mat("FenceDark", new Color(0.55f, 0.32f, 0.18f)), false);
            var machinePoint = new GameObject("MachinePoint").transform;
            machinePoint.SetParent(building, false);
            machinePoint.localPosition = new Vector3(1.2f, 1f, 0.2f);

            var inPile = new GameObject("LogPile").transform;
            inPile.SetParent(root, false);
            inPile.localPosition = new Vector3(-2.6f, 0.05f, 1.3f);
            var inPileC = inPile.gameObject.AddComponent<ItemPile>();
            var outPile = new GameObject("PlankPile").transform;
            outPile.SetParent(root, false);
            outPile.localPosition = new Vector3(2.6f, 0.05f, 1.3f);
            var outPileC = outPile.gameObject.AddComponent<ItemPile>();
            SetField(outPileC, "layerHeight", 0.16f);

            var mill = root.gameObject.AddComponent<Sawmill>();
            SetField(mill, "inputPile", inPileC);
            SetField(mill, "outputPile", outPileC);
            SetField(mill, "machinePoint", machinePoint);
            SetField(mill, "blade", bladePivot);
            SetField(mill, "label", Label(root, "Sawmill", new Vector3(0f, ModelKit.Has("building_lumbermill_yellow") ? 2.9f : 2.3f, 1.2f), cam, 4f));

            var inPad = new GameObject("LogsInPad").transform;
            inPad.SetParent(root, false);
            inPad.localPosition = new Vector3(-2.6f, 0f, -1f);
            Prim(PrimitiveType.Cube, "Pad", inPad, new Vector3(0f, 0.03f, 0f), new Vector3(2f, 0.06f, 2f), Mat("InPad", new Color(0.55f, 0.4f, 0.25f)), false);
            StyleMesh(inPad, "Frame", Vector3.zero, CampScenery.PadFrame(2f));
            Label(inPad, "LOGS IN", new Vector3(0f, 0.1f, -0.2f), cam, 3.5f);
            var input = inPad.gameObject.AddComponent<SawmillInput>();
            SetField(input, "sawmill", mill);
            SetField(input, "player", player);
            SetField(input, "radius", 1.1f);

            var outPad = new GameObject("PlanksOutPad").transform;
            outPad.SetParent(root, false);
            outPad.localPosition = new Vector3(2.6f, 0f, -1f);
            Prim(PrimitiveType.Cube, "Pad", outPad, new Vector3(0f, 0.03f, 0f), new Vector3(2f, 0.06f, 2f), Mat("OutPad", new Color(0.85f, 0.7f, 0.45f)), false);
            StyleMesh(outPad, "Frame", Vector3.zero, CampScenery.PadFrame(2f));
            Label(outPad, "PLANKS", new Vector3(0f, 0.1f, -0.2f), cam, 3.5f);
            var output = outPad.gameObject.AddComponent<SawmillOutput>();
            SetField(output, "sawmill", mill);
            SetField(output, "player", player);
            SetField(output, "radius", 1.1f);

            return root.gameObject;
        }

        private static void BuildUnlockPad(string id, Vector3 at, CarryStack player, Transform cam, GameObject[] show, GameObject[] hide)
        {
            var root = new GameObject("Unlock_" + id).transform;
            root.position = at;
            var text = PadBase(root, Mat("UnlockPad", new Color(0.3f, 0.55f, 0.82f)), cam, out var bar);
            var pad = root.gameObject.AddComponent<UnlockPad>();
            SetField(pad, "unlockId", id);
            SetField(pad, "radius", 1.2f);
            SetField(pad, "player", player);
            SetField(pad, "label", text);
            SetField(pad, "fillBar", bar);
            SetArray(pad, "showWhenUnlocked", show);
            SetArray(pad, "hideWhenUnlocked", hide);
        }

        /// <summary>Square pad with a progress bar along its front edge and a label. Returns the label.</summary>
        private static TMP_Text PadBase(Transform root, Material padMat, Transform cam, out Transform bar)
        {
            Prim(PrimitiveType.Cube, "Pad", root, new Vector3(0f, 0.03f, 0f), new Vector3(2.4f, 0.06f, 2.4f), padMat, false);
            StyleMesh(root, "Frame", Vector3.zero, CampScenery.PadFrame(2.4f));
            Prim(PrimitiveType.Cube, "BarBack", root, new Vector3(0f, 0.07f, -1.0f), new Vector3(2.2f, 0.04f, 0.25f), Mat("BarBack", new Color(0.12f, 0.12f, 0.14f)), false);
            // bar sits on the left edge, so scaling it on X grows the fill to the right.
            bar = new GameObject("Bar").transform;
            bar.SetParent(root, false);
            bar.localPosition = new Vector3(-1.1f, 0.08f, -1.0f);
            Prim(PrimitiveType.Cube, "Fill", bar, new Vector3(1.1f, 0f, 0f), new Vector3(2.2f, 0.05f, 0.22f), Mat("BarFill", new Color(1f, 0.8f, 0.2f)), false);
            return Label(root, "", new Vector3(0f, 0.1f, 0.2f), cam, 4.5f);
        }

        private static SellZone BuildMarket(Vector3 at, CarryStack player, Transform cam)
        {
            var root = new GameObject("Market").transform;
            root.position = at;
            Prim(PrimitiveType.Cube, "Pad", root, new Vector3(0f, 0.03f, 0f), new Vector3(3f, 0.06f, 3f), Mat("MarketPad", new Color(0.9f, 0.74f, 0.42f)), false);
            StyleMesh(root, "Frame", Vector3.zero, CampScenery.PadFrame(3f));
            // Box collider only for the counter; the stall mesh is the look.
            Prim(PrimitiveType.Cube, "Counter", root, new Vector3(0f, 0.5f, 2.1f), new Vector3(3f, 1f, 0.8f), Mat("Counter", new Color(0.71f, 0.53f, 0.35f))).GetComponent<MeshRenderer>().enabled = false;
            StyleMesh(root, "Stall", Vector3.zero, CampScenery.MarketStall(2.1f));
            var pile = new GameObject("Pile").transform;
            pile.SetParent(root, false);
            pile.localPosition = new Vector3(0f, 1.05f, 2.1f);

            Label(root, "SELL", new Vector3(0f, 0.1f, -1.1f), cam, 6f);

            var zone = root.gameObject.AddComponent<SellZone>();
            SetField(zone, "radius", 1.5f);
            SetField(zone, "player", player);
            SetField(zone, "pile", pile);
            return zone;
        }

        private static void BuildUpgradePad(string id, Vector3 at, CarryStack player, Transform cam)
        {
            var root = new GameObject("Upgrade_" + id).transform;
            root.position = at;
            var text = PadBase(root, Mat("UpgradePad", new Color(0.58f, 0.43f, 0.3f)), cam, out var bar);
            var pad = root.gameObject.AddComponent<UpgradePad>();
            SetField(pad, "upgradeId", id);
            SetField(pad, "radius", 1.2f);
            SetField(pad, "player", player);
            SetField(pad, "label", text);
            SetField(pad, "fillBar", bar);
        }

        // ---------------------------------------------------------------- player & items

        private static CarryStack BuildPlayer(VirtualJoystick joystick, Transform cam)
        {
            var go = new GameObject("Player");
            go.transform.position = new Vector3(0f, 0.05f, -4f);
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.7f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.85f, 0f);
            cc.stepOffset = 0.3f;

            var visual = Stickman(go.transform, Mat("Stickman", new Color(0.1f, 0.1f, 0.12f)), Mat("Backpack", new Color(0.25f, 0.45f, 0.75f)), out var toolPivot, out var anchor);

            var mover = go.AddComponent<PlayerMover>();
            SetField(mover, "joystick", joystick);
            SetField(mover, "cameraTransform", cam);
            SetField(mover, "visual", visual);

            var stack = go.AddComponent<CarryStack>();
            SetField(stack, "anchor", anchor);
            SetField(stack, "mover", mover);

            var harvester = go.AddComponent<PlayerHarvester>();
            SetField(harvester, "stack", stack);
            SetField(harvester, "toolPivot", toolPivot);

            // Pickaxe for rocks and metal tools after the Axe upgrade (Kenney survival kit), if the models exist.
            var axe = toolPivot.Find(ModelKit.Name(AxeModel) + "Holder");
            if (axe != null)
            {
                var look = go.AddComponent<ToolLook>();
                SetField(look, "harvester", harvester);
                SetField(look, "axe", axe.gameObject);
                SetField(look, "axeUpgraded", HandTool(toolPivot, "Kenney/Survival/tool-axe-upgraded"));
                SetField(look, "pickaxe", HandTool(toolPivot, "Kenney/Survival/tool-pickaxe"));
                SetField(look, "pickaxeUpgraded", HandTool(toolPivot, "Kenney/Survival/tool-pickaxe-upgraded"));
            }
            return stack;
        }

        private const string AxeModel = "Kenney/Survival/tool-axe";

        /// <summary>
        /// A tool model in the stickman's hand: handle end at the hand, handle pointing forward (+Z),
        /// head pointing down so the swing chops. Returns the holder, or null if the model is missing.
        /// </summary>
        private static GameObject HandTool(Transform toolPivot, string model)
        {
            if (!ModelKit.Has(model)) return null;
            var holder = new GameObject(ModelKit.Name(model) + "Holder").transform;
            holder.SetParent(toolPivot, false);
            holder.localPosition = new Vector3(0.08f, -0.38f, 0.05f);
            // Model axes: +Y handle, -X head. In the hand: +Y -> +Z (forward), +X -> +Y, so the head points down.
            holder.localRotation = Quaternion.LookRotation(Vector3.right, Vector3.forward);
            ModelKit.Spawn(holder, model, Vector3.zero, 0f, ModelKit.Fit.Height, 0.7f, false, false);
            return holder.gameObject;
        }

        /// <summary>Stickman body built from primitives: head, body, legs, left arm, an axe arm that swings, and a pack.</summary>
        private static Transform Stickman(Transform root, Material ink, Material pack, out Transform toolPivot, out Transform anchor)
        {
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root, false);
            Prim(PrimitiveType.Sphere, "Head", visual, new Vector3(0f, 1.5f, 0f), Vector3.one * 0.38f, ink, false);
            Prim(PrimitiveType.Capsule, "Body", visual, new Vector3(0f, 1.02f, 0f), new Vector3(0.12f, 0.3f, 0.12f), ink, false);
            Limb(visual, "LegL", new Vector3(-0.1f, 0.38f, 0f), 8f, ink);
            Limb(visual, "LegR", new Vector3(0.1f, 0.38f, 0f), -8f, ink);
            Limb(visual, "ArmL", new Vector3(-0.2f, 1.05f, 0f), 25f, ink);

            toolPivot = new GameObject("ToolPivot").transform;
            toolPivot.SetParent(visual, false);
            toolPivot.localPosition = new Vector3(0.22f, 1.25f, 0.05f);
            Prim(PrimitiveType.Capsule, "ArmR", toolPivot, new Vector3(0.05f, -0.22f, 0.05f), new Vector3(0.09f, 0.22f, 0.09f), ink, false);
            if (HandTool(toolPivot, AxeModel) == null)
            {
                Prim(PrimitiveType.Cube, "Handle", toolPivot, new Vector3(0.08f, -0.35f, 0.3f), new Vector3(0.06f, 0.06f, 0.5f), Mat("Trunk", new Color(0.45f, 0.3f, 0.18f)), false);
                Prim(PrimitiveType.Cube, "Blade", toolPivot, new Vector3(0.08f, -0.28f, 0.52f), new Vector3(0.04f, 0.22f, 0.14f), Mat("Steel", new Color(0.8f, 0.82f, 0.86f)), false);
            }

            Prim(PrimitiveType.Cube, "Backpack", visual, new Vector3(0f, 1.05f, -0.22f), new Vector3(0.4f, 0.5f, 0.2f), pack, false);
            anchor = new GameObject("StackAnchor").transform;
            anchor.SetParent(visual, false);
            anchor.localPosition = new Vector3(0f, 1.35f, -0.32f);
            return visual;
        }

        private static void BuildHelpers(Vector3 hutAt, SellZone market, Doorway[] doorways, CarryStack player, Transform cam)
        {
            // Hut where helpers come from.
            var hut = new GameObject("HelperHut").transform;
            hut.position = hutAt;
            // Box collider only; a log cabin with a mossy roof and a door facing the pads is the look.
            Prim(PrimitiveType.Cube, "Walls", hut, new Vector3(0f, 0.8f, 0f), new Vector3(2.4f, 1.6f, 2.2f), Mat("HutWalls", new Color(0.82f, 0.68f, 0.5f))).GetComponent<MeshRenderer>().enabled = false;
            // The KayKit cottage with its door turned to +X (towards the pads); the procedural cabin if the pack is missing.
            if (ModelKit.Spawn(hut, "building_home_A_yellow", Vector3.zero, 90f, ModelKit.Fit.Width, 2.6f) == null)
                StyleMesh(hut, "Cabin", Vector3.zero, CampScenery.LogCabin(2.4f, 2.2f, 1.6f, 0.35f, true, Swatch.GrassSide));
            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(hut, false);
            spawn.localPosition = new Vector3(1.9f, 0f, 0f);

            // Helper template: the same stickman with an orange pack, no collider so helpers never block anyone.
            var manager = new GameObject("Helpers").AddComponent<HelperManager>();
            var tmpl = new GameObject("HelperTemplate");
            tmpl.transform.SetParent(manager.transform, false);
            var visual = Stickman(tmpl.transform, Mat("HelperInk", new Color(0.2f, 0.18f, 0.16f)), Mat("HelperPack", new Color(0.95f, 0.55f, 0.15f)), out var tool, out var anchor);
            Prim(PrimitiveType.Cylinder, "Hat", visual, new Vector3(0f, 1.72f, 0f), new Vector3(0.42f, 0.04f, 0.42f), Mat("HelperPack", new Color(0.95f, 0.55f, 0.15f)), false);
            var helper = tmpl.AddComponent<Helper>();
            SetField(helper, "stackAnchor", anchor);
            SetField(helper, "visual", visual);
            SetField(helper, "toolPivot", tool);

            SetField(manager, "template", helper);
            SetField(manager, "spawnPoint", spawn);
            SetField(manager, "market", market);
            var so = new SerializedObject(manager);
            var arr = so.FindProperty("doorways");
            arr.arraySize = doorways.Length;
            for (int i = 0; i < doorways.Length; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = doorways[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            tmpl.SetActive(false);

            BuildUpgradePad(UpgradeIds.Helpers, hutAt + new Vector3(3.5f, 0f, -0.5f), player, cam);
            BuildUpgradePad(UpgradeIds.HelperBag, hutAt + new Vector3(7f, 0f, -0.5f), player, cam);
        }

        /// <summary>Beginner guide: objective line under the backpack count, bouncing arrow, ground arrow.</summary>
        private static void BuildGuide(CarryStack player, SellZone market, Transform hud)
        {
            var guide = new GameObject("Guide").AddComponent<BeginnerGuide>();
            var marker = IslandStyle.CreateMeshObject(guide.transform, "Marker", new Vector3(0f, 3f, 0f), CampScenery.GuideMarker(), s_style, false, ShadowCastingMode.Off);
            var pointer = IslandStyle.CreateMeshObject(guide.transform, "Pointer", Vector3.zero, CampScenery.GroundArrow(), s_style, false, ShadowCastingMode.Off);
            Transform safe = hud.Find("SafeArea");
            if (safe == null) safe = hud;
            var text = Text("Objective", safe, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -230f), new Vector2(980f, 80f), 44f, TextAlignmentOptions.Center);
            text.color = new Color(1f, 0.92f, 0.55f);
            text.outlineWidth = 0.22f;
            text.outlineColor = new Color32(40, 25, 10, 255);
            SetField(guide, "player", player);
            SetField(guide, "market", market);
            SetField(guide, "marker", marker.transform);
            SetField(guide, "pointer", pointer.transform);
            SetField(guide, "objective", text);
        }

        private static Doorway BuildDoorway(string name, Vector3 campSide, Vector3 areaSide, Vector2 areaMin, Vector2 areaMax)
        {
            var d = new GameObject(name).AddComponent<Doorway>();
            d.transform.position = (campSide + areaSide) * 0.5f;
            var a = new GameObject("CampSide").transform;
            a.SetParent(d.transform, false);
            a.position = campSide;
            var b = new GameObject("AreaSide").transform;
            b.SetParent(d.transform, false);
            b.position = areaSide;
            SetField(d, "campSide", a);
            SetField(d, "areaSide", b);
            SetField(d, "areaMin", areaMin);
            SetField(d, "areaMax", areaMax);
            return d;
        }

        private static void Limb(Transform parent, string name, Vector3 pos, float tiltZ, Material m)
        {
            var limb = Prim(PrimitiveType.Capsule, name, parent, pos, new Vector3(0.09f, 0.38f, 0.09f), m, false);
            limb.transform.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
        }

        private static ItemPool BuildItemPool()
        {
            var pool = new GameObject("ItemPool").AddComponent<ItemPool>();

            var wood = new GameObject("WoodItem").AddComponent<StackItem>();
            wood.transform.SetParent(pool.transform, false);
            if (ModelKit.Spawn(wood.transform, "resource_lumber", Vector3.zero, 0f, ModelKit.Fit.Width, 0.62f, false, false) == null)
            {
                var log = Prim(PrimitiveType.Cylinder, "Log", wood.transform, new Vector3(0f, 0.13f, 0f), new Vector3(0.26f, 0.3f, 0.26f), Mat("Log", new Color(0.62f, 0.4f, 0.22f)), false);
                log.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

            var stone = new GameObject("StoneItem").AddComponent<StackItem>();
            stone.transform.SetParent(pool.transform, false);
            if (ModelKit.Spawn(stone.transform, "resource_stone", Vector3.zero, 0f, ModelKit.Fit.Height, 0.27f, false, false) == null)
                Prim(PrimitiveType.Cube, "Block", stone.transform, new Vector3(0f, 0.13f, 0f), new Vector3(0.45f, 0.26f, 0.38f), Mat("StoneBlock", new Color(0.55f, 0.57f, 0.62f)), false);

            var plank = new GameObject("PlankItem").AddComponent<StackItem>();
            plank.transform.SetParent(pool.transform, false);
            if (ModelKit.Spawn(plank.transform, "Kenney/Survival/resource-planks", Vector3.zero, 90f, ModelKit.Fit.Width, 0.75f, false, false) == null)
                Prim(PrimitiveType.Cube, "Board", plank.transform, new Vector3(0f, 0.07f, 0f), new Vector3(0.75f, 0.12f, 0.28f), Mat("Plank", new Color(0.9f, 0.72f, 0.45f)), false);

            SetField(pool, "woodTemplate", wood);
            SetField(pool, "plankTemplate", plank);
            SetField(pool, "stoneTemplate", stone);
            return pool;
        }

        private static Camera BuildCamera()
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = 40f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.62f, 0.78f, 0.9f);
            go.AddComponent<AudioListener>();
            var offset = new Vector3(0f, 22f, -13f);
            go.transform.position = offset;
            go.transform.rotation = Quaternion.LookRotation(-offset, Vector3.up);
            var follow = go.AddComponent<CameraFollow>();
            SetField(follow, "offset", offset);
            return cam;
        }

        // ---------------------------------------------------------------- UI

        private static GameObject BuildHud(out VirtualJoystick joystick, out TMP_Text coinText, out RectTransform coinPunch, out TMP_Text stackText, out RectTransform coinIcon, out Button settingsButton)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("HUD", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var canvasRt = (RectTransform)canvasGo.transform;

            // Full-screen touch area for the floating joystick, drawn first so the HUD sits on top.
            var area = UiRect("JoystickArea", canvasRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var areaImg = area.gameObject.AddComponent<Image>();
            areaImg.color = new Color(0f, 0f, 0f, 0f);
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            var bg = UiRect("Background", area, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, 240f));
            var bgImg = bg.gameObject.AddComponent<Image>();
            bgImg.sprite = knob;
            bgImg.color = new Color(1f, 1f, 1f, 0.3f);
            bgImg.raycastTarget = false;
            var handle = UiRect("Handle", bg, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(110f, 110f));
            var hImg = handle.gameObject.AddComponent<Image>();
            hImg.sprite = knob;
            hImg.color = new Color(1f, 1f, 1f, 0.85f);
            hImg.raycastTarget = false;
            joystick = area.gameObject.AddComponent<VirtualJoystick>();
            SetField(joystick, "background", bg);
            SetField(joystick, "handle", handle);

            // Everything else stays inside the screen's safe area (clear of notches and rounded corners).
            var safe = UiRect("SafeArea", canvasRt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            safe.gameObject.AddComponent<SafeAreaFitter>();

            // Coins, top-left.
            var coinPanel = UiRect("Coins", safe, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -140f), new Vector2(330f, 100f));
            coinPanel.pivot = new Vector2(0f, 0.5f);
            var panelImg = coinPanel.gameObject.AddComponent<Image>();
            panelImg.sprite = RoundedSprite();
            panelImg.type = Image.Type.Sliced;
            panelImg.color = new Color(0.1f, 0.08f, 0.06f, 0.6f);
            panelImg.raycastTarget = false;
            var coin = UiRect("CoinIcon", coinPanel, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(55f, 0f), new Vector2(70f, 70f));
            var coinImg = coin.gameObject.AddComponent<Image>();
            coinImg.sprite = knob;
            coinImg.color = new Color(1f, 0.82f, 0.2f);
            coinImg.raycastTarget = false;
            coinText = Text("Amount", coinPanel, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(50f, 0f), new Vector2(-110f, 0f), 64f, TextAlignmentOptions.MidlineLeft);
            coinPunch = coinPanel;
            coinIcon = coin;

            // Backpack count, top-centre.
            stackText = Text("StackCount", safe, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(500f, 90f), 56f, TextAlignmentOptions.Center);

            // Settings (pause) button, top-right.
            settingsButton = MakeButton(safe, "SettingsButton", "II", new Vector2(1f, 1f), new Vector2(-90f, -140f), new Vector2(110f, 110f), new Color(0.1f, 0.08f, 0.06f, 0.6f), 48f);

            return canvasGo;
        }

        private static Sprite RoundedSprite() => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        private static Button MakeButton(Transform parent, string name, string text, Vector2 anchor, Vector2 pos, Vector2 size, Color color, float fontSize)
        {
            var rt = UiRect(name, parent, anchor, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = RoundedSprite();
            img.type = Image.Type.Sliced;
            img.color = color;
            var b = rt.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            b.colors = colors;
            Text("Label", rt, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, fontSize, TextAlignmentOptions.Center).text = text;
            return b;
        }

        /// <summary>Title screen and settings panel, on their own canvas above the HUD.</summary>
        private static void BuildMenus(Button hudSettingsButton)
        {
            var canvasGo = new GameObject("Menus", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)canvasGo.transform;

            var green = new Color(0.36f, 0.68f, 0.3f);
            var brown = new Color(0.55f, 0.36f, 0.2f);

            // Title.
            var title = UiRect("TitlePanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var dim = title.gameObject.AddComponent<Image>();
            dim.color = new Color(0.08f, 0.06f, 0.04f, 0.55f);
            var name = Text("Title", title, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 420f), new Vector2(1000f, 200f), 130f, TextAlignmentOptions.Center);
            name.text = "TIMBER HAVEN";
            name.color = new Color(1f, 0.85f, 0.45f);
            name.outlineWidth = 0.25f;
            name.outlineColor = new Color32(60, 35, 15, 255);
            var tag = Text("Tagline", title, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 290f), new Vector2(1000f, 80f), 48f, TextAlignmentOptions.Center);
            tag.text = "Chop. Carry. Sell. Grow.";
            tag.fontStyle = FontStyles.Italic;
            var play = MakeButton(title, "PlayButton", "PLAY", new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(520f, 170f), green, 80f);
            var titleSettings = MakeButton(title, "SettingsButton", "Settings", new Vector2(0.5f, 0.5f), new Vector2(0f, -260f), new Vector2(420f, 120f), brown, 52f);

            // Settings.
            var settings = UiRect("SettingsPanel", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var sdim = settings.gameObject.AddComponent<Image>();
            sdim.color = new Color(0.08f, 0.06f, 0.04f, 0.55f);
            var box = UiRect("Box", settings, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 760f));
            var boxImg = box.gameObject.AddComponent<Image>();
            boxImg.sprite = RoundedSprite();
            boxImg.type = Image.Type.Sliced;
            boxImg.color = new Color(0.96f, 0.9f, 0.78f);
            var head = Text("Heading", box, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(700f, 100f), 72f, TextAlignmentOptions.Center);
            head.text = "Settings";
            head.color = new Color(0.35f, 0.22f, 0.12f);
            var sound = MakeButton(box, "SoundButton", "Sound: ON", new Vector2(0.5f, 0.5f), new Vector2(0f, 110f), new Vector2(620f, 130f), brown, 54f);
            var reset = MakeButton(box, "ResetButton", "Reset progress", new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(620f, 130f), new Color(0.7f, 0.22f, 0.18f), 44f);
            var close = MakeButton(box, "CloseButton", "Close", new Vector2(0.5f, 0.5f), new Vector2(0f, -250f), new Vector2(420f, 120f), green, 54f);

            var menu = canvasGo.AddComponent<MenuController>();
            SetField(menu, "titlePanel", title.gameObject);
            SetField(menu, "settingsPanel", settings.gameObject);
            SetField(menu, "playButton", play);
            SetField(menu, "titleSettingsButton", titleSettings);
            SetField(menu, "hudSettingsButton", hudSettingsButton);
            SetField(menu, "soundButton", sound);
            SetField(menu, "soundLabel", sound.GetComponentInChildren<TMP_Text>());
            SetField(menu, "resetButton", reset);
            SetField(menu, "resetLabel", reset.GetComponentInChildren<TMP_Text>());
            SetField(menu, "closeButton", close);
            settings.gameObject.SetActive(false);
        }

        private static RectTransform UiRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static TMP_Text Text(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align)
        {
            var rt = UiRect(name, parent, anchorMin, anchorMax, pos, size);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.fontSize = fontSize;
            t.fontStyle = FontStyles.Bold;
            t.alignment = align;
            t.color = Color.white;
            t.raycastTarget = false;
            t.text = "0";
            return t;
        }

        /// <summary>World-space text lying over a pad, tilted to face the fixed camera.</summary>
        private static TMP_Text Label(Transform parent, string text, Vector3 localPos, Transform cam, float size)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.rotation = cam.rotation;
            var t = go.AddComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyles.Bold;
            t.alignment = TextAlignmentOptions.Center;
            t.color = Color.white;
            t.outlineWidth = 0.2f;
            t.outlineColor = new Color32(0, 0, 0, 200);
            t.rectTransform.sizeDelta = new Vector2(4f, 2f);
            return t;
        }

        // ---------------------------------------------------------------- helpers

        private static bool CheckTextMeshPro()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") != null) return true;
            EditorUtility.DisplayDialog("Timber Haven",
                "TextMeshPro resources are missing.\n\nOpen Window > TextMeshPro > Import TMP Essential Resources, click Import, then run this menu again.",
                "OK");
            return false;
        }

        private static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (parent) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            if (mat) go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static Material Mat(string name, Color color)
        {
            if (s_materials.TryGetValue(name, out var cached)) return cached;
            string path = $"{Root}/Materials/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(mat);
            s_materials[name] = mat;
            return mat;
        }

        private static GameBalance LoadOrCreateBalance()
        {
            var balance = AssetDatabase.LoadAssetAtPath<GameBalance>(BalancePath);
            if (balance != null)
            {
                // Older assets get the new upgrades and unlocks; tuned values stay.
                if (balance.AddMissingDefaults()) EditorUtility.SetDirty(balance);
                return balance;
            }
            balance = ScriptableObject.CreateInstance<GameBalance>();
            AssetDatabase.CreateAsset(balance, BalancePath);
            return balance;
        }

        private static void SetField(Object target, string field, object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null)
            {
                Debug.LogError($"Timber Haven builder: field '{field}' not found on {target.GetType().Name}.");
                return;
            }
            switch (value)
            {
                case Object o: p.objectReferenceValue = o; break;
                case int i: p.intValue = i; break;
                case float f: p.floatValue = f; break;
                case string s: p.stringValue = s; break;
                case Vector3 v: p.vector3Value = v; break;
                case Vector2 v2: p.vector2Value = v2; break;
                case ResourceType r: p.enumValueIndex = (int)r; break;
                default: Debug.LogError($"Timber Haven builder: unsupported value for '{field}'."); break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(Object target, string field, GameObject[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null || !p.isArray)
            {
                Debug.LogError($"Timber Haven builder: array '{field}' not found on {target.GetType().Name}.");
                return;
            }
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void AddSceneToBuild(string path)
        {
            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.RemoveAll(s => s.path == path);
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
