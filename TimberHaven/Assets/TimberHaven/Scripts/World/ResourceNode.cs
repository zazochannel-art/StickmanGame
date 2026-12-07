using System.Collections.Generic;
using UnityEngine;

namespace TimberHaven.World
{
    /// <summary>
    /// A tree or rock. Gives a fixed number of items, shrinks to a stump when empty,
    /// then grows back after a while.
    /// </summary>
    public sealed class ResourceNode : MonoBehaviour
    {
        private static readonly List<ResourceNode> s_active = new List<ResourceNode>();
        /// <summary>Raised for every hit by anyone (player or helper), with the number of items taken.</summary>
        public static event System.Action<ResourceNode, int> Harvested;

        /// <summary>All enabled nodes in the scene.</summary>
        public static IReadOnlyList<ResourceNode> Active => s_active;

        [SerializeField] private ResourceType type = ResourceType.Wood;
        [SerializeField, Min(1)] private int yield = 4;
        [SerializeField, Min(0.05f)] private float hitInterval = 0.45f;
        [SerializeField, Min(0f)] private float regrowSeconds = 10f;
        [SerializeField, Min(0.1f)] private float interactRadius = 1.8f;
        [Tooltip("The part that shakes and shrinks. Its scale at start is the full size.")]
        [SerializeField] private Transform visual;
        [SerializeField, Range(0f, 1f)] private float depletedScale = 0.15f;
        [SerializeField] private float dropHeight = 1.2f;

        private int _remaining;
        private float _regrowAt;
        private float _shake;
        private Vector3 _fullScale = Vector3.one;
        private Quaternion _baseRotation = Quaternion.identity;

        public ResourceType Type => type;
        public float HitInterval => hitInterval;
        public float InteractRadius => interactRadius;
        public bool IsAvailable => _remaining > 0;
        public int Remaining => _remaining;
        public Vector3 DropPoint => transform.position + Vector3.up * dropHeight;

        /// <summary>The helper working on this node, so two helpers don't pick the same one. The player ignores it.</summary>
        public object Claimant { get; private set; }

        public bool TryClaim(object who)
        {
            if (Claimant != null && !ReferenceEquals(Claimant, who)) return false;
            Claimant = who;
            return true;
        }

        public void ReleaseClaim(object who)
        {
            if (ReferenceEquals(Claimant, who)) Claimant = null;
        }

        private void Awake()
        {
            _remaining = yield;
            if (visual)
            {
                _fullScale = visual.localScale;
                _baseRotation = visual.localRotation;
            }
        }

        private void OnEnable() => s_active.Add(this);
        private void OnDisable()
        {
            s_active.Remove(this);
            Claimant = null;
        }

        /// <summary>Takes up to <paramref name="amount"/> items. Returns how many were taken.</summary>
        public int Harvest(int amount)
        {
            if (amount <= 0 || _remaining <= 0) return 0;
            int taken = Mathf.Min(amount, _remaining);
            _remaining -= taken;
            _shake = 1f;
            if (_remaining == 0) _regrowAt = Time.time + regrowSeconds;
            Harvested?.Invoke(this, taken);
            return taken;
        }

        private void Update()
        {
            if (_remaining == 0 && Time.time >= _regrowAt) _remaining = yield;
            if (!visual) return;

            Vector3 target = _remaining > 0 ? _fullScale : _fullScale * depletedScale;
            visual.localScale = Vector3.Lerp(visual.localScale, target, 1f - Mathf.Exp(-8f * Time.deltaTime));

            _shake = Mathf.MoveTowards(_shake, 0f, Time.deltaTime * 4f);
            float wobble = Mathf.Sin(Time.time * 45f) * 6f * _shake;
            visual.localRotation = _baseRotation * Quaternion.Euler(wobble, 0f, wobble * 0.5f);
        }
    }
}
