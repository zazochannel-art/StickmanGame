using UnityEngine;

namespace TimberHaven.Visuals
{
    /// <summary>
    /// Where the three islands are. Shared by the scene builder and the tests, so the walkable boxes,
    /// bridges and helper doorways always line up.
    /// </summary>
    public static class CampLayout
    {
        /// <summary>Sea level. Island tops (where everyone walks) are at y = 0.</summary>
        public const float WaterY = -2.5f;
        /// <summary>Width of the water between two islands, crossed by a plank bridge.</summary>
        public const float BridgeGap = 3f;
        /// <summary>Width of the fence openings and of the bridges.</summary>
        public const float OpeningWidth = 4f;

        // Each island as (min x, min z, max x, max z).
        public static readonly Vector4 Camp = new Vector4(-12f, -12f, 12f, 12f);
        public static readonly Vector4 Quarry = new Vector4(12f + BridgeGap, -6f, 28f + BridgeGap, 10f);
        public static readonly Vector4 Grove = new Vector4(-12f, 12f + BridgeGap, 4f, 26f + BridgeGap);

        /// <summary>Openings: camp east side z 0..4 (to the quarry), camp north side x 0..4 (to the grove).</summary>
        public const float QuarryOpeningZ = 2f;
        public const float GroveOpeningX = 2f;

        public static Vector3 Center(Vector4 island) => new Vector3((island.x + island.z) * 0.5f, 0f, (island.y + island.w) * 0.5f);
        public static Vector2 Size(Vector4 island) => new Vector2(island.z - island.x, island.w - island.y);
    }

    /// <summary>Extra scenery meshes for the camp, in the same palette style as <see cref="StyleGeometry"/>.</summary>
    public static class CampScenery
    {
        public const float FencePostHeight = 1.15f;
        public const float FenceRopeHigh = 0.95f;
        public const float FenceRopeLow = 0.5f;

        /// <summary>
        /// Post-and-rope fence from <paramref name="a"/> to <paramref name="b"/> (feet at their y), posts about
        /// <paramref name="spacing"/> apart (always one at each end), two sagging ropes between them.
        /// </summary>
        public static MeshData RopeFence(Vector3 a, Vector3 b, float spacing, int seed)
        {
            var rng = new System.Random(seed);
            var mesh = new MeshData();
            float length = Vector3.Distance(a, b);
            int spans = Mathf.Max(1, Mathf.RoundToInt(length / Mathf.Max(0.5f, spacing)));
            var tops = new float[spans + 1];
            for (int i = 0; i <= spans; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, (float)i / spans);
                tops[i] = FencePostHeight + StyleGeometry.Range(rng, -0.08f, 0.08f);
                StyleGeometry.Cylinder(mesh, p + Vector3.down * 0.15f, p + Vector3.up * tops[i], 0.13f, 0.12f, 7,
                    Swatch.WoodDark, Swatch.WoodLight, true, false);
            }
            foreach (float h in new[] { FenceRopeHigh, FenceRopeLow })
            {
                for (int i = 0; i < spans; i++)
                {
                    Vector3 p0 = Vector3.Lerp(a, b, (float)i / spans), p1 = Vector3.Lerp(a, b, (float)(i + 1) / spans);
                    const int pieces = 4;
                    for (int k = 0; k < pieces; k++)
                    {
                        float t0 = (float)k / pieces, t1 = (float)(k + 1) / pieces;
                        Vector3 from = Vector3.Lerp(p0, p1, t0) + Vector3.up * (h - Sag(t0));
                        Vector3 to = Vector3.Lerp(p0, p1, t1) + Vector3.up * (h - Sag(t1));
                        StyleGeometry.Cylinder(mesh, from, to, 0.035f, 0.035f, 4, Swatch.Rope, Swatch.Rope, false, false);
                    }
                }
            }
            return mesh;
        }

        private static float Sag(float t) => 0.14f * 4f * t * (1f - t);
    }
}
