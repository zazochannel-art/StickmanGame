using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace TimberHaven.EditorTools
{
    /// <summary>
    /// Places the CC0 KayKit models (ThirdParty/KayKit) in the camp scene.
    /// Every model is fitted to a size in metres from its measured bounds, stands with its
    /// bottom centre on the given point, and shares one material that uses the pack's colour atlas.
    /// <see cref="Spawn"/> returns null when a model file is missing, so callers can fall back to the
    /// procedural meshes and the scene still builds without the pack.
    /// </summary>
    internal static class ModelKit
    {
        internal const string Folder = "Assets/TimberHaven/ThirdParty/KayKit";
        private const string AtlasPath = Folder + "/Textures/hexagons_medieval.png";
        private const string MaterialPath = IslandStyle.ArtFolder + "/M_KayKit.mat";

        internal enum Fit { Height, Width }

        private static Material s_material;

        /// <summary>Call once at the start of a build, so a rebuild picks up a changed pack.</summary>
        internal static void Reset() => s_material = null;

        internal static bool Has(string model) => AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(model)) != null;

        /// <summary>
        /// Adds <paramref name="model"/> under <paramref name="parent"/> at <paramref name="localPos"/>,
        /// turned by <paramref name="yaw"/> degrees and scaled so its height (or its larger ground side) is <paramref name="size"/> metres.
        /// The model files face +Z, so yaw 180 turns a front towards the camera.
        /// </summary>
        internal static GameObject Spawn(Transform parent, string model, Vector3 localPos, float yaw, Fit fit, float size, bool isStatic = false, bool shadows = true)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(model));
            if (asset == null) return null;

            var root = new GameObject(model).transform;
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

            var material = SharedMaterial();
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

        private static string ModelPath(string model) => Folder + "/Models/" + model + ".fbx";

        private static Material SharedMaterial()
        {
            if (s_material != null) return s_material;
            CampBuilder.EnsureFolder(IslandStyle.ArtFolder);
            var atlas = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
            s_material = IslandStyle.LoadOrCreateLit(MaterialPath, atlas, 0.1f);
            return s_material;
        }
    }
}
