using UnityEngine;

namespace TimberHaven.World
{
    /// <summary>
    /// A small decorative animal: hops to a random spot near its home, waits, hops on.
    /// No physics and no gameplay effect. The visual child bobs up and down while moving.
    /// </summary>
    public sealed class AnimalWander : MonoBehaviour
    {
        [SerializeField] private Transform visual;
        [SerializeField, Min(0.1f)] private float radius = 2f;
        [SerializeField, Min(0.1f)] private float speed = 1.2f;
        [SerializeField, Min(0f)] private float hopHeight = 0.12f;
        [SerializeField, Min(0.1f)] private float hopsPerSecond = 3f;
        [SerializeField] private Vector2 waitRange = new Vector2(1f, 3.5f);

        private Vector3 _home;
        private Vector3 _target;
        private float _waitUntil;
        private float _hopPhase;

        /// <summary>A point inside the home circle for random numbers <paramref name="u"/> and <paramref name="v"/> in [0, 1).</summary>
        public static Vector2 PointInCircle(float u, float v, float r)
        {
            float a = u * Mathf.PI * 2f;
            float d = Mathf.Sqrt(v) * r;
            return new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d);
        }

        private void Awake()
        {
            _home = transform.position;
            _target = _home;
            _waitUntil = Time.time + Random.Range(0f, waitRange.y);
        }

        private void Update()
        {
            Vector3 p = transform.position;
            Vector3 to = _target - p;
            to.y = 0f;
            bool moving = Time.time >= _waitUntil && to.sqrMagnitude > 0.0025f;
            if (moving)
            {
                Vector3 step = Vector3.ClampMagnitude(to, speed * Time.deltaTime);
                transform.position = p + step;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), 540f * Time.deltaTime);
                _hopPhase += Time.deltaTime * hopsPerSecond;
            }
            else if (Time.time >= _waitUntil)
            {
                // Arrived: rest, then pick the next spot.
                _waitUntil = Time.time + Random.Range(waitRange.x, waitRange.y);
                Vector2 o = PointInCircle(Random.value, Random.value, radius);
                _target = _home + new Vector3(o.x, 0f, o.y);
                _hopPhase = 0f;
            }

            if (visual)
            {
                float hop = moving ? Mathf.Abs(Mathf.Sin(_hopPhase * Mathf.PI)) * hopHeight : 0f;
                visual.localPosition = new Vector3(0f, hop, 0f);
            }
        }
    }
}
