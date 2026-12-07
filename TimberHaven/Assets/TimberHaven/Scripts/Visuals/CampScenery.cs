using UnityEngine;

namespace TimberHaven.Visuals
{
    /// <summary>
    /// Where the five islands are. Shared by the scene builder and the tests, so the walkable boxes,
    /// bridges and helper doorways always line up.
    /// </summary>
    public static class CampLayout
    {
        /// <summary>Sea level. Island tops (where everyone walks) are at y = 0.</summary>
        public const float WaterY = -3.5f;
        /// <summary>Width of the water between two islands, crossed by a plank bridge.</summary>
        public const float BridgeGap = 3f;
        /// <summary>Width of the fence openings and of the bridges.</summary>
        public const float OpeningWidth = 4f;

        // Each island as (min x, min z, max x, max z).
        public static readonly Vector4 Camp = new Vector4(-12f, -12f, 12f, 12f);
        public static readonly Vector4 Quarry = new Vector4(12f + BridgeGap, -6f, 28f + BridgeGap, 10f);
        public static readonly Vector4 Grove = new Vector4(-12f, 12f + BridgeGap, 4f, 26f + BridgeGap);
        /// <summary>South of the camp: autumn trees, more logs per tree.</summary>
        public static readonly Vector4 Forest = new Vector4(-14f, -12f - BridgeGap - 16f, 8f, -12f - BridgeGap);
        /// <summary>East of the quarry (reached through it): big rocks, more stone per rock.</summary>
        public static readonly Vector4 Cliffs = new Vector4(28f + 2f * BridgeGap, -8f, 46f + 2f * BridgeGap, 12f);

        /// <summary>Openings: camp east side z 0..4 (to the quarry), camp north side x 0..4 (to the grove).</summary>
        public const float QuarryOpeningZ = 2f;
        public const float GroveOpeningX = 2f;
        /// <summary>Camp south side x -4..0 (to the forest); quarry east side z 0..4 (to the cliffs).</summary>
        public const float ForestOpeningX = -2f;
        public const float CliffsOpeningZ = 2f;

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

        // ------------------------------------------------------------------ buildings and pads

        /// <summary>
        /// Box turned around Y: <paramref name="size"/> is along (right, up, forward) where right and forward are
        /// the X and Z axes turned <paramref name="yawDegrees"/>, optionally tipped by <paramref name="pitchDegrees"/>
        /// around the turned right axis (for roof slabs).
        /// </summary>
        public static void OrientedBox(MeshData mesh, Vector3 center, Vector3 size, float yawDegrees, float pitchDegrees, Swatch swatch)
        {
            float yaw = yawDegrees * Mathf.Deg2Rad, pitch = pitchDegrees * Mathf.Deg2Rad;
            var right = new Vector3(Mathf.Cos(yaw), 0f, -Mathf.Sin(yaw));
            var flatForward = new Vector3(Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            Vector3 up = Vector3.up * Mathf.Cos(pitch) - flatForward * Mathf.Sin(pitch);
            Vector3 forward = flatForward * Mathf.Cos(pitch) + Vector3.up * Mathf.Sin(pitch);
            Vector3[] axes = { right * (size.x * 0.5f), up * (size.y * 0.5f), forward * (size.z * 0.5f) };
            for (int a = 0; a < 3; a++)
            {
                Vector3 u = axes[(a + 1) % 3], v = axes[(a + 2) % 3];
                foreach (float sign in new[] { 1f, -1f })
                {
                    Vector3 n = axes[a] * sign;
                    Vector3 c = center + n;
                    int i0 = mesh.Add(c - u - v, n, swatch), i1 = mesh.Add(c + u - v, n, swatch);
                    int i2 = mesh.Add(c + u + v, n, swatch), i3 = mesh.Add(c - u + v, n, swatch);
                    mesh.Quad(i0, i1, i2, i3);
                }
            }
        }

        /// <summary>Square frame of logs around a pad of side <paramref name="size"/> (centred, on y = 0), with short corner posts.</summary>
        public static MeshData PadFrame(float size)
        {
            var mesh = new MeshData();
            const float r = 0.09f;
            float h = size * 0.5f + r;
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2;
                float off = side % 2 == 0 ? h : -h;
                Vector3 a = alongX ? new Vector3(-h, r, off) : new Vector3(off, r, -h);
                Vector3 b = alongX ? new Vector3(h, r, off) : new Vector3(off, r, h);
                StyleGeometry.Cylinder(mesh, a, b, r, r, 7, side % 2 == 0 ? Swatch.WoodLight : Swatch.WoodDark, Swatch.Rope, true, true);
            }
            foreach (float x in new[] { -h, h })
            foreach (float z in new[] { -h, h })
                StyleGeometry.Cylinder(mesh, new Vector3(x, 0f, z), new Vector3(x, 0.32f, z), 0.12f, 0.11f, 7, Swatch.WoodDark, Swatch.Rope, true, false);
            return mesh;
        }

