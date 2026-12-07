using EchoRun.Echo;
using EchoRun.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace EchoRun.EditorTools
{
    /// <summary>
    /// Adds the Echo system on top of the Milestone 1 content:
    /// transparent blue Echo material, Echo settings asset, Echo clone prefab, an EchoRecorder on the
    /// Player prefab, and an EchoManager plus recording-start marker in the movement test scene.
    /// Menu: Echo Run > Milestone 2 > Add Echo System.
    /// </summary>
    public static class Milestone2Setup
    {
        private const string EchoSettingsFolder = "Assets/Settings/Echo";
        internal const string EchoSettingsPath = EchoSettingsFolder + "/DefaultEchoSettings.asset";
        internal const string EchoPrefabPath = Milestone1Setup.PrefabsFolder + "/Echo.prefab";
        private const string EchoMaterialPath = Milestone1Setup.MaterialsFolder + "/M_Echo.mat";

        private static readonly Color EchoColor = new Color(0.25f, 0.65f, 1f, 0.38f);

        [MenuItem("Echo Run/Milestone 2/Add Echo System")]
        public static void AddEchoSystem()
        {
            if (!Milestone1Setup.ValidateEnvironment(showSuccessDialog: false)) return;

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Milestone1Setup.PlayerPrefabPath);
            if (playerPrefab == null || AssetDatabase.LoadAssetAtPath<SceneAsset>(Milestone1Setup.ScenePath) == null)
            {
                EditorUtility.DisplayDialog("Echo Run setup",
                    "Milestone 1 content is missing. Run Echo Run > Milestone 1 > Build Player and Test Scene first.", "OK");
                return;
            }

            InputActionReference echoAction = FindAction("Player/Echo");
            InputActionReference deleteAction = FindAction("Player/DeleteEcho");
            if (echoAction == null || deleteAction == null)
            {
                EditorUtility.DisplayDialog("Echo Run setup",
                    $"Actions Player/Echo and Player/DeleteEcho were not found in {Milestone1Setup.InputActionsPath}.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            Milestone1Setup.EnsureFolder(EchoSettingsFolder);
            Material echoMaterial = LoadOrCreateEchoMaterial();
            EchoSettings settings = LoadOrCreateEchoSettings();
            EchoPlayback echoPrefab = CreateOrReuseEchoPrefab(echoMaterial);
            if (echoPrefab == null) return;

            AddRecorderToPlayerPrefab(settings);
            SetUpScene(settings, echoPrefab, echoMaterial, echoAction, deleteAction);
        }

        // ------------------------------------------------------------------ assets

        internal static InputActionReference FindAction(string mapSlashAction)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(Milestone1Setup.InputActionsPath))
            {
                if (asset is InputActionReference r && (r.hideFlags & HideFlags.HideInHierarchy) == 0 && r.name == mapSlashAction)
                    return r;
            }
            return null;
        }

        internal static EchoSettings LoadOrCreateEchoSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<EchoSettings>(EchoSettingsPath);
            if (settings != null) return settings;
            settings = ScriptableObject.CreateInstance<EchoSettings>();
            AssetDatabase.CreateAsset(settings, EchoSettingsPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        /// <summary>
        /// URP Lit set to Transparent / Alpha blend, unlit-looking blue glow. The property and keyword
        /// set below is what the URP material inspector writes when Surface Type = Transparent.
        /// </summary>
        internal static Material LoadOrCreateEchoMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(EchoMaterialPath);
            if (existing != null) return existing;

            Shader shader = Shader.Find(Milestone1Setup.UrpLitShader);
            if (shader == null)
            {
                Debug.LogWarning("[Echo Run] URP Lit shader not found; the Echo material falls back to Standard (Fade).");
                shader = Shader.Find("Standard");
            }

            var mat = new Material(shader) { name = "M_Echo" };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", EchoColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", EchoColor);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.6f);

            // Transparent, alpha-blended, no depth write.
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 2f); // Standard shader: Fade
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)RenderQueue.Transparent;
            mat.SetShaderPassEnabled("ShadowCaster", false);
            mat.SetShaderPassEnabled("DepthOnly", false);

            // Soft self-glow so the clone reads as an "echo" in shadow too.
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(0.1f, 0.35f, 0.8f) * 0.8f);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }

            mat.enableInstancing = true;
            AssetDatabase.CreateAsset(mat, EchoMaterialPath);
            return mat;
        }

        private static EchoPlayback CreateOrReuseEchoPrefab(Material echoMaterial)
        {
            var existing = AssetDatabase.LoadAssetAtPath<EchoPlayback>(EchoPrefabPath);
            if (existing != null)
            {
                int choice = EditorUtility.DisplayDialogComplex("Echo Run setup",
                    $"{EchoPrefabPath} already exists.", "Keep existing", "Cancel", "Replace it");
                if (choice == 0) return existing;
                if (choice == 1) return null;
            }

            var root = new GameObject("Echo");
            var playback = root.AddComponent<EchoPlayback>();

            // Kinematic body + trigger capsule: plates (Milestone 3) can detect the clone,
            // while the player and the camera pass through it.
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.None;

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            capsule.height = 1.8f;
            capsule.radius = 0.3f;

            Milestone1Setup.BuildStickmanVisual(root.transform, echoMaterial, playback);
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, EchoPrefabPath, out bool success);
            Object.DestroyImmediate(root);
            if (!success || saved == null)
            {
                EditorUtility.DisplayDialog("Echo Run setup", $"Saving {EchoPrefabPath} failed. See the Console.", "OK");
                return null;
            }
            return saved.GetComponent<EchoPlayback>();
        }

        private static void AddRecorderToPlayerPrefab(EchoSettings settings)
        {
            GameObject contents = PrefabUtility.LoadPrefabContents(Milestone1Setup.PlayerPrefabPath);
            try
            {
                var recorder = contents.GetComponent<EchoRecorder>();
                if (recorder == null) recorder = contents.AddComponent<EchoRecorder>();
                Milestone1Setup.SetFields(recorder, ("settings", settings));
                PrefabUtility.SaveAsPrefabAsset(contents, Milestone1Setup.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(contents);
            }
        }

        // ------------------------------------------------------------------ scene

        private static void SetUpScene(EchoSettings settings, EchoPlayback echoPrefab, Material echoMaterial,
                                       InputActionReference echoAction, InputActionReference deleteAction)
        {
            var scene = EditorSceneManager.OpenScene(Milestone1Setup.ScenePath, OpenSceneMode.Single);

            PlayerMotor player = Object.FindFirstObjectByType<PlayerMotor>();
            EchoRecorder recorder = player != null ? player.GetComponent<EchoRecorder>() : null;
            if (recorder == null)
            {
                EditorUtility.DisplayDialog("Echo Run setup",
                    "The test scene has no Player with an EchoRecorder. Make sure the Player in the scene is an instance of Assets/Prefabs/Player.prefab.", "OK");
                return;
            }

            EchoManager manager = Object.FindFirstObjectByType<EchoManager>();
            if (manager == null)
            {
                GameObject systems = GameObject.Find("GameSystems") ?? new GameObject("GameSystems");
                var go = new GameObject("EchoManager");
                go.transform.SetParent(systems.transform, false);
                manager = go.AddComponent<EchoManager>();
            }

            GameObject marker = GameObject.Find("EchoRecordStartMarker");
            if (marker == null)
            {
                marker = new GameObject("EchoRecordStartMarker");
                Transform disc = Milestone1Setup.CreatePrimitive(PrimitiveType.Cylinder, "Disc", marker.transform, echoMaterial);
                disc.localScale = new Vector3(1f, 0.01f, 1f);
                disc.localPosition = new Vector3(0f, 0.02f, 0f);
                disc.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            Milestone1Setup.SetFields(manager,
                ("settings", settings),
                ("recorder", recorder),
                ("echoPrefab", echoPrefab),
                ("recordStartMarker", marker),
                ("echoAction", echoAction),
                ("deleteEchoAction", deleteAction));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Selection.activeGameObject = manager.gameObject;
            Debug.Log("[Echo Run] Echo system added. Play: E starts recording, E again (or 5 s) stops it and the blue Echo replays your path; Q deletes the Echo.");
        }
    }
}
