using UnityEngine;

namespace TimberHaven.Helpers
{
    /// <summary>Marks a fence opening for helpers. Put it in the gap; set the area rectangle it leads to.</summary>
    public sealed class Doorway : MonoBehaviour
    {
        [SerializeField] private Transform campSide;
        [SerializeField] private Transform areaSide;
        [SerializeField] private Vector2 areaMin;
        [SerializeField] private Vector2 areaMax;

        public DoorwayData Data => new DoorwayData
        {
            campSide = campSide ? campSide.position : transform.position,
            areaSide = areaSide ? areaSide.position : transform.position,
            areaMin = areaMin,
            areaMax = areaMax,
        };

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            if (campSide) Gizmos.DrawWireSphere(campSide.position, 0.3f);
            if (areaSide) Gizmos.DrawWireSphere(areaSide.position, 0.3f);
            var c = new Vector3((areaMin.x + areaMax.x) * 0.5f, 0.1f, (areaMin.y + areaMax.y) * 0.5f);
            Gizmos.DrawWireCube(c, new Vector3(areaMax.x - areaMin.x, 0.2f, areaMax.y - areaMin.y));
        }
    }
}
