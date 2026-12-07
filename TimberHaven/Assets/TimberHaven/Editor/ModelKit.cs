using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TimberHaven.EditorTools
{
    /// <summary>
    /// Places the CC0 third-party models (ThirdParty/KayKit and ThirdParty/Kenney) in the camp scene.
    /// A plain name such as "tree_single_A" is a KayKit model; a path such as "Kenney/Survival/tool-axe"
    /// means ThirdParty/Kenney/Survival/Models/tool-axe (.fbx or .obj) with the first texture in that pack's Textures folder.
    /// Every model is fitted to a size in metres from its measured bounds, stands with its
    /// bottom centre on the given point, and shares one material that uses the pack's colour atlas.
    /// <see cref="Spawn"/> returns null when a model file is missing, so callers can fall back to the
    /// procedural meshes and the scene still builds without the pack.
    /// </summary>
    internal static class ModelKit
    {
        internal const string ThirdParty = "Assets/TimberHaven/ThirdParty";
        private const string DefaultPack = "KayKit";

        internal enum Fit { Height, Width }

        private static readonly System.Collections.Generic.Dictionary<string, Material> s_materials =
            new System.Collections.Generic.Dictionary<string, Material>();

        /// <summary>Call once at the start of a build, so a rebuild picks up a changed pack.</summary>
        internal static void Reset() => s_materials.Clear();

        internal static bool Has(string model) => Load(model) != null;

        /// <summary>
        /// Adds <paramref name="model"/> under <paramref name="parent"/> at <paramref name="localPos"/>,
        /// turned by <paramref name="yaw"/> degrees and scaled so its height (or its larger ground side) is <paramref name="size"/> metres.
        /// The model files face +Z, so yaw 180 turns a front towards the camera.
        /// </summary>
        internal static GameObject Spawn(Transform parent, string model, Vector3 localPos, float yaw, Fit fit, float size, bool isStatic = false, bool shadows = true)
        {
            var asset = Load(model);
            if (asset == null) return null;

            var root = new GameObject(Name(model)).transform;
            root.SetParent(parent, false);
            root.localPosition = localPos;
            root.localRotation = Quaternion.Euler(0f, yaw, 0f);

            // Measure at the world origin with no rotation, then hang the model under the root.
            var body = (GameObject)Object.Instantiate(asset);
            body.name = "Model";
            body.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var renderers = body.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                Object.DestroyImmediate(body);
                Object.DestroyImmediate(root.gameObject);
                return null;
            }
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            float measured = fit == Fit.Height ? b.size.y : Mathf.Max(b.size.x, b.size.z);
            float scale = measured > 1e-4f ? size / measured : 1f;

            body.transform.SetParent(root, false);
            body.transform.localScale = body.transform.localScale * scale;
            body.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z) * scale;

            var material = PackMaterial(Pack(model));
            foreach (var r in renderers)
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++) shared[i] = material;
                r.sharedMaterials = shared;
                r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            foreach (var c in body.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var a in body.GetComponentsInChildren<Animator>()) Object.DestroyImmediate(a);

            if (isStatic)
                foreach (var t in root.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return root.gameObject;
        }

        /// <summary>"Kenney/Survival/tool-axe" gives "Kenney/Survival"; a plain name gives "KayKit".</summary>
        internal static string Pack(string model)
        {
            int slash = model.LastIndexOf('/');
            return slash < 0 ? DefaultPack : model.Substring(0, slash);
        }

        internal static string Name(string model) => model.Substring(model.LastIndexOf('/') + 1);

        private static GameObject Load(string model)
        {
            string basePath = ThirdParty + "/" + Pack(model) + "/Models/" + Name(model);
            return AssetDatabase.LoadAssetAtPath<GameObject>(basePath + ".fbx")
                ?? AssetDatabase.LoadAssetAtPath<GameObject>(basePath + ".obj");
        }

        /// <summary>One URP Lit material per pack, using the pack's colour texture.</summary>
        private static Material PackMaterial(string pack)
        {
            if (s_materials.TryGetValue(pack, out var cached) && cached != null) return cached;
            CampBuilder.EnsureFolder(IslandStyle.ArtFolder);
            Texture2D atlas = null;
            string textures = ThirdParty + "/" + pack + "/Textures";
            if (AssetDatabase.IsValidFolder(textures))
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { textures }))
                {
                    atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guid));
                    if (atlas != null) break;
                }
            string path = IslandStyle.ArtFolder + "/M_" + pack.Replace('/', '_') + ".mat";
            var material = IslandStyle.LoadOrCreateLit(path, atlas, 0.1f);
            s_materials[pack] = material;
            return material;
        }
    }
}
