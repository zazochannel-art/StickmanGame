using System.Collections.Generic;
using System.IO;
using TimberHaven.CameraRig;
using TimberHaven.Economy;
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
    /// Builds the Milestone 1 camp scene from code: ground, fence, trees, rocks, market, three
    /// upgrade pads, the stickman, camera, HUD and joystick. Placeholder shapes only; art comes in Milestone 4.
    /// </summary>
    public static class Milestone1Builder
    {
        private const string Root = "Assets/TimberHaven/Generated";
        private const string ScenePath = "Assets/TimberHaven/Scenes/Camp.unity";
        private const string BalancePath = Root + "/GameBalance.asset";

        private static readonly Dictionary<string, Material> s_materials = new Dictionary<string, Material>();

        [MenuItem("Timber Haven/Milestone 1/Build Camp Scene")]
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

            BuildGround();
            BuildFence(12f);

            var pool = BuildItemPool();
            var cam = BuildCamera();
            var hud = BuildHud(out var joystick, out var coinText, out var coinPunch, out var stackText);
            var player = BuildPlayer(joystick, cam.transform);
            SetField(cam.GetComponent<CameraFollow>(), "target", player.transform);

            var counter = hud.AddComponent<CoinCounter>();
            SetField(counter, "text", coinText);
            SetField(counter, "punchTarget", coinPunch);
            var stackCounter = hud.AddComponent<StackCounter>();
            SetField(stackCounter, "stack", player);
            SetField(stackCounter, "text", stackText);

            BuildTrees();
            BuildRocks();
            BuildMarket(new Vector3(-6f, 0f, -7.5f), player, cam.transform);
            BuildUpgradePad(UpgradeIds.Capacity, new Vector3(2f, 0f, -8.5f), player, cam.transform);
            BuildUpgradePad(UpgradeIds.Speed, new Vector3(5.5f, 0f, -8.5f), player, cam.transform);
            BuildUpgradePad(UpgradeIds.Tool, new Vector3(9f, 0f, -8.5f), player, cam.transform);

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

        private static void BuildGround()
        {
            var meadow = Prim(PrimitiveType.Cube, "Meadow", null, new Vector3(0f, -0.6f, 0f), new Vector3(90f, 1f, 90f), Mat("Meadow", new Color(0.55f, 0.68f, 0.32f)));
            meadow.isStatic = true;
            var camp = Prim(PrimitiveType.Cube, "CampGround", null, new Vector3(0f, -0.5f, 0f), new Vector3(24f, 1f, 24f), Mat("Dirt", new Color(0.78f, 0.62f, 0.45f)));
            camp.isStatic = true;
        }

        private static void BuildFence(float half)
        {
            var root = new GameObject("Fence").transform;
            var wood = Mat("FenceWood", new Color(0.72f, 0.45f, 0.24f));
            var dark = Mat("FenceDark", new Color(0.55f, 0.32f, 0.18f));

            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2;
                float sign = side % 2 == 0 ? 1f : -1f;
                var center = alongX ? new Vector3(0f, 0f, sign * half) : new Vector3(sign * half, 0f, 0f);

                // One invisible wall per side keeps the player inside.
                var wall = new GameObject("Wall").AddComponent<BoxCollider>();
                wall.transform.SetParent(root, false);
                wall.transform.position = center + Vector3.up;
                wall.size = alongX ? new Vector3(half * 2f + 1f, 2f, 0.5f) : new Vector3(0.5f, 2f, half * 2f + 1f);

                for (float t = -half; t <= half + 0.01f; t += 0.8f)
                {
                    var pos = alongX ? new Vector3(t, 0.6f, center.z) : new Vector3(center.x, 0.6f, t);
                    var post = Prim(PrimitiveType.Cube, "Post", root, pos, new Vector3(0.28f, 1.2f, 0.28f), wood, false);
                    post.isStatic = true;
                }
                var rail = Prim(PrimitiveType.Cube, "Rail", root, center + Vector3.up * 0.75f,
                    alongX ? new Vector3(half * 2f, 0.14f, 0.12f) : new Vector3(0.12f, 0.14f, half * 2f), dark, false);
                rail.isStatic = true;
            }
        }

        private static void BuildTrees()
        {
            var root = new GameObject("Trees").transform;
            var trunk = Mat("Trunk", new Color(0.45f, 0.3f, 0.18f));
            var leaves = new[]
            {
                Mat("LeavesOrange", new Color(0.95f, 0.55f, 0.2f)),
                Mat("LeavesRed", new Color(0.85f, 0.32f, 0.2f)),
                Mat("LeavesYellow", new Color(0.97f, 0.78f, 0.3f)),
            };

            int i = 0;
            for (float x = -9f; x <= -2.9f; x += 3f)
            for (float z = 2.5f; z <= 8.6f; z += 3f)
            {
                var tree = new GameObject("Tree").transform;
                tree.SetParent(root, false);
                tree.position = new Vector3(x + (i % 2) * 0.6f, 0f, z);

                var col = tree.gameObject.AddComponent<CapsuleCollider>();
                col.radius = 0.3f;
                col.height = 2f;
                col.center = Vector3.up;

                var visual = new GameObject("Visual").transform;
                visual.SetParent(tree, false);
                Prim(PrimitiveType.Cylinder, "Trunk", visual, new Vector3(0f, 0.7f, 0f), new Vector3(0.35f, 0.7f, 0.35f), trunk, false);
                Prim(PrimitiveType.Sphere, "Crown", visual, new Vector3(0f, 2.1f, 0f), new Vector3(1.7f, 1.6f, 1.7f), leaves[i % leaves.Length], false);

                var node = tree.gameObject.AddComponent<ResourceNode>();
                SetField(node, "type", ResourceType.Wood);
                SetField(node, "yield", 4);
                SetField(node, "hitInterval", 0.45f);
                SetField(node, "regrowSeconds", 9f);
                SetField(node, "interactRadius", 1.7f);
                SetField(node, "visual", visual);
                i++;
            }
        }

        private static void BuildRocks()
        {
            var root = new GameObject("Rocks").transform;
            var stone = Mat("Rock", new Color(0.6f, 0.62f, 0.66f));
            var positions = new[] { new Vector3(5f, 0f, 5f), new Vector3(8.5f, 0f, 4f), new Vector3(6f, 0f, 8.5f), new Vector3(9.5f, 0f, 8f) };

            foreach (var p in positions)
            {
                var rock = new GameObject("Rock").transform;
                rock.SetParent(root, false);
                rock.position = p;

                var col = rock.gameObject.AddComponent<SphereCollider>();
                col.radius = 0.6f;
                col.center = Vector3.up * 0.4f;

                var visual = new GameObject("Visual").transform;
                visual.SetParent(rock, false);
                Prim(PrimitiveType.Sphere, "Boulder", visual, new Vector3(0f, 0.45f, 0f), new Vector3(1.5f, 1f, 1.3f), stone, false);
                Prim(PrimitiveType.Sphere, "Chunk", visual, new Vector3(0.55f, 0.25f, -0.35f), new Vector3(0.6f, 0.5f, 0.55f), stone, false);

                var node = rock.gameObject.AddComponent<ResourceNode>();
                SetField(node, "type", ResourceType.Stone);
                SetField(node, "yield", 3);
                SetField(node, "hitInterval", 0.65f);
                SetField(node, "regrowSeconds", 14f);
                SetField(node, "interactRadius", 1.8f);
                SetField(node, "dropHeight", 0.8f);
                SetField(node, "visual", visual);
            }
        }

        private static void BuildMarket(Vector3 at, CarryStack player, Transform cam)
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
        }

        private static void BuildUpgradePad(string id, Vector3 at, CarryStack player, Transform cam)
        {
            var root = new GameObject("Upgrade_" + id).transform;
            root.position = at;
            Prim(PrimitiveType.Cube, "Pad", root, new Vector3(0f, 0.03f, 0f), new Vector3(2.4f, 0.06f, 2.4f), Mat("UpgradePad", new Color(0.25f, 0.27f, 0.32f)), false);

            // Progress bar along the front edge, growing from the left.
            var barRoot = new GameObject("Bar").transform;
            barRoot.SetParent(root, false);
            barRoot.localPosition = new Vector3(-1.1f, 0.08f, -1.0f);
            Prim(PrimitiveType.Cube, "BarBack", root, new Vector3(0f, 0.07f, -1.0f), new Vector3(2.2f, 0.04f, 0.25f), Mat("BarBack", new Color(0.12f, 0.12f, 0.14f)), false);
            // barRoot sits on the left edge, so scaling it on X grows the bar to the right.
            Prim(PrimitiveType.Cube, "Fill", barRoot, new Vector3(1.1f, 0f, 0f), new Vector3(2.2f, 0.05f, 0.22f), Mat("BarFill", new Color(1f, 0.8f, 0.2f)), false);

            var text = Label(root, id, new Vector3(0f, 0.1f, 0.2f), cam, 4.5f);

            var pad = root.gameObject.AddComponent<UpgradePad>();
            SetField(pad, "upgradeId", id);
            SetField(pad, "radius", 1.2f);
            SetField(pad, "player", player);
            SetField(pad, "label", text);
            SetField(pad, "fillBar", barRoot);
        }

        // ---------------------------------------------------------------- player & items

        private static CarryStack BuildPlayer(VirtualJoystick joystick, Transform cam)
        {
            var go = new GameObject("Player");
            go.transform.position = new Vector3(0f, 0.05f, -2f);
            var cc = go.AddComponent<CharacterController>();
            cc.height = 1.7f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.85f, 0f);
            cc.stepOffset = 0.3f;

            var ink = Mat("Stickman", new Color(0.1f, 0.1f, 0.12f));
            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            Prim(PrimitiveType.Sphere, "Head", visual, new Vector3(0f, 1.5f, 0f), Vector3.one * 0.38f, ink, false);
            Prim(PrimitiveType.Capsule, "Body", visual, new Vector3(0f, 1.02f, 0f), new Vector3(0.12f, 0.3f, 0.12f), ink, false);
            Limb(visual, "LegL", new Vector3(-0.1f, 0.38f, 0f), 8f, ink);
            Limb(visual, "LegR", new Vector3(0.1f, 0.38f, 0f), -8f, ink);
            Limb(visual, "ArmL", new Vector3(-0.2f, 1.05f, 0f), 25f, ink);

            // Right arm holds the axe and swings on hits.
            var toolPivot = new GameObject("ToolPivot").transform;
            toolPivot.SetParent(visual, false);
            toolPivot.localPosition = new Vector3(0.22f, 1.25f, 0.05f);
            Prim(PrimitiveType.Capsule, "ArmR", toolPivot, new Vector3(0.05f, -0.22f, 0.05f), new Vector3(0.09f, 0.22f, 0.09f), ink, false);
            Prim(PrimitiveType.Cube, "Handle", toolPivot, new Vector3(0.08f, -0.35f, 0.3f), new Vector3(0.06f, 0.06f, 0.5f), Mat("Trunk", new Color(0.45f, 0.3f, 0.18f)), false);
            Prim(PrimitiveType.Cube, "Blade", toolPivot, new Vector3(0.08f, -0.28f, 0.52f), new Vector3(0.04f, 0.22f, 0.14f), Mat("Steel", new Color(0.8f, 0.82f, 0.86f)), false);

            // Backpack frame and the anchor the pile stands on.
            Prim(PrimitiveType.Cube, "Backpack", visual, new Vector3(0f, 1.05f, -0.22f), new Vector3(0.4f, 0.5f, 0.2f), Mat("Backpack", new Color(0.25f, 0.45f, 0.75f)), false);
            var anchor = new GameObject("StackAnchor").transform;
            anchor.SetParent(visual, false);
            anchor.localPosition = new Vector3(0f, 1.35f, -0.32f);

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

            SetField(pool, "woodTemplate", wood);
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
            var offset = new Vector3(0f, 14f, -10f);
            go.transform.position = offset;
            go.transform.rotation = Quaternion.LookRotation(-offset, Vector3.up);
            var follow = go.AddComponent<CameraFollow>();
            SetField(follow, "offset", offset);
            return cam;
        }

        // ---------------------------------------------------------------- UI

        private static GameObject BuildHud(out VirtualJoystick joystick, out TMP_Text coinText, out RectTransform coinPunch, out TMP_Text stackText)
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
            panelImg.color = new Color(0f, 0f, 0f, 0.45f);
            panelImg.raycastTarget = false;
            var coin = UiRect("CoinIcon", coinPanel, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(55f, 0f), new Vector2(70f, 70f));
            var coinImg = coin.gameObject.AddComponent<Image>();
            coinImg.sprite = knob;
            coinImg.color = new Color(1f, 0.82f, 0.2f);
            coinImg.raycastTarget = false;
            coinText = Text("Amount", coinPanel, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(50f, 0f), new Vector2(-110f, 0f), 64f, TextAlignmentOptions.MidlineLeft);
            coinPunch = coinPanel;

            // Backpack count, top-centre.
            stackText = Text("StackCount", canvasRt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(500f, 90f), 56f, TextAlignmentOptions.Center);

            // Dev reset, top-right (hidden in release builds).
            var reset = UiRect("DevReset", canvasRt, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-130f, -140f), new Vector2(200f, 80f));
            var resetImg = reset.gameObject.AddComponent<Image>();
            resetImg.color = new Color(0.6f, 0.15f, 0.15f, 0.7f);
            reset.gameObject.AddComponent<Button>();
            reset.gameObject.AddComponent<DevResetButton>();
            Text("Label", reset, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, 32f, TextAlignmentOptions.Center).text = "Reset save";

            return canvasGo;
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
            if (balance != null) return balance;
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
                case ResourceType r: p.enumValueIndex = (int)r; break;
                default: Debug.LogError($"Timber Haven builder: unsupported value for '{field}'."); break;
            }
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
