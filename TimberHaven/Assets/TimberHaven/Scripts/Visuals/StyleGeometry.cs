using System;
using System.Collections.Generic;
using UnityEngine;

namespace TimberHaven.Visuals
{
    /// <summary>
    /// Colours of the cartoon art style. Every generated mesh uses ONE material whose texture is a small
    /// grid of flat colours (the palette); each vertex's UV points at the centre of one cell. One material
    /// for all scenery keeps draw calls and SRP-batcher switches low on phones.
    /// </summary>
    public enum Swatch
    {
        GrassTop, GrassSide, GrassDark, Earth1, Earth2, Earth3, RockLight, RockDark,
        WoodLight, WoodDark, Rope, Leaves1, Leaves2, Leaves3, Trunk, Foam,
        FlowerYellow, FlowerPurple, FlowerWhite, Mountain, MountainDark, MushroomRed, MushroomWhite, Flag,
    }

    public static class StylePalette
    {
        /// <summary>The palette texture is GridSize x GridSize cells.</summary>
        public const int GridSize = 8;
        public const int SwatchCount = (int)Swatch.Flag + 1;

        /// <summary>UV of the centre of the swatch's cell (cell i: column i % GridSize, row i / GridSize from the bottom).</summary>
        public static Vector2 UV(Swatch swatch)
        {
            int i = (int)swatch;
            return new Vector2((i % GridSize + 0.5f) / GridSize, (i / GridSize + 0.5f) / GridSize);
        }
    }

    /// <summary>Vertex/triangle lists for one generated mesh (copied into a UnityEngine.Mesh by the editor tools).</summary>
    public sealed class MeshData
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Vector2> Uvs = new List<Vector2>();
        public readonly List<int> Triangles = new List<int>();

        public int VertexCount => Vertices.Count;

        public int Add(Vector3 position, Vector3 normal, Swatch swatch)
        {
            Vertices.Add(position);
            Normals.Add(normal.normalized);
            Uvs.Add(StylePalette.UV(swatch));
            return Vertices.Count - 1;
        }

        /// <summary>
        /// Adds a triangle wound so that its front face points along <paramref name="facing"/>
        /// (Unity draws the side from which the vertices appear clockwise; its normal is Cross(b - a, c - a)).
        /// </summary>
        public void Triangle(int a, int b, int c, Vector3 facing)
        {
            Vector3 n = Vector3.Cross(Vertices[b] - Vertices[a], Vertices[c] - Vertices[a]);
            if (Vector3.Dot(n, facing) < 0f) (b, c) = (c, b);
            Triangles.Add(a);
            Triangles.Add(b);
            Triangles.Add(c);
        }

        public void Triangle(int a, int b, int c) => Triangle(a, b, c, Normals[a] + Normals[b] + Normals[c]);

        /// <summary>Quad from four vertices in order around its edge (either direction).</summary>
        public void Quad(int a, int b, int c, int d)
        {
            Vector3 facing = Normals[a] + Normals[b] + Normals[c] + Normals[d];
            Triangle(a, b, c, facing);
            Triangle(a, c, d, facing);
        }

        /// <summary>Appends <paramref name="other"/> scaled (positive scale only), turned <paramref name="yawDegrees"/> around Y, then moved.</summary>
        public void Append(MeshData other, Vector3 offset, float yawDegrees, Vector3 scale)
        {
            int start = Vertices.Count;
            float rad = yawDegrees * Mathf.Deg2Rad;
            float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
            for (int i = 0; i < other.Vertices.Count; i++)
            {
                Vector3 p = other.Vertices[i];
                Vertices.Add(RotateY(new Vector3(p.x * scale.x, p.y * scale.y, p.z * scale.z), c, s) + offset);
                Vector3 n = other.Normals[i];
                // Normals transform with the inverse scale.
                Normals.Add(RotateY(new Vector3(n.x / scale.x, n.y / scale.y, n.z / scale.z), c, s).normalized);
                Uvs.Add(other.Uvs[i]);
            }
            for (int i = 0; i < other.Triangles.Count; i++) Triangles.Add(other.Triangles[i] + start);
        }

        /// <summary>Stretches the mesh along Z (factor > 0), fixing the normals to match.</summary>
        public void ScaleZ(float factor)
        {
            for (int i = 0; i < Vertices.Count; i++)
            {
                Vector3 p = Vertices[i];
                Vertices[i] = new Vector3(p.x, p.y, p.z * factor);
                Vector3 n = Normals[i];
                Normals[i] = new Vector3(n.x, n.y, n.z / factor).normalized;
            }
        }

