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
        }
    }
}
