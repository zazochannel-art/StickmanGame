using System;
using System.Collections.Generic;
using TimberHaven.Economy;
using TimberHaven.Items;
using UnityEngine;

namespace TimberHaven.Player
{
    /// <summary>
    /// The pile of goods on the stickman's back. Its size limit comes from the Backpack upgrade.
    /// Items are added on top and sold from the top.
    /// </summary>
    public sealed class CarryStack : MonoBehaviour
    {
        [SerializeField] private Transform anchor;
        [SerializeField, Min(0.01f)] private float itemHeight = 0.3f;
        [SerializeField] private PlayerMover mover;
        [Tooltip("Degrees the pile leans per metre-per-second of speed.")]
        [SerializeField] private float leanPerSpeed = 2.2f;
        [SerializeField] private float maxLean = 14f;
        [SerializeField, Min(0f)] private float fallbackCapacity = 8f;

        private readonly List<StackItem> _items = new List<StackItem>();
        private Vector3 _leanVelocity;
        private Vector3 _leanEuler;

        public int Count => _items.Count;
        public int Capacity => Mathf.Max(1, Mathf.RoundToInt(GameManager.Instance ? GameManager.Instance.Stat(UpgradeIds.Capacity) : fallbackCapacity));
        public bool IsFull => _items.Count >= Capacity;
        public Transform Anchor => anchor;

        /// <summary>Raised whenever items are added or removed.</summary>
        public event Action Changed;

        private void Start()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            gm.RegisterCarriedSource(Snapshot);
            if (ItemPool.Instance == null) return;
            foreach (var type in gm.SavedCarried)
            {
                if (IsFull) break;
                var item = ItemPool.Instance.Get(type);
                item.Snap(anchor, SlotPosition(_items.Count));
                _items.Add(item);
            }
            if (_items.Count > 0) Changed?.Invoke();
        }

        /// <summary>Adds an item that flies in from <paramref name="worldFrom"/>. False when the backpack is full.</summary>
        public bool TryAdd(ResourceType type, Vector3 worldFrom)
        {
            if (IsFull || ItemPool.Instance == null) return false;
            var item = ItemPool.Instance.Get(type);
            item.transform.position = worldFrom;
            item.transform.rotation = UnityEngine.Random.rotation;
            item.FlyTo(anchor, SlotPosition(_items.Count), 0.35f, 0.9f);
            _items.Add(item);
            Changed?.Invoke();
            GameManager.Instance?.MarkDirty();
            return true;
        }

        /// <summary>Removes the top item. The caller owns it afterwards and must release it to the pool.</summary>
        public bool TryTakeTop(out StackItem item)
        {
            item = null;
            if (_items.Count == 0) return false;
            item = _items[_items.Count - 1];
            _items.RemoveAt(_items.Count - 1);
            Changed?.Invoke();
            GameManager.Instance?.MarkDirty();
            return true;
        }

        private List<int> Snapshot()
        {
            var list = new List<int>(_items.Count);
            foreach (var i in _items) list.Add((int)i.Type);
            return list;
        }

        private Vector3 SlotPosition(int index) => new Vector3(0f, index * itemHeight, 0f);

        private void LateUpdate()
        {
            if (!anchor || !mover) return;
            // Lean the pile backward when walking, like a wobbly tower.
            Vector3 local = transform.InverseTransformDirection(mover.Velocity);
            var target = new Vector3(
                Mathf.Clamp(-local.z * leanPerSpeed, -maxLean, maxLean),
                0f,
                Mathf.Clamp(local.x * leanPerSpeed, -maxLean, maxLean));
            _leanEuler = Vector3.SmoothDamp(_leanEuler, target, ref _leanVelocity, 0.18f);
            anchor.localRotation = Quaternion.Euler(_leanEuler);
        }
    }
}
