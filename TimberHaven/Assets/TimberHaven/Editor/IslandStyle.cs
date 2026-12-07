using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using TimberHaven.Visuals;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TimberHaven.EditorTools
{
    /// <summary>
    /// Cartoon island look, generated in code (no imported models or textures): grass-topped islands with
    /// layered earth cliffs standing in turquoise water, foam and grey rocks at the water line, round trees,
    /// flowers, rope fences, plank bridges, yellow flags, sky, fog, scenery islands and pale mountains.
    ///
    /// Phone cost: all scenery shares one material (a small colour-palette texture), static scenery batches,
    /// decorations have no colliders, far scenery casts no shadows.
    /// </summary>
    internal static class IslandStyle
    {
        internal const float WaterY = CampLayout.WaterY;

        internal const string ArtFolder = "Assets/TimberHaven/Generated/Style";
        private const string PalettePath = ArtFolder + "/T_StylePalette.asset";
        private const string WaterTexturePath = ArtFolder + "/T_WaterPattern.asset";
        private const string StyleMaterialPath = ArtFolder + "/M_Style.mat";
        private const string WaterMaterialPath = ArtFolder + "/M_Water.mat";
        private const string SkyMaterialPath = ArtFolder + "/M_Sky.mat";
        private const string VolumeProfilePath = ArtFolder + "/PP_Style.asset";
        internal const float CameraFarClip = 320f;

        internal struct Assets
        {
            public Material Style, Water, Sky;
        }

        /// <summary>Rectangle in the XZ plane.</summary>
        internal struct Area
        {
            public float MinX, MaxX, MinZ, MaxZ;
            public static Area Of(Vector4 r) => new Area { MinX = r.x, MinZ = r.y, MaxX = r.z, MaxZ = r.w };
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

        // ------------------------------------------------------------------ assets

        internal static Assets LoadOrCreateAssets()
        {
            CampBuilder.EnsureFolder(ArtFolder);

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

        internal static Material LoadOrCreateLit(string path, Texture2D baseMap, float smoothness)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                    Debug.LogWarning($"[Timber Haven] URP Lit shader not found for {path}; enable URP and run the build again.");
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

            var deep = new Color(0.38f, 0.82f, 0.90f);
            var light = new Color(0.80f, 0.97f, 1f);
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

        // ------------------------------------------------------------------ lighting

        /// <summary>Sun, sky, soft ambient light and fog like the reference picture.</summary>
        internal static void SetUpEnvironment(Assets assets, Camera cam)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.sun = sun;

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

            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.Skybox;
                cam.farClipPlane = CameraFarClip;
            }
        }

        // ------------------------------------------------------------------ islands and water

        /// <summary>One island standing in the sea, top at y = 0, footprint (min x, min z, max x, max z).</summary>
        internal static GameObject Island(Transform parent, string name, Vector4 rect, int seed, Material material)
        {
            Vector2 size = CampLayout.Size(rect);
            MeshData mesh = StyleGeometry.Island(new IslandSpec
            {
                Width = size.x, Depth = size.y, TopY = 0f, BottomY = WaterY - 0.4f, InWater = true, WaterY = WaterY, Seed = seed,
            });
            return CreateMeshObject(parent, name, CampLayout.Center(rect), mesh, material, true, ShadowCastingMode.On);
        }

        /// <summary>Unreachable scenery islands with trees around the level.</summary>
        internal static void AddDecorIslands(Transform parent, Area level, List<Vector4> keepClear, Material material,
            System.Random rng, int count, float spread, float clearance)
        {
            var avoid = new List<Area>();
            foreach (Vector4 b in keepClear) avoid.Add(Area.Of(b));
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

        internal static void AddMountains(Transform parent, Vector3 middle, float ringRadius, Material material, System.Random rng)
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

        internal static void AddWater(Transform parent, Vector3 middle, Material material)
        {
            const float size = 900f, tile = 14f;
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

        /// <summary>Small islands floating high in the air (out of reach), with a rocky underside.</summary>
        internal static void AddFloatingIslands(Transform parent, Area level, List<Vector4> keepClear, Material material,
            System.Random rng, int count, float spread, float clearance)
        {
            var avoid = new List<Area>();
            foreach (Vector4 b in keepClear) avoid.Add(Area.Of(b));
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

        // ------------------------------------------------------------------ post-processing

        /// <summary>
        /// Soft colour grading like the reference: neutral tonemapping, a little more saturation and contrast,
        /// a faint bloom and vignette. Uses URP's Volume types by name, so this file compiles without URP and
        /// simply skips the step (with a warning) if URP is missing.
        /// </summary>
        internal static void AddPostProcessing()
        {
            Type profileType = FindType("UnityEngine.Rendering.VolumeProfile");
            Type volumeType = FindType("UnityEngine.Rendering.Volume");
            if (profileType == null || volumeType == null)
            {
                Debug.LogWarning("[Timber Haven] URP Volume types not found; post-processing skipped.");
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
                Debug.LogWarning($"[Timber Haven] {componentTypeName} not found; skipped.");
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
                    Debug.LogWarning($"[Timber Haven] {componentTypeName}.{name} not found; skipped.");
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
            else Debug.LogWarning($"[Timber Haven] {type.Name}.{name} not found; skipped.");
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

        internal static GameObject CreateMeshObject(Transform parent, string name, Vector3 position, MeshData data, Material material,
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

    }
}
