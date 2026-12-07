using System.Collections.Generic;
using UnityEngine;

namespace TimberHaven.Helpers
{
    /// <summary>An opening between the camp and a fenced area, with the rectangle (on X/Z) of that area.</summary>
    public struct DoorwayData
    {
        /// <summary>Point just inside the camp, in front of the opening.</summary>
        public Vector3 campSide;
        /// <summary>Point just inside the area, behind the opening.</summary>
        public Vector3 areaSide;
        public Vector2 areaMin;
        public Vector2 areaMax;

        public bool AreaContains(Vector3 p) =>
            p.x >= areaMin.x && p.x <= areaMax.x && p.z >= areaMin.y && p.z <= areaMax.y;
    }

    /// <summary>
    /// Plans a walk that goes through the fence openings instead of into the fence.
    /// The camp has no walls inside, so a route is at most: leave the current area, cross the camp, enter the target area.
    /// </summary>
    public static class RoutePlanner
    {
        public static void Plan(Vector3 from, Vector3 to, IList<DoorwayData> doors, List<Vector3> result)
        {
            result.Clear();
            int fromArea = AreaOf(from, doors);
            int toArea = AreaOf(to, doors);
            if (fromArea != toArea)
            {
                if (fromArea >= 0)
                {
                    result.Add(doors[fromArea].areaSide);
                    result.Add(doors[fromArea].campSide);
                }
                if (toArea >= 0)
                {
                    result.Add(doors[toArea].campSide);
                    result.Add(doors[toArea].areaSide);
                }
            }
            result.Add(to);
        }

        /// <summary>Index of the doorway whose area contains the point, or -1 for the camp.</summary>
        public static int AreaOf(Vector3 p, IList<DoorwayData> doors)
        {
            if (doors == null) return -1;
            for (int i = 0; i < doors.Count; i++)
                if (doors[i].AreaContains(p)) return i;
            return -1;
        }
    }
}
