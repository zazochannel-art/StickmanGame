using System.Collections.Generic;
using EchoRun.Gameplay;
using EchoRun.Player;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace EchoRun.EditorTools
{
    /// <summary>
    /// One-click builder for Milestone 1 content, so nothing has to be wired by hand:
    /// materials, the movement settings asset, the placeholder stickman prefab and a movement test
    /// scene with a Cinemachine third-person camera.
    /// Menu: Echo Run > Milestone 1 > Build Player and Test Scene.
    /// Existing assets are reused; the prefab and scene are only replaced after a confirmation dialog.
    /// </summary>
    public static class Milestone1Setup
    {
        internal const string MaterialsFolder = "Assets/Materials";
        internal const string PrefabsFolder = "Assets/Prefabs";
        internal const string ScenesFolder = "Assets/Scenes";
        private const string PlayerSettingsFolder = "Assets/Settings/Player";

        internal const string InputActionsPath = "Assets/Settings/Input/EchoRunControls.inputactions";
        internal const string MovementSettingsPath = PlayerSettingsFolder + "/DefaultPlayerMovementSettings.asset";
        internal const string PlayerPrefabPath = PrefabsFolder + "/Player.prefab";
        internal const string ScenePath = ScenesFolder + "/M1_MovementTest.unity";

        internal const string UrpLitShader = "Universal Render Pipeline/Lit";

        private struct InputRefs
        {
            public InputActionReference Move, Look, Jump, Dash;
            public bool IsComplete => Move != null && Look != null && Jump != null && Dash != null;
        }

        internal struct Materials
        {
            public Material Stickman, Ground, Platform, Accent, Hazard;
        }

        [MenuItem("Echo Run/Milestone 1/Build Player and Test Scene")]
        public static void BuildAll()
        {
            if (!ValidateEnvironment(showSuccessDialog: false)) return;

            InputRefs input = LoadInputRefs();
            if (!input.IsComplete)
            {
                EditorUtility.DisplayDialog("Echo Run setup",
                    $"Could not find the actions Player/Move, Player/Look, Player/Jump and Player/Dash in\n{InputActionsPath}.\n\n" +
                    "Make sure the file exists and imported without errors (select it and check the Console).", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            EnsureFolder(MaterialsFolder);
            EnsureFolder(PrefabsFolder);
            EnsureFolder(ScenesFolder);
            EnsureFolder(PlayerSettingsFolder);

            Materials mats = CreateMaterials();
            PlayerMovementSettings settings = LoadOrCreateMovementSettings();
            GameObject playerPrefab = CreateOrReusePlayerPrefab(settings, input, mats.Stickman);
            if (playerPrefab == null) return;

            CreateTestScene(playerPrefab, input, mats);
        }

        [MenuItem("Echo Run/Milestone 1/Validate Project Setup")]
        public static void ValidateMenu() => ValidateEnvironment(showSuccessDialog: true);

        // ------------------------------------------------------------------ validation

        internal static bool ValidateEnvironment(bool showSuccessDialog)
        {
            var problems = new List<string>();

#if !ENABLE_INPUT_SYSTEM
            problems.Add("The Input System is not the active input handler. Set Edit > Project Settings > Player > " +
                         "Other Settings > Active Input Handling to 'Input System Package (New)' (or 'Both') and restart the Editor.");
#endif
            if (GraphicsSettings.currentRenderPipeline == null)
                problems.Add("No Scriptable Render Pipeline is active. This project expects URP: create the project from the " +
                             "'Universal 3D' template, or assign a URP asset in Project Settings > Graphics and Quality.");

            if (Shader.Find(UrpLitShader) == null)
                problems.Add($"Shader '{UrpLitShader}' was not found. Is the Universal RP package installed?");

            if (AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath) == null)
                problems.Add($"Input actions asset missing at {InputActionsPath}.");

            if (problems.Count > 0)
            {
                string message = "Fix these before building Milestone 1 content:\n\n- " + string.Join("\n- ", problems);
                Debug.LogError("[Echo Run] " + message);
                // URP missing is the only problem we can work around (materials fall back to Standard).
                bool onlyRenderWarnings = problems.TrueForAll(p => p.Contains("Render Pipeline") || p.Contains("Shader"));
                if (onlyRenderWarnings && !showSuccessDialog)
                    return EditorUtility.DisplayDialog("Echo Run setup", message + "\n\nContinue anyway?", "Continue", "Cancel");
                EditorUtility.DisplayDialog("Echo Run setup", message, "OK");
                return false;
            }

            if (showSuccessDialog)
                EditorUtility.DisplayDialog("Echo Run setup", "Input System, URP and the Echo Run input actions are set up correctly.", "OK");
            return true;
        }

        // ------------------------------------------------------------------ assets

        private static InputRefs LoadInputRefs()
        {
            var refs = new InputRefs();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(InputActionsPath))
            {
                if (asset is not InputActionReference reference) continue;
                // The importer also adds a hidden back-compat duplicate of every reference; use the visible one.
                if ((reference.hideFlags & HideFlags.HideInHierarchy) != 0) continue;
                switch (reference.name)
                {
                    case "Player/Move": refs.Move = reference; break;
                    case "Player/Look": refs.Look = reference; break;
                    case "Player/Jump": refs.Jump = reference; break;
                    case "Player/Dash": refs.Dash = reference; break;
                }
            }
            return refs;
        }

        internal static Materials CreateMaterials()
        {
            return new Materials
            {
                Stickman = LoadOrCreateMaterial("M_Stickman", new Color(0.06f, 0.06f, 0.08f), 0.35f),
                Ground = LoadOrCreateMaterial("M_Ground", new Color(0.42f, 0.45f, 0.5f), 0.1f),
                Platform = LoadOrCreateMaterial("M_Platform", new Color(0.78f, 0.82f, 0.88f), 0.2f),
                Accent = LoadOrCreateMaterial("M_TargetLedge", new Color(1f, 0.55f, 0.1f), 0.2f),
                Hazard = LoadOrCreateMaterial("M_Ceiling", new Color(0.75f, 0.2f, 0.2f), 0.2f),
            };
        }

        internal static Material LoadOrCreateMaterial(string name, Color color, float smoothness)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find(UrpLitShader);
            if (shader == null)
            {
                shader = Shader.Find("Standard");
                Debug.LogWarning($"[Echo Run] URP Lit shader not found, '{name}' uses the Standard shader. It will render pink under URP; re-run setup after enabling URP.");
            }

            var material = new Material(shader) { name = name };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color")) material.SetColor("_Color", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", smoothness);
            // GPU instancing lets the many identical blocks batch cheaply on mobile.
            material.enableInstancing = true;

            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static PlayerMovementSettings LoadOrCreateMovementSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayerMovementSettings>(MovementSettingsPath);
            if (settings != null) return settings;

            settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
            AssetDatabase.CreateAsset(settings, MovementSettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        // ------------------------------------------------------------------ player prefab

        private static GameObject CreateOrReusePlayerPrefab(PlayerMovementSettings settings, InputRefs input, Material stickmanMaterial)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (existing != null)
            {
                int choice = EditorUtility.DisplayDialogComplex("Echo Run setup",
                    $"{PlayerPrefabPath} already exists.", "Keep existing", "Cancel", "Replace it");
                if (choice == 0) return existing;
                if (choice == 1) return null;
            }

            GameObject root = BuildPlayerHierarchy(settings, input, stickmanMaterial);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath, out bool success);
            Object.DestroyImmediate(root);

            if (!success || prefab == null)
            {
                EditorUtility.DisplayDialog("Echo Run setup", $"Saving {PlayerPrefabPath} failed. See the Console.", "OK");
                return null;
            }
            return prefab;
        }

        private static GameObject BuildPlayerHierarchy(PlayerMovementSettings settings, InputRefs input, Material mat)
        {
            var root = new GameObject("Player") { tag = "Player" };

            var controller = root.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.3f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.stepOffset = 0.35f;
            controller.slopeLimit = 50f;
            controller.skinWidth = 0.04f;
            controller.minMoveDistance = 0f; // 0 so tiny per-frame moves at high frame rates are not dropped

            var reader = root.AddComponent<PlayerInputReader>();
            SetFields(reader, ("moveAction", input.Move), ("jumpAction", input.Jump), ("dashAction", input.Dash));

            var motor = root.AddComponent<PlayerMotor>();
            SetFields(motor, ("settings", settings));

            root.AddComponent<PlayerFallRecovery>();

            var cameraTarget = new GameObject("CameraTarget").transform;
            cameraTarget.SetParent(root.transform, false);
            cameraTarget.localPosition = new Vector3(0f, 1.5f, 0f);

            BuildStickmanVisual(root.transform, mat, motor);

            return root;
        }

        /// <summary>
        /// Builds the placeholder stickman under <paramref name="parent"/> and wires a
        /// <see cref="StickmanProceduralAnimator"/> to <paramref name="motionSource"/>. Shared by the
        /// player (Milestone 1) and the Echo clone (Milestone 2).
        /// </summary>
        internal static StickmanProceduralAnimator BuildStickmanVisual(Transform parent, Material mat, MonoBehaviour motionSource)
        {
            // All visual parts hang off pivots so the animator only rotates pivots.
            var visual = new GameObject("Visual").transform;
            visual.SetParent(parent, false);

            var body = new GameObject("Body").transform; // pivot at the hips / centre of mass
            body.SetParent(visual, false);
            body.localPosition = new Vector3(0f, 0.9f, 0f);

            CreateLimb("Torso", body, Vector3.zero, 0.56f, 0.12f, mat, hangsDown: false);

            var head = CreatePrimitive(PrimitiveType.Sphere, "Head", body, mat);
            head.localPosition = new Vector3(0f, 0.74f, 0f);
            head.localScale = Vector3.one * 0.34f;

            Transform leftArm = CreatePivot("LeftArmPivot", body, new Vector3(-0.13f, 0.52f, 0f));
            Transform rightArm = CreatePivot("RightArmPivot", body, new Vector3(0.13f, 0.52f, 0f));
            Transform leftLeg = CreatePivot("LeftLegPivot", body, new Vector3(-0.09f, 0f, 0f));
            Transform rightLeg = CreatePivot("RightLegPivot", body, new Vector3(0.09f, 0f, 0f));

            CreateLimb("LeftArm", leftArm, Vector3.zero, 0.56f, 0.08f, mat, hangsDown: true);
            CreateLimb("RightArm", rightArm, Vector3.zero, 0.56f, 0.08f, mat, hangsDown: true);
            CreateLimb("LeftLeg", leftLeg, Vector3.zero, 0.86f, 0.09f, mat, hangsDown: true);
            CreateLimb("RightLeg", rightLeg, Vector3.zero, 0.86f, 0.09f, mat, hangsDown: true);

            var animator = visual.gameObject.AddComponent<StickmanProceduralAnimator>();
            SetFields(animator,
                ("motionSource", motionSource), ("body", body),
                ("leftArm", leftArm), ("rightArm", rightArm),
                ("leftLeg", leftLeg), ("rightLeg", rightLeg));
            return animator;
        }

        private static Transform CreatePivot(string name, Transform parent, Vector3 localPosition)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPosition;
            return pivot;
        }

        /// <summary>Cylinder of the given length/thickness that starts at the pivot and extends down (limbs) or up (torso).</summary>
        private static void CreateLimb(string name, Transform pivot, Vector3 offset, float length, float thickness, Material mat, bool hangsDown)
        {
            // Unity's cylinder primitive is 2 units tall with radius 0.5 at scale 1.
            Transform t = CreatePrimitive(PrimitiveType.Cylinder, name, pivot, mat);
            t.localScale = new Vector3(thickness, length * 0.5f, thickness);
            t.localPosition = offset + new Vector3(0f, hangsDown ? -length * 0.5f : length * 0.5f, 0f);
        }

        internal static Transform CreatePrimitive(PrimitiveType type, string name, Transform parent, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            // Visual only: the CharacterController is the player's sole collider.
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        // ------------------------------------------------------------------ test scene

        private static void CreateTestScene(GameObject playerPrefab, InputRefs input, Materials mats)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
                !EditorUtility.DisplayDialog("Echo Run setup", $"{ScenePath} already exists. Replace it?", "Replace", "Keep existing"))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            Camera mainCamera = Camera.main;
            if (mainCamera == null)
            {
                mainCamera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            }
            mainCamera.nearClipPlane = 0.1f;
            mainCamera.farClipPlane = 200f;
            if (mainCamera.GetComponent<CinemachineBrain>() == null) mainCamera.gameObject.AddComponent<CinemachineBrain>();

            BuildTestLevel(mats);

            // ---- Player
            var spawn = new GameObject("PlayerSpawn").transform;
            spawn.position = new Vector3(0f, 0.05f, -6f);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            SetFields(player.GetComponent<PlayerFallRecovery>(), ("respawnPoint", spawn));
            SetFields(player.GetComponent<PlayerMotor>(), ("cameraTransform", mainCamera.transform));
            Transform cameraTarget = player.transform.Find("CameraTarget");

            // ---- Third-person Cinemachine camera
            CinemachineInputAxisController axisController = CreateFollowCamera(cameraTarget, input.Look);

            // ---- Systems
            var systems = new GameObject("GameSystems");
            var cursor = systems.AddComponent<CursorLockController>();
            SetFields(cursor, ("enabledOnlyWhileLocked", new Object[] { axisController }));

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Selection.activeGameObject = player;
            Debug.Log($"[Echo Run] Milestone 1 test scene created at {ScenePath}. Press Play: WASD/left stick move, Space/A jump (press again in the air to double jump), Left Shift/RMB/B dash, mouse/right stick orbit the camera, Esc frees the cursor.");
        }

        internal static CinemachineInputAxisController CreateFollowCamera(Transform target, InputActionReference look)
        {
            var go = new GameObject("PlayerFollowCamera");
            go.transform.position = target.position + new Vector3(0f, 1.5f, -5f);

            var cmCamera = go.AddComponent<CinemachineCamera>();
            cmCamera.Target.TrackingTarget = target;
            cmCamera.Lens.FieldOfView = 60f;
            cmCamera.Lens.NearClipPlane = 0.1f;
            cmCamera.Lens.FarClipPlane = 200f;

            var orbit = go.AddComponent<CinemachineOrbitalFollow>();
            orbit.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            orbit.Radius = 5.5f;
            orbit.TrackerSettings.PositionDamping = new Vector3(0.15f, 0.25f, 0.15f);
            orbit.VerticalAxis.Range = new Vector2(-20f, 70f);
            orbit.VerticalAxis.Center = 15f;
            orbit.VerticalAxis.Value = 15f;
            orbit.HorizontalAxis.Value = 0f;

            var composer = go.AddComponent<CinemachineRotationComposer>();
            composer.Damping = new Vector2(0.2f, 0.2f);

            // Pull the camera in front of walls instead of clipping through them; ignore the player itself.
            var deoccluder = go.AddComponent<CinemachineDeoccluder>();
            deoccluder.CollideAgainst = ~0;
            deoccluder.IgnoreTag = "Player";
            deoccluder.MinimumDistanceFromTarget = 0.4f;
            deoccluder.AvoidObstacles.Enabled = true;
            deoccluder.AvoidObstacles.CameraRadius = 0.25f;
            deoccluder.AvoidObstacles.Strategy = CinemachineDeoccluder.ObstacleAvoidance.ResolutionStrategy.PullCameraForward;
            deoccluder.AvoidObstacles.MaximumEffort = 4;
            deoccluder.AvoidObstacles.Damping = 0.3f;
            deoccluder.AvoidObstacles.DampingWhenOccluded = 0.05f;

            // Drive the orbit axes from our own Look action (mouse delta / right stick).
            var axisController = go.AddComponent<CinemachineInputAxisController>();
            axisController.SynchronizeControllers();
            foreach (var c in axisController.Controllers)
            {
                switch (c.Name)
                {
                    case "Look Orbit X":
                        c.Enabled = true;
                        c.Input.InputAction = look;
                        c.Input.Gain = 1f;
                        break;
                    case "Look Orbit Y":
                        c.Enabled = true;
                        c.Input.InputAction = look;
                        c.Input.Gain = -1f; // moving the mouse up tilts the camera up
                        break;
                    default:
                        // Orbit Scale (zoom) is not used in this game.
                        c.Enabled = false;
                        c.Input.InputAction = null;
                        break;
                }
            }
            EditorUtility.SetDirty(axisController);
            return axisController;
        }

        private static void BuildTestLevel(Materials m)
        {
            var level = new GameObject("Level").transform;

            // Main floor, top surface at y = 0, spans x/z -15..15.
            Block(level, "Ground", new Vector3(0f, -0.5f, 0f), new Vector3(30f, 1f, 30f), m.Ground);

            // Jump tests.
            Block(level, "Step_1m (single jump)", new Vector3(6f, 0.5f, 4f), new Vector3(3f, 1f, 3f), m.Platform);
            Block(level, "Ledge_2.5m (needs double jump)", new Vector3(-6f, 1.25f, 4f), new Vector3(3f, 2.5f, 3f), m.Accent);
            Block(level, "Tower_4m (unreachable from ground)", new Vector3(-6f, 2f, 9f), new Vector3(3f, 4f, 3f), m.Platform);

            // Ceiling bonk test: a slab 2.4 m above the floor.
            Block(level, "LowCeiling_2.4m", new Vector3(10f, 2.6f, -10f), new Vector3(4f, 0.4f, 4f), m.Hazard);
            Block(level, "CeilingPost", new Vector3(11.8f, 1.2f, -8.2f), new Vector3(0.4f, 2.4f, 0.4f), m.Hazard);

            // Camera collision test: tall wall.
            Block(level, "CameraWall", new Vector3(8f, 2f, 2f), new Vector3(1f, 4f, 8f), m.Platform);

            // 25° ramp up to a deck (CharacterController slope limit is 50°).
            const float rampAngle = 25f, rampLength = 8f, rampWidth = 3f, rampThickness = 0.4f;
            float rise = Mathf.Sin(rampAngle * Mathf.Deg2Rad) * rampLength;
            float run = Mathf.Cos(rampAngle * Mathf.Deg2Rad) * rampLength;
            Vector3 rampBottom = new Vector3(-11f, 0f, -12f);
            Vector3 rampUp = Quaternion.Euler(-rampAngle, 0f, 0f) * Vector3.forward;   // along the slope
            Vector3 rampNormal = Quaternion.Euler(-rampAngle, 0f, 0f) * Vector3.up;
            Vector3 rampCenter = rampBottom + rampUp * (rampLength * 0.5f) - rampNormal * (rampThickness * 0.5f);
            Block(level, "Ramp_25deg", rampCenter, new Vector3(rampWidth, rampThickness, rampLength), m.Platform, Quaternion.Euler(-rampAngle, 0f, 0f));
            Block(level, "RampDeck", new Vector3(-11f, rise * 0.5f, rampBottom.z + run + 2f), new Vector3(rampWidth, rise, 4f), m.Platform);

            // Gap course beyond the north edge (z = 15). Falling in respawns the player.
            // Gap 1 = 3 m (single jump), gap 2 = 5 m (double jump), gap 3 = 8 m (double jump + dash).
            // Simulated max air distance at run speed (default settings): single jump 3.6 m, double jump 6.8 m, double jump + dash 11.8 m.
            float z = 15f;
            z = GapPlatform(level, "GapPlatform_A (after 3m gap)", z, 3f, m.Platform);
            z = GapPlatform(level, "GapPlatform_B (after 5m gap)", z, 5f, m.Accent);
            GapPlatform(level, "GapPlatform_C (after 8m gap)", z, 8f, m.Hazard);
        }

        private static float GapPlatform(Transform parent, string name, float previousEdgeZ, float gap, Material mat)
        {
            const float length = 5f;
            float startZ = previousEdgeZ + gap;
            Block(parent, name, new Vector3(0f, -0.5f, startZ + length * 0.5f), new Vector3(5f, 1f, length), mat);
            return startZ + length;
        }

        internal static void Block(Transform parent, string name, Vector3 center, Vector3 size, Material mat, Quaternion? rotation = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(center, rotation ?? Quaternion.identity);
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        }

        // ------------------------------------------------------------------ helpers

        internal static void AddSceneToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        /// <summary>Assigns private [SerializeField] fields through SerializedObject so the values are saved.</summary>
        internal static void SetFields(Object target, params (string field, object value)[] values)
        {
            if (target == null) return;
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                SerializedProperty prop = so.FindProperty(field);
                if (prop == null)
                {
                    Debug.LogError($"[Echo Run] Field '{field}' not found on {target.GetType().Name}.", target);
                    continue;
                }

                if (value is Object[] array)
                {
                    prop.arraySize = array.Length;
                    for (int i = 0; i < array.Length; i++)
                        prop.GetArrayElementAtIndex(i).objectReferenceValue = array[i];
                }
                else
                {
                    prop.objectReferenceValue = value as Object;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
