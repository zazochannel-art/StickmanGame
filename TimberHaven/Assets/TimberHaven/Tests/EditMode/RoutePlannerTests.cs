using System.Collections.Generic;
using NUnit.Framework;
using TimberHaven.Helpers;
using UnityEngine;

namespace TimberHaven.Tests
{
    public class RoutePlannerTests
    {
        private static readonly List<DoorwayData> Doors = new List<DoorwayData>
        {
            // East area x 12..28, z -6..10, opening at z = 2.
            new DoorwayData { campSide = new Vector3(10.6f, 0f, 2f), areaSide = new Vector3(13.6f, 0f, 2f), areaMin = new Vector2(12f, -6f), areaMax = new Vector2(28f, 10f) },
            // North area x -12..4, z 12..26, opening at x = 2.
            new DoorwayData { campSide = new Vector3(2f, 0f, 10.6f), areaSide = new Vector3(2f, 0f, 13.6f), areaMin = new Vector2(-12f, 12f), areaMax = new Vector2(4f, 26f) },
        };

        private static List<Vector3> Plan(Vector3 from, Vector3 to)
        {
            var path = new List<Vector3>();
            RoutePlanner.Plan(from, to, Doors, path);
            return path;
        }

        [Test]
        public void InsideCamp_GoesStraight()
        {
            var to = new Vector3(-6f, 0f, -7f);
            Assert.That(Plan(new Vector3(0f, 0f, 0f), to), Is.EqualTo(new[] { to }));
        }

        [Test]
        public void CampToArea_GoesThroughItsOpening()
        {
            var to = new Vector3(20f, 0f, 5f);
            Assert.That(Plan(new Vector3(-5f, 0f, -5f), to),
                Is.EqualTo(new[] { Doors[0].campSide, Doors[0].areaSide, to }));
        }

        [Test]
        public void AreaToCamp_LeavesThroughItsOpening()
        {
            var to = new Vector3(-6f, 0f, -7f);
            Assert.That(Plan(new Vector3(-5f, 0f, 20f), to),
                Is.EqualTo(new[] { Doors[1].areaSide, Doors[1].campSide, to }));
        }

        [Test]
        public void AreaToOtherArea_CrossesTheCamp()
        {
            var to = new Vector3(-5f, 0f, 20f);
            Assert.That(Plan(new Vector3(20f, 0f, 0f), to),
                Is.EqualTo(new[] { Doors[0].areaSide, Doors[0].campSide, Doors[1].campSide, Doors[1].areaSide, to }));
        }

        [Test]
        public void WithinSameArea_GoesStraight()
        {
            var to = new Vector3(25f, 0f, 8f);
            Assert.That(Plan(new Vector3(15f, 0f, -3f), to), Is.EqualTo(new[] { to }));
        }
    }
}