        /// <summary>Same rotation as Quaternion.Euler(0, yaw, 0) * p.</summary>
        public static Vector3 RotateY(Vector3 p, float cos, float sin) =>
            new Vector3(p.x * cos + p.z * sin, p.y, -p.x * sin + p.z * cos);
    }

    /// <summary>One point of a closed outline in the XZ plane, with its outward normal.</summary>
    public struct OutlinePoint
    {
        public Vector3 Position;
        public Vector3 Normal;
    }

    /// <summary>Description of one island-style block: grass cap, layered earth cliff, optional foam and rocks.</summary>
    public struct IslandSpec
    {
        /// <summary>Footprint of the walkable box (the collider), centred on the origin.</summary>
        public float Width, Depth;
        /// <summary>Walking surface height and where the cliff ends.</summary>
        public float TopY, BottomY;
        /// <summary>
        /// Sides that touch a neighbouring platform of the same height (+X, +Z, -X, -Z). The visual grows
        /// <see cref="StyleGeometry.JoinOverlap"/> into the neighbour there, with square corners, so the two read as one piece of land.
        /// </summary>
        public bool ExtendPosX, ExtendPosZ, ExtendNegX, ExtendNegZ;
        /// <summary>True when the cliff stands in the water: adds a foam ring and rocks at <see cref="WaterY"/>.</summary>
        public bool InWater;
        public float WaterY;
        public int Seed;
    }

    /// <summary>
    /// Procedural meshes for the cartoon island look (no imported models). Pure math, so it is unit tested.
    /// </summary>
    public static class StyleGeometry
    {
        public const float JoinOverlap = 0.5f;
        /// <summary>Nothing of an island (grass, rocks) pokes outside its collider within this depth below the top.</summary>
        public const float CleanTopDepth = 1f;
        public const int CornerSegments = 4;
        /// <summary>Thickness of the grass cap, and how far the earth below it is tucked in.</summary>
        public const float GrassDepth = 0.72f;
        public const float EarthTopInset = 0.2f;
        private const float StrataStep = 0.09f, StrataRecess = 0.03f;

        // ------------------------------------------------------------------ outlines

        /// <summary>
        /// Rounded rectangle, counter-clockwise seen from above, shrunk by <paramref name="inset"/> (negative grows it).
        /// Corner radii in the order (+X+Z), (-X+Z), (-X-Z), (+X-Z). Always 4 * (CornerSegments + 1) points, so rings line up.
        /// </summary>
        public static OutlinePoint[] RoundedRect(Vector3 center, float halfWidth, float halfDepth, float inset, float[] cornerRadii)
        {
            float hw = Mathf.Max(0.01f, halfWidth - inset);
            float hd = Mathf.Max(0.01f, halfDepth - inset);
            var points = new OutlinePoint[4 * (CornerSegments + 1)];
            float[] signX = { 1f, -1f, -1f, 1f };
            float[] signZ = { 1f, 1f, -1f, -1f };
            int k = 0;
            for (int corner = 0; corner < 4; corner++)
            {
                float radius = Mathf.Clamp(cornerRadii[corner] - inset, 0f, Mathf.Min(hw, hd));
                var cornerCenter = new Vector3(center.x + signX[corner] * (hw - radius), center.y, center.z + signZ[corner] * (hd - radius));
                float startAngle = corner * 90f;
                for (int s = 0; s <= CornerSegments; s++)
                {
                    float a = (startAngle + 90f * s / CornerSegments) * Mathf.Deg2Rad;
                    var n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    points[k++] = new OutlinePoint { Position = cornerCenter + n * radius, Normal = n };
                }
            }
            return points;
        }

        // ------------------------------------------------------------------ island

        public static MeshData Island(IslandSpec spec)
        {
            var rng = new System.Random(spec.Seed);
            var mesh = new MeshData();

            float minX = -spec.Width * 0.5f - (spec.ExtendNegX ? JoinOverlap : 0f);
            float maxX = spec.Width * 0.5f + (spec.ExtendPosX ? JoinOverlap : 0f);
            float minZ = -spec.Depth * 0.5f - (spec.ExtendNegZ ? JoinOverlap : 0f);
            float maxZ = spec.Depth * 0.5f + (spec.ExtendPosZ ? JoinOverlap : 0f);
            var center = new Vector3((minX + maxX) * 0.5f, 0f, (minZ + maxZ) * 0.5f);
            float hw = (maxX - minX) * 0.5f, hd = (maxZ - minZ) * 0.5f;

            float r = Mathf.Clamp(Mathf.Min(spec.Width, spec.Depth) * 0.18f, 0.2f, 0.9f);
            float[] radii =
            {
                spec.ExtendPosX || spec.ExtendPosZ ? 0f : r,
                spec.ExtendNegX || spec.ExtendPosZ ? 0f : r,
                spec.ExtendNegX || spec.ExtendNegZ ? 0f : r,
                spec.ExtendPosX || spec.ExtendNegZ ? 0f : r,
            };

            float top = spec.TopY;
            // ---- grass cap: flat top rolling over a rounded edge (quarter circle), a soft bulge, then a dark
            //      underside curling in, like the thick cartoon turf in the reference art.
            const float roll = 0.38f, flatInset = roll + 0.04f;
            int[] ringTop = Ring(mesh, RoundedRect(center, hw, hd, flatInset, radii), top, 0f, Vector3.up, 0f, Swatch.GrassTop);
            int middle = mesh.Add(new Vector3(center.x, top, center.z), Vector3.up, Swatch.GrassTop);
            for (int i = 0; i < ringTop.Length; i++) mesh.Triangle(middle, ringTop[i], ringTop[(i + 1) % ringTop.Length]);
            int[] previous = ringTop;
            const int rollSteps = 4;
            for (int k = 1; k <= rollSteps; k++)
            {
                float a = 90f * k / rollSteps * Mathf.Deg2Rad;
                float inset = flatInset - roll * Mathf.Sin(a);
                float y = top - roll * (1f - Mathf.Cos(a));
                int[] ring = Ring(mesh, RoundedRect(center, hw, hd, inset, radii), y, 0f, Vector3.up * Mathf.Cos(a), Mathf.Sin(a),
                    k < rollSteps ? Swatch.GrassTop : Swatch.GrassSide);
                Strip(mesh, previous, ring);
                previous = ring;
            }
            int[] bulge = Ring(mesh, RoundedRect(center, hw, hd, 0.02f, radii), top - roll - 0.14f, 0f, -0.15f * Vector3.up, 1f, Swatch.GrassSide);
            Strip(mesh, previous, bulge);
            int[] bulgeDark = Ring(mesh, RoundedRect(center, hw, hd, 0.02f, radii), top - roll - 0.14f, 0f, -0.4f * Vector3.up, 1f, Swatch.GrassDark);
            int[] lip = Ring(mesh, RoundedRect(center, hw, hd, EarthTopInset, radii), top - GrassDepth, 0f, -1.2f * Vector3.up, 1f, Swatch.GrassDark);
            Strip(mesh, bulgeDark, lip);

            // ---- earth cliff in strata: each band sticks out a little over the one below, with a small ledge between.
            float earthTop = top - GrassDepth;
            float earthBottom = Mathf.Min(spec.BottomY, earthTop - 0.2f);
            int pointCount = ringTop.Length;
            var wobble = new float[pointCount];
            Swatch[] earth = { Swatch.Earth1, Swatch.Earth2, Swatch.Earth3 };
            int band = rng.Next(3);
            float y0 = earthTop;
            float[] topInsets = EarthInsets(spec, y0, earthTop, earthBottom, wobble);
            while (y0 > earthBottom + 0.01f)
            {
                float y1 = Mathf.Max(earthBottom, y0 - Range(rng, 0.55f, 1.05f));
                if (y1 - earthBottom < 0.3f) y1 = earthBottom;
                for (int i = 0; i < pointCount; i++) wobble[i] = Range(rng, 0f, 0.1f);
                float[] bottomInsets = EarthInsets(spec, y1, earthTop, earthBottom, wobble);
                for (int i = 0; i < pointCount; i++) bottomInsets[i] += StrataRecess;
                Swatch colour = earth[band++ % earth.Length];
                int[] upper = Ring(mesh, Offset(RoundedRect(center, hw, hd, 0f, radii), topInsets), y0, 0f, Vector3.zero, 1f, colour);
                int[] lower = Ring(mesh, Offset(RoundedRect(center, hw, hd, 0f, radii), bottomInsets), y1, 0f, Vector3.zero, 1f, colour);
                Strip(mesh, upper, lower);
                if (y1 > earthBottom + 0.01f)
                {
                    float[] nextTop = EarthInsets(spec, y1, earthTop, earthBottom, wobble);
                    for (int i = 0; i < pointCount; i++) nextTop[i] -= StrataStep;
                    Swatch next = earth[band % earth.Length];
                    int[] ledgeIn = Ring(mesh, Offset(RoundedRect(center, hw, hd, 0f, radii), bottomInsets), y1, 0f, Vector3.up, 0f, next);
                    int[] ledgeOut = Ring(mesh, Offset(RoundedRect(center, hw, hd, 0f, radii), nextTop), y1, 0f, Vector3.up, 0f, next);
                    Strip(mesh, ledgeIn, ledgeOut);
                    topInsets = nextTop;
                }
                y0 = y1;
            }

            if (!spec.InWater) return mesh;

            // ---- foam ring on the water around the cliff foot.
            float foamY = spec.WaterY + 0.04f;
            int[] foamInner = Ring(mesh, RoundedRect(center, hw, hd, -0.1f, radii), foamY, 0f, Vector3.up, 0f, Swatch.Foam);
            int[] foamOuter = Ring(mesh, RoundedRect(center, hw, hd, -0.8f, radii), foamY, 0f, Vector3.up, 0f, Swatch.Foam);
            Strip(mesh, foamInner, foamOuter);

            // ---- rocks along the foot (and a few up the cliff on tall islands), never on a joined side.
            OutlinePoint[] foot = RoundedRect(center, hw, hd, 0f, radii);
            float perimeter = 2f * (hw + hd) * 2f;
            int rockCount = Mathf.Max(3, Mathf.RoundToInt(perimeter / 2.8f));
            float ceiling = top - CleanTopDepth;
            MeshData[] rockShapes = { Rock(spec.Seed * 7 + 1), Rock(spec.Seed * 7 + 2), Rock(spec.Seed * 7 + 3) };
            for (int i = 0; i < rockCount; i++)
            {
                OutlinePoint p = foot[rng.Next(foot.Length)];
                if (FacesJoinedSide(spec, p.Normal)) continue;
                float radius = Range(rng, 0.5f, 1.2f);
                float y = spec.WaterY + Range(rng, -0.4f, 0.4f);
                float scaleY = radius * Range(rng, 0.7f, 1.2f);
                scaleY = Mathf.Min(scaleY, (ceiling - y) / RockMaxRadius);
                if (scaleY <= 0.05f) continue;
                Vector3 at = p.Position + p.Normal * (radius * 0.35f);
                mesh.Append(rockShapes[i % rockShapes.Length], new Vector3(at.x, y, at.z), Range(rng, 0f, 360f), new Vector3(radius, scaleY, radius));
            }
            if (top - spec.WaterY > 3f)
            {
                int cliffRocks = Mathf.RoundToInt(perimeter / 6f);
                for (int i = 0; i < cliffRocks; i++)
                {
                    OutlinePoint p = foot[rng.Next(foot.Length)];
                    if (FacesJoinedSide(spec, p.Normal)) continue;
                    float radius = Range(rng, 0.45f, 0.85f);
                    float y = Range(rng, spec.WaterY + 1f, ceiling - radius * RockMaxRadius);
                    if (y + radius * RockMaxRadius > ceiling) continue;
                    Vector3 at = p.Position + p.Normal * (radius * 0.2f);
                    mesh.Append(rockShapes[(i + 1) % rockShapes.Length], new Vector3(at.x, y, at.z), Range(rng, 0f, 360f), new Vector3(radius, radius, radius));
                }
            }
            return mesh;
        }

        /// <summary>Largest distance of a <see cref="Rock"/> vertex from its centre (radius 1 before scaling).</summary>
        public const float RockMaxRadius = 1.15f;

        private static bool FacesJoinedSide(IslandSpec spec, Vector3 n) =>
            (spec.ExtendPosX && n.x > 0.5f) || (spec.ExtendNegX && n.x < -0.5f) ||
            (spec.ExtendPosZ && n.z > 0.5f) || (spec.ExtendNegZ && n.z < -0.5f);

        /// <summary>Cliff inset at height y: tucked under the grass at the top, flaring out at the water.</summary>
        private static float[] EarthInsets(IslandSpec spec, float y, float earthTop, float earthBottom, float[] wobble)
        {
            float t = earthTop - earthBottom > 0.01f ? Mathf.Clamp01((earthTop - y) / (earthTop - earthBottom)) : 0f;
            float flare = spec.InWater ? t * t : 0f;
            var insets = new float[wobble.Length];
            for (int i = 0; i < insets.Length; i++) insets[i] = Mathf.Lerp(EarthTopInset, -0.15f, flare) + wobble[i] * (1f - flare);
            return insets;
        }

        /// <summary>
        /// Moves each point inward by its inset. At a square corner (all of its points in one place) the whole corner
        /// moves together along the mitre, so the two walls stay straight instead of crossing over each other.
        /// </summary>
        private static OutlinePoint[] Offset(OutlinePoint[] outline, float[] insets)
        {
            const int perCorner = CornerSegments + 1;
            for (int corner = 0; corner < 4; corner++)
            {
                int first = corner * perCorner, last = first + CornerSegments;
                bool square = (outline[first].Position - outline[last].Position).sqrMagnitude < 1e-8f;
                Vector3 mitre = outline[first].Normal + outline[last].Normal;
                for (int i = first; i <= last; i++)
                {
                    if (square) outline[i].Position -= mitre * insets[first];
                    else outline[i].Position -= outline[i].Normal * insets[i];
                }
            }
            return outline;
        }

        /// <summary>
        /// A ring of vertices at height y. Normal = outward * <paramref name="outward"/> + <paramref name="extra"/>
        /// (+ <paramref name="up"/> * Vector3.up) so bevels shade softly.
        /// </summary>
        private static int[] Ring(MeshData mesh, OutlinePoint[] outline, float y, float up, Vector3 extra, float outward, Swatch swatch)
        {
            var ring = new int[outline.Length];
            for (int i = 0; i < outline.Length; i++)
            {
                Vector3 n = outline[i].Normal * outward + extra + Vector3.up * up;
                if (n.sqrMagnitude < 1e-6f) n = Vector3.up;
                Vector3 p = outline[i].Position;
                ring[i] = mesh.Add(new Vector3(p.x, y, p.z), n, swatch);
            }
            return ring;
        }

        private static void Strip(MeshData mesh, int[] upper, int[] lower)
        {
            int n = upper.Length;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                mesh.Quad(upper[i], upper[j], lower[j], lower[i]);
            }
        }

        // ------------------------------------------------------------------ props

        /// <summary>
        /// Soft rounded boulder, about radius 1 (at most <see cref="RockMaxRadius"/>): a lumpy sphere, smooth shaded,
        /// slightly flattened, like the pale stones around the islands in the reference art.
        /// </summary>
        public static MeshData Rock(int seed)
        {
            var rng = new System.Random(seed);
            Icosphere(2, out List<Vector3> unit, out List<int> tris);
            // Low-frequency lumps: a few random directions push the surface out or in.
            var lumps = new Vector3[5];
            var strength = new float[lumps.Length];
            for (int i = 0; i < lumps.Length; i++)
            {
                lumps[i] = new Vector3(Range(rng, -1f, 1f), Range(rng, -0.3f, 1f), Range(rng, -1f, 1f)).normalized;
                strength[i] = Range(rng, -0.12f, 0.14f);
            }
            var mesh = new MeshData();
            int start = mesh.VertexCount;
            for (int i = 0; i < unit.Count; i++)
            {
                Vector3 u = unit[i];
                float r = 0.95f;
                for (int k = 0; k < lumps.Length; k++)
                {
                    float d = Vector3.Dot(u, lumps[k]);
                    if (d > 0f) r += strength[k] * d * d;
                }
                r = Mathf.Clamp(r, 0.7f, RockMaxRadius);
                var p = new Vector3(u.x * r, u.y * r * 0.85f, u.z * r);
                mesh.Add(p, new Vector3(u.x, u.y / 0.85f, u.z), u.y < -0.35f ? Swatch.RockDark : Swatch.RockLight);
            }
            for (int t = 0; t < tris.Count; t += 3)
            {
                int a = start + tris[t], b = start + tris[t + 1], c = start + tris[t + 2];
                mesh.Triangle(a, b, c, mesh.Vertices[a] + mesh.Vertices[b] + mesh.Vertices[c]);
            }
            return mesh;
        }

        /// <summary>Round cartoon tree: tapered trunk and 3-4 soft leaf balls. Origin at the trunk's foot. About 3.5-4.5 m tall.</summary>
        public static MeshData Tree(int seed)
        {
            var rng = new System.Random(seed);
            var mesh = new MeshData();
            float height = Range(rng, 1.6f, 2.3f);
            Cylinder(mesh, new Vector3(0f, -0.2f, 0f), new Vector3(0f, height, 0f), 0.24f, 0.15f, 7, Swatch.Trunk, Swatch.Trunk, false, false);
            Swatch[] leaves = { Swatch.Leaves1, Swatch.Leaves2, Swatch.Leaves3 };
            int blobs = 3 + rng.Next(2);
            for (int i = 0; i < blobs; i++)
            {
                float angle = (i * 360f / blobs + Range(rng, -20f, 20f)) * Mathf.Deg2Rad;
                float spread = i == 0 ? 0f : Range(rng, 0.45f, 0.75f);
                var c = new Vector3(Mathf.Cos(angle) * spread, height + Range(rng, 0.2f, 0.9f) + (i == 0 ? 0.5f : 0f), Mathf.Sin(angle) * spread);
                float radius = i == 0 ? Range(rng, 1.0f, 1.25f) : Range(rng, 0.7f, 0.95f);
                // Only the big crown ball gets the finer sphere: keeps a tree around 400 vertices.
                Blob(mesh, c, new Vector3(radius, radius * 0.88f, radius), leaves[rng.Next(leaves.Length)], i == 0 ? 2 : 1);
            }
            return mesh;
        }

        public static MeshData Bush(int seed)
        {
            var rng = new System.Random(seed);
            var mesh = new MeshData();
            int blobs = 2 + rng.Next(2);
            for (int i = 0; i < blobs; i++)
            {
                float r = Range(rng, 0.4f, 0.65f);
                var c = new Vector3(Range(rng, -0.4f, 0.4f), r * 0.6f, Range(rng, -0.4f, 0.4f));
                Blob(mesh, c, new Vector3(r, r * 0.85f, r), i % 2 == 0 ? Swatch.Leaves2 : Swatch.Leaves1, 1);
            }
            return mesh;
        }

        /// <summary>Small flower: green stem and a coloured head, about 0.35 m tall.</summary>
        public static MeshData Flower(Swatch head)
        {
            var mesh = new MeshData();
            Cylinder(mesh, Vector3.zero, new Vector3(0f, 0.28f, 0f), 0.025f, 0.02f, 4, Swatch.GrassDark, Swatch.GrassDark, false, false);
            Blob(mesh, new Vector3(0f, 0.32f, 0f), new Vector3(0.12f, 0.07f, 0.12f), head, 0);
            Blob(mesh, new Vector3(0f, 0.35f, 0f), new Vector3(0.05f, 0.04f, 0.05f), Swatch.FlowerYellow == head ? Swatch.FlowerWhite : Swatch.FlowerYellow, 0);
            return mesh;
        }

        /// <summary>Tuft of 4 grass blades, about 0.35 m tall.</summary>
        public static MeshData GrassTuft(int seed)
        {
            var rng = new System.Random(seed);
            var mesh = new MeshData();
            for (int i = 0; i < 4; i++)
            {
                float angle = Range(rng, 0f, 360f) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                var foot = dir * Range(rng, 0f, 0.08f);
                var tip = foot + dir * Range(rng, 0.05f, 0.15f) + Vector3.up * Range(rng, 0.25f, 0.4f);
                Cylinder(mesh, foot, tip, 0.045f, 0.004f, 3, Swatch.GrassSide, Swatch.GrassSide, false, false);
            }
            return mesh;
        }

        public static MeshData Mushroom()
        {
            var mesh = new MeshData();
            Cylinder(mesh, Vector3.zero, new Vector3(0f, 0.55f, 0f), 0.16f, 0.13f, 8, Swatch.MushroomWhite, Swatch.MushroomWhite, false, false);
            Blob(mesh, new Vector3(0f, 0.6f, 0f), new Vector3(0.5f, 0.3f, 0.5f), Swatch.MushroomRed, 2);
            return mesh;
        }

        /// <summary>Wooden post, foot at the origin.</summary>
        public static MeshData Post(float height, float radius)
        {
            var mesh = new MeshData();
            Cylinder(mesh, Vector3.zero, new Vector3(0f, height, 0f), radius, radius * 0.92f, 8, Swatch.WoodDark, Swatch.WoodLight, true, false);
            return mesh;
        }

        /// <summary>
        /// Row of sharpened logs along X, centred on the origin, from <paramref name="bottomY"/> up to at most
        /// <paramref name="topY"/> (tips included).
        /// </summary>
        public static MeshData Palisade(float width, float bottomY, float topY, int seed)
        {
            var rng = new System.Random(seed);
            var mesh = new MeshData();
            const float radius = 0.3f, tip = 0.55f;
            int count = Mathf.Max(1, Mathf.RoundToInt(width / (radius * 2.05f)));
            float step = width / count;
            for (int i = 0; i < count; i++)
            {
                float x = -width * 0.5f + step * (i + 0.5f);
                float z = Range(rng, -0.06f, 0.06f);
                float shaftTop = topY - tip - Range(rng, 0f, 0.45f);
                Cylinder(mesh, new Vector3(x, bottomY, z), new Vector3(x, shaftTop, z), radius, radius, 7, Swatch.WoodLight, Swatch.WoodLight, false, false);
                Cylinder(mesh, new Vector3(x, shaftTop, z), new Vector3(x, shaftTop + tip, z), radius, 0.02f, 7, Swatch.WoodDark, Swatch.WoodDark, false, false);
            }
            return mesh;
        }

        /// <summary>
        /// Raft of logs lying along X for a sizeX x sizeZ moving platform whose top is at y = 0
        /// (logs reach down to about -0.6), plus two cross beams underneath.
        /// </summary>
        public static MeshData LogRaft(float sizeX, float sizeZ)
        {
            var mesh = new MeshData();
            const float radius = 0.3f;
            int count = Mathf.Max(1, Mathf.RoundToInt(sizeZ / (radius * 2f)));
            float step = sizeZ / count;
            for (int i = 0; i < count; i++)
            {
                float z = -sizeZ * 0.5f + step * (i + 0.5f);
                Cylinder(mesh, new Vector3(-sizeX * 0.5f, -radius, z), new Vector3(sizeX * 0.5f, -radius, z), radius, radius, 8, Swatch.WoodLight, Swatch.Rope, true, true);
            }
            foreach (float x in new[] { -sizeX * 0.3f, sizeX * 0.3f })
                Cylinder(mesh, new Vector3(x, -2f * radius - 0.08f, -sizeZ * 0.5f), new Vector3(x, -2f * radius - 0.08f, sizeZ * 0.5f), 0.12f, 0.12f, 6, Swatch.WoodDark, Swatch.WoodDark, true, true);
            return mesh;
        }

        /// <summary>Low-poly mountain cone, foot at y = 0, flat shaded.</summary>
        public static MeshData Mountain(float radius, float height, int seed)
        {
            var rng = new System.Random(seed);
            var mesh = new MeshData();
            const int sides = 9;
            var apex = new Vector3(Range(rng, -0.15f, 0.15f) * radius, height, Range(rng, -0.15f, 0.15f) * radius);
            var foot = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i * 360f / sides + Range(rng, -12f, 12f)) * Mathf.Deg2Rad;
                float rr = radius * Range(rng, 0.75f, 1.1f);
                foot[i] = new Vector3(Mathf.Cos(a) * rr, 0f, Mathf.Sin(a) * rr);
            }
            for (int i = 0; i < sides; i++)
            {
                Vector3 a = foot[i], b = foot[(i + 1) % sides];
                Vector3 n = Vector3.Cross(b - a, apex - a).normalized;
                Vector3 outward = ((a + b) * 0.5f).normalized;
                if (Vector3.Dot(n, outward) < 0f) n = -n;
                Swatch s = i % 2 == 0 ? Swatch.Mountain : Swatch.MountainDark;
                mesh.Triangle(mesh.Add(a, n, s), mesh.Add(b, n, s), mesh.Add(apex, n, s), n);
            }
            return mesh;
        }

        /// <summary>
        /// Plank bridge with rope railings on posts, lying along +Z from z = 0 to <paramref name="length"/>,
        /// walking surface at y = 0, <paramref name="width"/> wide (posts and ropes stand just outside it).
        /// </summary>
        public static MeshData RopeBridge(float length, float width, int seed)
        {
            var rng = new System.Random(seed);
            var mesh = new MeshData();
            const float plank = 0.42f, gap = 0.06f, thickness = 0.12f;
            int planks = Mathf.Max(1, Mathf.FloorToInt((length + gap) / (plank + gap)));
            float pitch = length / planks;
            for (int i = 0; i < planks; i++)
            {
                float z = pitch * (i + 0.5f);
                float w = width * Range(rng, 0.92f, 1f);
                Box(mesh, new Vector3(Range(rng, -0.04f, 0.04f), -thickness * 0.5f, z), new Vector3(w, thickness, pitch - gap),
                    rng.Next(4) == 0 ? Swatch.WoodDark : Swatch.WoodLight);
            }
            // Two beams under the planks.
            foreach (float x in new[] { -width * 0.32f, width * 0.32f })
                Box(mesh, new Vector3(x, -thickness - 0.07f, length * 0.5f), new Vector3(0.14f, 0.14f, length), Swatch.WoodDark);
            // Posts every ~2.4 m on both sides, rope at hand height and half way, sagging between posts.
            int spans = Mathf.Max(1, Mathf.RoundToInt(length / 2.4f));
            float side = width * 0.5f + 0.08f;
            foreach (float x in new[] { -side, side })
            {
                for (int i = 0; i <= spans; i++)
                {
                    float z = length * i / spans;
                    Cylinder(mesh, new Vector3(x, -0.25f, z), new Vector3(x, 1.05f, z), 0.07f, 0.06f, 6, Swatch.WoodDark, Swatch.WoodLight, true, false);
                }
                foreach (float h in new[] { 0.95f, 0.5f })
                {
                    for (int i = 0; i < spans; i++)
                    {
                        float z0 = length * i / spans, z1 = length * (i + 1) / spans;
                        const int pieces = 4;
                        for (int k = 0; k < pieces; k++)
                        {
                            float t0 = (float)k / pieces, t1 = (float)(k + 1) / pieces;
                            var a = new Vector3(x, h - Sag(t0), Mathf.Lerp(z0, z1, t0));
                            var b = new Vector3(x, h - Sag(t1), Mathf.Lerp(z0, z1, t1));
                            Cylinder(mesh, a, b, 0.03f, 0.03f, 4, Swatch.Rope, Swatch.Rope, false, false);
                        }
                    }
                }
            }
            return mesh;
        }

        private static float Sag(float t) => 0.16f * 4f * t * (1f - t);

        /// <summary>Flag pole with a yellow pennant, foot at the origin, about <paramref name="height"/> tall. The cloth points to +X.</summary>
        public static MeshData Flag(float height)
        {
            var mesh = new MeshData();
            Cylinder(mesh, Vector3.zero, new Vector3(0f, height, 0f), 0.07f, 0.05f, 7, Swatch.WoodDark, Swatch.WoodLight, false, false);
            Blob(mesh, new Vector3(0f, height + 0.05f, 0f), new Vector3(0.1f, 0.1f, 0.1f), Swatch.Flag, 0);
            // Cloth: two rows of a gently waving pennant, both sides.
            const int columns = 4;
            float topY = height - 0.12f, bottomY = height - 0.95f, length = 0.95f;
            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                var facing = new Vector3(0f, 0f, sideIndex == 0 ? -1f : 1f);
                int[] upper = new int[columns + 1], lower = new int[columns + 1];
                for (int c = 0; c <= columns; c++)
                {
                    float t = (float)c / columns;
                    float x = 0.06f + t * length;
                    float wave = 0.08f * Mathf.Sin(t * Mathf.PI * 1.6f);
                    float mid = (topY + bottomY) * 0.5f;
                    float half = (topY - bottomY) * 0.5f * (1f - t * 0.9f);
                    upper[c] = mesh.Add(new Vector3(x, mid + half, wave), facing, Swatch.Flag);
                    lower[c] = mesh.Add(new Vector3(x, mid - half, wave), facing, Swatch.Flag);
                }
                for (int c = 0; c < columns; c++) mesh.Quad(upper[c], upper[c + 1], lower[c + 1], lower[c]);
            }
            return mesh;
        }

        /// <summary>Wooden gate centred on the origin: vertical planks with two cross braces, inside the given box (braces stick out 0.05 m on each face).</summary>
        public static MeshData PlankDoor(float width, float height, float depth, int seed)
        {
            var rng = new System.Random(seed);
            var mesh = new MeshData();
            int planks = Mathf.Max(1, Mathf.RoundToInt(width / 0.5f));
            float pitch = width / planks;
            for (int i = 0; i < planks; i++)
            {
                float x = -width * 0.5f + pitch * (i + 0.5f);
                float h = height - Range(rng, 0f, 0.15f);
                Box(mesh, new Vector3(x, (h - height) * 0.5f, 0f), new Vector3(pitch - 0.05f, h, depth * 0.8f), rng.Next(3) == 0 ? Swatch.WoodDark : Swatch.WoodLight);
            }
            foreach (float y in new[] { -height * 0.28f, height * 0.28f })
                Box(mesh, new Vector3(0f, y, 0f), new Vector3(width - 0.1f, 0.35f, depth + 0.1f), Swatch.WoodDark);
            return mesh;
        }

        /// <summary>Log lying along X, centred on the origin, resting on y = 0.</summary>
        public static MeshData Log(float length, float radius)
        {
            var mesh = new MeshData();
            Cylinder(mesh, new Vector3(-length * 0.5f, radius, 0f), new Vector3(length * 0.5f, radius, 0f), radius, radius, 9, Swatch.WoodLight, Swatch.Rope, true, true);
            return mesh;
        }

        /// <summary>
        /// Rocky underside of a floating island: a jagged cone from a <paramref name="radius"/> ring at y = 0 down to a
        /// point <paramref name="depth"/> below, earth on top fading to rock.
        /// </summary>
        public static MeshData HangingRock(float radius, float depth, int seed)
        {
            var rng = new System.Random(seed);
            var mesh = new MeshData();
            const int sides = 9;
            var ring = new Vector3[sides];
            var middle = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = (i * 360f / sides + Range(rng, -10f, 10f)) * Mathf.Deg2Rad;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                ring[i] = dir * radius * Range(rng, 0.9f, 1f);
                middle[i] = dir * radius * Range(rng, 0.45f, 0.65f) + Vector3.up * (-depth * Range(rng, 0.4f, 0.6f));
            }
            var tip = new Vector3(Range(rng, -0.2f, 0.2f) * radius, -depth, Range(rng, -0.2f, 0.2f) * radius);
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                FlatTriangle(mesh, ring[i], ring[j], middle[j], Swatch.Earth2);
                FlatTriangle(mesh, ring[i], middle[j], middle[i], Swatch.Earth1);
                FlatTriangle(mesh, middle[i], middle[j], tip, i % 2 == 0 ? Swatch.RockLight : Swatch.RockDark);
            }
            return mesh;
        }

        /// <summary>Flat-shaded triangle facing away from the Y axis (for convex shapes around it).</summary>
        private static void FlatTriangle(MeshData mesh, Vector3 a, Vector3 b, Vector3 c, Swatch swatch)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            Vector3 centre = (a + b + c) / 3f;
            var outward = new Vector3(centre.x, 0f, centre.z);
            if (Vector3.Dot(n, outward) < 0f) n = -n;
            mesh.Triangle(mesh.Add(a, n, swatch), mesh.Add(b, n, swatch), mesh.Add(c, n, swatch), n);
        }

        /// <summary>Axis-aligned box with flat faces.</summary>
        public static void Box(MeshData mesh, Vector3 center, Vector3 size, Swatch swatch)
        {
            Vector3 h = size * 0.5f;
            Vector3[] normals = { Vector3.right, -Vector3.right, Vector3.up, -Vector3.up, Vector3.forward, -Vector3.forward };
            foreach (Vector3 n in normals)
            {
                // Two axes across the face.
                Vector3 u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 v = Vector3.Cross(n, u);
                var corners = new int[4];
                for (int k = 0; k < 4; k++)
                {
                    float su = k == 0 || k == 3 ? -1f : 1f, sv = k < 2 ? -1f : 1f;
                    Vector3 p = n + u * su + v * sv; // in -1..1 box space
                    corners[k] = mesh.Add(center + new Vector3(p.x * h.x, p.y * h.y, p.z * h.z), n, swatch);
                }
                mesh.Quad(corners[0], corners[1], corners[2], corners[3]);
            }
        }

        // ------------------------------------------------------------------ primitives

        /// <summary>Smooth ellipsoid.</summary>
        public static void Blob(MeshData mesh, Vector3 center, Vector3 radii, Swatch swatch, int subdivisions)
        {
            Icosphere(subdivisions, out List<Vector3> unit, out List<int> tris);
            int start = mesh.VertexCount;
            for (int i = 0; i < unit.Count; i++)
            {
                Vector3 u = unit[i];
                var p = new Vector3(u.x * radii.x, u.y * radii.y, u.z * radii.z);
                var n = new Vector3(u.x / radii.x, u.y / radii.y, u.z / radii.z);
                mesh.Add(center + p, n, swatch);
            }
            for (int t = 0; t < tris.Count; t += 3) mesh.Triangle(start + tris[t], start + tris[t + 1], start + tris[t + 2]);
        }

        /// <summary>Tapered cylinder from <paramref name="from"/> to <paramref name="to"/>, smooth sides, optional flat caps.</summary>
        public static void Cylinder(MeshData mesh, Vector3 from, Vector3 to, float radiusFrom, float radiusTo, int sides,
            Swatch side, Swatch cap, bool capTo, bool capFrom)
        {
            Vector3 axis = (to - from).normalized;
            Vector3 helper = Mathf.Abs(axis.y) < 0.9f ? Vector3.up : Vector3.right;
            Vector3 u = Vector3.Cross(axis, helper).normalized;
            Vector3 v = Vector3.Cross(axis, u).normalized;
            float slope = (radiusFrom - radiusTo) / Mathf.Max(0.001f, (to - from).magnitude);
            var lower = new int[sides];
            var upper = new int[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                Vector3 dir = u * Mathf.Cos(a) + v * Mathf.Sin(a);
                Vector3 n = dir + axis * slope;
                lower[i] = mesh.Add(from + dir * radiusFrom, n, side);
                upper[i] = mesh.Add(to + dir * radiusTo, n, side);
            }
            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                mesh.Quad(lower[i], lower[j], upper[j], upper[i]);
            }
            if (capTo) Cap(mesh, to, axis, u, v, radiusTo, sides, cap);
            if (capFrom) Cap(mesh, from, -axis, u, v, radiusFrom, sides, cap);
        }

        private static void Cap(MeshData mesh, Vector3 center, Vector3 normal, Vector3 u, Vector3 v, float radius, int sides, Swatch swatch)
        {
            if (radius < 0.01f) return;
            int middle = mesh.Add(center, normal, swatch);
            var ring = new int[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                ring[i] = mesh.Add(center + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius, normal, swatch);
            }
            for (int i = 0; i < sides; i++) mesh.Triangle(middle, ring[i], ring[(i + 1) % sides], normal);
        }

        /// <summary>Unit icosphere (subdivision 0 = 12 vertices, 1 = 42, 2 = 162).</summary>
        public static void Icosphere(int subdivisions, out List<Vector3> vertices, out List<int> triangles)
        {
            float t = (1f + Mathf.Sqrt(5f)) * 0.5f;
            vertices = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < vertices.Count; i++) vertices[i] = vertices[i].normalized;
            triangles = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            for (int s = 0; s < subdivisions; s++)
            {
                var cache = new Dictionary<long, int>();
                var next = new List<int>(triangles.Count * 4);
                for (int i = 0; i < triangles.Count; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                    int ab = Midpoint(vertices, cache, a, b), bc = Midpoint(vertices, cache, b, c), ca = Midpoint(vertices, cache, c, a);
                    next.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                triangles = next;
            }
        }

        private static int Midpoint(List<Vector3> vertices, Dictionary<long, int> cache, int a, int b)
        {
            long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
            if (cache.TryGetValue(key, out int index)) return index;
            vertices.Add(((vertices[a] + vertices[b]) * 0.5f).normalized);
            index = vertices.Count - 1;
            cache[key] = index;
            return index;
        }

        public static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
