using System.Collections.Generic;
using TimberHaven.Visuals;
using NUnit.Framework;
using UnityEngine;

namespace TimberHaven.Tests
{
    public class StyleGeometryTests
    {
        private static IslandSpec Spec(bool inWater = true) => new IslandSpec
        {
            Width = 8f, Depth = 6f, TopY = 0f, BottomY = -5.4f, InWater = inWater, WaterY = -5f, Seed = 12,
        };

        private static IEnumerable<TestCaseData> AllMeshes()
        {
            yield return new TestCaseData(StyleGeometry.Island(Spec())).SetName("Island");
            IslandSpec joined = Spec();
            joined.ExtendPosZ = true;
            joined.ExtendNegX = true;
            yield return new TestCaseData(StyleGeometry.Island(joined)).SetName("JoinedIsland");
            yield return new TestCaseData(StyleGeometry.Island(Spec(inWater: false))).SetName("RaisedLedge");
            yield return new TestCaseData(StyleGeometry.Rock(3)).SetName("Rock");
            yield return new TestCaseData(StyleGeometry.Tree(5)).SetName("Tree");
            yield return new TestCaseData(StyleGeometry.Bush(5)).SetName("Bush");
            yield return new TestCaseData(StyleGeometry.Flower(Swatch.FlowerPurple)).SetName("Flower");
            yield return new TestCaseData(StyleGeometry.GrassTuft(2)).SetName("GrassTuft");
            yield return new TestCaseData(StyleGeometry.Mushroom()).SetName("Mushroom");
            yield return new TestCaseData(StyleGeometry.Post(1.2f, 0.18f)).SetName("Post");
            yield return new TestCaseData(StyleGeometry.Palisade(8f, -5.5f, 5f, 4)).SetName("Palisade");
            yield return new TestCaseData(StyleGeometry.LogRaft(3f, 3f)).SetName("LogRaft");
            yield return new TestCaseData(StyleGeometry.Mountain(30f, 40f, 9)).SetName("Mountain");
            yield return new TestCaseData(StyleGeometry.RopeBridge(14f, 2.4f, 3)).SetName("RopeBridge");
            yield return new TestCaseData(StyleGeometry.Flag(2.6f)).SetName("Flag");
            yield return new TestCaseData(StyleGeometry.Log(3f, 0.3f)).SetName("Log");
            yield return new TestCaseData(StyleGeometry.PlankDoor(6f, 4f, 0.4f, 1)).SetName("PlankDoor");
            yield return new TestCaseData(StyleGeometry.HangingRock(4f, 5f, 2)).SetName("HangingRock");
            var box = new MeshData();
            StyleGeometry.Box(box, new Vector3(1f, 2f, 3f), new Vector3(2f, 1f, 0.5f), Swatch.WoodLight);
            yield return new TestCaseData(box).SetName("Box");
        }

        [TestCaseSource(nameof(AllMeshes))]
        public void Mesh_IsWellFormed(MeshData mesh)
        {
            Assert.That(mesh.VertexCount, Is.GreaterThan(0));
            Assert.That(mesh.Normals.Count, Is.EqualTo(mesh.VertexCount));
            Assert.That(mesh.Uvs.Count, Is.EqualTo(mesh.VertexCount));
            Assert.That(mesh.Triangles.Count % 3, Is.EqualTo(0));
            Assert.That(mesh.VertexCount, Is.LessThan(65535), "Must fit 16-bit indices (cheaper on phones).");
            foreach (int i in mesh.Triangles) Assert.That(i, Is.InRange(0, mesh.VertexCount - 1));
            foreach (Vector3 n in mesh.Normals) Assert.That(n.magnitude, Is.EqualTo(1f).Within(1e-3f));
        }

        /// <summary>Each triangle's visible side (Cross(b - a, c - a) in Unity) agrees with its vertex normals: no inside-out faces.</summary>
        [TestCaseSource(nameof(AllMeshes))]
        public void Mesh_FacesPointTheSameWayAsItsNormals(MeshData mesh)
        {
            int checkedCount = 0;
            for (int t = 0; t < mesh.Triangles.Count; t += 3)
            {
                int a = mesh.Triangles[t], b = mesh.Triangles[t + 1], c = mesh.Triangles[t + 2];
                Vector3 face = Vector3.Cross(mesh.Vertices[b] - mesh.Vertices[a], mesh.Vertices[c] - mesh.Vertices[a]);
                if (face.magnitude < 1e-6f) continue; // zero-size triangles at square corners
                Vector3 normals = mesh.Normals[a] + mesh.Normals[b] + mesh.Normals[c];
                Assert.That(Vector3.Dot(face, normals), Is.GreaterThan(0f), $"Triangle {t / 3} is inside out.");
                checkedCount++;
            }
            Assert.That(checkedCount, Is.GreaterThan(0));
        }