        /// <summary>
        /// Log cabin with a gable roof, centred on the origin, feet at y = 0: walls of stacked logs
        /// <paramref name="width"/> (X) by <paramref name="depth"/> (Z), <paramref name="wallHeight"/> high, ridge along X.
        /// A plank door on the +X wall when <paramref name="door"/> is true.
        /// </summary>
        public static MeshData LogCabin(float width, float depth, float wallHeight, float overhang, bool door, Swatch roof)
        {
            var mesh = new MeshData();
            const float r = 0.15f;
            float hw = width * 0.5f, hd = depth * 0.5f;
            // Solid core so nothing shows through the gaps between round logs.
            StyleGeometry.Box(mesh, new Vector3(0f, wallHeight * 0.5f, 0f), new Vector3(width - 0.1f, wallHeight, depth - 0.1f), Swatch.WoodDark);
            int rows = Mathf.Max(1, Mathf.RoundToInt(wallHeight / (2f * r)));
            float pitch = wallHeight / rows;
            for (int i = 0; i < rows; i++)
            {
                float y = pitch * (i + 0.5f);
                Swatch s = i % 2 == 0 ? Swatch.WoodLight : Swatch.Rope;
                foreach (float z in new[] { -hd, hd })
                    StyleGeometry.Cylinder(mesh, new Vector3(-hw - 0.18f, y, z), new Vector3(hw + 0.18f, y, z), r, r, 7, s, Swatch.Rope, true, true);
                foreach (float x in new[] { -hw, hw })
                    StyleGeometry.Cylinder(mesh, new Vector3(x, y, -hd - 0.18f), new Vector3(x, y, hd + 0.18f), r, r, 7, s, Swatch.Rope, true, true);
            }
            if (door)
                StyleGeometry.Box(mesh, new Vector3(hw + 0.17f, 0.55f, 0f), new Vector3(0.08f, 1.1f, 0.75f), Swatch.WoodDark);

            // Gable roof: two slabs meeting over the middle, and wooden triangles closing the ends.
            float rise = Mathf.Min(depth * 0.45f, 1.1f);
            float run = hd + overhang;
            float slope = Mathf.Atan2(rise, hd) * Mathf.Rad2Deg;
            float slabLength = Mathf.Sqrt(run * run + (rise * run / hd) * (rise * run / hd));
            float eaveY = wallHeight + rise - rise * run / hd;
            foreach (float sign in new[] { 1f, -1f })
            {
                // Slab centre half way between ridge and eave, lifted by half its thickness along its normal.
                var mid = new Vector3(0f, (wallHeight + rise + eaveY) * 0.5f, sign * run * 0.5f);
                float tilt = sign > 0f ? -slope : slope;
                var slab = new MeshData();
                OrientedBox(slab, Vector3.zero, new Vector3(width + 2f * overhang, 0.14f, slabLength), 0f, tilt, roof);
                float t = tilt * Mathf.Deg2Rad;
                mesh.Append(slab, mid + new Vector3(0f, Mathf.Cos(t), -Mathf.Sin(t)) * 0.07f, 0f, Vector3.one);
            }
            foreach (float x in new[] { -hw, hw })
            {
                var n = new Vector3(Mathf.Sign(x), 0f, 0f);
                int a = mesh.Add(new Vector3(x, wallHeight, -hd), n, Swatch.WoodLight);
                int b = mesh.Add(new Vector3(x, wallHeight, hd), n, Swatch.WoodLight);
                int c = mesh.Add(new Vector3(x, wallHeight + rise, 0f), n, Swatch.WoodLight);
                mesh.Triangle(a, b, c, n);
            }
            return mesh;
        }

