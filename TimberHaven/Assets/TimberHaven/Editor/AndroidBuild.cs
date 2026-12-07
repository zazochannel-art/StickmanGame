using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace TimberHaven.EditorTools
{
    /// <summary>
    /// Milestone 5: Android Player Settings, mobile render settings and one-click builds.
    /// Menu: Timber Haven > Android > ...
    /// </summary>
    public static class AndroidBuild
    {
        private const string Menu = "Timber Haven/Android/";
        private const string DefaultIdentifier = "com.timberhaven.game";
        private const string BuildFolder = "Builds/Android";
        private const string ScenePath = "Assets/TimberHaven/Scenes/Camp.unity";

        // Unity 6.3 supports API 25+; Google Play requires target API 36 for new apps and updates from 31 Aug 2026.
        private const AndroidSdkVersions MinSdk = AndroidSdkVersions.AndroidApiLevel25;
        // Cast: the enum name exists only in newer editors; the value is the API level.
        private const AndroidSdkVersions TargetSdk = (AndroidSdkVersions)36;

        [MenuItem(Menu + "Apply Android Settings")]
        public static void ApplyAndroidSettings()
        {
            var log = new List<string>();

            // ---- identity (only replaces Unity's defaults, never your own values)
            if (string.IsNullOrEmpty(PlayerSettings.productName) || PlayerSettings.productName.StartsWith("My project") || PlayerSettings.productName == "TimberHaven")
            {
                PlayerSettings.productName = "Timber Haven";
                log.Add("Product name: Timber Haven");
            }
            string id = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            if (string.IsNullOrEmpty(id) || id.StartsWith("com.DefaultCompany", System.StringComparison.OrdinalIgnoreCase) || id.StartsWith("com.Unity", System.StringComparison.Ordinal))
            {
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, DefaultIdentifier);
                log.Add($"Package name: {DefaultIdentifier} (change it to your own before publishing; it can never change after the first upload)");
            }
            if (string.IsNullOrEmpty(PlayerSettings.bundleVersion) || PlayerSettings.bundleVersion == "0.1" || PlayerSettings.bundleVersion == "1.0")
                PlayerSettings.bundleVersion = "0.5.0";
            if (PlayerSettings.Android.bundleVersionCode < 1) PlayerSettings.Android.bundleVersionCode = 1;
            log.Add($"Version {PlayerSettings.bundleVersion} (code {PlayerSettings.Android.bundleVersionCode}; raise the code for every Play upload)");

            // ---- code and CPU: Google Play requires 64-bit; IL2CPP is faster than Mono on phones.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // Low stripping removes unused engine code; Medium/High could strip what the builder wires by reflection.
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.Android.minSdkVersion = MinSdk;
            PlayerSettings.Android.targetSdkVersion = TargetSdk;
            log.Add("IL2CPP, ARM64, stripping Low, min API 25 (Android 7.1), target API 36 (Android 16)");

            // ---- graphics: Vulkan first, OpenGL ES 3 for phones without good Vulkan drivers.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.Android.optimizedFramePacing = true;
            log.Add("Graphics: Vulkan + OpenGL ES 3, optimized frame pacing");

            // ---- screen: portrait only (camera, HUD and joystick are made for it).
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.Android.renderOutsideSafeArea = true; // fill notched screens; the HUD uses SafeAreaFitter
            PlayerSettings.Android.startInFullscreen = true;
            log.Add("Orientation: portrait; full screen behind the notch (HUD stays in the safe area)");

            // ---- the game is offline: no internet permission.
            PlayerSettings.Android.forceInternetPermission = false;
            log.Add("Internet permission: not requested (offline game)");

            log.AddRange(ApplyMobileRenderSettings());

            AssetDatabase.SaveAssets();
            string summary = string.Join("\n- ", log);
            Debug.Log("[Timber Haven] Android settings applied:\n- " + summary);
            EditorUtility.DisplayDialog("Timber Haven: Android settings", "Applied:\n- " + summary, "OK");
        }

        /// <summary>
        /// Tunes the URP asset that Android uses (the quality level marked default for Android): HDR off
        /// (less memory bandwidth), shadows limited to 50 m (the camera sees about 40 m), no shadows from
        /// additional lights. Uses serialized field names, so it reports anything it cannot find.
        /// </summary>
        private static IEnumerable<string> ApplyMobileRenderSettings()
        {
            int level = FindAndroidQualityLevel();
            RenderPipelineAsset asset = level >= 0 ? QualitySettings.GetRenderPipelineAssetAt(level) : null;
            if (asset == null) asset = GraphicsSettings.defaultRenderPipeline;
            if (asset == null)
            {
                yield return "No URP asset found: render settings unchanged";
                yield break;
            }

            var so = new SerializedObject(asset);
            yield return SetBool(so, "m_SupportsHDR", false, "HDR off");
            SerializedProperty shadow = so.FindProperty("m_ShadowDistance");
            if (shadow != null && shadow.floatValue > 50f)
            {
                shadow.floatValue = 50f;
                yield return "Shadow distance 50 m";
            }
            yield return SetBool(so, "m_AdditionalLightShadowsSupported", false, "Additional light shadows off");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            yield return $"Render pipeline asset tuned: {asset.name} (quality level {(level >= 0 ? QualitySettings.names[level] : "default")})";
        }

        private static string SetBool(SerializedObject so, string property, bool value, string description)
        {
            SerializedProperty p = so.FindProperty(property);
            if (p == null) return $"(not found: {property}, left as is)";
            p.boolValue = value;
            return description;
        }

        /// <summary>Index of the quality level used by default on Android, or -1.</summary>
        private static int FindAndroidQualityLevel()
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset");
            if (assets == null || assets.Length == 0) return -1;
            var so = new SerializedObject(assets[0]);
            SerializedProperty map = so.FindProperty("m_PerPlatformDefaultQuality");
            if (map == null || !map.isArray) return -1;
            for (int i = 0; i < map.arraySize; i++)
            {
                SerializedProperty entry = map.GetArrayElementAtIndex(i);
                SerializedProperty key = entry.FindPropertyRelative("first");
                SerializedProperty value = entry.FindPropertyRelative("second");
                if (key != null && value != null && key.stringValue == "Android") return value.intValue;
            }
            return -1;
        }

        // ------------------------------------------------------------------ builds

        [MenuItem(Menu + "Build Development APK")]
        public static void BuildDevelopmentApk()
        {
            Build(appBundle: false, development: true, Path.Combine(BuildFolder, "TimberHaven-dev.apk"));
        }

        [MenuItem(Menu + "Build Release App Bundle (Google Play)")]
        public static void BuildReleaseBundle()
        {
            if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrEmpty(PlayerSettings.Android.keystoreName))
            {
                EditorUtility.DisplayDialog("Timber Haven: release build",
                    "A release for Google Play must be signed with your own key.\n\n" +
                    "Project Settings > Player > Android > Publishing Settings > Keystore Manager: create a keystore, " +
                    "then tick Custom Keystore and select it. Keep the keystore file and passwords safe (outside the repository).",
                    "OK");
                return;
            }
            Build(appBundle: true, development: false, Path.Combine(BuildFolder, $"TimberHaven-{PlayerSettings.bundleVersion}.aab"));
        }

        private static void Build(bool appBundle, bool development, string path)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                EditorUtility.DisplayDialog("Timber Haven: build",
                    "Android Build Support is not installed. Unity Hub > Installs > (your Unity 6.3) > Add modules > " +
                    "Android Build Support (with OpenJDK and Android SDK & NDK Tools).", "OK");
                return;
            }
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog("Timber Haven: build", "The camp scene does not exist yet. Run Timber Haven > Build Camp Scene first.", "OK");
                return;
            }

            // The camp scene is the whole game: build it alone, first.
            var scenes = new List<string> { ScenePath };
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (s.enabled && File.Exists(s.path) && s.path != ScenePath) scenes.Add(s.path);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            EditorUserBuildSettings.buildAppBundle = appBundle;
            var options = new BuildPlayerOptions
            {
                scenes = scenes.ToArray(),
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = development ? BuildOptions.Development : BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Timber Haven] Build succeeded: {summary.outputPath} ({summary.totalSize / (1024f * 1024f):0.0} MB, {summary.totalTime.TotalSeconds:0}s)");
                EditorUtility.RevealInFinder(summary.outputPath);
            }
            else
            {
                Debug.LogError($"[Timber Haven] Build {summary.result}: {summary.totalErrors} error(s). See the Console above.");
            }
        }
    }
}
