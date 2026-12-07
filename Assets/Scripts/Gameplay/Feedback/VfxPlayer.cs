using UnityEngine;

namespace EchoRun.Gameplay.Feedback
{
    public enum VfxKind
    {
        /// <summary>Small grey puff at the feet (jump, landing, dash).</summary>
        Dust,
        /// <summary>Coloured sparks rising (checkpoint, plate, Echo).</summary>
        Sparkle,
        /// <summary>Multicoloured burst (level complete).</summary>
        Confetti,
    }

    /// <summary>
    /// Particle effects without creating objects at runtime: one world-space ParticleSystem per kind,
    /// and every effect is emitted from it at the requested position and colour (ParticleSystem.Emit).
    /// This is cheaper than pooling whole effect objects and allocates nothing per effect.
    /// The systems must have Simulation Space = World, Play On Awake off, Emission rate 0.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VfxPlayer : MonoBehaviour
    {
        [SerializeField] private ParticleSystem dust;
        [SerializeField] private ParticleSystem sparkle;
        [SerializeField] private ParticleSystem confetti;

        private static VfxPlayer _instance;

        private void Awake()
        {
            if (_instance == null) _instance = this;
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        /// <summary>Emits <paramref name="count"/> particles of <paramref name="kind"/> at a world position.</summary>
        public static void Emit(VfxKind kind, Vector3 position, Color color, int count)
        {
            if (_instance == null || count <= 0) return;
            ParticleSystem ps = _instance.Get(kind);
            if (ps == null) return;
            var p = new ParticleSystem.EmitParams
            {
                position = position,
                applyShapeToPosition = true,
            };
            // Confetti keeps the random colours set on the system; the others are tinted per call.
            if (kind != VfxKind.Confetti) p.startColor = color;
            ps.Emit(p, count);
        }

        private ParticleSystem Get(VfxKind kind)
        {
            switch (kind)
            {
                case VfxKind.Dust: return dust;
                case VfxKind.Sparkle: return sparkle;
                default: return confetti;
            }
        }
    }
}
