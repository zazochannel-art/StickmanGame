using System;
using System.Reflection;
using EchoRun.Gameplay;
using EchoRun.Levels;
using EchoRun.Player;
using EchoRun.UI;
using TMPro;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EchoRun.EditorTools
{
    /// <summary>
    /// Milestone 4: builds the main menu scene, the level catalog, and rebuilds the tutorial level
    /// with checkpoints, a jump section after the door, the HUD, pause menu, results screen,
    /// settings and on-screen touch controls.
    /// Menu: Echo Run > Milestone 4 > Build Menus and Tutorial Level.
    /// </summary>
    public static class Milestone4Setup
    {
        internal const string LevelsSettingsFolder = "Assets/Settings/Levels";
        internal const string CatalogPath = LevelsSettingsFolder + "/LevelCatalog.asset";
        internal const string MainMenuSceneName = "MainMenu";
        internal const string MainMenuScenePath = Milestone1Setup.ScenesFolder + "/" + MainMenuSceneName + ".unity";
        internal const string TutorialLevelId = "L01_Tutorial";

        internal const string BuildMenuPath = "Echo Run/Milestone 4/Build Menus and Tutorial Level";

        /// <summary>Parts of the generated main menu that later milestones extend before it is saved.</summary>
        internal struct MenuParts
        {
            public Canvas Canvas;
            public RectTransform SafeArea;
            public RectTransform ButtonColumn;
            public Button PlayButton;
            public MainMenuController Menu;
            public LevelCatalog Catalog;
        }

        [MenuItem(BuildMenuPath)]
        public static void BuildAll()
        {
            if (!CheckPrerequisites(BuildMenuPath)) return;
            BuildScenes(null, null);
            Debug.Log("[Echo Run] Milestone 4 built. MainMenu is open: press Play, then Play > 1. Tutorial. " +
                      "Escape pauses. To try touch controls in the Editor: Settings > Touch controls: ON.");
        }

        /// <summary>TMP resources, input actions, earlier milestones, overwrite confirmations. False = stop.</summary>
        internal static bool CheckPrerequisites(string rerunMenuPath)
        {
            if (!EnsureTextMeshProResources(rerunMenuPath)) return false;
            if (Milestone2Setup.FindAction("Player/Pause") == null)
            {
                EditorUtility.DisplayDialog("Echo Run setup",
                    $"Action Player/Pause is missing in {Milestone1Setup.InputActionsPath}. Pull the Milestone 4 version of the file.", "OK");
                return false;
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MainMenuScenePath) != null &&
                !EditorUtility.DisplayDialog("Echo Run setup", $"{MainMenuScenePath} already exists. Replace it?", "Replace", "Cancel"))
                return false;
            foreach (LevelDefinition def in LevelDefinitions.All)
            {
                if (def.ScenePath == Milestone3Setup.TutorialScenePath) continue; // asked by ConfirmAndPrepare
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(def.ScenePath) != null &&
                    !EditorUtility.DisplayDialog("Echo Run setup", $"{def.ScenePath} already exists. Replace it?", "Replace", "Cancel"))
                    return false;
            }
            return Milestone3Setup.ConfirmAndPrepare();
        }

        /// <summary>
        /// Builds and saves every level in <see cref="LevelDefinitions.All"/> and the main menu. The optional
        /// callbacks let later milestones add to each scene before it is saved (level: scene + its UI safe area).
        /// </summary>
        internal static void BuildScenes(Action<Milestone3Setup.TutorialScene, RectTransform> extendLevel, Action<MenuParts> extendMenu)
        {
            LevelCatalog catalog = LoadOrCreateCatalog();

            foreach (LevelDefinition def in LevelDefinitions.All)
            {
                // Geometry, puzzles, goal and checkpoints are level-specific; the rest is shared.
                Checkpoint[] checkpointList = def.Build(out Milestone3Setup.TutorialScene level);
                CheckpointSystem checkpoints = CreateCheckpointSystem(level, checkpointList);
                RectTransform levelSafeArea = AddLevelUi(level, checkpoints, catalog);
                extendLevel?.Invoke(level, levelSafeArea);
                // Art style: islands, water, sky (visual only; colliders unchanged).
                VisualStyle.ApplyToLevel(level, def.Id);
                // Milestone 6: sound, effects, FPS overlay.
                Milestone6Content.AddFeedback(level, checkpoints, levelSafeArea);
                Milestone3Setup.SaveLevelScene(level, def.ScenePath);
            }

            BuildMainMenuScene(catalog, extendMenu);

            // Build order: main menu first (index 0 = the scene the app starts with), then the levels in order.
            for (int i = LevelDefinitions.All.Length - 1; i >= 0; i--)
                Milestone3Setup.AddSceneFirstInBuildSettings(LevelDefinitions.All[i].ScenePath);
            Milestone3Setup.AddSceneFirstInBuildSettings(MainMenuScenePath);
            AssetDatabase.SaveAssets();

            EditorSceneManager.OpenScene(MainMenuScenePath);
        }

        /// <summary>The tutorial: Milestone 3 puzzle, Milestone 4 jump section, Milestone 6 moving platform.</summary>
        internal static Checkpoint[] BuildTutorial(out Milestone3Setup.TutorialScene level)
        {
            level = Milestone3Setup.BuildTutorialScene();
            Checkpoint[] jump = AddJumpSectionAndCheckpoints(level);
            Checkpoint moving = Milestone6Content.AddMovingPlatformSection(level);
            return new[] { jump[0], jump[1], moving };
        }

        private static CheckpointSystem CreateCheckpointSystem(Milestone3Setup.TutorialScene t, Checkpoint[] list)
        {
            var go = new GameObject("CheckpointSystem");
            go.transform.SetParent(t.Systems.transform, false);
            var system = go.AddComponent<CheckpointSystem>();
            Milestone1Setup.SetFields(system,
                ("level", t.LevelController),
                ("player", t.Player.GetComponent<PlayerMotor>()),
                ("followCamera", t.AxisController.GetComponent<CinemachineCamera>()),
                ("checkpoints", (Object[])list));
            return system;
        }

        [MenuItem("Echo Run/Milestone 4/Delete Save File")]
        public static void DeleteSaveFile()
        {
            string path = System.IO.Path.Combine(Application.persistentDataPath, SaveSystem.SaveService.FileName);
            if (!EditorUtility.DisplayDialog("Echo Run", $"Delete the save file (progress, checkpoints, settings)?\n{path}", "Delete", "Cancel")) return;
            foreach (string p in new[] { path, path + ".bak", path + ".tmp" })
            {
                if (System.IO.File.Exists(p)) System.IO.File.Delete(p);
            }
            if (Application.isPlaying) SaveSystem.SaveService.Load();
            Debug.Log("[Echo Run] Save file deleted.");
        }

        // ------------------------------------------------------------------ prerequisites

        /// <summary>
        /// TextMeshPro needs its "Essential Resources" (default font and shaders) in the project.
        /// Imports them without a dialog if missing; the import finishes after this call returns,
        /// so the user is asked to run the menu again.
        /// </summary>
        private static bool EnsureTextMeshProResources(string rerunMenuPath)
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0 && TMP_Settings.defaultFontAsset != null) return true;

            Type importer = Type.GetType("TMPro.TMP_PackageResourceImporter, Unity.TextMeshPro.Editor");
            MethodInfo import = importer?.GetMethod("ImportResources", BindingFlags.Public | BindingFlags.Static, null,
                new[] { typeof(bool), typeof(bool), typeof(bool) }, null);
            if (import != null)
            {
                import.Invoke(null, new object[] { true, false, false });
                EditorUtility.DisplayDialog("Echo Run setup",
                    "TextMeshPro Essential Resources are being imported (needed for UI text).\n\n" +
                    $"When the import finishes, run {rerunMenuPath.Replace("/", " > ")} again.", "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("Echo Run setup",
                    "TextMeshPro Essential Resources are missing.\n\nImport them with Window > TextMeshPro > Import TMP Essential Resources, " +
                    $"then run {rerunMenuPath.Replace("/", " > ")} again.", "OK");
            }
            return false;
        }

        private static LevelCatalog LoadOrCreateCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog == null)
            {
                Milestone1Setup.EnsureFolder(LevelsSettingsFolder);
                catalog = ScriptableObject.CreateInstance<LevelCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.mainMenuScene = MainMenuSceneName;
            // Add missing built-in levels at their place in the order; entries you added yourself are kept.
            var list = new System.Collections.Generic.List<LevelEntry>(catalog.levels ?? new LevelEntry[0]);
            for (int i = 0; i < LevelDefinitions.All.Length; i++)
            {
                LevelDefinition def = LevelDefinitions.All[i];
                if (list.Exists(e => e != null && e.levelId == def.Id)) continue;
                list.Insert(Mathf.Min(i, list.Count), new LevelEntry { levelId = def.Id, displayName = def.DisplayName, sceneName = def.SceneName });
            }
            catalog.levels = list.ToArray();
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        // ------------------------------------------------------------------ level additions

        /// <summary>
        /// After the door: checkpoint 0, a 2.5 m gap (single jump), a small platform with
        /// checkpoint 1, a 4.5 m gap (needs the double jump), then the goal platform.
        /// Falling into a gap respawns at the last checkpoint instead of the level start.
        /// </summary>
        private static Checkpoint[] AddJumpSectionAndCheckpoints(Milestone3Setup.TutorialScene t)
        {
            Material platform = Milestone1Setup.LoadOrCreateMaterial("M_Platform", new Color(0.78f, 0.82f, 0.88f), 0.2f);
            Material idle = Milestone1Setup.LoadOrCreateMaterial("M_CheckpointIdle", new Color(0.55f, 0.58f, 0.62f), 0.3f);
            Material active = Milestone1Setup.LoadOrCreateMaterial("M_CheckpointActive", new Color(0.2f, 0.9f, 1f), 0.5f);

            // Finish platform from Milestone 3 spans z 16..23 (top at y = 0).
            Milestone1Setup.Block(t.Level, "JumpPlatformA", new Vector3(0f, -0.5f, 27f), new Vector3(4f, 1f, 3f), platform);   // z 25.5..28.5 (2.5 m gap)
            Milestone1Setup.Block(t.Level, "GoalPlatform", new Vector3(0f, -0.5f, 36f), new Vector3(6f, 1f, 6f), platform);    // z 33..39 (4.5 m gap)
            t.Goal.transform.position = new Vector3(0f, 0f, 37f);

            Checkpoint cp0 = CreateCheckpoint(t.Level, 0, new Vector3(0f, 0f, 20.5f), new Vector2(6f, 1f), idle, active);
            Checkpoint cp1 = CreateCheckpoint(t.Level, 1, new Vector3(0f, 0f, 27f), new Vector2(4f, 1f), idle, active);

            return new[] { cp0, cp1 };
        }

        internal static Checkpoint CreateCheckpoint(Transform parent, int index, Vector3 position, Vector2 triggerSize, Material idle, Material active)
        {
            var root = new GameObject($"Checkpoint_{index}");
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.5f, 0f);
            trigger.size = new Vector3(triggerSize.x, 3f, triggerSize.y);

            // Flag at the left edge: pole + flag cloth (the cloth changes colour when reached). No colliders.
            float x = -triggerSize.x * 0.5f + 0.3f;
            Transform pole = Milestone1Setup.CreatePrimitive(PrimitiveType.Cylinder, "Pole", root.transform, idle);
            pole.localPosition = new Vector3(x, 1.1f, 0f);
            pole.localScale = new Vector3(0.08f, 1.1f, 0.08f);
            Transform flag = Milestone1Setup.CreatePrimitive(PrimitiveType.Cube, "Flag", root.transform, idle);
            flag.localPosition = new Vector3(x + 0.35f, 1.9f, 0f);
            flag.localScale = new Vector3(0.6f, 0.4f, 0.04f);

            var spawn = new GameObject("SpawnPoint").transform;
            spawn.SetParent(root.transform, false);
            spawn.localPosition = new Vector3(0f, 0.05f, 0f); // facing +Z, along the level

            var checkpoint = root.AddComponent<Checkpoint>();
            Milestone1Setup.SetFields(checkpoint,
                ("spawnPoint", spawn),
                ("indicator", flag.GetComponent<MeshRenderer>()),
                ("inactiveMaterial", idle),
                ("activeMaterial", active));
            SetInt(checkpoint, "index", index);
            return checkpoint;
        }

        // ------------------------------------------------------------------ level UI

        private static RectTransform AddLevelUi(Milestone3Setup.TutorialScene t, CheckpointSystem checkpoints, LevelCatalog catalog)
        {
            // Gameplay links.
            Milestone1Setup.SetFields(t.LevelController,
                ("checkpoints", checkpoints),
                ("pauseAction", Milestone2Setup.FindAction("Player/Pause")));

            GameObject cameraGo = t.AxisController.gameObject;
            var touchLook = cameraGo.AddComponent<TouchCameraLook>();
            Milestone1Setup.SetFields(touchLook, ("orbit", cameraGo.GetComponent<CinemachineOrbitalFollow>()));
            var cameraSettings = cameraGo.AddComponent<CameraSettingsApplier>();
            Milestone1Setup.SetFields(cameraSettings, ("axisController", t.AxisController));

            EchoUiBuilder.CreateEventSystem();
            Canvas canvas = EchoUiBuilder.CreateCanvas("GameUI");
            RectTransform safe = EchoUiBuilder.Stretch(EchoUiBuilder.Rect("SafeArea", canvas.transform));
            safe.gameObject.AddComponent<SafeAreaFitter>();

            // ---- touch controls (first child = drawn behind the HUD and menus)
            RectTransform touchRoot = EchoUiBuilder.Stretch(EchoUiBuilder.Rect("TouchControls", safe));
            Button pauseButton = BuildTouchControls(touchRoot, touchLook, out TextMeshProUGUI echoLabel);
            touchRoot.gameObject.SetActive(false);
            var touchView = canvas.gameObject.AddComponent<TouchControlsView>();
            Milestone1Setup.SetFields(touchView, ("controlsRoot", touchRoot.gameObject));

            // ---- HUD
            RectTransform hud = EchoUiBuilder.Stretch(EchoUiBuilder.Rect("HUD", safe));
            var timer = EchoUiBuilder.Text("Timer", hud, "0.0", 56f, TextAlignmentOptions.Left);
            EchoUiBuilder.Place(timer.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -24f), new Vector2(400f, 70f));
            var echoState = EchoUiBuilder.Text("EchoState", hud, "Echo ready", 38f, TextAlignmentOptions.Left);
            EchoUiBuilder.Place(echoState.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -96f), new Vector2(600f, 56f));

            RectTransform recordBar = EchoUiBuilder.Place(EchoUiBuilder.Rect("RecordBar", hud), new Vector2(0f, 1f), new Vector2(40f, -158f), new Vector2(420f, 22f));
            EchoUiBuilder.AddImage(recordBar, new Color(0f, 0f, 0f, 0.5f), EchoUiBuilder.UISprite);
            RectTransform fillRt = EchoUiBuilder.Stretch(EchoUiBuilder.Rect("Fill", recordBar));
            Image fill = EchoUiBuilder.AddImage(fillRt, new Color(1f, 0.35f, 0.3f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;
            recordBar.gameObject.SetActive(false);

            var toast = EchoUiBuilder.Text("Toast", hud, "Checkpoint", 64f, TextAlignmentOptions.Center, new Color(0.2f, 0.9f, 1f));
            EchoUiBuilder.Place(toast.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(900f, 90f));

            var hudController = canvas.gameObject.AddComponent<HudController>();
            Milestone1Setup.SetFields(hudController,
                ("level", t.LevelController),
                ("echoManager", t.EchoManager),
                ("checkpoints", checkpoints),
                ("timerText", timer),
                ("echoStateText", echoState),
                ("recordFill", fill),
                ("recordBar", recordBar.gameObject),
                ("toastText", toast),
                ("pauseButton", pauseButton),
                ("echoButtonLabel", echoLabel));

            // ---- settings (shared by pause menu)
            SettingsPanel settings = BuildSettingsPanel(safe);

            // ---- pause menu
            RectTransform pausePanel = EchoUiBuilder.Panel("PausePanel", safe, new Vector2(760f, 880f), out RectTransform pauseBox);
            EchoUiBuilder.Prefer(EchoUiBuilder.Text("Title", pauseBox, "PAUSED", 72f), 100f);
            Button resume = EchoUiBuilder.Button("Resume", pauseBox, "Resume");
            Button restartCp = EchoUiBuilder.Button("RestartCheckpoint", pauseBox, "Restart from checkpoint");
            Button restartLevel = EchoUiBuilder.Button("RestartLevel", pauseBox, "Restart level");
            Button settingsButton = EchoUiBuilder.Button("Settings", pauseBox, "Settings");
            Button menuButton = EchoUiBuilder.Button("MainMenu", pauseBox, "Main menu");
            pausePanel.gameObject.SetActive(false);

            var pauseMenu = canvas.gameObject.AddComponent<PauseMenu>();
            Milestone1Setup.SetFields(pauseMenu,
                ("level", t.LevelController),
                ("catalog", catalog),
                ("panel", pausePanel.gameObject),
                ("settingsPanel", settings),
                ("resumeButton", resume),
                ("restartCheckpointButton", restartCp),
                ("restartLevelButton", restartLevel),
                ("settingsButton", settingsButton),
                ("mainMenuButton", menuButton));

            // ---- level complete
            RectTransform donePanel = EchoUiBuilder.Panel("LevelCompletePanel", safe, new Vector2(760f, 860f), out RectTransform doneBox);
            EchoUiBuilder.Prefer(EchoUiBuilder.Text("Title", doneBox, "LEVEL COMPLETE", 64f, TextAlignmentOptions.Center, new Color(1f, 0.85f, 0.2f)), 90f);
            var timeText = EchoUiBuilder.Text("Time", doneBox, "Time  0:00.00", 48f);
            EchoUiBuilder.Prefer(timeText, 64f);
            var bestText = EchoUiBuilder.Text("Best", doneBox, "Best  0:00.00", 40f, TextAlignmentOptions.Center, new Color(0.8f, 0.85f, 0.9f));
            EchoUiBuilder.Prefer(bestText, 56f);
            var badge = EchoUiBuilder.Text("NewRecord", doneBox, "NEW RECORD!", 44f, TextAlignmentOptions.Center, new Color(0.2f, 0.95f, 0.4f));
            EchoUiBuilder.Prefer(badge, 60f);
            Button next = EchoUiBuilder.Button("Next", doneBox, "Next level");
            Button retry = EchoUiBuilder.Button("Retry", doneBox, "Play again");
            Button doneMenu = EchoUiBuilder.Button("MainMenu", doneBox, "Main menu");
            donePanel.gameObject.SetActive(false);

            var complete = canvas.gameObject.AddComponent<LevelCompletePanel>();
            Milestone1Setup.SetFields(complete,
                ("level", t.LevelController),
                ("catalog", catalog),
                ("panel", donePanel.gameObject),
                ("timeText", timeText),
                ("bestText", bestText),
                ("newRecordBadge", badge.gameObject),
                ("nextButton", next),
                ("retryButton", retry),
                ("mainMenuButton", doneMenu));

            // Settings must draw above the pause panel.
            settings.transform.SetAsLastSibling();
            return safe;
        }

        /// <summary>
        /// Left: virtual joystick (gamepad left stick -> Move). Right half: drag to look. Bottom right:
        /// Jump (south), Dash (east), Echo (north), Delete Echo (west). Top right: pause.
        /// </summary>
        private static Button BuildTouchControls(RectTransform root, TouchCameraLook look, out TextMeshProUGUI echoLabel)
        {
            RectTransform lookArea = EchoUiBuilder.Rect("LookArea", root);
            lookArea.anchorMin = new Vector2(0.4f, 0f);
            lookArea.anchorMax = new Vector2(1f, 1f);
            lookArea.offsetMin = Vector2.zero;
            lookArea.offsetMax = Vector2.zero;
            EchoUiBuilder.AddImage(lookArea, new Color(0f, 0f, 0f, 0f), raycast: true); // invisible but receives touches
            var lookComponent = lookArea.gameObject.AddComponent<TouchLookArea>();
            Milestone1Setup.SetFields(lookComponent, ("cameraLook", look));

            RectTransform stickBase = EchoUiBuilder.Place(EchoUiBuilder.Rect("StickBase", root), new Vector2(0f, 0f), new Vector2(110f, 90f), new Vector2(320f, 320f));
            EchoUiBuilder.AddImage(stickBase, new Color(1f, 1f, 1f, 0.18f), EchoUiBuilder.KnobSprite);
            RectTransform knob = EchoUiBuilder.Place(EchoUiBuilder.Rect("StickKnob", stickBase), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 170f));
            knob.pivot = new Vector2(0.5f, 0.5f);
            EchoUiBuilder.AddImage(knob, new Color(1f, 1f, 1f, 0.55f), EchoUiBuilder.KnobSprite, raycast: true);
            var stick = knob.gameObject.AddComponent<OnScreenStick>();
            var so = new SerializedObject(stick);
            so.FindProperty("m_ControlPath").stringValue = "<Gamepad>/leftStick";
            so.FindProperty("m_MovementRange").floatValue = 120f;
            so.ApplyModifiedPropertiesWithoutUndo();

            TouchButton(root, "JumpButton", "JUMP", "<Gamepad>/buttonSouth", new Vector2(-70f, 70f), 230f, new Color(0.3f, 0.65f, 1f, 0.6f));
            TouchButton(root, "DashButton", "DASH", "<Gamepad>/buttonEast", new Vector2(-330f, 50f), 170f, new Color(1f, 0.6f, 0.15f, 0.6f));
            echoLabel = TouchButton(root, "EchoButton", "ECHO", "<Gamepad>/buttonNorth", new Vector2(-100f, 330f), 170f, new Color(0.45f, 0.85f, 1f, 0.6f));
            TouchButton(root, "DeleteEchoButton", "DEL", "<Gamepad>/buttonWest", new Vector2(-310f, 270f), 130f, new Color(1f, 0.35f, 0.3f, 0.55f));

            Button pause = EchoUiBuilder.Button("PauseButton", root, "II", 52f, 110f);
            EchoUiBuilder.Place((RectTransform)pause.transform, new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(120f, 110f));
            Object.DestroyImmediate(pause.GetComponent<LayoutElement>());
            return pause;
        }

        private static TextMeshProUGUI TouchButton(RectTransform root, string name, string label, string controlPath, Vector2 position, float size, Color color)
        {
            RectTransform rt = EchoUiBuilder.Place(EchoUiBuilder.Rect(name, root), new Vector2(1f, 0f), position, new Vector2(size, size));
            EchoUiBuilder.AddImage(rt, color, EchoUiBuilder.KnobSprite, raycast: true);
            var button = rt.gameObject.AddComponent<OnScreenButton>();
            var so = new SerializedObject(button);
            so.FindProperty("m_ControlPath").stringValue = controlPath;
            so.ApplyModifiedPropertiesWithoutUndo();
            TextMeshProUGUI text = EchoUiBuilder.Text("Label", rt, label, size * 0.2f, TextAlignmentOptions.Center, Color.white);
            EchoUiBuilder.Stretch(text.rectTransform);
            return text;
        }

        private static SettingsPanel BuildSettingsPanel(RectTransform parent)
        {
            RectTransform panel = EchoUiBuilder.Panel("SettingsPanel", parent, new Vector2(1100f, 920f), out RectTransform box);
            EchoUiBuilder.Prefer(EchoUiBuilder.Text("Title", box, "SETTINGS", 64f), 90f);

            Slider sensitivity = SliderRow(box, "Sensitivity", "Camera sensitivity", out TextMeshProUGUI sensitivityValue);
            Slider volume = SliderRow(box, "Volume", "Volume", out TextMeshProUGUI volumeValue);

            Button invert = EchoUiBuilder.Button("InvertY", box, "Invert camera Y: OFF", 40f, 90f);
            Button touch = EchoUiBuilder.Button("TouchControls", box, "Touch controls: AUTO", 40f, 90f);
            Button fps = EchoUiBuilder.Button("FrameRate", box, "Frame rate: 60 FPS", 40f, 90f);
            Button back = EchoUiBuilder.Button("Back", box, "Back", 44f, 100f);

            var settings = panel.gameObject.AddComponent<SettingsPanel>();
            Milestone1Setup.SetFields(settings,
                ("sensitivitySlider", sensitivity),
                ("sensitivityValue", sensitivityValue),
                ("volumeSlider", volume),
                ("volumeValue", volumeValue),
                ("invertYButton", invert),
                ("invertYLabel", invert.GetComponentInChildren<TextMeshProUGUI>()),
                ("touchControlsButton", touch),
                ("touchControlsLabel", touch.GetComponentInChildren<TextMeshProUGUI>()),
                ("frameRateButton", fps),
                ("frameRateLabel", fps.GetComponentInChildren<TextMeshProUGUI>()),
                ("backButton", back));
            panel.gameObject.SetActive(false);
            return settings;
        }

        private static Slider SliderRow(RectTransform box, string name, string label, out TextMeshProUGUI value)
        {
            RectTransform row = EchoUiBuilder.Row(name + "Row", box, 80f);
            var text = EchoUiBuilder.Text("Label", row, label, 38f, TextAlignmentOptions.Left);
            text.rectTransform.sizeDelta = new Vector2(400f, 60f);
            EchoUiBuilder.Prefer(text, width: 400f);
            Slider slider = EchoUiBuilder.Slider(name + "Slider", row);
            EchoUiBuilder.Prefer(slider, width: 360f, flexibleWidth: 1f);
            value = EchoUiBuilder.Text("Value", row, "1.0x", 38f, TextAlignmentOptions.Right);
            value.rectTransform.sizeDelta = new Vector2(140f, 60f);
            EchoUiBuilder.Prefer(value, width: 140f);
            return slider;
        }

        // ------------------------------------------------------------------ main menu

        private static void BuildMainMenuScene(LevelCatalog catalog, Action<MenuParts> extend)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            // Islands, water and sky behind the menu, the camera slowly circling them.
            VisualStyle.BuildMenuBackdrop();

            EchoUiBuilder.CreateEventSystem();
            Canvas canvas = EchoUiBuilder.CreateCanvas("MenuUI");
            RectTransform safe = EchoUiBuilder.Stretch(EchoUiBuilder.Rect("SafeArea", canvas.transform));
            safe.gameObject.AddComponent<SafeAreaFitter>();

            // ---- main panel
            RectTransform main = EchoUiBuilder.Stretch(EchoUiBuilder.Rect("MainPanel", safe));
            var title = EchoUiBuilder.Text("Title", main, "STICKMAN\n<size=70%><color=#4DA6FF>ECHO RUN</color></size>", 130f);
            EchoUiBuilder.Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1400f, 330f));
            // Dark outline: the title sits on a bright sky now.
            title.outlineWidth = 0.22f;
            title.outlineColor = new Color32(20, 40, 70, 255);

            RectTransform column = EchoUiBuilder.Place(EchoUiBuilder.Rect("Buttons", main), new Vector2(0.5f, 0f), new Vector2(0f, 80f), new Vector2(640f, 520f));
            var layout = column.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 24f;
            layout.childAlignment = TextAnchor.LowerCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            Button cont = EchoUiBuilder.Button("Continue", column, "Continue", 48f, 110f);
            Button play = EchoUiBuilder.Button("Play", column, "Play", 48f, 110f);
            Button settingsButton = EchoUiBuilder.Button("Settings", column, "Settings", 48f, 110f);
            Button quit = EchoUiBuilder.Button("Quit", column, "Quit", 48f, 110f);

            // ---- level select
            RectTransform selectPanel = EchoUiBuilder.Panel("LevelSelectPanel", safe, new Vector2(1000f, 920f), out RectTransform selectBox);
            EchoUiBuilder.Prefer(EchoUiBuilder.Text("Title", selectBox, "SELECT LEVEL", 64f), 90f);
            RectTransform list = EchoUiBuilder.Rect("List", selectBox);
            var listLayout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            listLayout.spacing = 18f;
            listLayout.childControlWidth = true;
            listLayout.childControlHeight = true;
            listLayout.childForceExpandWidth = true;
            listLayout.childForceExpandHeight = false;
            EchoUiBuilder.Prefer(list, 520f);
            Button template = EchoUiBuilder.Button("LevelButtonTemplate", list, "1. Level", 42f, 100f);
            template.gameObject.SetActive(false);
            Button selectBack = EchoUiBuilder.Button("Back", selectBox, "Back", 44f, 100f);
            selectPanel.gameObject.SetActive(false);

            var levelSelect = canvas.gameObject.AddComponent<LevelSelectView>();
            Milestone1Setup.SetFields(levelSelect,
                ("catalog", catalog),
                ("buttonTemplate", template),
                ("listRoot", list));

            SettingsPanel settings = BuildSettingsPanel(safe);

            var menu = canvas.gameObject.AddComponent<MainMenuController>();
            Milestone1Setup.SetFields(menu,
                ("catalog", catalog),
                ("mainPanel", main.gameObject),
                ("levelSelectPanel", selectPanel.gameObject),
                ("levelSelect", levelSelect),
                ("settingsPanel", settings),
                ("continueButton", cont),
                ("playButton", play),
                ("settingsButton", settingsButton),
                ("quitButton", quit),
                ("levelSelectBackButton", selectBack));

            var parts = new MenuParts
            {
                Canvas = canvas,
                SafeArea = safe,
                ButtonColumn = column,
                PlayButton = play,
                Menu = menu,
                Catalog = catalog,
            };
            extend?.Invoke(parts);
            Milestone6Content.AddToMenu(parts);
            // Settings must draw above everything else in the menu.
            settings.transform.SetAsLastSibling();

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        // ------------------------------------------------------------------ helpers

        private static void SetInt(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
