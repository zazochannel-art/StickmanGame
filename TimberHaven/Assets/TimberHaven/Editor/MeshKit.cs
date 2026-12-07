using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TimberHaven.EditorTools
{
    /// <summary>
    /// Low-poly, flat-shaded meshes made in code (crowns, cones, rocks, bushes) and saved as assets,
    /// for a toy-like look without imported models.
    /// </summary>
    public static class MeshKit
    {
        private const string Folder = "Assets/TimberHaven/Generated/Meshes";

        /// <summary>A lumpy ball. <paramref name="noise"/> 0 = round, 0.25 = rough rock.</summary>
        public static Mesh Blob(string name, int seed, float noise, int subdivisions = 1)
        {
            return Save(name, () =>
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                Icosahedron(verts, tris);
                for (int s = 0; s < subdivisions; s++) Subdivide(verts, tris);

                var rng = new System.Random(seed);
                for (int i = 0; i < verts.Count; i++)
                {
                    float r = 0.5f * (1f + noise * (float)(rng.NextDouble() * 2 - 1));
                    verts[i] = verts[i].normalized * r;
                }
                return Flat(verts, tris);
            });
        }

        /// <summary>A cone with its base at y = 0 and tip at y = 1, radius 0.5.</summary>
        public static Mesh Cone(string name, int segments)
        {
            return Save(name, () =>
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                verts.Add(new Vector3(0f, 1f, 0f));
                verts.Add(Vector3.zero);
                for (int i = 0; i < segments; i++)
                {
                    float a = i / (float)segments * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f));
                }
                for (int i = 0; i < segments; i++)
                {
                    int a = 2 + i, b = 2 + (i + 1) % segments;
                    tris.AddRange(new[] { 0, b, a });
                    tris.AddRange(new[] { 1, a, b });
                }
                return Flat(verts, tris);
            });
        }

        /// <summary>A prism (few-sided cylinder) from y = -1 to 1, radius 0.5, like Unity's cylinder.</summary>
        public static Mesh Prism(string name, int sides)
        {
            return Save(name, () =>
            {
                var verts = new List<Vector3>();
                var tris = new List<int>();
                verts.Add(new Vector3(0f, 1f, 0f));
                verts.Add(new Vector3(0f, -1f, 0f));
                for (int i = 0; i < sides; i++)
                {
                    float a = i / (float)sides * Mathf.PI * 2f;
                    var p = new Vector3(Mathf.Cos(a) * 0.5f, 0f, Mathf.Sin(a) * 0.5f);
                    verts.Add(p + Vector3.up);
                    verts.Add(p + Vector3.down);
                }
                for (int i = 0; i < sides; i++)
                {
                    int t0 = 2 + i * 2, b0 = t0 + 1;
                    int t1 = 2 + (i + 1) % sides * 2, b1 = t1 + 1;
                    tris.AddRange(new[] { 0, t1, t0 });
                    tris.AddRange(new[] { 1, b0, b1 });
                    tris.AddRange(new[] { t0, t1, b1 });
                    tris.AddRange(new[] { t0, b1, b0 });
                }
                return Flat(verts, tris);
            });
        }

        // ------------------------------------------------------------------

        private static Mesh Save(string name, System.Func<Mesh> build)
        {
            if (!AssetDatabase.IsValidFolder(Folder))
            {
                if (!AssetDatabase.IsValidFolder("Assets/TimberHaven/Generated")) AssetDatabase.CreateFolder("Assets/TimberHaven", "Generated");
                AssetDatabase.CreateFolder("Assets/TimberHaven/Generated", "Meshes");
            }
            string path = $"{Folder}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var mesh = build();
            mesh.name = name;
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Splits vertices per triangle so every face gets its own normal (faceted look).</summary>
        private static Mesh Flat(List<Vector3> verts, List<int> tris)
        {
            var v = new Vector3[tris.Count];
            var t = new int[tris.Count];
            for (int i = 0; i < tris.Count; i++)
            {
                v[i] = verts[tris[i]];
                t[i] = i;
            }
            var mesh = new Mesh { vertices = v, triangles = t };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void Icosahedron(List<Vector3> v, List<int> t)
        {
            float p = (1f + Mathf.Sqrt(5f)) / 2f;
            v.AddRange(new[]
            {
                new Vector3(-1, p, 0), new Vector3(1, p, 0), new Vector3(-1, -p, 0), new Vector3(1, -p, 0),
                new Vector3(0, -1, p), new Vector3(0, 1, p), new Vector3(0, -1, -p), new Vector3(0, 1, -p),
                new Vector3(p, 0, -1), new Vector3(p, 0, 1), new Vector3(-p, 0, -1), new Vector3(-p, 0, 1),
            });
            // Ordered so cross(b - a, c - a) points outward, which Unity treats as the front face.
            t.AddRange(new[]
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11,
                1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9,
                4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            });
        }

        private static void Subdivide(List<Vector3> v, List<int> t)
        {
            var cache = new Dictionary<long, int>();
            int Mid(int a, int b)
            {
                long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (cache.TryGetValue(key, out int m)) return m;
                v.Add(((v[a] + v[b]) * 0.5f).normalized * v[a].magnitude);
                cache[key] = v.Count - 1;
                return v.Count - 1;
            }
            var result = new List<int>(t.Count * 4);
            for (int i = 0; i < t.Count; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                result.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            t.Clear();
            t.AddRange(result);
        }
    }
}
