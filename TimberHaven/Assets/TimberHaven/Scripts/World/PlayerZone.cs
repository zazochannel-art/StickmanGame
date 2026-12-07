using TimberHaven.Player;
using UnityEngine;

namespace TimberHaven.World
{
    /// <summary>Base for floor pads that react while the player stands on them (round area, ignores height).</summary>
    public abstract class PlayerZone : MonoBehaviour
    {
        [SerializeField, Min(0.1f)] protected float radius = 1.4f;
        [SerializeField] protected CarryStack player;

        private bool _wasInside;
        protected float EnteredAt { get; private set; }

        protected virtual void Awake()
        {
            if (player == null) player = FindAnyObjectByType<CarryStack>();
        }

        protected bool PlayerInside()
        {
            if (player == null) return false;
            Vector3 d = player.transform.position - transform.position;
            d.y = 0f;
            bool inside = d.sqrMagnitude <= radius * radius;
            if (inside && !_wasInside) EnteredAt = Time.time;
            _wasInside = inside;
            return inside;
        }

        protected virtual void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
