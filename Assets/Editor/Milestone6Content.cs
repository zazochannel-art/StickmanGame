using EchoRun.Gameplay;
using EchoRun.Gameplay.Feedback;
using EchoRun.Levels;
using EchoRun.Player;
using EchoRun.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EchoRun.EditorTools
{
    /// <summary>
    /// Milestone 6 scene content, added by the Milestone 4 / Milestone 5 build menus:
    ///  - tutorial: a moving platform section after the double-jump gap (checkpoint 2, new finish platform);
    ///  - every scene: AudioService (synthesized placeholder sounds), click sounds on buttons;
    ///  - tutorial: particle effects, the feedback hooks that trigger sounds and effects, FPS overlay (development builds).
    /// </summary>
    internal static class Milestone6Content
    {
        private const string AudioFolder = "Assets/Settings/Audio";
        internal const string SoundLibraryPath = AudioFolder + "/SoundLibrary.asset";

        // ------------------------------------------------------------------ level

        /// <summary>Sound, effects, feedback hooks and FPS overlay: added to every level.</summary>
        internal static void AddFeedback(Milestone3Setup.TutorialScene t, CheckpointSystem checkpoints, RectTransform safeArea)
        {
            var feedbackRoot = new GameObject("Feedback");
            feedbackRoot.transform.SetParent(t.Systems.transform, false);
            AddAudioService();
            AddVfx(feedbackRoot.transform);

            var hooks = feedbackRoot.AddComponent<FeedbackHooks>();
            Milestone1Setup.SetFields(hooks,
                ("player", t.Player.GetComponent<PlayerMotor>()),
                ("echoManager", t.EchoManager),
                ("level", t.LevelController),
                ("checkpoints", checkpoints),
                ("plates", (Object[])t.Level.GetComponentsInChildren<PressurePlate>(true)));

            TextMeshProUGUI fps = EchoUiBuilder.Text("PerformanceOverlay", safeArea, "-- FPS", 26f, TextAlignmentOptions.Left, new Color(1f, 1f, 1f, 0.8f));
            EchoUiBuilder.Place(fps.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -190f), new Vector2(700f, 40f));
            var overlay = fps.gameObject.AddComponent<PerformanceOverlay>(); // hides itself in release builds
            Milestone1Setup.SetFields(overlay, ("label", fps));

            AddClickSounds(safeArea.root);
        }

        /// <summary>
        /// After the 4.5 m gap (platform z 33..39, now checkpoint 2) comes a 14 m gap that only a moving
        /// platform crosses (the best jump + double jump + air dash covers about 12.4 m, see LevelReachTests):
        /// 3 x 3 m, shuttling 10 m along Z (3 s travel, 1.2 s wait at each end), leaving 0.5 m to the
        /// platforms at both ends. The finish moves to a new platform at z 53..59.
        /// </summary>
        internal static Checkpoint AddMovingPlatformSection(Milestone3Setup.TutorialScene t)
        {
            Material platformMat = Milestone1Setup.LoadOrCreateMaterial("M_Platform", new Color(0.78f, 0.82f, 0.88f), 0.2f);
            Material movingMat = Milestone1Setup.LoadOrCreateMaterial("M_MovingPlatform", new Color(0.95f, 0.6f, 0.15f), 0.3f);
            Material idle = Milestone1Setup.LoadOrCreateMaterial("M_CheckpointIdle", new Color(0.55f, 0.58f, 0.62f), 0.3f);
            Material active = Milestone1Setup.LoadOrCreateMaterial("M_CheckpointActive", new Color(0.2f, 0.9f, 1f), 0.5f);

            Transform landing = t.Level.Find("GoalPlatform");
            if (landing != null) landing.name = "PlatformLanding";

            CreateMovingPlatform(t.Level, "MovingPlatform", new Vector3(0f, -0.25f, 41f), new Vector3(3f, 0.5f, 3f),
                new Vector3(0f, 0f, 10f), travelTime: 3f, waitTime: 1.2f, phaseOffset: 0f, movingMat);

            Milestone1Setup.Block(t.Level, "FinishPlatform2", new Vector3(0f, -0.5f, 56f), new Vector3(6f, 1f, 6f), platformMat);
            t.Goal.transform.position = new Vector3(0f, 0f, 57f);

            return Milestone4Setup.CreateCheckpoint(t.Level, 2, new Vector3(0f, 0f, 35f), new Vector2(6f, 1f), idle, active);
        }

        /// <summary>
        /// A box platform (top at center.y + size.y / 2) that shuttles between its start and start + travel.
        /// Not static (it moves), kinematic Rigidbody.
        /// </summary>
        internal static MovingPlatform CreateMovingPlatform(Transform parent, string name, Vector3 center, Vector3 size,
            Vector3 travel, float travelTime, float waitTime, float phaseOffset, Material material)
        {
            Milestone1Setup.Block(parent, name, center, size, material);
            GameObject moving = parent.Find(name).gameObject;
            // Moves at runtime: must not be static (static batching would freeze its mesh in place).
            GameObjectUtility.SetStaticEditorFlags(moving, 0);
            var body = moving.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var platform = moving.AddComponent<MovingPlatform>();
            var so = new SerializedObject(platform);
            so.FindProperty("travel").vector3Value = travel;
            so.FindProperty("travelTime").floatValue = travelTime;
            so.FindProperty("waitTime").floatValue = waitTime;
            so.FindProperty("phaseOffset").floatValue = phaseOffset;
            so.ApplyModifiedPropertiesWithoutUndo();
            return platform;
        }

        // ------------------------------------------------------------------ menu

        internal static void AddToMenu(Milestone4Setup.MenuParts m)
        {
            AddAudioService();
            AddClickSounds(m.Canvas.transform);
        }

        // ------------------------------------------------------------------ pieces

        private static void AddAudioService()
        {
            // Own root object: AudioService keeps itself alive across scenes (DontDestroyOnLoad needs a root).
            var go = new GameObject("AudioService");
            var service = go.AddComponent<AudioService>();
            Milestone1Setup.SetFields(service, ("library", LoadOrCreateSoundLibrary()));
        }

        private static void AddClickSounds(Transform root)
        {
            foreach (Button b in root.GetComponentsInChildren<Button>(true))
            {
                if (!b.TryGetComponent(out ButtonClickSound _)) b.gameObject.AddComponent<ButtonClickSound>();
            }
        }

        private static SoundLibrary LoadOrCreateSoundLibrary()
        {
            var library = AssetDatabase.LoadAssetAtPath<SoundLibrary>(SoundLibraryPath);
            if (library != null) return library; // keep the user's edits and real clips
            Milestone1Setup.EnsureFolder(AudioFolder);
            library = ScriptableObject.CreateInstance<SoundLibrary>();
            library.entries = SoundLibrary.CreateDefaults();
            AssetDatabase.CreateAsset(library, SoundLibraryPath);
            AssetDatabase.SaveAssets();
            return library;
        }

        private static void AddVfx(Transform parent)
        {
            Material mat = LoadOrCreateParticleMaterial();
            var root = new GameObject("Vfx");
            root.transform.SetParent(parent, false);

            ParticleSystem dust = CreateSystem(root.transform, "Dust", mat, 48,
                lifetime: new Vector2(0.3f, 0.6f), speed: new Vector2(0.5f, 1.5f), size: new Vector2(0.12f, 0.25f),
                gravity: 0.1f, shape: ParticleSystemShapeType.Hemisphere, radius: 0.25f);
            ParticleSystem sparkle = CreateSystem(root.transform, "Sparkle", mat, 96,
                lifetime: new Vector2(0.5f, 0.9f), speed: new Vector2(2f, 4f), size: new Vector2(0.06f, 0.14f),
                gravity: 0.4f, shape: ParticleSystemShapeType.Hemisphere, radius: 0.3f);
            ParticleSystem confetti = CreateSystem(root.transform, "Confetti", mat, 120,
                lifetime: new Vector2(1.2f, 2f), speed: new Vector2(4f, 8f), size: new Vector2(0.1f, 0.18f),
                gravity: 0.7f, shape: ParticleSystemShapeType.Sphere, radius: 0.5f);

            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.3f, 0.3f), 0f),
                    new GradientColorKey(new Color(1f, 0.85f, 0.2f), 0.33f),
                    new GradientColorKey(new Color(0.3f, 0.9f, 0.4f), 0.66f),
                    new GradientColorKey(new Color(0.3f, 0.65f, 1f), 1f),
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            ParticleSystem.MainModule confettiMain = confetti.main;
            confettiMain.startColor = new ParticleSystem.MinMaxGradient(gradient) { mode = ParticleSystemGradientMode.RandomColor };
            confettiMain.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            var player = root.AddComponent<VfxPlayer>();
            Milestone1Setup.SetFields(player, ("dust", dust), ("sparkle", sparkle), ("confetti", confetti));
        }

        /// <summary>
        /// A world-space system that only emits when <see cref="VfxPlayer"/> asks (no continuous emission).
        /// Opaque unlit squares that shrink away: no transparency, so no overdraw cost on phones.
        /// </summary>
        private static ParticleSystem CreateSystem(Transform parent, string name, Material mat, int maxParticles,
            Vector2 lifetime, Vector2 speed, Vector2 size, float gravity, ParticleSystemShapeType shape, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // hemisphere / cone point up
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed.x, speed.y);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.gravityModifier = gravity;
            main.startColor = Color.white;

            ParticleSystem.EmissionModule emission = ps.emission;
            emission.enabled = false; // only explicit Emit calls

            ParticleSystem.ShapeModule sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = shape;
            sh.radius = radius;

            ParticleSystem.SizeOverLifetimeModule sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = mat;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private static Material LoadOrCreateParticleMaterial()
        {
            string path = Milestone1Setup.MaterialsFolder + "/M_Particle.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Particles/Standard Unlit");
                Debug.LogWarning("[Echo Run] URP particle shader not found; M_Particle uses the built-in particle shader.");
            }
            var mat = new Material(shader) { name = "M_Particle", enableInstancing = true };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
