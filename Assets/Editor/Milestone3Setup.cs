using System.Collections.Generic;
using EchoRun.Echo;
using EchoRun.Gameplay;
using EchoRun.Levels;
using EchoRun.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace EchoRun.EditorTools
{
    /// <summary>
    /// Builds the first playable level, Assets/Scenes/L01_Tutorial.unity:
    ///
    ///   [Plate platform]          The player records an Echo while jumping onto the plate,
    ///         |  2.5 m gap         returns to the start, and the Echo replays and holds the plate.
    ///   [Start platform] ===14 m bridge===> [door] [goal]   (14 m is too far to jump or dash, see LevelReachTests)
    ///
    /// The plate extends the bridge and opens the door only while something stands on it.
    /// Menu: Echo Run > Milestone 3 > Build Tutorial Level. Requires Milestone 1 and 2 setup.
    /// </summary>
    public static class Milestone3Setup
    {
        internal const string TutorialScenePath = Milestone1Setup.ScenesFolder + "/L01_Tutorial.unity";

        internal struct LevelMaterials
        {
            public Material Platform, Start, PlateBase, PlateIdle, PlatePressed, PlateEchoOnly, Bridge, Door, Goal, GoalReached, Echo;
        }

        /// <summary>Objects of the generated tutorial scene that later milestones extend.</summary>
        internal struct TutorialScene
        {
            public Scene Scene;
            public GameObject Player;
            public Transform Level;
            public GameObject Systems;
            public LevelController LevelController;
            public EchoManager EchoManager;
            public Unity.Cinemachine.CinemachineInputAxisController AxisController;
            public LevelGoal Goal;
            public PressurePlate Plate;
        }

        [MenuItem("Echo Run/Milestone 3/Build Tutorial Level")]
        public static void BuildTutorialLevel()
        {
            if (!ConfirmAndPrepare()) return;
            TutorialScene built = BuildTutorialScene();
            SaveTutorialScene(built);
            Selection.activeGameObject = built.Plate.gameObject;
            Debug.Log("[Echo Run] Tutorial level created. Solve it: E (record) -> jump onto the plate -> E (stop). " +
                      "You return to the start, the blue Echo walks to the plate, the bridge extends and the door opens. Cross to the goal. R restarts.");
        }

        /// <summary>Checks Milestone 1/2 setup, asks before replacing the scene and saves open scenes. False = stop.</summary>
        internal static bool ConfirmAndPrepare()
        {
            if (!Milestone1Setup.ValidateEnvironment(showSuccessDialog: false)) return false;

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Milestone1Setup.PlayerPrefabPath);
            var echoPrefab = AssetDatabase.LoadAssetAtPath<EchoPlayback>(Milestone2Setup.EchoPrefabPath);
            var echoSettings = AssetDatabase.LoadAssetAtPath<EchoSettings>(Milestone2Setup.EchoSettingsPath);
            if (playerPrefab == null || playerPrefab.GetComponent<EchoRecorder>() == null || echoPrefab == null || echoSettings == null)
            {
                EditorUtility.DisplayDialog("Echo Run setup",
                    "Run Echo Run > Milestone 1 > Build Player and Test Scene and then Echo Run > Milestone 2 > Add Echo System first.", "OK");
                return false;
            }

            InputActionReference look = Milestone2Setup.FindAction("Player/Look");
            InputActionReference echoAction = Milestone2Setup.FindAction("Player/Echo");
            InputActionReference deleteAction = Milestone2Setup.FindAction("Player/DeleteEcho");
            InputActionReference restartAction = Milestone2Setup.FindAction("Player/Restart");
            if (look == null || echoAction == null || deleteAction == null || restartAction == null)
            {
                EditorUtility.DisplayDialog("Echo Run setup",
                    $"Actions Player/Look, Player/Echo, Player/DeleteEcho and Player/Restart must exist in {Milestone1Setup.InputActionsPath}.", "OK");
                return false;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TutorialScenePath) != null &&
                !EditorUtility.DisplayDialog("Echo Run setup", $"{TutorialScenePath} already exists. Replace it?", "Replace", "Cancel"))
                return false;

            return EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();
        }

        /// <summary>Creates the tutorial scene in memory (not saved). Call <see cref="ConfirmAndPrepare"/> first.</summary>
        internal static TutorialScene BuildTutorialScene()
        {
            LevelMaterials mats = CreateMaterials();
            TutorialScene t = BuildLevelBase("L01_Tutorial", new Vector3(0f, 0.05f, -2.5f));
            Transform level = t.Level;

            // ---------------------------------------------------------------- geometry
            Milestone1Setup.Block(level, "StartPlatform", new Vector3(0f, -0.5f, -1f), new Vector3(6f, 1f, 6f), mats.Start);
            Milestone1Setup.Block(level, "PlatePlatform", new Vector3(7.5f, -0.5f, -1f), new Vector3(4f, 1f, 4f), mats.Platform);
            Milestone1Setup.Block(level, "FinishPlatform", new Vector3(0f, -0.5f, 19.5f), new Vector3(6f, 1f, 7f), mats.Platform);

            ActivatableBridge bridge = CreateBridge(level, new Vector3(0f, 0f, 2f), length: 14f, width: 2.4f, mats);
            ActivatableDoor door = CreateDoor(level, new Vector3(0f, 0f, 17.5f), mats);
            t.Plate = CreatePlate(level, new Vector3(7.5f, 0f, -0.5f), mats, bridge, door);
            t.Goal = CreateGoal(level, new Vector3(0f, 0f, 21f), t.LevelController, mats);
            return t;
        }

        /// <summary>
        /// A new level scene in memory with everything except the level geometry: camera, player at
        /// <paramref name="spawnPosition"/>, Echo system, level controller (id <paramref name="levelId"/>) and an
        /// empty "Level" root for the geometry. Goal and Plate are left empty for the caller.
        /// </summary>
        internal static TutorialScene BuildLevelBase(string levelId, Vector3 spawnPosition)
        {
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Milestone1Setup.PlayerPrefabPath);
            var echoPrefab = AssetDatabase.LoadAssetAtPath<EchoPlayback>(Milestone2Setup.EchoPrefabPath);
            var echoSettings = AssetDatabase.LoadAssetAtPath<EchoSettings>(Milestone2Setup.EchoSettingsPath);
            InputActionReference look = Milestone2Setup.FindAction("Player/Look");
            InputActionReference echoAction = Milestone2Setup.FindAction("Player/Echo");
            InputActionReference deleteAction = Milestone2Setup.FindAction("Player/DeleteEcho");
            InputActionReference restartAction = Milestone2Setup.FindAction("Player/Restart");

            LevelMaterials mats = CreateMaterials();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Camera mainCamera = Camera.main;
            mainCamera.nearClipPlane = 0.1f;
            mainCamera.farClipPlane = 200f;
            mainCamera.gameObject.AddComponent<Unity.Cinemachine.CinemachineBrain>();

            var level = new GameObject("Level").transform;

            // ---------------------------------------------------------------- player + camera
            var spawn = new GameObject("PlayerSpawn").transform;
            spawn.position = spawnPosition;

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            Milestone1Setup.SetFields(player.GetComponent<PlayerFallRecovery>(), ("respawnPoint", spawn));
            Milestone1Setup.SetFields(player.GetComponent<PlayerMotor>(), ("cameraTransform", mainCamera.transform));

            var axisController = Milestone1Setup.CreateFollowCamera(player.transform.Find("CameraTarget"), look);

            // ---------------------------------------------------------------- systems
            var systems = new GameObject("GameSystems");

            var cursor = systems.AddComponent<Gameplay.CursorLockController>();
            Milestone1Setup.SetFields(cursor, ("enabledOnlyWhileLocked", new Object[] { axisController }));

            var marker = new GameObject("EchoRecordStartMarker");
            Transform disc = Milestone1Setup.CreatePrimitive(PrimitiveType.Cylinder, "Disc", marker.transform, mats.Echo);
            disc.localScale = new Vector3(1f, 0.01f, 1f);
            disc.localPosition = new Vector3(0f, 0.02f, 0f);
            disc.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var echoManagerGo = new GameObject("EchoManager");
            echoManagerGo.transform.SetParent(systems.transform, false);
            var echoManager = echoManagerGo.AddComponent<EchoManager>();
            Milestone1Setup.SetFields(echoManager,
                ("settings", echoSettings),
                ("recorder", player.GetComponent<EchoRecorder>()),
                ("echoPrefab", echoPrefab),
                ("recordStartMarker", marker),
                ("echoAction", echoAction),
                ("deleteEchoAction", deleteAction));

            var levelGo = new GameObject("LevelController");
            levelGo.transform.SetParent(systems.transform, false);
            var levelController = levelGo.AddComponent<LevelController>();
            Milestone1Setup.SetFields(levelController,
                ("playerInput", player.GetComponent<PlayerInputReader>()),
                ("echoManager", echoManager),
                ("restartAction", restartAction));
            var so = new SerializedObject(levelController);
            so.FindProperty("levelId").stringValue = levelId;
            so.ApplyModifiedPropertiesWithoutUndo();

            return new TutorialScene
            {
                Scene = scene,
                Player = player,
                Level = level,
                Systems = systems,
                LevelController = levelController,
                EchoManager = echoManager,
                AxisController = axisController,
            };
        }

        internal static void SaveLevelScene(TutorialScene built, string path)
        {
            EditorSceneManager.SaveScene(built.Scene, path);
            AssetDatabase.SaveAssets();
        }

        internal static void SaveTutorialScene(TutorialScene built)
        {
            EditorSceneManager.SaveScene(built.Scene, TutorialScenePath);
            AddSceneFirstInBuildSettings(TutorialScenePath);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------------ pieces

        internal static PressurePlate CreatePlate(Transform parent, Vector3 position, LevelMaterials m, params MonoBehaviour[] targets)
            => CreatePlate(parent, position, m, acceptPlayer: true, latch: false, targets);

        /// <summary>
        /// Pressure plate. <paramref name="acceptPlayer"/> false = only the Echo can press it (shown in blue).
        /// <paramref name="latch"/> true = stays pressed once pressed.
        /// </summary>
        internal static PressurePlate CreatePlate(Transform parent, Vector3 position, LevelMaterials m, bool acceptPlayer, bool latch, params MonoBehaviour[] targets)
        {
            var root = new GameObject("PressurePlate");
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            // Trigger volume above the plate: the player's capsule and the Echo's trigger capsule overlap it when standing on it.
            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 0.6f, 0f);
            trigger.size = new Vector3(1.8f, 1.2f, 1.8f);

            // Solid base the player stands on (top at y + 0.1).
            Milestone1Setup.Block(root.transform, "Base", position + new Vector3(0f, 0.05f, 0f), new Vector3(2.2f, 0.1f, 2.2f), m.PlateBase);

            // Visual top, no collider; sinks when pressed and swaps material.
            Material idle = acceptPlayer ? m.PlateIdle : m.PlateEchoOnly;
            Transform top = Milestone1Setup.CreatePrimitive(PrimitiveType.Cube, "Top", root.transform, idle);
            top.localPosition = new Vector3(0f, 0.14f, 0f);
            top.localScale = new Vector3(1.6f, 0.08f, 1.6f);

            var plate = root.AddComponent<PressurePlate>();
            Milestone1Setup.SetFields(plate,
                ("targets", ToObjects(targets)),
                ("plateTop", top),
                ("indicator", top.GetComponent<MeshRenderer>()),
                ("idleMaterial", idle),
                ("pressedMaterial", m.PlatePressed));
            var plateSo = new SerializedObject(plate);
            plateSo.FindProperty("acceptPlayer").boolValue = acceptPlayer;
            plateSo.FindProperty("latch").boolValue = latch;
            plateSo.ApplyModifiedPropertiesWithoutUndo();
            return plate;
        }

        internal static ActivatableBridge CreateBridge(Transform parent, Vector3 start, float length, float width, LevelMaterials m)
        {
            const float thickness = 0.4f;
            var root = new GameObject("Bridge");
            root.transform.SetParent(parent, false);
            root.transform.position = start;

            // Pivot at the start edge; Z scale = length. The child cube spans local z 0..1.
            var deck = new GameObject("Deck").transform;
            deck.SetParent(root.transform, false);
            deck.localScale = new Vector3(1f, 1f, length);
            var body = deck.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            GameObject slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.name = "Slab";
            slab.transform.SetParent(deck, false);
            slab.transform.localPosition = new Vector3(0f, -thickness * 0.5f, 0.5f);
            slab.transform.localScale = new Vector3(width, thickness, 1f);
            slab.GetComponent<MeshRenderer>().sharedMaterial = m.Bridge;

            // Faint outline of where the bridge will appear.
            Transform preview = Milestone1Setup.CreatePrimitive(PrimitiveType.Cube, "InactivePreview", root.transform, m.Echo);
            preview.localPosition = new Vector3(0f, -0.03f, length * 0.5f);
            preview.localScale = new Vector3(width, 0.04f, length);
            preview.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var bridge = root.AddComponent<ActivatableBridge>();
            Milestone1Setup.SetFields(bridge, ("deck", deck), ("inactivePreview", preview.gameObject));
            return bridge;
        }

        internal static ActivatableDoor CreateDoor(Transform parent, Vector3 position, LevelMaterials m)
        {
            var root = new GameObject("Door");
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            // Frame pillars just outside the finish platform, lintel above the opening.
            Milestone1Setup.Block(root.transform, "PillarLeft", position + new Vector3(-3.5f, 2f, 0f), new Vector3(1f, 6f, 0.6f), m.Door);
            Milestone1Setup.Block(root.transform, "PillarRight", position + new Vector3(3.5f, 2f, 0f), new Vector3(1f, 6f, 0.6f), m.Door);
            Milestone1Setup.Block(root.transform, "Lintel", position + new Vector3(0f, 4.5f, 0f), new Vector3(8f, 1f, 0.6f), m.Door);

            // Leaf: 6 m wide, 4 m tall (taller than a double jump), slides up into the lintel.
            var leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leaf.name = "Leaf";
            leaf.transform.SetParent(root.transform, false);
            leaf.transform.localPosition = new Vector3(0f, 2f, 0f);
            leaf.transform.localScale = new Vector3(6f, 4f, 0.4f);
            leaf.GetComponent<MeshRenderer>().sharedMaterial = m.Door;
            var body = leaf.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;

            var door = root.AddComponent<ActivatableDoor>();
            Milestone1Setup.SetFields(door, ("leaf", leaf.transform));
            var so = new SerializedObject(door);
            so.FindProperty("openOffset").vector3Value = new Vector3(0f, 4.2f, 0f);
            so.ApplyModifiedPropertiesWithoutUndo();
            return door;
        }

        internal static LevelGoal CreateGoal(Transform parent, Vector3 position, LevelController level, LevelMaterials m)
        {
            var root = new GameObject("Goal");
            root.transform.SetParent(parent, false);
            root.transform.position = position;

            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, 1.5f, 0f);
            trigger.size = new Vector3(2.5f, 3f, 2.5f);

            Transform beacon = Milestone1Setup.CreatePrimitive(PrimitiveType.Cylinder, "Beacon", root.transform, m.Goal);
            beacon.localPosition = new Vector3(0f, 1.5f, 0f);
            beacon.localScale = new Vector3(0.5f, 1.5f, 0.5f);
            Transform pad = Milestone1Setup.CreatePrimitive(PrimitiveType.Cylinder, "Pad", root.transform, m.Goal);
            pad.localPosition = new Vector3(0f, 0.02f, 0f);
            pad.localScale = new Vector3(2.2f, 0.02f, 2.2f);

            var goal = root.AddComponent<LevelGoal>();
            Milestone1Setup.SetFields(goal,
                ("level", level),
                ("beacon", beacon.GetComponent<MeshRenderer>()),
                ("reachedMaterial", m.GoalReached));
            return goal;
        }

        // ------------------------------------------------------------------ helpers

        internal static LevelMaterials CreateMaterials()
        {
            return new LevelMaterials
            {
                Platform = Milestone1Setup.LoadOrCreateMaterial("M_Platform", new Color(0.78f, 0.82f, 0.88f), 0.2f),
                Start = Milestone1Setup.LoadOrCreateMaterial("M_StartPlatform", new Color(0.55f, 0.6f, 0.68f), 0.15f),
                PlateBase = Milestone1Setup.LoadOrCreateMaterial("M_PlateBase", new Color(0.25f, 0.27f, 0.3f), 0.3f),
                PlateIdle = Milestone1Setup.LoadOrCreateMaterial("M_PlateIdle", new Color(1f, 0.6f, 0.1f), 0.4f),
                PlatePressed = Milestone1Setup.LoadOrCreateMaterial("M_PlatePressed", new Color(0.2f, 0.9f, 0.35f), 0.4f),
                PlateEchoOnly = Milestone1Setup.LoadOrCreateMaterial("M_PlateEchoOnly", new Color(0.3f, 0.65f, 1f), 0.4f),
                Bridge = Milestone1Setup.LoadOrCreateMaterial("M_Bridge", new Color(0.3f, 0.6f, 1f), 0.3f),
                Door = Milestone1Setup.LoadOrCreateMaterial("M_Door", new Color(0.45f, 0.35f, 0.6f), 0.2f),
                Goal = Milestone1Setup.LoadOrCreateMaterial("M_Goal", new Color(1f, 0.85f, 0.2f), 0.5f),
                GoalReached = Milestone1Setup.LoadOrCreateMaterial("M_GoalReached", new Color(0.2f, 0.95f, 0.4f), 0.5f),
                Echo = Milestone2Setup.LoadOrCreateEchoMaterial(),
            };
        }

        private static Object[] ToObjects(MonoBehaviour[] behaviours)
        {
            var result = new Object[behaviours.Length];
            for (int i = 0; i < behaviours.Length; i++) result[i] = behaviours[i];
            return result;
        }

        internal static void AddSceneFirstInBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
