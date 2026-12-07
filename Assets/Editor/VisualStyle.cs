using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using EchoRun.Gameplay;
using EchoRun.Levels;
using EchoRun.Player;
using EchoRun.Visuals;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace EchoRun.EditorTools
{
    /// <summary>
    /// Cartoon "floating islands" look, generated in code (no imported models or textures):
    /// grass-topped islands with layered earth cliffs standing in turquoise water, grey rocks and foam at the
    /// water line, round trees, flowers, wooden palisades, log rafts for moving platforms, sky, fog and
    /// distant mountains.
    ///
    /// Gameplay is untouched: colliders stay exactly where they were; only their box renderers are hidden and
    /// replaced by the generated visuals. Plates, doors, bridges, checkpoints and the goal keep their colours.
    ///
    /// Phone cost: all scenery shares one material (a small colour-palette texture), scenery is static so it
    /// batches, decorations have no colliders, far scenery casts no shadows.
    /// </summary>
    internal static class VisualStyle
    {
        /// <summary>Height of the sea. Falling below <see cref="KillHeight"/> respawns the player.</summary>
        internal const float WaterY = -5f;
        internal const float KillHeight = WaterY - 1.2f;
        /// <summary>Decorative islands are at least this far from anything you can stand on (best jump ≈ 13 m), so they cannot be used as shortcuts.</summary>
        internal const float DecorClearance = 18f;

        internal const string ArtFolder = "Assets/Art/Style";
        private const string PalettePath = ArtFolder + "/T_StylePalette.asset";
        private const string WaterTexturePath = ArtFolder + "/T_WaterPattern.asset";
        private const string StyleMaterialPath = ArtFolder + "/M_Style.mat";
        private const string WaterMaterialPath = ArtFolder + "/M_Water.mat";
        private const string SkyMaterialPath = ArtFolder + "/M_Sky.mat";
        private const string VolumeProfilePath = ArtFolder + "/PP_Style.asset";
        private const float CameraFarClip = 320f;

        private struct Assets
        {
            public Material Style, Water, Sky;
        }

        /// <summary>Axis-aligned walkable box of the level.</summary>
        private struct Block
        {
            public Transform Transform;
            public Vector3 Center, Size;
            public float Top => Center.y + Size.y * 0.5f;
            public float MinX => Center.x - Size.x * 0.5f;
            public float MaxX => Center.x + Size.x * 0.5f;
            public float MinZ => Center.z - Size.z * 0.5f;
            public float MaxZ => Center.z + Size.z * 0.5f;
            public bool ContainsXZ(float x, float z, float margin = 0f) =>
                x >= MinX - margin && x <= MaxX + margin && z >= MinZ - margin && z <= MaxZ + margin;
        }

        /// <summary>Rectangle in the XZ plane.</summary>
        private struct Area
        {
            public float MinX, MaxX, MinZ, MaxZ;
            public static Area Of(Bounds b) => new Area { MinX = b.min.x, MaxX = b.max.x, MinZ = b.min.z, MaxZ = b.max.z };
            public float Distance(Area o)
            {
                float dx = Mathf.Max(0f, Mathf.Max(o.MinX - MaxX, MinX - o.MaxX));
                float dz = Mathf.Max(0f, Mathf.Max(o.MinZ - MaxZ, MinZ - o.MaxZ));
                return Mathf.Sqrt(dx * dx + dz * dz);
            }
            public void Encapsulate(Area o)
            {
                MinX = Mathf.Min(MinX, o.MinX); MaxX = Mathf.Max(MaxX, o.MaxX);
                MinZ = Mathf.Min(MinZ, o.MinZ); MaxZ = Mathf.Max(MaxZ, o.MaxZ);
            }
        }

        // ------------------------------------------------------------------ entry points

        /// <summary>Restyles a generated level scene (call before saving it).</summary>
        internal static void ApplyToLevel(Milestone3Setup.TutorialScene t, string levelId)
        {
            Assets assets = LoadOrCreateAssets();
            SetUpEnvironment(assets);
            var rng = new System.Random(StableHash(levelId));
            Transform scenery = new GameObject("Scenery").transform;

            List<Block> blocks = CollectPlatforms(t.Level);
            List<Bounds> keepClear = CollectGameplayBounds(t.Level, blocks);
            var everything = new List<Bounds>(keepClear);
            foreach (Block b in blocks) everything.Add(new Bounds(b.Center, b.Size));

            // ---- walkable platforms become islands
            for (int i = 0; i < blocks.Count; i++)
            {
                Block b = blocks[i];
                IslandSpec spec = SpecFor(blocks, i, rng.Next());
                MeshData mesh = StyleGeometry.Island(spec);
                DecorateTop(mesh, blocks, i, keepClear, rng);
                CreateMeshObject(scenery, b.Transform.name + "_Island", new Vector3(b.Center.x, 0f, b.Center.z), mesh, assets.Style, true, ShadowCastingMode.On);
                b.Transform.GetComponent<MeshRenderer>().enabled = false; // the collider stays
            }

            RestyleWalls(t.Level, scenery, assets.Style, rng);
            RestyleMovingPlatforms(t.Level, assets.Style);
            RestyleBridges(t.Level, assets.Style, rng);
            RestyleDoors(t.Level, scenery, assets.Style, rng);
            AddBridgePosts(t.Level, scenery, assets.Style);
            AddFlags(t.Level, scenery, assets.Style);
            RecolourSharedMaterials();

            // ---- surroundings
            Area level = LevelArea(everything);
            AddDecorIslands(scenery, level, everything, assets.Style, rng, count: 14, spread: 55f);
            AddFloatingIslands(scenery, level, everything, assets.Style, rng, count: 5, spread: 45f, clearance: 20f);
            AddPostProcessing();
            Vector3 middle = new Vector3((level.MinX + level.MaxX) * 0.5f, 0f, (level.MinZ + level.MaxZ) * 0.5f);
            float levelRadius = 0.5f * Mathf.Sqrt((level.MaxX - level.MinX) * (level.MaxX - level.MinX) + (level.MaxZ - level.MinZ) * (level.MaxZ - level.MinZ));
            AddMountains(scenery, middle, levelRadius + 95f, assets.Style, rng);
            AddWater(scenery, middle, assets.Water);

            // Falling into the sea respawns (the old -15 m would show the player sinking far under the water).
            var fall = t.Player.GetComponent<PlayerFallRecovery>();
            if (fall != null)
            {
                var so = new SerializedObject(fall);
                so.FindProperty("killHeight").floatValue = KillHeight;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>Main menu background: an island with trees and its neighbours, the camera slowly circling them.</summary>
        internal static void BuildMenuBackdrop()
        {
            Assets assets = LoadOrCreateAssets();
            SetUpEnvironment(assets);
            var rng = new System.Random(StableHash("MainMenu"));
            Transform scenery = new GameObject("Scenery").transform;

            var centre = new Bounds(Vector3.zero, new Vector3(12f, 1f, 10f));
            CreateMeshObject(scenery, "MenuIsland", Vector3.zero, DecorIsland(12f, 10f, 0f, rng, trees: 3), assets.Style, true, ShadowCastingMode.On);
            var keepClear = new List<Bounds> { centre };
            AddDecorIslands(scenery, Area.Of(centre), keepClear, assets.Style, rng, count: 9, spread: 40f, clearance: 6f);
            AddFloatingIslands(scenery, Area.Of(centre), keepClear, assets.Style, rng, count: 4, spread: 35f, clearance: 8f);
            AddPostProcessing();
            AddMountains(scenery, Vector3.zero, 115f, assets.Style, rng);
            AddWater(scenery, Vector3.zero, assets.Water);

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.farClipPlane = CameraFarClip;
                cam.gameObject.AddComponent<MenuCameraOrbit>();
            }
        }

        // ------------------------------------------------------------------ assets

        private static Assets LoadOrCreateAssets()
        {
            Milestone1Setup.EnsureFolder(ArtFolder);

            Texture2D palette = LoadOrCreateTexture(PalettePath, StylePalette.GridSize * 4, false);
            palette.filterMode = FilterMode.Point;
            palette.wrapMode = TextureWrapMode.Clamp;
            FillPalette(palette);

            Texture2D waterPattern = LoadOrCreateTexture(WaterTexturePath, 256, true);
            waterPattern.filterMode = FilterMode.Bilinear;
            waterPattern.wrapMode = TextureWrapMode.Repeat;
            waterPattern.anisoLevel = 2;
            FillWaterPattern(waterPattern);

            Material style = LoadOrCreateLit(StyleMaterialPath, palette, 0.12f);
            Material water = LoadOrCreateLit(WaterMaterialPath, waterPattern, 0.8f);

            var sky = AssetDatabase.LoadAssetAtPath<Material>(SkyMaterialPath);
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (sky == null && skyShader != null)
            {
                sky = new Material(skyShader) { name = "M_Sky" };
                AssetDatabase.CreateAsset(sky, SkyMaterialPath);
            }
            if (sky != null)
            {
                SetFloat(sky, "_SunSize", 0.035f);
                SetFloat(sky, "_SunSizeConvergence", 6f);
                SetFloat(sky, "_AtmosphereThickness", 0.65f);
                SetFloat(sky, "_Exposure", 1.3f);
                if (sky.HasProperty("_SkyTint")) sky.SetColor("_SkyTint", new Color(0.45f, 0.7f, 0.95f));
                if (sky.HasProperty("_GroundColor")) sky.SetColor("_GroundColor", new Color(0.55f, 0.78f, 0.88f));
                EditorUtility.SetDirty(sky);
            }
            AssetDatabase.SaveAssets();
            return new Assets { Style = style, Water = water, Sky = sky };
        }

        private static Texture2D LoadOrCreateTexture(string path, int size, bool mipmaps)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture != null && texture.width == size && texture.isReadable) return texture;
            if (texture != null) AssetDatabase.DeleteAsset(path);
            texture = new Texture2D(size, size, TextureFormat.RGBA32, mipmaps, false) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
            AssetDatabase.CreateAsset(texture, path);
            return texture;
        }

        private static Material LoadOrCreateLit(string path, Texture2D baseMap, float smoothness)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find(Milestone1Setup.UrpLitShader);
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                    Debug.LogWarning($"[Echo Run] URP Lit shader not found for {path}; enable URP and run the build again.");
                }
                material = new Material(shader) { name = System.IO.Path.GetFileNameWithoutExtension(path) };
                AssetDatabase.CreateAsset(material, path);
            }
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", baseMap);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", baseMap);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            SetFloat(material, "_Smoothness", smoothness);
            SetFloat(material, "_Metallic", 0f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SetFloat(Material m, string property, float value)
        {
            if (m.HasProperty(property)) m.SetFloat(property, value);
        }

        /// <summary>sRGB colour of each palette swatch, picked to match the reference art.</summary>
        internal static Color32 ColourOf(Swatch s)
        {
            switch (s)
            {
                case Swatch.GrassTop: return new Color32(140, 205, 78, 255);
                case Swatch.GrassSide: return new Color32(110, 178, 58, 255);
                case Swatch.GrassDark: return new Color32(78, 140, 44, 255);
                case Swatch.Earth1: return new Color32(198, 152, 132, 255);
                case Swatch.Earth2: return new Color32(174, 128, 112, 255);
                case Swatch.Earth3: return new Color32(216, 176, 154, 255);
                case Swatch.RockLight: return new Color32(200, 206, 214, 255);
                case Swatch.RockDark: return new Color32(156, 164, 178, 255);
                case Swatch.WoodLight: return new Color32(182, 134, 88, 255);
                case Swatch.WoodDark: return new Color32(132, 94, 60, 255);
                case Swatch.Rope: return new Color32(206, 176, 120, 255);
                case Swatch.Leaves1: return new Color32(126, 200, 76, 255);
                case Swatch.Leaves2: return new Color32(100, 176, 62, 255);
                case Swatch.Leaves3: return new Color32(156, 216, 92, 255);
                case Swatch.Trunk: return new Color32(104, 78, 58, 255);
                case Swatch.Foam: return new Color32(246, 250, 255, 255);
                case Swatch.FlowerYellow: return new Color32(255, 206, 52, 255);
                case Swatch.FlowerPurple: return new Color32(168, 116, 240, 255);
                case Swatch.FlowerWhite: return new Color32(250, 248, 240, 255);
                case Swatch.Mountain: return new Color32(168, 212, 234, 255);
                case Swatch.MountainDark: return new Color32(150, 198, 226, 255);
                case Swatch.MushroomRed: return new Color32(230, 66, 56, 255);
                case Swatch.MushroomWhite: return new Color32(250, 242, 228, 255);
                case Swatch.Flag: return new Color32(255, 214, 64, 255);
                default: return new Color32(255, 0, 255, 255);
            }
        }

        private static void FillPalette(Texture2D texture)
        {
            int cell = texture.width / StylePalette.GridSize;
            var pixels = new Color32[texture.width * texture.height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 0, 255, 255);
            for (int s = 0; s < StylePalette.SwatchCount; s++)
            {
                Color32 c = ColourOf((Swatch)s);
                int cx = s % StylePalette.GridSize, cy = s / StylePalette.GridSize;
                for (int y = 0; y < cell; y++)
                for (int x = 0; x < cell; x++)
                    pixels[(cy * cell + y) * texture.width + cx * cell + x] = c;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            EditorUtility.SetDirty(texture);
        }

        /// <summary>Tileable cell pattern (the light lines on shallow water in the reference), from a wrapped jittered grid.</summary>
        private static void FillWaterPattern(Texture2D texture)
        {
            const int cells = 5;
            int size = texture.width;
            var rng = new System.Random(1234);
            var points = new Vector2[cells, cells];
            for (int y = 0; y < cells; y++)
            for (int x = 0; x < cells; x++)
                points[x, y] = new Vector2(x + 0.15f + 0.7f * (float)rng.NextDouble(), y + 0.15f + 0.7f * (float)rng.NextDouble());

            var deep = new Color(0.30f, 0.76f, 0.90f);
            var light = new Color(0.72f, 0.94f, 1f);
            var pixels = new Color[size * size];
            for (int py = 0; py < size; py++)
            for (int px = 0; px < size; px++)
            {
                float u = (px + 0.5f) / size * cells, v = (py + 0.5f) / size * cells;
                int cx = Mathf.FloorToInt(u), cy = Mathf.FloorToInt(v);
                float f1 = float.MaxValue, f2 = float.MaxValue;
                for (int oy = -1; oy <= 1; oy++)
                for (int ox = -1; ox <= 1; ox++)
                {
                    int gx = cx + ox, gy = cy + oy;
                    Vector2 p = points[(gx % cells + cells) % cells, (gy % cells + cells) % cells];
                    p.x += gx - (gx % cells + cells) % cells;
                    p.y += gy - (gy % cells + cells) % cells;
                    float d = Vector2.Distance(new Vector2(u, v), p);
                    if (d < f1) { f2 = f1; f1 = d; }
                    else if (d < f2) f2 = d;
                }
                float line = 1f - Mathf.SmoothStep(0f, 0.07f, f2 - f1);
                float glow = 0.12f * (1f - Mathf.Clamp01(f1));
                pixels[py * size + px] = Color.Lerp(deep, light, Mathf.Clamp01(line * 0.55f + glow));
            }
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            EditorUtility.SetDirty(texture);
        }

        private static void RecolourSharedMaterials()
        {
            // Doors and bridges read as wooden structures, like the reference; plates, checkpoints and the goal keep their signal colours.
            SetBaseColour(Milestone1Setup.MaterialsFolder + "/M_Door.mat", new Color32(150, 108, 70, 255));
            SetBaseColour(Milestone1Setup.MaterialsFolder + "/M_Bridge.mat", ColourOf(Swatch.WoodLight));
        }

        private static void SetBaseColour(string path, Color colour)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", colour);
            if (m.HasProperty("_Color")) m.SetColor("_Color", colour);
            EditorUtility.SetDirty(m);
        }

        // ------------------------------------------------------------------ lighting

        private static void SetUpEnvironment(Assets assets)
        {
            if (assets.Sky != null) RenderSettings.skybox = assets.Sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.66f, 0.82f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.74f, 0.80f);
            RenderSettings.ambientGroundColor = new Color(0.42f, 0.48f, 0.44f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.72f, 0.88f, 0.97f);
            RenderSettings.fogStartDistance = 55f;
            RenderSettings.fogEndDistance = 300f;

            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (light.type != LightType.Directional) continue;
                light.color = new Color(1f, 0.95f, 0.86f);
                light.intensity = 1.25f;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.55f;
                light.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
                RenderSettings.sun = light;
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.farClipPlane = CameraFarClip;
            }
            foreach (CinemachineCamera vcam in Object.FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
            {
                LensSettings lens = vcam.Lens;
                lens.FarClipPlane = CameraFarClip;
                vcam.Lens = lens;
            }
        }

        // ------------------------------------------------------------------ level analysis

        private static List<Block> CollectPlatforms(Transform level)
        {
            var result = new List<Block>();
            foreach (Transform child in level)
            {
                var r = child.GetComponent<MeshRenderer>();
                if (r == null || r.sharedMaterial == null || child.GetComponent<BoxCollider>() == null) continue;
                string material = r.sharedMaterial.name;
                if (material != "M_Platform" && material != "M_StartPlatform") continue;
                if (Quaternion.Angle(child.rotation, Quaternion.identity) > 0.1f) continue;
                result.Add(new Block { Transform = child, Center = child.position, Size = child.lossyScale });
            }
            return result;
        }

        /// <summary>Bounds of every visible gameplay object except the platform boxes (plates, doors, goal, walls, moving platform paths...).</summary>
        private static List<Bounds> CollectGameplayBounds(Transform level, List<Block> blocks)
        {
            var platformSet = new HashSet<Transform>();
            foreach (Block b in blocks) platformSet.Add(b.Transform);
            var result = new List<Bounds>();
            foreach (Renderer r in level.GetComponentsInChildren<Renderer>(true))
            {
                if (platformSet.Contains(r.transform)) continue;
                result.Add(r.bounds);
            }
            // A moving platform sweeps its whole path.
            foreach (MovingPlatform mover in level.GetComponentsInChildren<MovingPlatform>(true))
            {
                var r = mover.GetComponent<Renderer>();
                if (r == null) continue;
                Bounds path = r.bounds;
                Vector3 travel = new SerializedObject(mover).FindProperty("travel").vector3Value;
                path.Encapsulate(new Bounds(r.bounds.center + travel, r.bounds.size));
                result.Add(path);
            }
            return result;
        }

        private static Area LevelArea(List<Bounds> all)
        {
            var area = new Area { MinX = 0f, MaxX = 0f, MinZ = 0f, MaxZ = 0f };
            for (int i = 0; i < all.Count; i++)
            {
                if (i == 0) area = Area.Of(all[i]);
                else area.Encapsulate(Area.Of(all[i]));
            }
            return area;
        }

        private static IslandSpec SpecFor(List<Block> blocks, int index, int seed)
        {
            Block b = blocks[index];
            var spec = new IslandSpec
            {
                Width = b.Size.x, Depth = b.Size.z, TopY = b.Top,
                InWater = true, WaterY = WaterY, BottomY = WaterY - 0.4f, Seed = seed,
            };

            // Standing on a lower platform (a ledge on a big platform): the cliff ends just inside that platform.
            for (int j = 0; j < blocks.Count; j++)
            {
                if (j == index) continue;
                Block s = blocks[j];
                if (s.Top < b.Top - 0.01f && s.ContainsXZ(b.Center.x, b.Center.z) && s.Top > WaterY)
                {
                    spec.InWater = false;
                    spec.BottomY = s.Top - 0.3f;
                    break;
                }
            }

            spec.ExtendPosX = Joins(blocks, index, 0);
            spec.ExtendPosZ = Joins(blocks, index, 1);
            spec.ExtendNegX = Joins(blocks, index, 2);
            spec.ExtendNegZ = Joins(blocks, index, 3);
            return spec;
        }

        /// <summary>
        /// True if a platform at the same height touches this block's side (0 = +X, 1 = +Z, 2 = -X, 3 = -Z) and
        /// covers that whole side: then this island grows into it so they look like one piece of land.
        /// </summary>
        private static bool Joins(List<Block> blocks, int index, int side)
        {
            const float touch = 0.05f;
            Block a = blocks[index];
            for (int j = 0; j < blocks.Count; j++)
            {
                if (j == index) continue;
                Block o = blocks[j];
                if (Mathf.Abs(o.Top - a.Top) > 0.01f) continue;
                bool touches, covers, sameSpan;
                switch (side)
                {
                    case 0: touches = Mathf.Abs(o.MinX - a.MaxX) < touch; covers = o.MinZ <= a.MinZ + 0.01f && o.MaxZ >= a.MaxZ - 0.01f; sameSpan = Mathf.Abs(o.MinZ - a.MinZ) < 0.01f && Mathf.Abs(o.MaxZ - a.MaxZ) < 0.01f; break;
                    case 1: touches = Mathf.Abs(o.MinZ - a.MaxZ) < touch; covers = o.MinX <= a.MinX + 0.01f && o.MaxX >= a.MaxX - 0.01f; sameSpan = Mathf.Abs(o.MinX - a.MinX) < 0.01f && Mathf.Abs(o.MaxX - a.MaxX) < 0.01f; break;
                    case 2: touches = Mathf.Abs(o.MaxX - a.MinX) < touch; covers = o.MinZ <= a.MinZ + 0.01f && o.MaxZ >= a.MaxZ - 0.01f; sameSpan = Mathf.Abs(o.MinZ - a.MinZ) < 0.01f && Mathf.Abs(o.MaxZ - a.MaxZ) < 0.01f; break;
                    default: touches = Mathf.Abs(o.MaxZ - a.MinZ) < touch; covers = o.MinX <= a.MinX + 0.01f && o.MaxX >= a.MaxX - 0.01f; sameSpan = Mathf.Abs(o.MinX - a.MinX) < 0.01f && Mathf.Abs(o.MaxX - a.MaxX) < 0.01f; break;
                }
                // Two equal sides: only one of the pair grows, or their cliffs would overlap and flicker.
                if (touches && covers && (!sameSpan || index > j)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ decoration

        /// <summary>Flowers and grass tufts near the edges of a walkable island, away from plates, doors, checkpoints and ledges.</summary>
        private static void DecorateTop(MeshData mesh, List<Block> blocks, int index, List<Bounds> keepClear, System.Random rng)
        {
            Block b = blocks[index];
            int count = Mathf.Clamp(Mathf.RoundToInt(b.Size.x * b.Size.z / 7f), 0, 10);
            Swatch[] heads = { Swatch.FlowerYellow, Swatch.FlowerPurple, Swatch.FlowerWhite };
            for (int attempt = 0, placed = 0; attempt < count * 6 && placed < count; attempt++)
            {
                float edge = StyleGeometry.Range(rng, 0.35f, 1.1f);
                float x, z;
                if (rng.Next(2) == 0)
                {
                    x = rng.Next(2) == 0 ? b.MinX + edge : b.MaxX - edge;
                    z = StyleGeometry.Range(rng, b.MinZ + 0.35f, b.MaxZ - 0.35f);
                }
                else
                {
                    z = rng.Next(2) == 0 ? b.MinZ + edge : b.MaxZ - edge;
                    x = StyleGeometry.Range(rng, b.MinX + 0.35f, b.MaxX - 0.35f);
                }
                if (!IsClear(x, b.Top, z, keepClear, blocks, index)) continue;
                MeshData prop = rng.Next(3) == 0 ? StyleGeometry.GrassTuft(rng.Next()) : StyleGeometry.Flower(heads[rng.Next(heads.Length)]);
                mesh.Append(prop, new Vector3(x - b.Center.x, b.Top, z - b.Center.z), StyleGeometry.Range(rng, 0f, 360f), Vector3.one);
                placed++;
            }
        }

        private static bool IsClear(float x, float y, float z, List<Bounds> keepClear, List<Block> blocks, int index)
        {
            foreach (Bounds k in keepClear)
            {
                if (k.max.y < y - 0.5f || k.min.y > y + 3f) continue;
                if (x > k.min.x - 1f && x < k.max.x + 1f && z > k.min.z - 1f && z < k.max.z + 1f) return false;
            }
            for (int j = 0; j < blocks.Count; j++)
            {
                if (j != index && blocks[j].Top > y + 0.01f && blocks[j].ContainsXZ(x, z, 0.4f)) return false;
            }
            return true;
        }

        /// <summary>Unreachable scenery islands with trees around the level.</summary>
        private static void AddDecorIslands(Transform parent, Area level, List<Bounds> keepClear, Material material,
            System.Random rng, int count, float spread, float clearance = DecorClearance)
        {
            var avoid = new List<Area>();
            foreach (Bounds b in keepClear) avoid.Add(Area.Of(b));
            var placed = new List<Area>();
            for (int attempt = 0; attempt < count * 40 && placed.Count < count; attempt++)
            {
                float w = StyleGeometry.Range(rng, 5f, 11f), d = StyleGeometry.Range(rng, 5f, 11f);
                float x = StyleGeometry.Range(rng, level.MinX - spread, level.MaxX + spread);
                float z = StyleGeometry.Range(rng, level.MinZ - spread, level.MaxZ + spread);
                var area = new Area { MinX = x - w * 0.5f, MaxX = x + w * 0.5f, MinZ = z - d * 0.5f, MaxZ = z + d * 0.5f };
                bool ok = true;
                foreach (Area a in avoid) if (a.Distance(area) < clearance) { ok = false; break; }
                foreach (Area a in placed) if (ok && a.Distance(area) < 4f) ok = false;
                if (!ok) continue;
                placed.Add(area);
                float top = StyleGeometry.Range(rng, -1.5f, 1f);
                int trees = Mathf.Clamp(Mathf.RoundToInt(w * d / 22f), 1, 4);
                MeshData mesh = DecorIsland(w, d, top, rng, trees);
                CreateMeshObject(parent, $"DecorIsland{placed.Count}", new Vector3(x, 0f, z), mesh, material, true, ShadowCastingMode.On);
            }
        }

        private static MeshData DecorIsland(float w, float d, float top, System.Random rng, int trees)
        {
            MeshData mesh = StyleGeometry.Island(new IslandSpec
            {
                Width = w, Depth = d, TopY = top, BottomY = WaterY - 0.4f, InWater = true, WaterY = WaterY, Seed = rng.Next(),
            });
            float hx = w * 0.5f - 1.3f, hz = d * 0.5f - 1.3f;
            var used = new List<Vector3>();
            void Put(MeshData prop, float minSpacing)
            {
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    var p = new Vector3(StyleGeometry.Range(rng, -hx, hx), top, StyleGeometry.Range(rng, -hz, hz));
                    bool free = true;
                    foreach (Vector3 u in used) if ((u - p).sqrMagnitude < minSpacing * minSpacing) { free = false; break; }
                    if (!free) continue;
                    used.Add(p);
                    mesh.Append(prop, p, StyleGeometry.Range(rng, 0f, 360f), Vector3.one);
                    return;
                }
            }
            for (int i = 0; i < trees; i++) Put(StyleGeometry.Tree(rng.Next()), 2.6f);
            int bushes = 1 + rng.Next(3);
            for (int i = 0; i < bushes; i++) Put(StyleGeometry.Bush(rng.Next()), 1.4f);
            if (rng.NextDouble() < 0.35) Put(StyleGeometry.Mushroom(), 1.2f);
            if (rng.NextDouble() < 0.5) Put(StyleGeometry.Log(StyleGeometry.Range(rng, 1.4f, 2.4f), StyleGeometry.Range(rng, 0.22f, 0.32f)), 2f);
            if (rng.NextDouble() < 0.3) Put(StyleGeometry.Flag(StyleGeometry.Range(rng, 2.2f, 3f)), 1.5f);
            Swatch[] heads = { Swatch.FlowerYellow, Swatch.FlowerPurple, Swatch.FlowerWhite };
            int flowers = 3 + rng.Next(5);
            for (int i = 0; i < flowers; i++)
                Put(rng.Next(3) == 0 ? StyleGeometry.GrassTuft(rng.Next()) : StyleGeometry.Flower(heads[rng.Next(heads.Length)]), 0.5f);

            if (rng.NextDouble() < 0.45)
            {
                // A short fence of posts along one edge.
                bool alongX = rng.Next(2) == 0;
                float length = (alongX ? w : d) - 1.6f;
                float edge = (alongX ? d : w) * 0.5f - 0.5f;
                int posts = Mathf.Max(2, Mathf.RoundToInt(length / 1.3f));
                for (int i = 0; i < posts; i++)
                {
                    float s = -length * 0.5f + length * i / (posts - 1);
                    Vector3 p = alongX ? new Vector3(s, top, edge) : new Vector3(edge, top, s);
                    mesh.Append(StyleGeometry.Post(StyleGeometry.Range(rng, 0.8f, 1.3f), 0.17f), p, 0f, Vector3.one);
                }
            }
            return mesh;
        }

        private static void AddMountains(Transform parent, Vector3 middle, float ringRadius, Material material, System.Random rng)
        {
            var mesh = new MeshData();
            const int count = 13;
            for (int i = 0; i < count; i++)
            {
                float angle = (i * 360f / count + StyleGeometry.Range(rng, -10f, 10f)) * Mathf.Deg2Rad;
                float distance = ringRadius + StyleGeometry.Range(rng, -15f, 25f);
                var at = new Vector3(middle.x + Mathf.Cos(angle) * distance, WaterY - 1f, middle.z + Mathf.Sin(angle) * distance);
                mesh.Append(StyleGeometry.Mountain(StyleGeometry.Range(rng, 34f, 55f), StyleGeometry.Range(rng, 16f, 34f), rng.Next()), at, 0f, Vector3.one);
            }
            GameObject go = CreateMeshObject(parent, "Mountains", Vector3.zero, mesh, material, true, ShadowCastingMode.Off);
            go.GetComponent<MeshRenderer>().receiveShadows = false;
        }

        private static void AddWater(Transform parent, Vector3 middle, Material material)
        {
            const float size = 900f, tile = 22f;
            var mesh = new MeshData();
            var corners = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) };
            var indices = new int[4];
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = corners[i] * (size * 0.5f);
                indices[i] = mesh.Add(new Vector3(p.x, WaterY, p.z), Vector3.up, Swatch.Foam);
                // World-space UVs so the pattern repeats every `tile` metres.
                mesh.Uvs[indices[i]] = new Vector2((middle.x + p.x) / tile, (middle.z + p.z) / tile);
            }
            mesh.Quad(indices[0], indices[1], indices[2], indices[3]);
            GameObject go = CreateMeshObject(parent, "Water", new Vector3(middle.x, 0f, middle.z), mesh, material, false, ShadowCastingMode.Off);
            go.AddComponent<WaterSurface>();
        }

        // ------------------------------------------------------------------ gameplay pieces

        /// <summary>The 5 m walls beside doors become rows of sharpened logs standing in the water.</summary>
        private static void RestyleWalls(Transform level, Transform parent, Material material, System.Random rng)
        {
            foreach (MeshRenderer r in level.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterial == null || r.sharedMaterial.name != "M_Wall") continue;
                Transform w = r.transform;
                if (Quaternion.Angle(w.rotation, Quaternion.identity) > 0.1f) continue;
                float top = w.position.y + w.lossyScale.y * 0.5f;
                MeshData mesh = StyleGeometry.Palisade(w.lossyScale.x, WaterY - 0.5f, top, rng.Next());
                CreateMeshObject(parent, w.name + "_Palisade", new Vector3(w.position.x, 0f, w.position.z), mesh, material, true, ShadowCastingMode.On);
                r.enabled = false;
            }
        }

        /// <summary>Moving platforms become log rafts (a child visual that moves with them).</summary>
        private static void RestyleMovingPlatforms(Transform level, Material material)
        {
            foreach (MovingPlatform mover in level.GetComponentsInChildren<MovingPlatform>(true))
            {
                var r = mover.GetComponent<MeshRenderer>();
                Vector3 s = mover.transform.lossyScale;
                if (r == null || s.x <= 0f || s.y <= 0f || s.z <= 0f) continue;
                GameObject raft = CreateMeshObject(mover.transform, "RaftVisual", Vector3.zero, StyleGeometry.LogRaft(s.x, s.z), material, false, ShadowCastingMode.On);
                // Undo the parent's box scale; sit at the top face of the (unit) cube.
                raft.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
                raft.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                raft.transform.localRotation = Quaternion.identity;
                r.enabled = false;
            }
        }

        /// <summary>Wooden posts at both ends of every bridge.</summary>
        private static void AddBridgePosts(Transform level, Transform parent, Material material)
        {
            var mesh = new MeshData();
            foreach (ActivatableBridge bridge in level.GetComponentsInChildren<ActivatableBridge>(true))
            {
                Transform preview = bridge.transform.Find("InactivePreview");
                if (preview == null) continue;
                float length = preview.localScale.z;
                float halfWidth = preview.localScale.x * 0.5f + 0.25f;
                Vector3 start = bridge.transform.position, forward = bridge.transform.forward, right = bridge.transform.right;
                Vector3 end = start + forward * length;
                foreach (Vector3 p in new[]
                {
                    start - forward * 0.3f + right * halfWidth, start - forward * 0.3f - right * halfWidth,
                    end + forward * 0.3f + right * halfWidth, end + forward * 0.3f - right * halfWidth,
                })
                    mesh.Append(StyleGeometry.Post(1.1f, 0.16f), p, 0f, Vector3.one);
            }
            if (mesh.VertexCount > 0) CreateMeshObject(parent, "BridgePosts", Vector3.zero, mesh, material, true, ShadowCastingMode.On);
        }

        /// <summary>Small islands floating high in the air (out of reach), with a rocky underside.</summary>
        private static void AddFloatingIslands(Transform parent, Area level, List<Bounds> keepClear, Material material,
            System.Random rng, int count, float spread, float clearance)
        {
            var avoid = new List<Area>();
            foreach (Bounds b in keepClear) avoid.Add(Area.Of(b));
            var placed = new List<Area>();
            for (int attempt = 0; attempt < count * 40 && placed.Count < count; attempt++)
            {
                float w = StyleGeometry.Range(rng, 3f, 6f), d = StyleGeometry.Range(rng, 3f, 6f);
                float x = StyleGeometry.Range(rng, level.MinX - spread, level.MaxX + spread);
                float z = StyleGeometry.Range(rng, level.MinZ - spread, level.MaxZ + spread);
                var area = new Area { MinX = x - w * 0.5f, MaxX = x + w * 0.5f, MinZ = z - d * 0.5f, MaxZ = z + d * 0.5f };
                bool ok = true;
                foreach (Area a in avoid) if (a.Distance(area) < clearance) { ok = false; break; }
                foreach (Area a in placed) if (ok && a.Distance(area) < 6f) ok = false;
                if (!ok) continue;
                placed.Add(area);

                float top = StyleGeometry.Range(rng, 8f, 15f);
                MeshData mesh = StyleGeometry.Island(new IslandSpec
                {
                    Width = w, Depth = d, TopY = top, BottomY = top - 1.4f, InWater = false, WaterY = WaterY, Seed = rng.Next(),
                });
                mesh.Append(StyleGeometry.HangingRock(Mathf.Min(w, d) * 0.5f, StyleGeometry.Range(rng, 2.5f, 4.5f), rng.Next()),
                    new Vector3(0f, top - 1.3f, 0f), StyleGeometry.Range(rng, 0f, 360f), Vector3.one);
                MeshData prop = rng.Next(3) switch
                {
                    0 => StyleGeometry.Mushroom(),
                    1 => StyleGeometry.Tree(rng.Next()),
                    _ => StyleGeometry.Bush(rng.Next()),
                };
                mesh.Append(prop, new Vector3(StyleGeometry.Range(rng, -0.5f, 0.5f), top, StyleGeometry.Range(rng, -0.5f, 0.5f)), StyleGeometry.Range(rng, 0f, 360f), Vector3.one);
                CreateMeshObject(parent, $"FloatingIsland{placed.Count}", new Vector3(x, 0f, z), mesh, material, true, ShadowCastingMode.Off);
            }
        }

        /// <summary>Bridge decks become plank bridges with rope railings. The visual is a child of the deck, so it extends with it.</summary>
        private static void RestyleBridges(Transform level, Material material, System.Random rng)
        {
            foreach (ActivatableBridge bridge in level.GetComponentsInChildren<ActivatableBridge>(true))
            {
                Transform preview = bridge.transform.Find("InactivePreview");
                Transform deck = bridge.transform.Find("Deck");
                Transform slab = deck != null ? deck.Find("Slab") : null;
                if (preview == null || deck == null || slab == null) continue;
                float length = preview.localScale.z;
                if (length <= 0.01f) continue;
                MeshData mesh = StyleGeometry.RopeBridge(length, preview.localScale.x, rng.Next());
                // The deck's Z scale is the bridge length (0 while retracted): build at length 1 and let the deck stretch it.
                mesh.ScaleZ(1f / length);
                CreateMeshObject(deck, "RopeBridgeVisual", Vector3.zero, mesh, material, false, ShadowCastingMode.On);
                Transform visual = deck.Find("RopeBridgeVisual");
                visual.localPosition = Vector3.zero;
                visual.localRotation = Quaternion.identity;
                visual.localScale = Vector3.one;
                var slabRenderer = slab.GetComponent<MeshRenderer>();
                if (slabRenderer != null) slabRenderer.enabled = false;
            }
        }

        /// <summary>Doors become plank gates (a child of the sliding leaf) between two upright logs under a log lintel.</summary>
        private static void RestyleDoors(Transform level, Transform parent, Material material, System.Random rng)
        {
            var frame = new MeshData();
            foreach (ActivatableDoor door in level.GetComponentsInChildren<ActivatableDoor>(true))
            {
                Transform leaf = door.transform.Find("Leaf");
                if (leaf != null && leaf.GetComponent<MeshRenderer>() != null)
                {
                    Vector3 s = leaf.lossyScale;
                    if (s.x > 0f && s.y > 0f && s.z > 0f)
                    {
                        CreateMeshObject(leaf, "PlankDoorVisual", Vector3.zero, StyleGeometry.PlankDoor(s.x, s.y, s.z, rng.Next()), material, false, ShadowCastingMode.On);
                        Transform visual = leaf.Find("PlankDoorVisual");
                        visual.localPosition = Vector3.zero;
                        visual.localRotation = Quaternion.identity;
                        visual.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
                        leaf.GetComponent<MeshRenderer>().enabled = false;
                    }
                }
                foreach (string name in new[] { "PillarLeft", "PillarRight", "Lintel" })
                {
                    Transform piece = door.transform.Find(name);
                    var r = piece != null ? piece.GetComponent<MeshRenderer>() : null;
                    if (r == null) continue;
                    Bounds b = r.bounds;
                    float radius = Mathf.Min(b.size.x, b.size.y) * 0.5f + 0.05f;
                    if (b.size.y >= b.size.x)
                        StyleGeometry.Cylinder(frame, new Vector3(b.center.x, b.min.y, b.center.z), new Vector3(b.center.x, b.max.y, b.center.z),
                            radius, radius * 0.95f, 9, Swatch.WoodLight, Swatch.Rope, true, false);
                    else
                        StyleGeometry.Cylinder(frame, new Vector3(b.min.x - 0.2f, b.center.y, b.center.z), new Vector3(b.max.x + 0.2f, b.center.y, b.center.z),
                            b.size.y * 0.5f + 0.05f, b.size.y * 0.5f + 0.05f, 9, Swatch.WoodLight, Swatch.Rope, true, true);
                    r.enabled = false;
                }
            }
            if (frame.VertexCount > 0) CreateMeshObject(parent, "DoorFrames", Vector3.zero, frame, material, true, ShadowCastingMode.On);
        }

        /// <summary>Yellow flags beside every checkpoint and the goal (the reference art marks paths with them).</summary>
        private static void AddFlags(Transform level, Transform parent, Material material)
        {
            var mesh = new MeshData();
            foreach (Checkpoint checkpoint in level.GetComponentsInChildren<Checkpoint>(true))
            {
                Renderer[] renderers = checkpoint.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0) continue;
                Bounds b = renderers[0].bounds;
                foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
                mesh.Append(StyleGeometry.Flag(2.6f), new Vector3(b.max.x - 0.35f, checkpoint.transform.position.y, b.center.z), 0f, Vector3.one);
            }
            foreach (LevelGoal goal in level.GetComponentsInChildren<LevelGoal>(true))
                mesh.Append(StyleGeometry.Flag(3.2f), goal.transform.position + new Vector3(1.7f, 0f, 0f), 0f, Vector3.one);
            if (mesh.VertexCount > 0) CreateMeshObject(parent, "Flags", Vector3.zero, mesh, material, true, ShadowCastingMode.On);
        }

        // ------------------------------------------------------------------ post-processing

        /// <summary>
        /// Soft colour grading like the reference: neutral tonemapping, a little more saturation and contrast,
        /// a faint bloom and vignette. Uses URP's Volume types by name, so this file compiles without URP and
        /// simply skips the step (with a warning) if URP is missing.
        /// </summary>
        private static void AddPostProcessing()
        {
            Type profileType = FindType("UnityEngine.Rendering.VolumeProfile");
            Type volumeType = FindType("UnityEngine.Rendering.Volume");
            if (profileType == null || volumeType == null)
            {
                Debug.LogWarning("[Echo Run] URP Volume types not found; post-processing skipped.");
                return;
            }

            var profile = AssetDatabase.LoadAssetAtPath(VolumeProfilePath, profileType) as ScriptableObject;
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance(profileType);
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }
            const string urp = "UnityEngine.Rendering.Universal.";
            SetOverride(profile, profileType, urp + "Tonemapping", ("mode", "Neutral"));
            SetOverride(profile, profileType, urp + "ColorAdjustments", ("postExposure", 0.15f), ("contrast", 8f), ("saturation", 14f));
            SetOverride(profile, profileType, urp + "Bloom", ("threshold", 1.05f), ("intensity", 0.3f), ("scatter", 0.6f));
            SetOverride(profile, profileType, urp + "Vignette", ("intensity", 0.16f), ("smoothness", 0.45f));
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var go = new GameObject("PostProcessing");
            Component volume = go.AddComponent(volumeType);
            SetMember(volume, "isGlobal", true);
            SetMember(volume, "sharedProfile", profile);

            Camera cam = Camera.main;
            Type cameraDataType = FindType(urp + "UniversalAdditionalCameraData");
            if (cam != null && cameraDataType != null)
            {
                Component data = cam.GetComponent(cameraDataType);
                if (data == null) data = cam.gameObject.AddComponent(cameraDataType);
                SetMember(data, "renderPostProcessing", true);
            }
        }

        private static void SetOverride(ScriptableObject profile, Type profileType, string componentTypeName, params (string name, object value)[] values)
        {
            Type type = FindType(componentTypeName);
            if (type == null)
            {
                Debug.LogWarning($"[Echo Run] {componentTypeName} not found; skipped.");
                return;
            }
            object component = null;
            if (profileType.GetField("components")?.GetValue(profile) is IList list)
            {
                foreach (object c in list) if (c != null && c.GetType() == type) component = c;
            }
            if (component == null)
            {
                MethodInfo add = profileType.GetMethod("Add", new[] { typeof(Type), typeof(bool) });
                if (add == null) return;
                component = add.Invoke(profile, new object[] { type, false });
                if (component is Object sub) AssetDatabase.AddObjectToAsset(sub, profile);
            }
            SetMember(component, "active", true);
            foreach ((string name, object value) in values)
            {
                object parameter = type.GetField(name, BindingFlags.Public | BindingFlags.Instance)?.GetValue(component);
                PropertyInfo valueProperty = parameter?.GetType().GetProperty("value", BindingFlags.Public | BindingFlags.Instance);
                if (valueProperty == null)
                {
                    Debug.LogWarning($"[Echo Run] {componentTypeName}.{name} not found; skipped.");
                    continue;
                }
                SetMember(parameter, "overrideState", true);
                object v = valueProperty.PropertyType.IsEnum ? Enum.Parse(valueProperty.PropertyType, (string)value) : value;
                valueProperty.SetValue(parameter, v);
            }
        }

        private static void SetMember(object target, string name, object value)
        {
            if (target == null) return;
            Type type = target.GetType();
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
            PropertyInfo property = type.GetProperty(name, flags);
            if (property != null && property.CanWrite) { property.SetValue(target, value); return; }
            FieldInfo field = type.GetField(name, flags);
            if (field != null) field.SetValue(target, value);
            else Debug.LogWarning($"[Echo Run] {type.Name}.{name} not found; skipped.");
        }

        private static Type FindType(string fullName)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(fullName, false);
                if (type != null) return type;
            }
            return null;
        }

        // ------------------------------------------------------------------ helpers

        private static GameObject CreateMeshObject(Transform parent, string name, Vector3 position, MeshData data, Material material,
            bool isStatic, ShadowCastingMode shadows)
        {
            var mesh = new Mesh { name = name };
            if (data.VertexCount > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(data.Vertices);
            mesh.SetNormals(data.Normals);
            mesh.SetUVs(0, data.Uvs);
            mesh.SetTriangles(data.Triangles, 0);
            mesh.RecalculateBounds();

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows;
            renderer.receiveShadows = true;
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        /// <summary>FNV-1a: the same level always gets the same scenery (string.GetHashCode may differ between runs).</summary>
        private static int StableHash(string text)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (char c in text ?? string.Empty) hash = (hash ^ c) * 16777619;
                return (int)hash;
            }
        }
    }
}
