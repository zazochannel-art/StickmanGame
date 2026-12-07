using TimberHaven.Visuals;
using NUnit.Framework;
using UnityEngine;

namespace TimberHaven.Tests
{
    public class CampSceneryTests
    {
        [Test]
        public void RopeFence_IsValidMesh_AndStaysOnItsLine()
        {
            var a = new Vector3(-11.6f, 0f, -11.6f);
            var b = new Vector3(11.6f, 0f, -11.6f);
            MeshData mesh = CampScenery.RopeFence(a, b, 2f, 7);

            Assert.Greater(mesh.VertexCount, 0);
            Assert.AreEqual(0, mesh.Triangles.Count % 3);
            Assert.AreEqual(mesh.VertexCount, mesh.Normals.Count);
            Assert.AreEqual(mesh.VertexCount, mesh.Uvs.Count);
            foreach (int index in mesh.Triangles) Assert.That(index, Is.InRange(0, mesh.VertexCount - 1));
            foreach (Vector3 p in mesh.Vertices)
            {
                Assert.That(p.x, Is.InRange(a.x - 0.2f, b.x + 0.2f));
                Assert.That(p.z, Is.InRange(a.z - 0.2f, a.z + 0.2f), "fence pokes sideways");
                Assert.That(p.y, Is.InRange(-0.2f, CampScenery.FencePostHeight + 0.15f));
            }
            foreach (Vector3 n in mesh.Normals) Assert.AreEqual(1f, n.magnitude, 1e-3f);
        }

        [Test]
        public void RopeFence_HasAPostAtBothEnds()
        {
            var a = new Vector3(0f, 0f, 0f);
            var b = new Vector3(0f, 0f, 7f);
            MeshData mesh = CampScenery.RopeFence(a, b, 2f, 1);
            bool nearA = false, nearB = false;
            foreach (Vector3 p in mesh.Vertices)
            {
                if (p.y > 1f && Mathf.Abs(p.z - a.z) < 0.2f) nearA = true;
                if (p.y > 1f && Mathf.Abs(p.z - b.z) < 0.2f) nearB = true;
            }
            Assert.IsTrue(nearA && nearB);
        }

        [Test]
        public void Islands_AreSeparatedByTheBridgeGap()
        {
            Assert.AreEqual(CampLayout.BridgeGap, CampLayout.Quarry.x - CampLayout.Camp.z, 1e-4f);
            Assert.AreEqual(CampLayout.BridgeGap, CampLayout.Grove.y - CampLayout.Camp.w, 1e-4f);
            // The grove lies north of the camp and the quarry east of it, so they never touch.
            Assert.Less(CampLayout.Grove.z, CampLayout.Quarry.x);
            Assert.AreEqual(CampLayout.BridgeGap, CampLayout.Camp.y - CampLayout.Forest.w, 1e-4f);
            Assert.AreEqual(CampLayout.BridgeGap, CampLayout.Cliffs.x - CampLayout.Quarry.z, 1e-4f);
        }

        [Test]
        public void Islands_DoNotOverlap()
        {
            var all = new[] { CampLayout.Camp, CampLayout.Quarry, CampLayout.Grove, CampLayout.Forest, CampLayout.Cliffs };
            for (int i = 0; i < all.Length; i++)
            for (int j = i + 1; j < all.Length; j++)
            {
                bool apart = all[i].z + 1f <= all[j].x || all[j].z + 1f <= all[i].x || all[i].w + 1f <= all[j].y || all[j].w + 1f <= all[i].y;
                Assert.IsTrue(apart, $"islands {i} and {j} overlap");
            }
        }