        [Test]
        public void Rock_FacesPointAwayFromItsCentre()
        {
            MeshData rock = StyleGeometry.Rock(7);
            for (int t = 0; t < rock.Triangles.Count; t += 3)
            {
                Vector3 a = rock.Vertices[rock.Triangles[t]], b = rock.Vertices[rock.Triangles[t + 1]], c = rock.Vertices[rock.Triangles[t + 2]];
                Assert.That(Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c), Is.GreaterThan(0f));
                Assert.That(a.magnitude, Is.LessThanOrEqualTo(StyleGeometry.RockMaxRadius + 1e-4f));
            }
        }

        [Test]
        public void Island_TopFacesPointUp_AndNothingRisesAboveTheWalkingSurface()
        {
            IslandSpec spec = Spec();
            MeshData island = StyleGeometry.Island(spec);
            foreach (Vector3 v in island.Vertices) Assert.That(v.y, Is.LessThanOrEqualTo(spec.TopY + 1e-4f));
            int upward = 0;
            for (int t = 0; t < island.Triangles.Count; t += 3)
            {
                Vector3 a = island.Vertices[island.Triangles[t]], b = island.Vertices[island.Triangles[t + 1]], c = island.Vertices[island.Triangles[t + 2]];
                if (a.y == spec.TopY && b.y == spec.TopY && c.y == spec.TopY)
                {
                    Assert.That(Vector3.Cross(b - a, c - a).y, Is.GreaterThan(0f), "The grass top must be visible from above.");
                    upward++;
                }
            }
            Assert.That(upward, Is.GreaterThan(0));
        }

        /// <summary>The visual never sticks out past the collider near the top, so you never seem to stand on air or fall off grass.</summary>
        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        public void Island_StaysInsideItsColliderNearTheTop(bool extendPosX, bool extendNegZ)
        {
            IslandSpec spec = Spec();
            spec.ExtendPosX = extendPosX;
            spec.ExtendNegZ = extendNegZ;
            MeshData island = StyleGeometry.Island(spec);
            float maxX = spec.Width * 0.5f + (extendPosX ? StyleGeometry.JoinOverlap : 0f);
            float minZ = -spec.Depth * 0.5f - (extendNegZ ? StyleGeometry.JoinOverlap : 0f);
            foreach (Vector3 v in island.Vertices)
            {
                if (v.y < spec.TopY - StyleGeometry.CleanTopDepth) continue;
                Assert.That(v.x, Is.InRange(-spec.Width * 0.5f - 1e-4f, maxX + 1e-4f));
                Assert.That(v.z, Is.InRange(minZ - 1e-4f, spec.Depth * 0.5f + 1e-4f));
            }
        }

        [Test]
        public void Island_InWater_HasFoamAndRocksAtTheWaterLine_RaisedLedgeHasNone()
        {
            IslandSpec spec = Spec();
            MeshData island = StyleGeometry.Island(spec);
            Vector2 foam = StylePalette.UV(Swatch.Foam);
            Vector2 rock = StylePalette.UV(Swatch.RockLight);
            Assert.That(island.Uvs.Exists(u => u.x == foam.x && u.y == foam.y), Is.True);
            Assert.That(island.Uvs.Exists(u => u.x == rock.x && u.y == rock.y), Is.True);

            MeshData ledge = StyleGeometry.Island(Spec(inWater: false));
            Assert.That(ledge.Uvs.Exists(u => u.x == foam.x && u.y == foam.y), Is.False);
            Assert.That(ledge.Uvs.Exists(u => u.x == rock.x && u.y == rock.y), Is.False);
        }

        [Test]
        public void Island_SameSeed_SameMesh_OtherSeed_DifferentMesh()
        {
            MeshData a = StyleGeometry.Island(Spec()), b = StyleGeometry.Island(Spec());
            IslandSpec other = Spec();
            other.Seed = 99;
            MeshData c = StyleGeometry.Island(other);
            Assert.That(a.VertexCount, Is.EqualTo(b.VertexCount));
            for (int i = 0; i < a.VertexCount; i++) Assert.That((a.Vertices[i] - b.Vertices[i]).magnitude, Is.LessThan(1e-6f));
            bool differs = a.VertexCount != c.VertexCount;
            for (int i = 0; !differs && i < a.VertexCount; i++) differs = (a.Vertices[i] - c.Vertices[i]).magnitude > 1e-4f;
            Assert.That(differs, Is.True);
        }

