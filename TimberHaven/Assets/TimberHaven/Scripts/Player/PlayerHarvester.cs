using System;
using TimberHaven.Economy;
using TimberHaven.World;
using UnityEngine;

namespace TimberHaven.Player
{
    /// <summary>
    /// Gathers automatically from the nearest tree or rock in reach, while the backpack has room.
    /// Items per hit come from the Axe upgrade.
    /// </summary>
    public sealed class PlayerHarvester : MonoBehaviour
    {
        [SerializeField] private CarryStack stack;
        [Tooltip("Optional: swings on every hit.")]
        [SerializeField] private Transform toolPivot;

        private float _nextHitTime;
        private float _swing;

        /// <summary>The node being worked on, or null.</summary>
        public ResourceNode Target { get; private set; }

        /// <summary>Raised on every successful hit.</summary>
        public event Action<ResourceNode> Hit;

        private void Update()
        {
            Target = stack && !stack.IsFull ? FindNearest() : null;
            if (Target != null && Time.time >= _nextHitTime)
            {
                int power = Mathf.Max(1, Mathf.RoundToInt(GameManager.Instance ? GameManager.Instance.Stat(UpgradeIds.Tool) : 1f));
                int room = stack.Capacity - stack.Count;
                int gathered = Target.Harvest(Mathf.Min(power, room));
                for (int i = 0; i < gathered; i++)
                {
                    var from = Target.DropPoint + UnityEngine.Random.insideUnitSphere * 0.25f;
                    stack.TryAdd(Target.Type, from);
                }
                _nextHitTime = Time.time + Target.HitInterval;
                _swing = 1f;
                Hit?.Invoke(Target);
            }

            if (toolPivot)
            {
                _swing = Mathf.MoveTowards(_swing, 0f, Time.deltaTime * 4f);
                toolPivot.localRotation = Quaternion.Euler(Mathf.Sin(_swing * Mathf.PI) * 70f, 0f, 0f);
            }
        }

        private ResourceNode FindNearest()
        {
            ResourceNode best = null;
            float bestSqr = float.MaxValue;
            Vector3 p = transform.position;
            var all = ResourceNode.Active;
            for (int i = 0; i < all.Count; i++)
            {
                var n = all[i];
                if (!n.IsAvailable) continue;
                Vector3 d = n.transform.position - p;
                d.y = 0f;
                float sqr = d.sqrMagnitude;
                if (sqr <= n.InteractRadius * n.InteractRadius && sqr < bestSqr)
                {
                    best = n;
                    bestSqr = sqr;
                }
            }
            return best;
        }
    }
}