        [Test]
        public void Openings_LineUpOnBothIslands()
        {
            float half = CampLayout.OpeningWidth * 0.5f;
            // Quarry opening (along Z) lies on both the camp's east side and the quarry's west side.
            Assert.That(CampLayout.QuarryOpeningZ - half, Is.GreaterThanOrEqualTo(Mathf.Max(CampLayout.Camp.y, CampLayout.Quarry.y)));
            Assert.That(CampLayout.QuarryOpeningZ + half, Is.LessThanOrEqualTo(Mathf.Min(CampLayout.Camp.w, CampLayout.Quarry.w)));
            // Grove opening (along X) lies on both the camp's north side and the grove's south side.
            Assert.That(CampLayout.GroveOpeningX - half, Is.GreaterThanOrEqualTo(Mathf.Max(CampLayout.Camp.x, CampLayout.Grove.x)));
            Assert.That(CampLayout.GroveOpeningX + half, Is.LessThanOrEqualTo(Mathf.Min(CampLayout.Camp.z, CampLayout.Grove.z)));
            // Forest opening (along X) on the camp's south side and the forest's north side.
            Assert.That(CampLayout.ForestOpeningX - half, Is.GreaterThanOrEqualTo(Mathf.Max(CampLayout.Camp.x, CampLayout.Forest.x)));
            Assert.That(CampLayout.ForestOpeningX + half, Is.LessThanOrEqualTo(Mathf.Min(CampLayout.Camp.z, CampLayout.Forest.z)));
            // Cliffs opening (along Z) on the quarry's east side and the cliffs' west side.
            Assert.That(CampLayout.CliffsOpeningZ - half, Is.GreaterThanOrEqualTo(Mathf.Max(CampLayout.Quarry.y, CampLayout.Cliffs.y)));
            Assert.That(CampLayout.CliffsOpeningZ + half, Is.LessThanOrEqualTo(Mathf.Min(CampLayout.Quarry.w, CampLayout.Cliffs.w)));
        }
        private static void AssertValid(MeshData mesh)
        {
            Assert.Greater(mesh.VertexCount, 0);
            Assert.AreEqual(0, mesh.Triangles.Count % 3);
            Assert.AreEqual(mesh.VertexCount, mesh.Normals.Count);
            Assert.AreEqual(mesh.VertexCount, mesh.Uvs.Count);
            foreach (int index in mesh.Triangles) Assert.That(index, Is.InRange(0, mesh.VertexCount - 1));
            foreach (Vector3 n in mesh.Normals) Assert.AreEqual(1f, n.magnitude, 1e-3f);
        }

        [Test]
        public void Buildings_AreValidMeshes_AndFitTheirColliders()
        {
            MeshData hut = CampScenery.LogCabin(2.4f, 2.2f, 1.6f, 0.35f, true, Swatch.GrassSide);
            MeshData mill = CampScenery.LogCabin(3f, 2f, 1.2f, 0.25f, false, Swatch.MushroomRed);
            MeshData stall = CampScenery.MarketStall(2.1f);
            MeshData frame = CampScenery.PadFrame(2.4f);
            foreach (MeshData m in new[] { hut, mill, stall, frame }) AssertValid(m);

            // Nothing hangs much past the collider footprint (logs and eaves may stick out a little).
            foreach (Vector3 p in hut.Vertices)
            {
                Assert.That(p.x, Is.InRange(-1.2f - 0.55f, 1.2f + 0.55f));
                Assert.That(p.z, Is.InRange(-1.1f - 0.55f, 1.1f + 0.55f));
                Assert.That(p.y, Is.InRange(-0.01f, 1.6f + 1.3f));
            }
            // The market pile sits on the counter top at y = 1.05.
            float counterTop = float.MinValue;
            foreach (Vector3 p in stall.Vertices)
                if (System.Math.Abs(p.x) < 1.7f && System.Math.Abs(p.z - 2.1f) < 0.55f && p.y < 1.5f) counterTop = System.Math.Max(counterTop, p.y);
            Assert.AreEqual(1f, counterTop, 0.01f);
        }

        [Test]
        public void CabinRoof_CoversTheWalls()
        {
            MeshData mill = CampScenery.LogCabin(3f, 2f, 1.2f, 0.25f, false, Swatch.MushroomRed);
            float top = float.MinValue, front = float.MaxValue;
            foreach (Vector3 p in mill.Vertices) { top = System.Math.Max(top, p.y); front = System.Math.Min(front, p.z); }
            Assert.Greater(top, 1.2f + 0.5f);
            // Eaves reach past the front wall logs (radius 0.15) by the overhang.
            Assert.Less(front, -1f - 0.15f);
        }
        [Test]
        public void GuideArrows_AreValidMeshes()
        {
            MeshData marker = CampScenery.GuideMarker();
            MeshData ground = CampScenery.GroundArrow();
            AssertValid(marker);
            AssertValid(ground);
            // The marker's tip is its lowest point, at the origin; the ground arrow stays flat.
            foreach (Vector3 p in marker.Vertices) Assert.GreaterOrEqual(p.y, -1e-4f);
            foreach (Vector3 p in ground.Vertices) Assert.That(p.y, Is.InRange(-1e-4f, 0.07f));
        }
    }
}
