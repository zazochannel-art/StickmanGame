using System.Collections.Generic;
using System.IO;
using TimberHaven.CameraRig;
using TimberHaven.Audio;
using TimberHaven.Economy;
using TimberHaven.Fx;
using TimberHaven.Helpers;
using TimberHaven.Items;
using TimberHaven.Player;
using TimberHaven.Save;
using TimberHaven.UI;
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
    /// Builds the camp scene from code: camp with trees, market and upgrade pads; a stone quarry,
    /// a sawmill and a pine grove bought with coins; the stickman, camera, HUD and joystick.
    /// Placeholder shapes only; art comes in Milestone 4. Re-run it after updating the code.
    /// </summary>
    public static class CampBuilder
    {
        private const string Root = "Assets/TimberHaven/Generated";
        private const string ScenePath = "Assets/TimberHaven/Scenes/Camp.unity";
        private const string BalancePath = Root + "/GameBalance.asset";

        private static readonly Dictionary<string, Material> s_materials = new Dictionary<string, Material>();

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

            BuildLighting();
            var gm = new GameObject("GameManager").AddComponent<GameManager>();
            SetField(gm, "balance", balance);

            BuildItemPool();
            var cam = BuildCamera();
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

            // ---- Ground and fences. Camp: x,z in [-12, 12]. Quarry east of it, Pine Grove north of it.
            Ground("Meadow", new Vector3(0f, -0.6f, 6f), new Vector3(120f, 1f, 120f), new Color(0.5f, 0.7f, 0.33f));
            Ground("CampGround", new Vector3(0f, -0.5f, 0f), new Vector3(24f, 1f, 24f), new Color(0.78f, 0.62f, 0.45f));
            Ground("QuarryGround", new Vector3(20f, -0.52f, 2f), new Vector3(16f, 1f, 16f), new Color(0.62f, 0.58f, 0.54f));
            Ground("GroveGround", new Vector3(-4f, -0.52f, 19f), new Vector3(16f, 1f, 14f), new Color(0.42f, 0.55f, 0.3f));

            var fences = new GameObject("Fences").transform;
            // Camp, with an opening east (z 0..4) to the quarry and north (x 0..4) to the grove.
            FenceLine(fences, new Vector3(-12f, 0f, -12f), new Vector3(12f, 0f, -12f));
            FenceLine(fences, new Vector3(-12f, 0f, -12f), new Vector3(-12f, 0f, 12f));
            FenceLine(fences, new Vector3(-12f, 0f, 12f), new Vector3(12f, 0f, 12f), new Vector2(12f, 16f));
            FenceLine(fences, new Vector3(12f, 0f, -12f), new Vector3(12f, 0f, 12f), new Vector2(12f, 16f));
            // Quarry.
            FenceLine(fences, new Vector3(12f, 0f, -6f), new Vector3(28f, 0f, -6f));
            FenceLine(fences, new Vector3(12f, 0f, 10f), new Vector3(28f, 0f, 10f));
            FenceLine(fences, new Vector3(28f, 0f, -6f), new Vector3(28f, 0f, 10f));
            // Pine Grove.
            FenceLine(fences, new Vector3(-12f, 0f, 12f), new Vector3(-12f, 0f, 26f));
            FenceLine(fences, new Vector3(4f, 0f, 12f), new Vector3(4f, 0f, 26f));
            FenceLine(fences, new Vector3(-12f, 0f, 26f), new Vector3(4f, 0f, 26f));

            var eastGate = Gate("QuarryGate", new Vector3(12f, 0f, 2f), true);
            var northGate = Gate("GroveGate", new Vector3(2f, 0f, 12f), false);
            var quarrySign = AreaSign("QuarrySign", new Vector3(20f, 0.1f, 2f), cam.transform);
            var groveSign = AreaSign("GroveSign", new Vector3(-4f, 0.1f, 19f), cam.transform);

            BuildDecor();

            // ---- Camp content (free from the start).
            var campTrees = new GameObject("CampTrees").transform;
            int i = 0;
            for (float x = -9f; x <= -2.9f; x += 3f)
            for (float z = 2.5f; z <= 8.6f; z += 3f)
                AutumnTree(campTrees, new Vector3(x + (i % 2) * 0.6f, 0f, z), i++);

            var market = BuildMarket(new Vector3(-6f, 0f, -7.5f), player, cam.transform);
            BuildUpgradePad(UpgradeIds.Capacity, new Vector3(2f, 0f, -8.5f), player, cam.transform);
            BuildUpgradePad(UpgradeIds.Speed, new Vector3(5.5f, 0f, -8.5f), player, cam.transform);
            BuildUpgradePad(UpgradeIds.Tool, new Vector3(9f, 0f, -8.5f), player, cam.transform);

            // ---- Things bought with coins. Their content starts inactive.
            var quarry = new GameObject("QuarryContent").transform;
            var rockSpots = new[]
            {
                new Vector3(16f, 0f, -2f), new Vector3(19.5f, 0f, 5f), new Vector3(23f, 0f, 0f),
                new Vector3(25f, 0f, 6f), new Vector3(17f, 0f, 6.5f), new Vector3(22.5f, 0f, -3.5f),
            };
            foreach (var p in rockSpots) Rock(quarry, p);

            var grove = new GameObject("GroveContent").transform;
            for (float x = -9.5f; x <= 1.6f; x += 3.6f)
            for (float z = 15f; z <= 23.1f; z += 3.5f)
                Pine(grove, new Vector3(x, 0f, z));

            var sawmill = BuildSawmill(new Vector3(5f, 0f, 5f), player, cam.transform);

            BuildUnlockPad(UnlockIds.Quarry, new Vector3(9.8f, 0f, 2f), player, cam.transform,
                new[] { quarry.gameObject }, new[] { eastGate, quarrySign });
            BuildUnlockPad(UnlockIds.Sawmill, new Vector3(5f, 0f, 4f), player, cam.transform,
                new[] { sawmill }, new GameObject[0]);
            BuildUnlockPad(UnlockIds.PineGrove, new Vector3(2f, 0f, 9.8f), player, cam.transform,
                new[] { grove.gameObject }, new[] { northGate, groveSign });

            // ---- Helpers: hut on the west side, hire and bag pads next to it, doorways for their routes.
            var doorways = new[]
            {
                BuildDoorway("QuarryDoorway", new Vector3(10.6f, 0f, 2f), new Vector3(13.6f, 0f, 2f), new Vector2(12f, -6f), new Vector2(28f, 10f)),
                BuildDoorway("GroveDoorway", new Vector3(2f, 0f, 10.6f), new Vector3(2f, 0f, 13.6f), new Vector2(-12f, 12f), new Vector2(4f, 26f)),
            };
            BuildHelpers(new Vector3(-9.6f, 0f, -2f), market, doorways, player, cam.transform);

            quarry.gameObject.SetActive(false);
            grove.gameObject.SetActive(false);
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

        private static void BuildLighting()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -35f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.75f, 0.82f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.65f, 0.6f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.35f, 0.3f, 0.25f);
        }

        private static void Ground(string name, Vector3 pos, Vector3 size, Color color)
        {
            var g = Prim(PrimitiveType.Cube, name, null, pos, size, Mat(name, color));
            g.isStatic = true;
        }

        /// <summary>
        /// A straight fence from a to b (along X or Z). <paramref name="gap"/> (x = from, y = to, measured
        /// from a) leaves an opening. Each solid part gets one box collider.
        /// </summary>
        private static void FenceLine(Transform root, Vector3 a, Vector3 b, Vector2? gap = null)
        {
            var wood = Mat("FenceWood", new Color(0.72f, 0.45f, 0.24f));
            var dark = Mat("FenceDark", new Color(0.55f, 0.32f, 0.18f));
            float length = Vector3.Distance(a, b);
            Vector3 dir = (b - a).normalized;

            var parts = new List<Vector2>();
            if (gap.HasValue)
            {
                if (gap.Value.x > 0f) parts.Add(new Vector2(0f, gap.Value.x));
                if (gap.Value.y < length) parts.Add(new Vector2(gap.Value.y, length));
            }
            else parts.Add(new Vector2(0f, length));

            foreach (var part in parts)
            {
                float len = part.y - part.x;
                Vector3 mid = a + dir * ((part.x + part.y) * 0.5f);
                bool alongX = Mathf.Abs(dir.x) > 0.5f;

                var wall = new GameObject("Wall").AddComponent<BoxCollider>();
                wall.transform.SetParent(root, false);
                wall.transform.position = mid + Vector3.up;
                wall.size = alongX ? new Vector3(len + 0.3f, 2f, 0.5f) : new Vector3(0.5f, 2f, len + 0.3f);

                int posts = Mathf.Max(1, Mathf.RoundToInt(len / 0.8f));
                for (int p = 0; p <= posts; p++)
                {
                    var pos = a + dir * (part.x + len * p / posts) + Vector3.up * 0.6f;
                    Prim(PrimitiveType.Cube, "Post", root, pos, new Vector3(0.28f, 1.2f, 0.28f), wood, false).isStatic = true;
                }
                Prim(PrimitiveType.Cube, "Rail", root, mid + Vector3.up * 0.75f,
                    alongX ? new Vector3(len, 0.14f, 0.12f) : new Vector3(0.12f, 0.14f, len), dark, false).isStatic = true;
            }
        }

        /// <summary>A closed gate filling a 4 m opening; removed when the area behind it is bought.</summary>
        private static GameObject Gate(string name, Vector3 center, bool alongZ)
        {
            var gate = new GameObject(name);
            gate.transform.position = center;
            var col = gate.AddComponent<BoxCollider>();
            col.center = Vector3.up;
            col.size = alongZ ? new Vector3(0.5f, 2f, 4f) : new Vector3(4f, 2f, 0.5f);

            var plank = Mat("GatePlank", new Color(0.35f, 0.55f, 0.8f));
            var frame = Mat("FenceDark", new Color(0.55f, 0.32f, 0.18f));
            for (int i = 0; i < 6; i++)
            {
                float t = -1.75f + i * 0.7f;
                var local = alongZ ? new Vector3(0f, 0.75f, t) : new Vector3(t, 0.75f, 0f);
                Prim(PrimitiveType.Cube, "Bar", gate.transform, local, alongZ ? new Vector3(0.15f, 1.5f, 0.5f) : new Vector3(0.5f, 1.5f, 0.15f), plank, false);
            }
            Prim(PrimitiveType.Cube, "Beam", gate.transform, new Vector3(0f, 1.2f, 0f), alongZ ? new Vector3(0.2f, 0.18f, 4f) : new Vector3(4f, 0.18f, 0.2f), frame, false);
            Prim(PrimitiveType.Cube, "Beam", gate.transform, new Vector3(0f, 0.4f, 0f), alongZ ? new Vector3(0.2f, 0.18f, 4f) : new Vector3(4f, 0.18f, 0.2f), frame, false);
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

        private static void AutumnTree(Transform parent, Vector3 pos, int index)
        {
            var leaves = new[]
            {
                Mat("LeavesOrange", new Color(0.95f, 0.55f, 0.2f)),
                Mat("LeavesRed", new Color(0.85f, 0.32f, 0.2f)),
                Mat("LeavesYellow", new Color(0.97f, 0.78f, 0.3f)),
            };
            var visual = NodeRoot(parent, "Tree", pos, out var node, 0.3f);
            MeshObj(MeshKit.Prism("Trunk6", 6), "Trunk", visual, new Vector3(0f, 0.7f, 0f), new Vector3(0.35f, 0.7f, 0.35f), Mat("Trunk", new Color(0.45f, 0.3f, 0.18f)));
            MeshObj(MeshKit.Blob("Crown" + index % 3, 100 + index % 3, 0.12f), "Crown", visual, new Vector3(0f, 2.1f, 0f), new Vector3(1.8f, 1.6f, 1.8f), leaves[index % leaves.Length]);
            MeshObj(MeshKit.Blob("CrownSmall", 7, 0.12f), "Crown2", visual, new Vector3(0.45f, 2.6f, -0.2f), new Vector3(0.9f, 0.8f, 0.9f), leaves[index % leaves.Length]);
            SetNode(node, ResourceType.Wood, 4, 0.45f, 9f, 1.7f, 1.2f);
        }

        private static void Pine(Transform parent, Vector3 pos)
        {
            var visual = NodeRoot(parent, "Pine", pos, out var node, 0.3f);
            var green = Mat("PineNeedles", new Color(0.2f, 0.45f, 0.28f));
            var cone = MeshKit.Cone("Cone7", 7);
            MeshObj(MeshKit.Prism("Trunk6", 6), "Trunk", visual, new Vector3(0f, 0.5f, 0f), new Vector3(0.35f, 0.5f, 0.35f), Mat("Trunk", new Color(0.45f, 0.3f, 0.18f)));
            MeshObj(cone, "Lower", visual, new Vector3(0f, 0.8f, 0f), new Vector3(2.1f, 1.7f, 2.1f), green);
            MeshObj(cone, "Middle", visual, new Vector3(0f, 1.8f, 0f), new Vector3(1.6f, 1.5f, 1.6f), green);
            MeshObj(cone, "Top", visual, new Vector3(0f, 2.7f, 0f), new Vector3(1.1f, 1.3f, 1.1f), green);
            // Big pines: more logs per tree, slower to regrow.
            SetNode(node, ResourceType.Wood, 6, 0.4f, 12f, 1.8f, 1.4f);
        }

        private static void Rock(Transform parent, Vector3 pos)
        {
            var visual = NodeRoot(parent, "Rock", pos, out var node, 0.6f);
            var stone = Mat("Rock", new Color(0.6f, 0.62f, 0.66f));
            int k = Mathf.Abs(Mathf.RoundToInt(pos.x * 7f + pos.z * 3f)) % 3;
            MeshObj(MeshKit.Blob("Rock" + k, 300 + k, 0.28f), "Boulder", visual, new Vector3(0f, 0.45f, 0f), new Vector3(1.6f, 1.1f, 1.4f), stone);
            MeshObj(MeshKit.Blob("Rock" + (k + 1) % 3, 300 + (k + 1) % 3, 0.28f), "Chunk", visual, new Vector3(0.6f, 0.25f, -0.4f), new Vector3(0.65f, 0.55f, 0.6f), stone);
            SetNode(node, ResourceType.Stone, 3, 0.65f, 14f, 1.8f, 0.8f);
        }

        /// <summary>An object showing a MeshKit mesh, with no collider.</summary>
        private static GameObject MeshObj(Mesh mesh, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            if (parent) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>
        /// Trees, bushes, flowers and stones scattered on the meadow outside the fences, just for looks
        /// (no colliders, nothing to gather). Same seed every time, so rebuilding gives the same layout.
        /// </summary>
        private static void BuildDecor()
        {
            var root = new GameObject("Decor").transform;
            var rng = new System.Random(1234);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

            // Fenced rectangles (x min, z min, x max, z max) plus a margin, kept clear.
            var keepOut = new[] { new Vector4(-13.5f, -13.5f, 13.5f, 13.5f), new Vector4(10.5f, -7.5f, 29.5f, 11.5f), new Vector4(-13.5f, 10.5f, 5.5f, 27.5f) };
            bool Clear(float x, float z)
            {
                foreach (var k in keepOut)
                    if (x > k.x && x < k.z && z > k.y && z < k.w) return false;
                return true;
            }

            var greens = new[] { Mat("DecorGreen", new Color(0.36f, 0.6f, 0.28f)), Mat("DecorGreenDark", new Color(0.24f, 0.45f, 0.24f)), Mat("LeavesOrange", new Color(0.95f, 0.55f, 0.2f)) };
            var trunk = Mat("Trunk", new Color(0.45f, 0.3f, 0.18f));
            var bushMesh = MeshKit.Blob("Bush", 55, 0.15f);
            var cone = MeshKit.Cone("Cone7", 7);
            var flowers = new[] { Mat("FlowerWhite", new Color(0.97f, 0.95f, 0.9f)), Mat("FlowerPink", new Color(0.95f, 0.55f, 0.65f)), Mat("FlowerYellow", new Color(1f, 0.85f, 0.3f)) };
            var pebble = Mat("Rock", new Color(0.6f, 0.62f, 0.66f));

            int placed = 0, tries = 0;
            while (placed < 140 && tries++ < 3000)
            {
                float x = R(-40f, 44f), z = R(-30f, 42f);
                if (!Clear(x, z)) continue;
                var pos = new Vector3(x, 0f, z);
                float roll = (float)rng.NextDouble();
                var item = new GameObject("Decor").transform;
                item.SetParent(root, false);
                item.position = pos;
                item.rotation = Quaternion.Euler(0f, R(0f, 360f), 0f);
                float size = R(0.8f, 1.3f);

                if (roll < 0.3f)
                {
                    MeshObj(MeshKit.Prism("Trunk6", 6), "Trunk", item, new Vector3(0f, 0.5f * size, 0f), new Vector3(0.3f, 0.5f, 0.3f) * size, trunk);
                    MeshObj(cone, "Cone", item, new Vector3(0f, 0.8f * size, 0f), new Vector3(1.9f, 2.6f, 1.9f) * size, greens[1]);
                }
                else if (roll < 0.5f)
                {
                    MeshObj(MeshKit.Prism("Trunk6", 6), "Trunk", item, new Vector3(0f, 0.7f * size, 0f), new Vector3(0.3f, 0.7f, 0.3f) * size, trunk);
                    MeshObj(MeshKit.Blob("Crown" + placed % 3, 100 + placed % 3, 0.12f), "Crown", item, new Vector3(0f, 2f * size, 0f), new Vector3(1.8f, 1.6f, 1.8f) * size, greens[placed % 2 == 0 ? 0 : 2]);
                }
                else if (roll < 0.75f)
                {
                    MeshObj(bushMesh, "Bush", item, new Vector3(0f, 0.3f * size, 0f), new Vector3(1.2f, 0.8f, 1.1f) * size, greens[0]);
                }
                else if (roll < 0.9f)
                {
                    for (int f = 0; f < 5; f++)
                        MeshObj(bushMesh, "Flower", item, new Vector3(R(-0.6f, 0.6f), 0.08f, R(-0.6f, 0.6f)), Vector3.one * 0.18f, flowers[f % flowers.Length]);
                }
                else
                {
                    MeshObj(MeshKit.Blob("Rock0", 300, 0.28f), "Stone", item, new Vector3(0f, 0.15f, 0f), new Vector3(0.7f, 0.4f, 0.6f) * size, pebble);
                }
                placed++;
            }
            foreach (Transform t in root) t.gameObject.isStatic = true;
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
            var wood = Mat("Counter", new Color(0.6f, 0.38f, 0.22f));
            var roof = Mat("SawmillRoof", new Color(0.3f, 0.45f, 0.65f));

            var building = new GameObject("Building").transform;
            building.SetParent(root, false);
            Prim(PrimitiveType.Cube, "Base", building, new Vector3(0f, 0.6f, 1.2f), new Vector3(3f, 1.2f, 2f), wood);
            Prim(PrimitiveType.Cube, "Roof", building, new Vector3(0f, 1.35f, 1.2f), new Vector3(3.4f, 0.2f, 2.4f), roof, false);
            // The pivot spins around its Z axis; the disc inside is tipped so it faces the camera.
            var bladePivot = new GameObject("BladePivot").transform;
            bladePivot.SetParent(building, false);
            bladePivot.localPosition = new Vector3(0f, 1.25f, 0.05f);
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
            SetField(mill, "label", Label(root, "Sawmill", new Vector3(0f, 2.3f, 1.2f), cam, 4f));

            var inPad = new GameObject("LogsInPad").transform;
            inPad.SetParent(root, false);
            inPad.localPosition = new Vector3(-2.6f, 0f, -1f);
            Prim(PrimitiveType.Cube, "Pad", inPad, new Vector3(0f, 0.03f, 0f), new Vector3(2f, 0.06f, 2f), Mat("InPad", new Color(0.55f, 0.4f, 0.25f)), false);
            Label(inPad, "LOGS IN", new Vector3(0f, 0.1f, -0.2f), cam, 3.5f);
            var input = inPad.gameObject.AddComponent<SawmillInput>();
            SetField(input, "sawmill", mill);
            SetField(input, "player", player);
            SetField(input, "radius", 1.1f);

            var outPad = new GameObject("PlanksOutPad").transform;
            outPad.SetParent(root, false);
            outPad.localPosition = new Vector3(2.6f, 0f, -1f);
            Prim(PrimitiveType.Cube, "Pad", outPad, new Vector3(0f, 0.03f, 0f), new Vector3(2f, 0.06f, 2f), Mat("OutPad", new Color(0.85f, 0.7f, 0.45f)), false);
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
            var text = PadBase(root, Mat("UnlockPad", new Color(0.2f, 0.35f, 0.55f)), cam, out var bar);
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
            Prim(PrimitiveType.Cube, "Pad", root, new Vector3(0f, 0.03f, 0f), new Vector3(3f, 0.06f, 3f), Mat("MarketPad", new Color(0.35f, 0.65f, 0.35f)), false);
            Prim(PrimitiveType.Cube, "Counter", root, new Vector3(0f, 0.5f, 2.1f), new Vector3(3f, 1f, 0.8f), Mat("Counter", new Color(0.6f, 0.38f, 0.22f)));
            Prim(PrimitiveType.Cube, "Awning", root, new Vector3(0f, 2.1f, 2.1f), new Vector3(3.4f, 0.15f, 1.3f), Mat("Awning", new Color(0.9f, 0.3f, 0.25f)), false);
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
            var text = PadBase(root, Mat("UpgradePad", new Color(0.25f, 0.27f, 0.32f)), cam, out var bar);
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
            return stack;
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
            Prim(PrimitiveType.Cube, "Handle", toolPivot, new Vector3(0.08f, -0.35f, 0.3f), new Vector3(0.06f, 0.06f, 0.5f), Mat("Trunk", new Color(0.45f, 0.3f, 0.18f)), false);
            Prim(PrimitiveType.Cube, "Blade", toolPivot, new Vector3(0.08f, -0.28f, 0.52f), new Vector3(0.04f, 0.22f, 0.14f), Mat("Steel", new Color(0.8f, 0.82f, 0.86f)), false);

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
            Prim(PrimitiveType.Cube, "Walls", hut, new Vector3(0f, 0.8f, 0f), new Vector3(2.4f, 1.6f, 2.2f), Mat("HutWalls", new Color(0.82f, 0.68f, 0.5f)));
            var roof = Prim(PrimitiveType.Cube, "Roof", hut, new Vector3(0f, 1.9f, 0f), new Vector3(1.9f, 1.9f, 2.4f), Mat("HutRoof", new Color(0.75f, 0.3f, 0.2f)), false);
            roof.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            roof.transform.localScale = new Vector3(1.75f, 1.75f, 2.4f);
            Prim(PrimitiveType.Cube, "Door", hut, new Vector3(1.21f, 0.55f, 0f), new Vector3(0.05f, 1.1f, 0.7f), Mat("FenceDark", new Color(0.55f, 0.32f, 0.18f)), false);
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
            var log = Prim(PrimitiveType.Cylinder, "Log", wood.transform, new Vector3(0f, 0.13f, 0f), new Vector3(0.26f, 0.3f, 0.26f), Mat("Log", new Color(0.62f, 0.4f, 0.22f)), false);
            log.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

            var stone = new GameObject("StoneItem").AddComponent<StackItem>();
            stone.transform.SetParent(pool.transform, false);
            Prim(PrimitiveType.Cube, "Block", stone.transform, new Vector3(0f, 0.13f, 0f), new Vector3(0.45f, 0.26f, 0.38f), Mat("StoneBlock", new Color(0.55f, 0.57f, 0.62f)), false);

            var plank = new GameObject("PlankItem").AddComponent<StackItem>();
            plank.transform.SetParent(pool.transform, false);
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
            cam.clearFlags = CameraClearFlags.SolidColor;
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

            // Coins, top-left.
            var coinPanel = UiRect("Coins", canvasRt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -140f), new Vector2(330f, 100f));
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
            stackText = Text("StackCount", canvasRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(500f, 90f), 56f, TextAlignmentOptions.Center);

            // Settings (pause) button, top-right.
            settingsButton = MakeButton(canvasRt, "SettingsButton", "II", new Vector2(1f, 1f), new Vector2(-90f, -140f), new Vector2(110f, 110f), new Color(0.1f, 0.08f, 0.06f, 0.6f), 48f);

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

        private static void EnsureFolder(string path)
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