        [Test]
        public void RoundedRect_SquareCornerReachesTheCorner_RoundCornerCutsIt()
        {
            OutlinePoint[] square = StyleGeometry.RoundedRect(Vector3.zero, 2f, 1f, 0f, new[] { 0f, 0f, 0f, 0f });
            OutlinePoint[] round = StyleGeometry.RoundedRect(Vector3.zero, 2f, 1f, 0f, new[] { 0.5f, 0.5f, 0.5f, 0.5f });
            Assert.That(square.Length, Is.EqualTo(round.Length));
            float bestSquare = 0f, bestRound = 0f;
            foreach (OutlinePoint p in square) bestSquare = Mathf.Max(bestSquare, p.Position.x + p.Position.z);
            foreach (OutlinePoint p in round) bestRound = Mathf.Max(bestRound, p.Position.x + p.Position.z);
            Assert.That(bestSquare, Is.EqualTo(3f).Within(1e-4f));
            Assert.That(bestRound, Is.LessThan(2.9f));
        }

        [Test]
        public void Palisade_And_Raft_StayWithinTheirColliders()
        {
            MeshData wall = StyleGeometry.Palisade(8f, -5.5f, 5f, 1);
            foreach (Vector3 v in wall.Vertices)
            {
                Assert.That(v.y, Is.LessThanOrEqualTo(5f + 1e-4f));
                Assert.That(Mathf.Abs(v.x), Is.LessThanOrEqualTo(4f + 1e-3f));
            }
            MeshData raft = StyleGeometry.LogRaft(3f, 3f);
            foreach (Vector3 v in raft.Vertices)
            {
                Assert.That(v.y, Is.LessThanOrEqualTo(1e-4f), "The raft must not rise above the moving platform's top.");
                Assert.That(Mathf.Abs(v.x), Is.LessThanOrEqualTo(1.5f + 1e-3f));
                Assert.That(Mathf.Abs(v.z), Is.LessThanOrEqualTo(1.5f + 1e-3f));
            }
        }

        [Test]
        public void RopeBridge_PlanksAreTheWalkingSurface_AndStayWithinTheBridge()
        {
            MeshData bridge = StyleGeometry.RopeBridge(14f, 2.4f, 1);
            Vector2 plankA = StylePalette.UV(Swatch.WoodLight), plankB = StylePalette.UV(Swatch.WoodDark);
            for (int i = 0; i < bridge.VertexCount; i++)
            {
                Vector3 v = bridge.Vertices[i];
                Assert.That(v.z, Is.InRange(-0.1f, 14.1f));
                // Nothing but posts and ropes (outside the deck) rises above the walking surface.
                if (Mathf.Abs(v.x) < 1.2f) Assert.That(v.y, Is.LessThanOrEqualTo(1e-4f));
            }
            // Stretching for the extending bridge keeps unit normals.
            bridge.ScaleZ(1f / 14f);
            foreach (Vector3 n in bridge.Normals) Assert.That(n.magnitude, Is.EqualTo(1f).Within(1e-3f));
        }

        [Test]
        public void PlankDoor_FillsTheDoorLeafWithoutGrowingPastIt()
        {
            MeshData door = StyleGeometry.PlankDoor(6f, 4f, 0.4f, 2);
            foreach (Vector3 v in door.Vertices)
            {
                Assert.That(Mathf.Abs(v.x), Is.LessThanOrEqualTo(3f + 1e-4f));
                Assert.That(Mathf.Abs(v.y), Is.LessThanOrEqualTo(2f + 1e-4f));
                Assert.That(Mathf.Abs(v.z), Is.LessThanOrEqualTo(0.25f + 1e-4f));
            }
        }

        [Test]
        public void Palette_EverySwatchHasItsOwnCellInsideTheTexture()
        {
            var seen = new HashSet<(float, float)>();
            Assert.That(StylePalette.SwatchCount, Is.LessThanOrEqualTo(StylePalette.GridSize * StylePalette.GridSize));
            for (int i = 0; i < StylePalette.SwatchCount; i++)
            {
                Vector2 uv = StylePalette.UV((Swatch)i);
                Assert.That(uv.x, Is.InRange(0f, 1f));
                Assert.That(uv.y, Is.InRange(0f, 1f));
                Assert.That(seen.Add((uv.x, uv.y)), Is.True);
            }
        }
    }
}
