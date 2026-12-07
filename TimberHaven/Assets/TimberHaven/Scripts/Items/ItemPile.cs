using System.Collections.Generic;
using UnityEngine;

namespace TimberHaven.Items
{
    /// <summary>A neat heap of items on the ground: rows and columns, then the next layer on top.</summary>
    public sealed class ItemPile : MonoBehaviour
    {
        [SerializeField, Min(1)] private int columns = 3;
        [SerializeField, Min(1)] private int rows = 3;
        [SerializeField] private Vector2 spacing = new Vector2(0.75f, 0.45f);
        [SerializeField, Min(0.01f)] private float layerHeight = 0.3f;

        private readonly List<StackItem> _items = new List<StackItem>();

        public int Count => _items.Count;

        /// <summary>Local position of slot <paramref name="index"/>; the grid is centred on the pile.</summary>
        public Vector3 SlotFor(int index)
        {
            int perLayer = columns * rows;
            int layer = index / perLayer;
            int inLayer = index % perLayer;
            int c = inLayer % columns;
            int r = inLayer / columns;
            return new Vector3(
                (c - (columns - 1) * 0.5f) * spacing.x,
                layer * layerHeight,
                (r - (rows - 1) * 0.5f) * spacing.y);
        }

        public void AddFlying(StackItem item, float duration = 0.3f, float arc = 1.2f)
        {
            item.FlyTo(transform, SlotFor(_items.Count), duration, arc);
            _items.Add(item);
        }

        public void AddInstant(StackItem item)
        {
            item.Snap(transform, SlotFor(_items.Count));
            _items.Add(item);
        }

        /// <summary>Removes the last item added, or null when empty.</summary>
        public StackItem TakeTop()
        {
            if (_items.Count == 0) return null;
            var item = _items[_items.Count - 1];
            _items.RemoveAt(_items.Count - 1);
            return item;
        }

        /// <summary>Removes the oldest item (bottom), so the newest stay visible on top.</summary>
        public StackItem TakeBottom()
        {
            if (_items.Count == 0) return null;
            var item = _items[0];
            _items.RemoveAt(0);
            for (int i = 0; i < _items.Count; i++) _items[i].Retarget(SlotFor(i));
            return item;
        }
    }
}