        /// <summary>
        /// Market stall around the counter box (3 x 1 x 0.8 m centred at (0, 0.5, <paramref name="counterZ"/>)):
        /// plank counter, four posts, a red and white striped awning and two crates. Feet at y = 0.
        /// </summary>
        public static MeshData MarketStall(float counterZ)
        {
            var mesh = new MeshData();
            StyleGeometry.Box(mesh, new Vector3(0f, 0.45f, counterZ), new Vector3(2.9f, 0.9f, 0.75f), Swatch.WoodLight);
            for (int i = 0; i < 6; i++)
                StyleGeometry.Box(mesh, new Vector3(-1.2f + i * 0.48f, 0.45f, counterZ - 0.39f), new Vector3(0.05f, 0.85f, 0.03f), Swatch.WoodDark);
            StyleGeometry.Box(mesh, new Vector3(0f, 0.95f, counterZ), new Vector3(3.2f, 0.1f, 1f), Swatch.WoodDark);
            foreach (float x in new[] { -1.55f, 1.55f })
            foreach (float z in new[] { counterZ - 0.6f, counterZ + 0.5f })
                StyleGeometry.Cylinder(mesh, new Vector3(x, 0f, z), new Vector3(x, 2.15f, z), 0.08f, 0.07f, 7, Swatch.WoodDark, Swatch.WoodLight, true, false);
            const int stripes = 7;
            float stripe = 3.5f / stripes;
            for (int i = 0; i < stripes; i++)
            {
                var c = new Vector3(-1.75f + stripe * (i + 0.5f), 2.2f, counterZ - 0.05f);
                OrientedBox(mesh, c, new Vector3(stripe, 0.06f, 1.6f), 0f, 14f, i % 2 == 0 ? Swatch.MushroomRed : Swatch.FlowerWhite);
            }
            StyleGeometry.Box(mesh, new Vector3(-2.05f, 0.27f, counterZ + 0.1f), new Vector3(0.55f, 0.54f, 0.55f), Swatch.WoodLight);
            StyleGeometry.Box(mesh, new Vector3(-2.05f, 0.62f, counterZ + 0.15f), new Vector3(0.4f, 0.16f, 0.4f), Swatch.WoodDark);
            StyleGeometry.Box(mesh, new Vector3(2.0f, 0.22f, counterZ + 0.2f), new Vector3(0.45f, 0.44f, 0.45f), Swatch.WoodLight);
            return mesh;
        }

        // ------------------------------------------------------------------ guide

        /// <summary>Chunky yellow arrow pointing down, its tip at the origin, about 1.6 m tall.</summary>
        public static MeshData GuideMarker()
        {
            var mesh = new MeshData();
            StyleGeometry.Box(mesh, new Vector3(0f, 1.15f, 0f), new Vector3(0.38f, 0.9f, 0.38f), Swatch.Flag);
            // Four-sided head: tip at the origin, square base at y = 0.7.
            const float h = 0.7f, w = 0.42f;
            var tip = Vector3.zero;
            Vector3[] b = { new Vector3(-w, h, -w), new Vector3(w, h, -w), new Vector3(w, h, w), new Vector3(-w, h, w) };
            for (int i = 0; i < 4; i++)
            {
                Vector3 p0 = b[i], p1 = b[(i + 1) % 4];
                Vector3 n = Vector3.Cross(p1 - p0, tip - p0).normalized;
                Vector3 outward = (p0 + p1) * 0.5f;
                outward.y = 0f;
                if (Vector3.Dot(n, outward) < 0f) n = -n;
                mesh.Triangle(mesh.Add(p0, n, Swatch.Flag), mesh.Add(p1, n, Swatch.Flag), mesh.Add(tip, n, Swatch.Flag), n);
            }
            int[] top = new int[4];
            for (int i = 0; i < 4; i++) top[i] = mesh.Add(b[i], Vector3.up, Swatch.FlowerYellow);
            mesh.Quad(top[0], top[1], top[2], top[3]);
            return mesh;
        }

        /// <summary>Flat yellow arrow lying on the ground, pointing along +Z, centred on the origin, about 1 m long.</summary>
        public static MeshData GroundArrow()
        {
            var mesh = new MeshData();
            const float t = 0.06f;
            StyleGeometry.Box(mesh, new Vector3(0f, t * 0.5f, -0.2f), new Vector3(0.28f, t, 0.6f), Swatch.Flag);
            // Head: a flat triangular prism.
            Vector3 l = new Vector3(-0.38f, 0f, 0.1f), r = new Vector3(0.38f, 0f, 0.1f), f = new Vector3(0f, 0f, 0.55f);
            var up = Vector3.up * t;
            mesh.Triangle(mesh.Add(l + up, Vector3.up, Swatch.Flag), mesh.Add(r + up, Vector3.up, Swatch.Flag), mesh.Add(f + up, Vector3.up, Swatch.Flag), Vector3.up);
            Vector3[] ring = { l, f, r };
            for (int i = 0; i < 3; i++)
            {
                Vector3 a = ring[i], c = ring[(i + 1) % 3];
                Vector3 n = Vector3.Cross(Vector3.up, c - a).normalized;
                if (Vector3.Dot(n, (a + c) * 0.5f - new Vector3(0f, 0f, 0.25f)) < 0f) n = -n;
                int i0 = mesh.Add(a, n, Swatch.Flag), i1 = mesh.Add(c, n, Swatch.Flag), i2 = mesh.Add(c + up, n, Swatch.Flag), i3 = mesh.Add(a + up, n, Swatch.Flag);
                mesh.Quad(i0, i1, i2, i3);
            }
            return mesh;
        }

        private static float Sag(float t) => 0.14f * 4f * t * (1f - t);
    }
}
