using UnityEngine;

namespace TimberHaven.Fx
{
    /// <summary>
    /// One shared particle system for every small burst (wood chips, stone dust, sparkles),
    /// emitted by hand so there is a single draw call and no per-effect objects.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class FxManager : MonoBehaviour
    {
        public static FxManager Instance { get; private set; }

        private ParticleSystem _ps;

        private void Awake()
        {
            Instance = this;
            _ps = GetComponent<ParticleSystem>();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Throws <paramref name="count"/> particles outward and up from a point.</summary>
        public void Burst(Vector3 position, Color color, int count, float speed = 3f, float size = 0.15f, float lifetime = 0.6f)
        {
            if (_ps == null) return;
            var p = new ParticleSystem.EmitParams
            {
                position = position,
                startColor = color,
                startSize = size,
                startLifetime = lifetime,
                applyShapeToPosition = false,
            };
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.insideUnitSphere;
                dir.y = Mathf.Abs(dir.y) + 0.6f;
                p.velocity = dir.normalized * speed * Random.Range(0.6f, 1.1f);
                p.startSize = size * Random.Range(0.7f, 1.3f);
                _ps.Emit(p, 1);
            }
        }

        /// <summary>A ring of particles rising from the ground, for buying something.</summary>
        public void Ring(Vector3 center, Color color, float radius, int count)
        {
            if (_ps == null) return;
            var p = new ParticleSystem.EmitParams { startColor = color, startLifetime = 0.9f, applyShapeToPosition = false };
            for (int i = 0; i < count; i++)
            {
                float a = i / (float)count * Mathf.PI * 2f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                p.position = center + dir * radius + Vector3.up * 0.2f;
                p.velocity = dir * 1.5f + Vector3.up * Random.Range(4f, 6f);
                p.startSize = Random.Range(0.15f, 0.3f);
                _ps.Emit(p, 1);
            }
        }
    }
}
