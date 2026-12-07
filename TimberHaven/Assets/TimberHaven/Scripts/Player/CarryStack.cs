using System;
using System.Collections.Generic;
using TimberHaven.Economy;
using TimberHaven.Items;
using TimberHaven.Save;
using UnityEngine;

namespace TimberHaven.Player
{
    /// <summary>
    /// The pile of goods on the stickman's back. Its size limit comes from the Backpack upgrade.
    /// Items are added on top and sold from the top.
    /// </summary>
    public sealed class CarryStack : MonoBehaviour, ISaveParticipant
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
            gm.Register(this);
            if (ItemPool.Instance == null || gm.Loaded == null) return;
            foreach (var t in gm.Loaded.carried)
            {
                if (IsFull) break;
                var item = ItemPool.Instance.Get((ResourceType)t);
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

        /// <summary>Takes an item that already exists (for example from a pile) onto the back.</summary>
        public bool TryAddExisting(StackItem item)
        {
            if (item == null || IsFull) return false;
            item.FlyTo(anchor, SlotPosition(_items.Count), 0.3f, 0.8f);
            _items.Add(item);
            Changed?.Invoke();
            GameManager.Instance?.MarkDirty();
            return true;
        }

        /// <summary>True when at least one item of <paramref name="type"/> is carried.</summary>
        public bool Contains(ResourceType type)
        {
            for (int i = 0; i < _items.Count; i++)
                if (_items[i].Type == type) return true;
            return false;
        }

        /// <summary>Total value of the carried items, priced by <paramref name="priceOf"/>.</summary>
        public int ValueOf(Func<ResourceType, int> priceOf)
        {
            int total = 0;
            for (int i = 0; i < _items.Count; i++) total += priceOf(_items[i].Type);
            return total;
        }

        /// <summary>
        /// Removes the highest item of one type, wherever it is in the pile; the items above drop down.
        /// The caller owns it afterwards.
        /// </summary>
        public bool TryTakeTopOf(ResourceType type, out StackItem item)
        {
            item = null;
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (_items[i].Type != type) continue;
                item = _items[i];
                _items.RemoveAt(i);
                for (int j = i; j < _items.Count; j++) _items[j].Retarget(SlotPosition(j));
                Changed?.Invoke();
                GameManager.Instance?.MarkDirty();
                return true;
            }
            return false;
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

        public void WriteTo(SaveData data)
        {
            data.carried.Clear();
            foreach (var i in _items) data.carried.Add((int)i.Type);
        }

        private void OnDestroy()
        {
            if (GameManager.Instance) GameManager.Instance.Unregister(this);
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
